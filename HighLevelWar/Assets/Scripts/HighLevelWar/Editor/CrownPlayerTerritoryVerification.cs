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
        public static string RunHazards(bool skip=false)
        {
            if(EditorApplication.isPlaying || EcsApi.GetSingletonRawComponent<CrownBattleComponent>()!=null)
                throw new InvalidOperationException("Requires idle Edit Mode");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            var records=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);records.Add("PASS "+label);}
            var map=new CrownMapDefinition{Id="hazard-proof",Width=12,Height=12};
            map.Buildings.Add(new CrownBuildingDefinition{Id="winter",Anchor=new CrownCell(4,4),Headquarters=true});
            var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,CurrentPlayer=1,Armies=new CrownArmyState[4]};
            var battle=new CrownBattleComponent{State=state};
            try
            {
                for(int p=0;p<4;p++)
                {
                    state.Armies[p]=new CrownArmyState{Info={Control=CrownPlayerControl.Local,Faction=p==0||p==3?CrownFaction.Northern:CrownFaction.Empire,Team=p==0||p==2?0:1}};
                }
                state.Buildings.Add(new CrownBuildingState{Id="winter",Owner=0});
                for(int p=0;p<6;p++)
                {
                    var unit=ObjectPool<CrownUnitState>.Alloc();unit.Id=p+1;unit.UnitId=p==4?"Goblin_Ogre":"Empire_Spearman";
                    unit.Owner=p<4?p:1;unit.Hp=p==5?1:10;unit.Cell=new CrownCell(3+p%3,3+p/3);state.Units.Add(unit);
                    if(p==1)unit.Shield=10;
                }
                CrownTerritoryRules.Refresh(state);CrownPresentation.Capture(battle);
                CrownTerritoryRules.ResolveEndTurnHazards(state);
                Check(state.Units.Find(u=>u.Id==1).Hp==10,"own northern unit immune");
                Check(state.Units.Find(u=>u.Id==3).Hp==10,"allied non-northern unit immune");
                Check(state.Units.Find(u=>u.Id==4).Hp==10,"enemy northern unit immune");
                Check(state.Units.Find(u=>u.Id==2).Hp==8 && state.Units.Find(u=>u.Id==5).Hp==8,"both enemy non-northern units damaged");
                Check(state.Units.Find(u=>u.Id==2).Shield==10,"environmental life loss preserves shields");
                Check(state.Units.All(u=>u.Id!=6) && state.Armies[1].Info.Lost==1,"fatal loss settled and collected once");
                Check(state.Events.Count(e=>e.Kind=="疆域伤害")==3,"one hit per victim");
                state.Phase=CrownPhase.Presenting;state.PhaseAfterPresentation=CrownPhase.Ready;
                CrownActionScheduling.Seal(battle);
                if(!skip)
                {
                    CrownPresentation.Tick(battle,.01f,false);
                    Check(battle.VisualUnits.Find(u=>u.Id==2).Hp==8 && battle.VisualUnits.Find(u=>u.Id==5).Hp==8 && battle.VisualUnits.Find(u=>u.Id==6).Hp==0,"all visual HP updates share the first tick");
                    Check(battle.PresentationIndex==0,"batch remains at a single presentation cursor during feedback");
                }
                CrownPresentation.Tick(battle,10,skip);
                Check(state.Phase==CrownPhase.Ready && !battle.VisualSnapshot,"batch including death completes and releases snapshots");
                File.WriteAllLines("AutoDoc/Temp/2026-11-09-Territory-Verification"+(skip?"-Skip":"")+".txt",records);
                return string.Join("\n",records);
            }
            finally
            {
                CrownPresentation.ClearAllSnapshots(battle);
                foreach(var unit in state.Units)unit.CollectToPool();state.Units.Clear();
            }
        }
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
                var state=new CrownBattleState{MapId="player-territory-proof",RandomState=123,Armies=new CrownArmyState[6]};battle.State=state;
                var map=new CrownMapDefinition{Id=state.MapId,Width=18,Height=8};state.ActiveMap=map;
                for(int p=0;p<state.Armies.Length;p++)
                {
                    state.Armies[p]=new CrownArmyState{Info={Control=p==2?CrownPlayerControl.Closed:CrownPlayerControl.Local,Team=p,Faction=CrownFaction.Empire}};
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
                    ReferenceEquals(owner.GetRawComponent<CrownPlayerAiComponent>().Data,army.Ai),"player components and rule records share authority without copying");
                owner.GetRawComponent<CrownPlayerEconomyComponent>().Data.Gold=321;
                Check(army.Economy.Gold==321,"writes through a component are visible to existing rules");
                Check(state.Territory.OwnerAt(new CrownCell(0,2))==0 && state.Territory.OwnerAt(new CrownCell(8,2))==4,
                    "same-faction roles retain separate player-slot ownership, including slots beyond faction count");
                Check(state.Territory.OwnerAt(new CrownCell(4,2))==-1,"cells outside settlement reach remain unowned");
                AssertProjection(battle,Check);
                void Flush()=>battle.PresentationCompleted.SetValue(battle.PresentationCompleted.Value+1);
                int revision=state.Territory.Revision;uint random=state.RandomState;
                CrownSettlementChanges.Set(state,state.Buildings[0],0,1);
                Check(state.Territory.Revision==revision && state.Territory.DirtyCells.Count>0,"prosperity marks cells without recomputing before playlist completion");Flush();
                Check(state.Territory.Revision==revision+1 && state.Territory.OwnerAt(new CrownCell(4,2))==0,"playlist completion expands player territory");
                revision=state.Territory.Revision;CrownSettlementChanges.Set(state,state.Buildings[0],0,1);
                Check(state.Territory.Revision==revision,"unchanged settlement values do not rebuild territory");
                CrownSettlementChanges.Set(state,state.Buildings[1],0,0);Flush();
                Check(state.Territory.OwnerAt(new CrownCell(8,2))==0 && owner.GetRawComponent<CrownPlayerTerritoryComponent>().Cells.Count==0,
                    "capture removes former owner cells and assigns the new player even within one faction");
                AssertProjection(battle,Check);
                var snapshot=ObjectPool<CrownPresentation.BattleFrame>.Alloc();
                try
                {
                    snapshot.Read(state,0);int captured=snapshot.State.Territory.OwnerAt(new CrownCell(8,2));
                    CrownSettlementChanges.Set(state,state.Buildings[1],4,0);Flush();
                    Check(snapshot.State.Territory.OwnerAt(new CrownCell(8,2))==captured && state.Territory.OwnerAt(new CrownCell(8,2))==4,
                        "presentation snapshots retain their own territory after live ownership changes");
                }
                finally{snapshot.CollectToPool();}
                var unit=CrownEconomyRules.AddUnit(state,"Empire_Spearman",4,new CrownCell(10,5),false);
                var units=owner.GetRawComponent<CrownPlayerUnitsComponent>();
                Check(units.Units.Count==1 && ReferenceEquals(units.Units[0],unit),"ordinary unit spawn updates the owning entity roster");
                var component=battle.UnitEntities[unit.Id].GetRawComponent<CrownUnitBuffComponent>();
                Check(component.UnitId==unit.Id && ReferenceEquals(component.Buffs,unit.Buffs),"spawn binds a single shared buff list");
                int armor=CrownBoardRules.UnitData(unit).Armor;
                int savedTurn=state.Armies[4].Info.OwnTurn;
                var protection=new CrownAttributeSource{Id="proof-ward",Description="Ward",
                    Changes={new CrownAttributeChange{Attribute=ECrownAttribute.Armor,Flat=1,Multiplier=1}}};
                void Ward(int duration)=>CrownBuffRules.AddTimed(state,unit,unit,protection,duration,
                    "Crown_Tech_empire_iron_shield","Armor per layer",maxStacks:2);
                Ward(1);Ward(2);Ward(1);
                var visible=new List<CrownUnitBuff>();
                CrownBuffRules.CollectVisible(unit,visible);
                var ward=visible.Single(x=>x.SourceId=="buff:proof-ward");
                Check(ward.Stacks==2 && ward.SourceActorId==unit.Id && ward.SourcePlayer==4 &&
                    CrownBuffRules.RemainingTurns(state,unit,ward)==2 && !ward.Negative && ward.EffectDescription=="Armor per layer",
                    "layer cap, longer refresh, origin and tooltip fields");
                Check(CrownBoardRules.UnitData(unit).Armor==armor+2 && protection.Changes[0].Flat==1,
                    "stacked attributes use one effective source without changing the template");
                var saved=UnityEngine.JsonUtility.FromJson<CrownUnitBuff>(UnityEngine.JsonUtility.ToJson(ward));
                Check(saved.IconKey==ward.IconKey && saved.Stacks==2 && saved.ExpiresOnOwnTurn==ward.ExpiresOnOwnTurn,
                    "buff fields survive a snapshot round trip");
                Check(CrownBuffRules.RemoveTimed(unit,protection.Id) && !CrownBuffRules.RemoveTimed(unit,protection.Id) &&
                    CrownBoardRules.UnitData(unit).Armor==armor,"dispel restores attributes and is idempotent");
                protection.Changes[0]=new CrownAttributeChange{Attribute=ECrownAttribute.Armor,Flat=-1,Multiplier=1};
                CrownBuffRules.AddTimed(state,unit,unit,protection,1,"Crown_Tech_republic_armor_shred","Reduced armor",true);
                Check(component.Buffs.Any(x=>x.Negative) && CrownBoardRules.UnitData(unit).Armor==armor-1,"debuff reduces effective armor");
                state.Armies[4].Info.OwnTurn=savedTurn+1;
                CrownBuffRules.Dispatch(state,CrownCombatEventKind.OwnTurnEnded,player:4);
                state.Armies[4].Info.OwnTurn=savedTurn;
                Check(!unit.Buffs.Exists(x=>x.SourceId=="buff:proof-ward") && CrownBoardRules.UnitData(unit).Armor==armor,
                    "own turn expiry removes the status and its attribute source");
                CrownBuffRules.ApplyFrozen(state,unit,unit);
                CrownBuffRules.CollectVisible(unit,visible);
                var frozen=visible.Single(b=>b.Kind==CrownBuffKind.Frozen);
                Check(frozen.Negative && frozen.IconKey=="Crown_Buff_Frozen" && frozen.SourceActorId==unit.Id &&
                    CrownBuffRules.DisplayStacks(frozen)==1,"legacy frozen effect exposes its icon and source");
                Ward(1);
                CrownTemporaryShieldRules.Absorb(unit,unit.Hp+unit.Shield+unit.TemporaryShield);
                Check(units.Units.Count==0,"authoritative fatal damage removes the unit from its player's roster before pool reuse");
                CrownUnitChanges.Notify(state,CrownUnitChangeKind.Removed,unit);state.RemoveUnitAt(state.Units.IndexOf(unit));unit.CollectToPool();
                Check(battle.UnitEntities.Count==0 && component.Buffs==null,"withdrawal releases the buff component");
                unit=CrownEconomyRules.AddUnit(state,"Empire_Spearman",4,new CrownCell(10,5),false);
                Check(!unit.Buffs.Exists(x=>x.SourceId=="buff:proof-ward") &&
                    ReferenceEquals(battle.UnitEntities[unit.Id].GetRawComponent<CrownUnitBuffComponent>().Buffs,unit.Buffs),
                    "pooled unit and component retain no old buffs");
                CrownUnitChanges.Notify(state,CrownUnitChangeKind.Removed,unit);state.RemoveUnitAt(state.Units.IndexOf(unit));unit.CollectToPool();
                Check(units.Units.Count==0,"withdrawal removes roster references before the pooled unit is collected");
                unit=CrownEconomyRules.AddUnit(state,"Empire_Spearman",1,new CrownCell(10,5),false);
                CrownActionRules.Retire(state,1);Flush();
                Check(state.Territory.CellOwners.All(p=>p!=1) && battle.Players[1].GetRawComponent<CrownPlayerTerritoryComponent>().Cells.Count==0,
                    "ordinary retirement neutralizes every territory cell of that role");
                Check(battle.Players[1].GetRawComponent<CrownPlayerUnitsComponent>().Units.Count==0,"ordinary retirement clears the player's unit roster");
                revision=state.Territory.Revision;CrownActionRules.SettleVillageProsperity(state,0);Flush();
                Check(state.Buildings[0].Prosperity==2 && state.Territory.Revision==revision+1,
                    "ordinary prosperity settlement publishes its territory event");
                var capturer=CrownEconomyRules.AddUnit(state,"Empire_Spearman",4,map.Buildings[1].Anchor,false);state.CurrentPlayer=4;
                for(int turn=0;turn<3;turn++)CrownActionRules.SettleVillageCapture(state);Flush();
                Check(state.Buildings[1].Owner==4 && state.Territory.OwnerAt(map.Buildings[1].Anchor)==4,
                    "ordinary completed capture updates territory and the role's cell list");
                capturer.Cell=new CrownCell(10,5);CrownEconomyRules.AddUnit(state,"Empire_Spearman",3,map.Buildings[1].Anchor,false);
                CrownActionRules.SettleVillageProsperity(state,4);Flush();
                Check(state.Buildings[1].Owner==-1 && state.Territory.OwnerAt(map.Buildings[1].Anchor)==-1,
                    "ordinary hostile pressure neutralizes territory through the ownership event");
                Check(state.RandomState==random,"territory and roster maintenance never consume battle randomness");
                AssertProjection(battle,Check);
                revision=state.Territory.Revision;Lifecycle("OnUnload");listening=false;
                CrownSettlementChanges.Set(state,state.Buildings[0],0,3);
                Check(state.Territory.Revision==revision,"Stage listener unload detaches change subscriptions");
                Lifecycle("OnLoad");listening=true;CrownSettlementChanges.Set(state,state.Buildings[0],0,2);Flush();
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
        public static string RunIncremental()
        {
            if(EditorApplication.isPlaying || EcsApi.GetSingletonRawComponent<CrownBattleComponent>()!=null)
                throw new InvalidOperationException("Requires Edit Mode without an active battle");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            var previous=World.DefaultGameObjectInjectionWorld;
            using var world=new World("Incremental territory verification");World.DefaultGameObjectInjectionWorld=world;
            var host=Entity.Null;var listener=new CrownTerritoryListener();bool listening=false;
            var records=new List<string>();
            void Check(bool condition,string message){if(!condition)throw new InvalidOperationException(message);records.Add("PASS "+message);}
            void Lifecycle(string method)=>typeof(StageListenerBase).GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(listener,null);
            try
            {
                var map=new CrownMapDefinition{Id="incremental-proof",Width=40,Height=24};
                map.Buildings.Add(new CrownBuildingDefinition{Id="a",Anchor=new CrownCell(1,1),Members=new(){new(2,1),new(2,2)}});
                map.Buildings.Add(new CrownBuildingDefinition{Id="b",Anchor=new CrownCell(10,6)});
                map.Buildings.Add(new CrownBuildingDefinition{Id="c",Anchor=new CrownCell(33,19),Headquarters=true});
                var state=new CrownBattleState{MapId=map.Id,ActiveMap=map,Armies=new CrownArmyState[3]};
                for(int p=0;p<3;p++)
                {
                    state.Armies[p]=new CrownArmyState{Info={Faction=(CrownFaction)p,Control=CrownPlayerControl.Local}};
                    state.Buildings.Add(new CrownBuildingState{Id=map.Buildings[p].Id,Owner=p});
                }
                host=EcsApi.CreateEntity("IncrementalTerritoryProof");var battle=host.AddRawComponent<CrownBattleComponent>();battle.State=state;
                CrownPlayerEntities.Initialize(battle);Lifecycle("OnLoad");listening=true;state.TerritoryInitialized.SetValue(1);
                void Finish()=>battle.PresentationCompleted.SetValue(battle.PresentationCompleted.Value+1);
                void Compare()
                {
                    var owners=state.Buildings.Select(b=>b.Owner).ToArray();var prosperity=state.Buildings.Select(b=>b.Prosperity).ToArray();
                    var expected=new int[map.Width*map.Height];CrownTerritoryRules.Fill(map,owners,prosperity,3,expected);
                    if(!expected.SequenceEqual(state.Territory.CellOwners))throw new InvalidOperationException("incremental/full owner mismatch");
                    for(int i=0;i<expected.Length;i++)expected[i]=expected[i]<0?-1:(int)state.Armies[expected[i]].Info.Faction;
                    if(!expected.SequenceEqual(state.Territory.FactionInfluence.Cells))throw new InvalidOperationException("incremental/full influence mismatch");
                }
                int revision=state.Territory.Revision;
                CrownSettlementChanges.Set(state,state.Buildings[0],1,3);
                var expectedDirty=Enumerable.Range(0,map.Width*map.Height).Where(i=>CrownFactionTerrainRules.Distance(new CrownCell(i%map.Width,i/map.Width),map.Buildings[0])<=7).ToHashSet();
                Check(expectedDirty.SetEquals(state.Territory.DirtyCells) && state.Territory.Revision==revision,"exact footprint distance, clipped map edges, deferred calculation");
                CrownSettlementChanges.Set(state,state.Buildings[0],2,1);
                Check(expectedDirty.SetEquals(state.Territory.DirtyCells),"repeated settlement changes deduplicate dirty cells");
                CrownSettlementChanges.Set(state,state.Buildings[1],0,3);
                var allDirty=state.Territory.DirtyCells.ToHashSet();
                CrownTerritoryListener.Flush(battle,map.Buildings[0]);
                allDirty.ExceptWith(expectedDirty);
                Check(allDirty.SetEquals(state.Territory.DirtyCells),"immediate settlement commit removes overlaps and preserves unrelated dirty cells");
                Finish();Compare();AssertProjection(battle,Check);
                revision=state.Territory.Revision;Finish();Check(state.Territory.Revision==revision,"empty playback completion performs no ownership calculation");
                var random=new Random(7329);
                for(int round=0;round<150;round++)
                {
                    for(int change=0;change<5;change++)
                    {int b=random.Next(3);CrownSettlementChanges.Set(state,state.Buildings[b],random.Next(-1,3),random.Next(4));}
                    Finish();Compare();
                }
                Check(true,"150 batches of mixed ownership/prosperity changes equal full calculation");AssertProjection(battle,Check);
                // Exercise the actual journal and clock rather than directly calling the landing hook.
                CrownSettlementChanges.Set(state,state.Buildings[0],0,0);Finish();state.Events.Clear();
                CrownPresentation.Capture(battle);
                CrownSettlementChanges.Set(state,state.Buildings[0],1,0);
                var entry=new CrownBattleEvent{Kind="占领完成",SubjectId="a",Player=1,Cell=map.Buildings[0].Anchor};
                state.Events.Add(entry);CrownPresentation.RecordFrame(state,entry);
                state.Phase=CrownPhase.Presenting;state.PhaseAfterPresentation=CrownPhase.Ready;state.Winner=-2;
                revision=state.Territory.Revision;
                CrownPresentation.Tick(battle,CrownPresentation.CaptureFlagDropSeconds*.5f,false);
                Check(state.Territory.Revision==revision,"capture does not convert territory before the flag lands");
                CrownPresentation.Tick(battle,CrownPresentation.CaptureFlagDropSeconds*.6f,false);
                Check(state.Territory.Revision==revision+1 && state.Territory.DirtyCells.Count==0,"landing immediately commits and clears the settlement region");
                Check(state.Territory.OwnerAt(map.Buildings[0].Anchor)==1 && battle.VisualFrame.State.Territory.OwnerAt(map.Buildings[0].Anchor)==1,"landing synchronizes authoritative and presentation territory");
                revision=state.Territory.Revision;
                CrownPresentation.Tick(battle,10,false);
                Check(state.Phase==CrownPhase.Ready && state.Territory.Revision==revision && battle.PresentationCompleted.Value>0,"actual playlist completion publishes the flush boundary without duplicate capture calculation");
                Compare();AssertProjection(battle,Check);
                state.Events.Clear();CrownPresentation.Capture(battle);
                CrownSettlementChanges.Set(state,state.Buildings[0],2,0);
                entry=new CrownBattleEvent{Kind="占领完成",SubjectId="a",Player=2,Cell=map.Buildings[0].Anchor};
                state.Events.Add(entry);CrownPresentation.RecordFrame(state,entry);
                state.Phase=CrownPhase.Presenting;state.PhaseAfterPresentation=CrownPhase.Ready;battle.ImpactShown=true;
                CrownPresentation.Tick(battle,0,true);
                Check(state.Phase==CrownPhase.Ready && state.Territory.OwnerAt(map.Buildings[0].Anchor)==2 && state.Territory.DirtyCells.Count==0 && battle.CaptureFlagLanded.Value.Player==1,
                    "skip commits capture even after an earlier impact and suppresses the landing sound event");
                Compare();AssertProjection(battle,Check);
                return string.Join("\n",records);
            }
            catch(Exception error){records.Add("FAIL "+error);throw;}
            finally
            {
                if(listening)Lifecycle("OnUnload");if(host!=Entity.Null)host.Destroy();World.DefaultGameObjectInjectionWorld=previous;
                File.WriteAllLines("AutoDoc/Temp/TerritoryTransition-IncrementalVerification.txt",records);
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

