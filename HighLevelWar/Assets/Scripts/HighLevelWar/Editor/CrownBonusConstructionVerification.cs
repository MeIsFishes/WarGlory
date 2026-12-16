using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownBonusConstructionVerification
    {
        internal static CrownBattleState Fixture(ECrownUnitBonusKind kind)
        {
            var authored=CrownMapEditingRules.Clone(DataApi.GetData<CrownMapCatalogData>().Find("anse-islands"));
            var source=authored.Buildings.Find(x=>x.SettlementMenu?.BonusKind==kind);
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
            var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,Phase=CrownPhase.Ready};
            for(int p=0;p<state.Armies.Length;p++)
            {
                var army=state.Armies[p];army.Info.Control=CrownPlayerControl.Local;army.Info.Team=p;
                army.Info.Faction=CrownFaction.Empire;army.Info.OwnTurn=1;army.Economy.Food=army.Economy.Gold=1000000;
            }
            foreach(var definition in map.Buildings)state.Buildings.Add(new CrownBuildingState{Id=definition.Id,Owner=definition.Headquarters?definition.Owner:0,Tier=definition.Headquarters?3:1,Prosperity=1});
            for(int player=0;player<2;player++)state.Units.Add(new CrownUnitState{Id=player+1,Owner=player,UnitId="Empire_Spearman",Hp=20,Cell=new CrownCell(player==0?3:20,3)});
            return state;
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
                var army=state.Armies[0];
                try
                {
                    string prefix="settlement:"+building.Id+":";
                    int food=army.Economy.Food,gold=army.Economy.Gold;
                    var action=new CrownAction{Kind=CrownActionKind.Construction,Player=0,Revision=state.Revision,Building=building.Id,ConstructionStageId=stage.Id};
                    var baseArcher=DataApi.GetData<CrownUnitCsvData>("Empire_Archer");
                    var baseAttack=new CrownAttackProfile(baseArcher,baseArcher.AttackIds[0]);
                    Check(CrownActionRules.Execute(state,action)==null,kind+": construction without unit");
                    Check(army.Economy.Food==food-stage.Food && army.Economy.Gold==gold-stage.Gold,kind+": charged once");
                    var presentation=new CrownBattleComponent{State=state,AnnouncedTurnPlayer=state.CurrentPlayer,AnnouncedOwnTurn=army.Info.OwnTurn};
                    CrownPresentation.Tick(presentation,0,true);
                    var sources=army.Progression.AttributeSources.FindAll(x=>x.Id.StartsWith(prefix,StringComparison.Ordinal));
                    Check(sources.Count==stage.Effects.Count && sources.TrueForAll(x=>
                        x.Applies(DataApi.GetData<CrownUnitCsvData>("Empire_Spearman")) &&
                        x.Applies(DataApi.GetData<CrownUnitCsvData>("Empire_Archer"))),kind+": both unit types benefit");
                    var archer=CrownAttributeRules.ForPlayer(state,0,baseArcher.Id);
                    var attack=new CrownAttackProfile(archer,baseArcher.AttackIds[0]);
                    Check(kind switch
                    {
                        ECrownUnitBonusKind.Health => archer.Hp>baseArcher.Hp && state.Units[0].Hp==20,
                        ECrownUnitBonusKind.Armor => archer.Armor>baseArcher.Armor,
                        ECrownUnitBonusKind.Recruitment => archer.Food<baseArcher.Food && archer.Gold<baseArcher.Gold,
                        ECrownUnitBonusKind.Attack => attack.Minimum>baseAttack.Minimum && attack.Maximum>baseAttack.Maximum,
                        _ => false
                    },kind+": player stats reflect building before archer recruitment");
                    if(kind==ECrownUnitBonusKind.Attack)
                    {
                        var catapult=DataApi.GetData<CrownUnitCsvData>("Empire_Catapult");
                        var skill=DataApi.GetData<CrownSkillCsvData>("catapult");
                        var before=new CrownAttackProfile(catapult,skill.AttackId);
                        var after=new CrownAttackProfile(CrownAttributeRules.ForPlayer(state,0,catapult.Id),skill.AttackId);
                        Check(sources.TrueForAll(x=>!x.Applies(catapult)) && before.Minimum==after.Minimum && before.Maximum==after.Maximum,
                            "Forge does not increase skill-only catapult damage");
                        var priest=DataApi.GetData<CrownUnitCsvData>("Shared_Priest");
                        var boosted=CrownAttributeRules.ForPlayer(state,0,priest.Id);
                        var healing=new CrownAttackProfile(priest,"Shared_Priest_Healing");
                        var actual=new CrownAttackProfile(boosted,healing.Definition.Id);
                        Check(healing.Minimum==actual.Minimum && healing.Maximum==actual.Maximum &&
                            new CrownAttackProfile(boosted,"Shared_Priest_HolyBolt").Minimum>new CrownAttackProfile(priest,"Shared_Priest_HolyBolt").Minimum,
                            "Forge increases ordinary magic damage but not healing");
                    }
                    Check(!state.Armies[1].Progression.AttributeSources.Exists(x=>x.Id.StartsWith(prefix,StringComparison.Ordinal)),kind+": owner only");
                    Check(CrownSettlementConstructionRules.Start(state,other,stage.Id)==null,kind+": second building stacks");
                    var upgrade=definition.SettlementMenu.Routes[0].Stages[1];
                    Check(CrownSettlementConstructionRules.Start(state,building,upgrade.Id)==null,kind+": upgrade");
                    CrownSettlementConstructionRules.ValidateState(state,building);
                    Check(CrownSettlementConstructionRules.Clear(state,building,ECrownSettlementClearReason.Captured),kind+": removal");
                    CrownSettlementConstructionRules.ValidateState(state,building);
                    CrownSettlementConstructionRules.ValidateState(state,other);
                }
                finally{CrownResourceRules.Release(state);CrownBattleLog.Abort(state);foreach(var unitState in state.Units)unitState.CollectToPool();}
            }
            return records.Count+" global construction checks passed";
        }
    }
}
