using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BbxCommon;
using Unity.Entities;
using UnityEditor;

namespace HighLevelWar.Editor
{
    /// <summary>Edit Mode regression against real ECS components and the framework listener lifecycle.</summary>
    public static class CrownPlayerTerritoryVerification
    {
        public const string Output="AutoDoc/Temp/PlayerTerritoryTools/Evidence/RuntimeVerification.txt";
        public static string Run()
        {
            if(EditorApplication.isPlaying || EcsApi.GetSingletonRawComponent<CrownBattleComponent>()!=null)
                throw new InvalidOperationException("Requires Edit Mode without an active battle");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            var previous=World.DefaultGameObjectInjectionWorld;
            using var world=new World("Player territory Edit Mode verification");World.DefaultGameObjectInjectionWorld=world;
            var host=Entity.Null;var listeners=new StageListenerBase[]{new CrownTerritoryListener(),new CrownPlayerUnitsListener()};bool listening=false;
            var records=new List<string>();
            void Check(bool success,string description){if(!success)throw new InvalidOperationException(description);records.Add("PASS "+description);}
            // Only the test invokes the internal hooks; production registration is GameStage.AddStageListener.
            void Lifecycle(string method)
            {foreach(var listener in listeners)typeof(StageListenerBase).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(listener,null);}
            try
            {
                host=EcsApi.CreateEntity("CrownTerritoryVerification");var battle=host.AddRawComponent<CrownBattleComponent>();
                var state=new CrownBattleState{MapId="player-territory-proof",RandomState=123,Fog=false,Armies=new CrownArmyState[6],Intel=new CrownIntel[6]};battle.State=state;
                var map=new CrownMapDefinition{Id=state.MapId,Width=18,Height=8};state.ActiveMap=map;
                for(int p=0;p<state.Armies.Length;p++)
                {
                    state.Armies[p]=new CrownArmyState{Info={Control=p==2?CrownPlayerControl.Closed:CrownPlayerControl.Local,Team=p,Faction=CrownFaction.Empire}};
                    state.Intel[p]=new CrownIntel{BuildingOwners=new List<int>{0,4,-1},Prosperity=new List<int>{0,0,0},
                        HeadquartersTiers=new List<int>{1,1,1},CaptureProgress=new List<int>{0,0,0}};
                }
                map.Buildings.Add(new CrownBuildingDefinition{Id="left",Anchor=new CrownCell(0,2),Owner=0});
                map.Buildings.Add(new CrownBuildingDefinition{Id="right",Anchor=new CrownCell(8,2),Owner=4});
                map.Buildings.Add(new CrownBuildingDefinition{Id="neutral",Anchor=new CrownCell(17,2),Owner=-1});
                foreach(var definition in map.Buildings)state.Buildings.Add(new CrownBuildingState{Id=definition.Id,Owner=definition.Owner});
                CrownPlayerEntities.Initialize(battle);Lifecycle("OnLoad");listening=true;state.TerritoryInitialized.SetValue(1);
                Check(battle.Players.Count==5 && !battle.Players.ContainsKey(2),"only enabled player slots receive distinct entities");
                Check(battle.Players.Values.Distinct().Count()==5,"every role owns a separate ECS entity");
                var owner=battle.Players[4];var army=state.Armies[4];
                Check(ReferenceEquals(owner.GetRawComponent<CrownPlayerInfoComponent>().Data,army.Info) &&
                    ReferenceEquals(owner.GetRawComponent<CrownPlayerEconomyComponent>().Data,army.Economy) &&
                    ReferenceEquals(owner.GetRawComponent<CrownPlayerProgressionComponent>().Data,army.Progression) &&
                    ReferenceEquals(owner.GetRawComponent<CrownPlayerAiComponent>().Data,army.Ai) &&
                    ReferenceEquals(owner.GetRawComponent<CrownPlayerIntelComponent>().Data,state.Intel[4]),"player components and rule records share authority without copying");
                owner.GetRawComponent<CrownPlayerEconomyComponent>().Data.Gold=321;
                Check(army.Economy.Gold==321,"writes through a component are visible to existing rules");
                Check(state.Territory.OwnerAt(new CrownCell(0,2))==0 && state.Territory.OwnerAt(new CrownCell(8,2))==4,
                    "same-faction roles retain separate player-slot ownership, including slots beyond faction count");
                Check(state.Territory.OwnerAt(new CrownCell(4,2))==-1,"cells outside settlement reach remain unowned");
                AssertProjection(battle,Check);
                int revision=state.Territory.Revision;uint random=state.RandomState;
                CrownSettlementChanges.Set(state,state.Buildings[0],0,1);
                Check(state.Territory.Revision==revision+1 && state.Territory.OwnerAt(new CrownCell(4,2))==0,"prosperity event immediately expands player territory");
                revision=state.Territory.Revision;CrownSettlementChanges.Set(state,state.Buildings[0],0,1);
                Check(state.Territory.Revision==revision,"unchanged settlement values do not rebuild territory");
                CrownSettlementChanges.Set(state,state.Buildings[1],0,0);
                Check(state.Territory.OwnerAt(new CrownCell(8,2))==0 && owner.GetRawComponent<CrownPlayerTerritoryComponent>().Cells.Count==0,
                    "capture removes former owner cells and assigns the new player even within one faction");
                AssertProjection(battle,Check);
                var snapshot=ObjectPool<CrownPresentation.KnowledgeFrame>.Alloc();
                try
                {
                    snapshot.Read(state,0);int captured=snapshot.State.Territory.OwnerAt(new CrownCell(8,2));
                    CrownSettlementChanges.Set(state,state.Buildings[1],4,0);
                    Check(snapshot.State.Territory.OwnerAt(new CrownCell(8,2))==captured && state.Territory.OwnerAt(new CrownCell(8,2))==4,
                        "presentation snapshots retain their own territory after live ownership changes");
                }
                finally{snapshot.CollectToPool();}
                state.Fog=true;state.Intel[0].BuildingOwners[1]=-2;CrownUnitChanges.Notify(state,CrownUnitChangeKind.Visibility);
                int knownRevision=state.Territory.InfluenceFor(0,true).Revision;
                CrownSettlementChanges.Set(state,state.Buildings[1],1,3);
                Check(state.Territory.InfluenceFor(0,true).Revision==knownRevision,"hidden ownership and prosperity do not update observed terrain");
                state.Intel[0].BuildingOwners[1]=1;state.Intel[0].Prosperity[1]=3;CrownUnitChanges.Notify(state,CrownUnitChangeKind.Visibility);
                Check(state.Territory.InfluenceFor(0,true).Revision>knownRevision,"new settlement intelligence updates its observer projection by event");
                state.Fog=false;
                var unit=CrownEconomyRules.AddUnit(state,"Empire_Spearman",4,new CrownCell(10,5),false);
                var units=owner.GetRawComponent<CrownPlayerUnitsComponent>();
                Check(units.Units.Count==1 && ReferenceEquals(units.Units[0],unit),"ordinary unit spawn updates the owning entity roster");
                CrownTemporaryShieldRules.Absorb(unit,unit.Hp+unit.Shield+unit.TemporaryShield);
                Check(units.Units.Count==0,"authoritative fatal damage removes the unit from its player's roster before pool reuse");
                CrownUnitChanges.Notify(state,CrownUnitChangeKind.Removed,unit);state.Units.Remove(unit);unit.CollectToPool();
                unit=CrownEconomyRules.AddUnit(state,"Empire_Spearman",4,new CrownCell(10,5),false);
                CrownUnitChanges.Notify(state,CrownUnitChangeKind.Removed,unit);state.Units.Remove(unit);unit.CollectToPool();
                Check(units.Units.Count==0,"withdrawal removes roster references before the pooled unit is collected");
                unit=CrownEconomyRules.AddUnit(state,"Empire_Spearman",1,new CrownCell(10,5),false);
                CrownActionRules.Retire(state,1);
                Check(state.Territory.CellOwners.All(p=>p!=1) && battle.Players[1].GetRawComponent<CrownPlayerTerritoryComponent>().Cells.Count==0,
                    "ordinary retirement neutralizes every territory cell of that role");
                Check(battle.Players[1].GetRawComponent<CrownPlayerUnitsComponent>().Units.Count==0,"ordinary retirement clears the player's unit roster");
                revision=state.Territory.Revision;CrownActionRules.SettleVillageProsperity(state,0);
                Check(state.Buildings[0].Prosperity==2 && state.Territory.Revision==revision+1,
                    "ordinary prosperity settlement publishes its territory event");
                var capturer=CrownEconomyRules.AddUnit(state,"Empire_Spearman",4,map.Buildings[1].Anchor,false);state.CurrentPlayer=4;
                for(int turn=0;turn<3;turn++)CrownActionRules.SettleVillageCapture(state);
                Check(state.Buildings[1].Owner==4 && state.Territory.OwnerAt(map.Buildings[1].Anchor)==4,
                    "ordinary completed capture updates territory and the role's cell list");
                capturer.Cell=new CrownCell(10,5);CrownEconomyRules.AddUnit(state,"Empire_Spearman",3,map.Buildings[1].Anchor,false);
                CrownActionRules.SettleVillageProsperity(state,4);
                Check(state.Buildings[1].Owner==-1 && state.Territory.OwnerAt(map.Buildings[1].Anchor)==-1,
                    "ordinary hostile pressure neutralizes territory through the ownership event");
                Check(state.RandomState==random,"territory and roster maintenance never consume battle randomness");
                AssertProjection(battle,Check);
                revision=state.Territory.Revision;Lifecycle("OnUnload");listening=false;
                CrownSettlementChanges.Set(state,state.Buildings[0],0,3);
                Check(state.Territory.Revision==revision,"Stage listener unload detaches change subscriptions");
                Lifecycle("OnLoad");listening=true;CrownSettlementChanges.Set(state,state.Buildings[0],0,2);
                Check(state.Territory.Revision==revision+1,"reloaded listener observes each mutation once");
                var entities=battle.Players.Values.ToArray();
                Lifecycle("OnUnload");listening=false;host.Destroy();host=Entity.Null;
                Check(entities.All(e=>!world.EntityManager.Exists(e)),"battle teardown destroys every player entity");
                Check(units.Units.Count==0,"pooled roster components retain no unit references after teardown");
                Check(EcsApi.GetSingletonRawComponent<CrownBattleComponent>()==null,"battle singleton is removed after teardown");
                // Recreate to exercise entity/component pool reuse and fresh listener registration.
                host=EcsApi.CreateEntity("CrownTerritoryVerification");battle=host.AddRawComponent<CrownBattleComponent>();
                battle.State=new CrownBattleState{ActiveMap=map,MapId=map.Id};
                CrownPlayerEntities.Initialize(battle);
                Check(battle.Players.Count==2 && battle.Players.Values.All(e=>e.GetRawComponent<CrownPlayerUnitsComponent>().Units.Count==0 &&
                    e.GetRawComponent<CrownPlayerTerritoryComponent>().Cells.Count==0),"new battle reuses clean player components");
                host.Destroy();host=Entity.Null;
                return string.Join("\n",records);
            }
            catch(Exception error){records.Add("FAIL "+error);throw;}
            finally
            {
                if(listening)Lifecycle("OnUnload");
                if(host!=Entity.Null)host.Destroy();
                World.DefaultGameObjectInjectionWorld=previous;
                Directory.CreateDirectory(Path.GetDirectoryName(Output));File.WriteAllLines(Output,records);
            }
        }
        private static void AssertProjection(CrownBattleComponent battle,Action<bool,string> check)
        {
            var state=battle.State;var found=new HashSet<CrownCell>();
            foreach(var pair in battle.Players)
                foreach(var cell in pair.Value.GetRawComponent<CrownPlayerTerritoryComponent>().Cells)
                    if(!found.Add(cell) || state.Territory.OwnerAt(cell)!=pair.Key)throw new InvalidOperationException("Territory projections disagree");
            check(found.Count==state.Territory.CellOwners.Count(p=>p>=0),"global owner grid and all per-player cell lists agree exactly");
        }
    }
}
