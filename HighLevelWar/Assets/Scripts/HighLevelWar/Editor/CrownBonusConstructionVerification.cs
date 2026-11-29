using System;
using System.Collections.Generic;
using System.IO;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static partial class CrownBonusConstructionVerification
    {
        internal static CrownBattleState Fixture(ECrownUnitBonusKind kind)
        {
            var authored=CrownMapEditingRules.Clone(DataApi.GetData<CrownMapCatalogData>().Find("anse-islands"));
            var source=authored.Buildings.Find(x=>CrownUnitBonusRules.Kind(x)==kind);
            if(source==null)throw new InvalidOperationException("No authored bonus building: "+kind);
            var map=new CrownMapDefinition{Id="bonus-construction-verification",Width=24,Height=24};
            map.Buildings.Add(new CrownBuildingDefinition{Id="home",Headquarters=true,Owner=0,Tier=3,Anchor=new CrownCell(1,1)});
            map.Buildings.Add(new CrownBuildingDefinition{Id="enemy",Headquarters=true,Owner=1,Tier=3,Anchor=new CrownCell(22,22)});
            for(int i=0;i<2;i++)
            {
                var definition=JsonUtility.FromJson<CrownBuildingDefinition>(JsonUtility.ToJson(source));
                var anchor=definition.Anchor;definition.Id="bonus-"+i;definition.Anchor=new CrownCell(6+i*9,6);
                for(int m=0;m<definition.Members.Count;m++)definition.Members[m]=new CrownCell(definition.Members[m].X-anchor.X+definition.Anchor.X,definition.Members[m].Y-anchor.Y+definition.Anchor.Y);
                map.Buildings.Add(definition);
            }
            var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,Phase=CrownPhase.Ready,Fog=false};
            for(int p=0;p<state.Armies.Length;p++)
            {
                var army=state.Armies[p];army.Info.Control=CrownPlayerControl.Local;army.Info.Team=p;
                army.Info.Faction=CrownFaction.Empire;army.Info.OwnTurn=1;army.Economy.Food=army.Economy.Gold=1000000;
            }
            foreach(var definition in map.Buildings)state.Buildings.Add(new CrownBuildingState{Id=definition.Id,Owner=definition.Headquarters?definition.Owner:0,Tier=definition.Headquarters?3:1,Prosperity=1});
            for(int player=0;player<2;player++)state.Units.Add(new CrownUnitState{Id=player+1,Owner=player,UnitId="Empire_Spearman",Hp=20,Cell=new CrownCell(player==0?3:20,3)});
            CrownUnitBonusRules.Initialize(state);CrownBoardRules.UpdateVisibility(state);return state;
        }
        public static string RunRules()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var records=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);records.Add("PASS "+label);}
            foreach(var kind in new[]{ECrownUnitBonusKind.Health,ECrownUnitBonusKind.Attack,ECrownUnitBonusKind.Armor,ECrownUnitBonusKind.Recruitment})
            {
                var state=Fixture(kind);var building=CrownBoardRules.Building(state,"bonus-0");var other=CrownBoardRules.Building(state,"bonus-1");
                var definition=state.ActiveMap.Buildings.Find(x=>x.Id==building.Id);var stage=definition.SettlementMenu.Routes[0].Stages[0];
                var roster=new List<CrownUnitCsvData>();CrownUnitBonusRules.FillRoster(CrownFaction.Empire,roster);
                var unit=roster.Find(x=>x.Tier==1);var army=state.Armies[0];
                try
                {
                    int food=army.Economy.Food,gold=army.Economy.Gold;
                    Check(CrownSettlementConstructionRules.Start(state,building,stage.Id)!=null && building.AssignedBonusUnitId==null && building.CompletedConstruction.Count==0 && army.Economy.Food==food && army.Economy.Gold==gold,kind+": missing selection cannot charge or build");
                    Check(CrownSettlementConstructionRules.Start(state,building,stage.Id,"unknown-unit")!=null && army.Economy.Food==food && building.UsedBuilds==0,kind+": invalid target rejected without mutation");
                    var capacity=army.Progression.BonusCapacities.Find(x=>x.UnitId==unit.Id);int savedCapacity=capacity.Capacity;capacity.Capacity=0;
                    Check(CrownUnitBonusRules.CandidateProblem(state,building,unit.Id,stage.Id)!=null,kind+": full candidate rejected");capacity.Capacity=savedCapacity;
                    var locked=roster.Find(x=>x.Tier>1);var home=CrownTechnologyRules.Headquarters(state,0);home.Tier=1;
                    Check(CrownUnitBonusRules.CandidateProblem(state,building,locked.Id,stage.Id)!=null,kind+": locked candidate rejected");home.Tier=3;
                    army.Economy.Food=0;
                    Check(CrownSettlementConstructionRules.Start(state,building,stage.Id,unit.Id)!=null && building.AssignedBonusUnitId==null,kind+": resource revalidation precedes assignment");army.Economy.Food=food;
                    var action=new CrownAction{Kind=CrownActionKind.Construction,Player=0,Revision=state.Revision,Building=building.Id,ConstructionStageId=stage.Id,RecruitId=unit.Id};
                    Check(CrownActionRules.Execute(state,action)==null,kind+": selected target accepted through authoritative command");
                    Check(building.AssignedBonusUnitId==unit.Id && building.CompletedConstruction.Count==1 && building.UsedBuilds==1 && building.Order==CrownOrderKind.None,kind+": target and completed stage committed together");
                    var completion=state.Events[state.Events.Count-1];
                    Check(completion.Kind=="建筑完成" && CrownSettlementTransitionCsvData.Require(definition,completion)!=null,
                        kind+": construction presentation is appended with a valid construction site");
                    var presentation=new CrownBattleComponent{State=state,AnnouncedTurnPlayer=state.CurrentPlayer,AnnouncedOwnTurn=army.Info.OwnTurn};
                    CrownPresentation.Tick(presentation,0,true);
                    Check(state.Phase==CrownPhase.Ready,kind+": skipping completion resumes the turn");
                    Check(army.Economy.Food==food-stage.Food && army.Economy.Gold==gold-stage.Gold && CrownUnitBonusRules.Pending(state,0)==null,kind+": single charge and no post-build modal");
                    Check(army.Progression.AttributeSources.Exists(x=>x.Id.StartsWith("settlement:"+building.Id+":") && x.UnitId==unit.Id) || army.Progression.AttributeSources.Exists(x=>x.UnitId==unit.Id),kind+": effect targets selected unit type");
                    int spentFood=army.Economy.Food,spentGold=army.Economy.Gold;
                    Check(CrownActionRules.Execute(state,action)!=null && army.Economy.Food==spentFood && army.Economy.Gold==spentGold,kind+": repeated stale command cannot charge twice");
                    var secondStage=state.ActiveMap.Buildings.Find(x=>x.Id==other.Id).SettlementMenu.Routes[0].Stages[0];
                    Check(CrownSettlementConstructionRules.Start(state,other,secondStage.Id,unit.Id)!=null && other.AssignedBonusUnitId==null,kind+": same-kind assignment rejected across buildings");
                    var upgrade=definition.SettlementMenu.Routes[0].Stages[1];
                    Check(!CrownUnitBonusRules.RequiresConstructionSelection(state,building,upgrade.Id) && CrownSettlementConstructionRules.Start(state,building,upgrade.Id)==null && building.AssignedBonusUnitId==unit.Id,kind+": upgrade retains chosen type without new selection");
                    CrownSettlementConstructionRules.ValidateState(state,building);
                    Check(CrownSettlementConstructionRules.Clear(state,building,ECrownSettlementClearReason.Captured) && building.AssignedBonusUnitId==null && CrownUnitBonusRules.Used(state,0,unit.Id)==0,kind+": clearing building releases assignment and slot");
                }
                finally{CrownResourceRules.Release(state);CrownBattleLog.Abort(state);foreach(var unitState in state.Units)unitState.CollectToPool();}
            }
            File.WriteAllLines("AutoDoc/Temp/2026-11-06-BonusConstruction-Rules.txt",records);
            return records.Count+" construction selection checks passed";
        }
    }
}
