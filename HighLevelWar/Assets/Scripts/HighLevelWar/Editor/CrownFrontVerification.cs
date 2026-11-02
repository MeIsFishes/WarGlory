#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownFrontVerification
    {
        public static string RunNeutralDistanceReward()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var records=new List<string>();int checks=0;
            const string output="AutoDoc/Temp/2026-11-01-AiNeutralDistance-Verification.txt";
            void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);checks++;}
            var optionType=typeof(CrownFrontOperations).GetNestedType("TargetOption",System.Reflection.BindingFlags.NonPublic);
            var listType=typeof(List<>).MakeGenericType(optionType);
            var scoreMethod=typeof(CrownFrontOperations).GetMethod("TargetScore",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
            try
            {
                foreach(string id in new[]{"republic-mayor","republic-consul","empire-baron"})
                {
                    var role=CrownSetupRules.Role(id);var front=role.FrontPolicy;front.Validate();
                    Check(front.Parameters.Double["Front.Config.NeutralDistanceBonus"]==100 &&
                        front.Parameters.Double["Front.Config.NeutralDistanceDecay"]==10,id+" reward configuration");
                    Check(front.Parameters.Double["Front.Config.NeutralCommittedPowerRatio"]==1.5 &&
                        front.Parameters.Double["Front.Config.NeutralSufficientPenalty"]==-1000,id+" saturation configuration");
                    var state=new CrownBattleState{MapId="neutral-distance",ActiveMap=new CrownMapDefinition{Id="neutral-distance",Width=30,Height=4}};
                    state.ActiveMap.Buildings.Add(new CrownBuildingDefinition{Id="target",Owner=-1,Anchor=new CrownCell(1,1)});
                    state.ActiveMap.Buildings.Add(new CrownBuildingDefinition{Id="other",Owner=-1,Anchor=new CrownCell(2,1)});
                    state.Intel[0].BuildingOwners.AddRange(new[]{-1,-1});
                    state.Armies[0].Info.RoleId=id;state.Armies[0].Ai.AiCampaign=new CrownAiCampaignState();
                    var context=TaskApi.CreateContext<TaskContextCrownAi>();
                    try
                    {
                        context.Initialize(state);var options=(System.Collections.IList)Activator.CreateInstance(listType);
                        var friendly=(List<CrownUnitState>)typeof(TaskContextCrownAi).GetField("Friendly",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(context);
                        object Add(string target,double distance)
                        {
                            var option=Activator.CreateInstance(optionType,true);
                            optionType.GetField("Target").SetValue(option,target);optionType.GetField("Distance").SetValue(option,distance);
                            options.Add(option);return option;
                        }
                        var target=Add("target",0);var other=Add("other",0);
                        double Evaluate()=>(double)scoreMethod.Invoke(null,new object[]{context,"target",options,new CrownOperationProposal{AvailablePopulation=100}});
                        var expected=new Dictionary<int,double>{{0,100},{1,90},{2,80},{5,50},{9,10},{10,0},{11,0},{20,0}};
                        foreach(int turn in new[]{1,6,7,50})
                        {
                            state.Armies[0].Info.OwnTurn=turn;
                            foreach(var sample in expected)
                            {
                                optionType.GetField("Distance").SetValue(target,sample.Key*context.GetBlackBoardDoubleValue("Front.Fact.InfantryPlainG"));
                                double score=Evaluate();
                                Check(Math.Abs(score-front.Parameters.Double["Front.Config.NeutralBonus"]-sample.Value)<1e-8,
                                    id+" distance="+sample.Key+" turn="+turn+" score="+score);
                                Check(context.GetBlackBoardDoubleValue("Front.Fact.NeutralDistanceReward")==sample.Value,id+" reward fact");
                            }
                        }
                        optionType.GetField("Distance").SetValue(target,5d);
                        double withCloser=Evaluate();optionType.GetField("Distance").SetValue(other,20d);
                        Check(withCloser==Evaluate(),id+" reward independent of nearest-neutral identity");
                        state.Intel[0].BuildingOwners[0]=1;
                        Check(Evaluate()==5*front.Parameters.Double["Front.Config.DistanceWeight"],id+" enemy distance unchanged");
                        Check(context.GetBlackBoardDoubleValue("Front.Fact.NeutralDistanceReward")==0,id+" clears neutral fact for enemy");
                        state.Intel[0].BuildingOwners[0]=-1;
                        Check(Evaluate()==front.Parameters.Double["Front.Config.NeutralBonus"]+50,id+" neutral/enemy context reuse");
                        Check(state.Armies[0].Ai.AiPlan.Trace.Exists(t=>t.FactorId=="neutral_distance"),id+" actual reward score trace");
                        double baseline=Evaluate();
                        var unit=CrownEconomyRules.AddUnit(state,"Republic_SpearMilitia",0,new CrownCell(3,1),false);friendly.Add(unit);
                        double power=CrownCombatPowerRules.Evaluate(CrownBoardRules.UnitData(unit),unit.Hp,unit.Shield,CrownCombatRules.Armor(state,unit));
                        var squad=new CrownSquadState{MobilizationId=1};squad.Members.Add(unit.Id);state.Armies[0].Ai.Squads.Add(squad);
                        var batch=new CrownFrontOperation{Target="target",GuardKnown=true,ObservedGuardPower=power};
                        batch.Routes.Add(new CrownOperationRoute{SquadId=1});state.Armies[0].Ai.AiCampaign.Operations.Add(batch);
                        Check(Evaluate()==baseline && context.GetBlackBoardDoubleValue("Front.Fact.NeutralCommittedPower")==0,id+" preparation is not departed power");
                        batch.Phase=ECrownOperationPhase.Attacking;
                        Check(Evaluate()==baseline,id+" insufficient departed power has no saturation penalty");
                        batch.ObservedGuardPower=power/2;
                        Check(Evaluate()==baseline+front.Parameters.Double["Front.Config.NeutralSufficientPenalty"],id+" sufficient departed power penalized");
                        batch.GuardKnown=false;Check(Evaluate()==baseline,id+" unknown guard is not zero guard");batch.GuardKnown=true;
                        int hp=unit.Hp;unit.Hp=0;Check(Evaluate()==baseline,id+" dead departed member excluded");unit.Hp=hp;
                        var newer=new CrownFrontOperation{Target="target",GuardKnown=true,ObservedGuardPower=power*2,GuardObservedRevision=1};
                        state.Armies[0].Ai.AiCampaign.Operations.Add(newer);
                        Check(Evaluate()==baseline,id+" latest shared guard observation wins");
                        state.Armies[0].Ai.AiCampaign.Operations.Clear();state.Armies[0].Ai.Squads.Clear();friendly.Clear();
                        foreach(string parameter in new[]{"Front.Config.NeutralDistanceBonus","Front.Config.NeutralDistanceDecay"})
                        {
                            double saved=front.Parameters.Double[parameter];bool rejected=false;
                            try{front.Parameters.Double[parameter]=-1;try{front.Validate();}catch(ArgumentException){rejected=true;}}
                            finally{front.Parameters.Double[parameter]=saved;}
                            Check(rejected,id+" rejects negative "+parameter);
                        }
                        records.Add("PASS "+id+": actual TargetScore and Task graph; distance rewards, zero floor, turns, competitors, enemy scoring, context reuse, departed power, guard knowledge, casualties, latest observation, trace and parameter validation");
                    }
                    finally{context.CollectToPool();}
                }
                records.Add("PASS total assertions="+checks);return string.Join("\n",records);
            }
            catch(Exception error){records.Add("FAIL "+error);throw;}
            finally{Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllLines(output,records);}
        }
        public static string RunContinuousProductionAndDefense()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var records=new List<string>();
            const string output="AutoDoc/Temp/2026-11-01-AI-continuous-production/rules-verification.txt";
            void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);records.Add("PASS "+name);}
            CrownBattleComponent Fixture(bool fog=false)
            {
                var battle=ObjectPool<CrownBattleComponent>.Alloc();
                var map=new CrownMapDefinition{Id="continuous-production",Width=32,Height=10};
                map.Buildings.Add(new CrownBuildingDefinition{Id="home",Headquarters=true,Owner=0,Tier=2,Anchor=new CrownCell(1,1)});
                var source=new CrownBuildingDefinition{Id="source",Owner=0,Tier=2,Anchor=new CrownCell(10,4),SupplyCapacity=60};
                source.Members.AddRange(new[]{new CrownCell(10,3),new CrownCell(11,3),new CrownCell(11,4)});map.Buildings.Add(source);
                map.Buildings.Add(new CrownBuildingDefinition{Id="neutral",Owner=-1,Tier=1,Anchor=new CrownCell(19,4),Food=20,Gold=10});
                map.Buildings.Add(new CrownBuildingDefinition{Id="enemy",Headquarters=true,Owner=1,Tier=2,Anchor=new CrownCell(30,4)});
                var s=new CrownBattleState{MapId=map.Id,ActiveMap=map,Fog=fog,Phase=CrownPhase.Ready,InitialSeed=2026110101,RandomState=2026110101};battle.State=s;
                for(int player=0;player<2;player++)
                {
                    var army=s.Armies[player];army.Info.Faction=player==0?CrownFaction.Republic:CrownFaction.Empire;
                    army.Info.Team=player;army.Info.OwnTurn=10;army.Economy.Food=army.Economy.Gold=10000;
                    army.Info.Control=player==0?CrownPlayerControl.RoleAi:CrownPlayerControl.Local;army.Info.RoleId=player==0?"republic-mayor":null;
                    army.Ai.AiCampaign=new CrownAiCampaignState();army.Ai.AiPlan.DecisionTurn=army.Info.OwnTurn;
                }
                foreach(var def in map.Buildings)s.Buildings.Add(new CrownBuildingState{Id=def.Id,Owner=def.Owner,Tier=def.Tier});
                CrownEconomyRules.AddUnit(s,"Empire_PeasantLevy",1,new CrownCell(30,4),false);
                CrownBoardRules.UpdateVisibility(s);CrownFrontTopology.Initialize(s);CrownResourceRules.Initialize(s);return battle;
            }
            CrownSquadState AddFormation(CrownBattleState s,int id,int members,bool attacking=false)
            {
                var army=s.Armies[0];var role=CrownSetupRules.Role(army.Info.RoleId);var template=role.Squads.Single(t=>t.Id=="mayor-spear");
                string position=template.Base.Keys.First();
                var squad=new CrownSquadState{MobilizationId=id,OperationId=id,TemplateId=template.Id,BehaviorTask=template.BehaviorTask,
                    CommandTask=template.CommandTask,ProductionBuilding="source",TargetBuilding="neutral",FrontId="neutral",
                    Rally=new CrownCell(10,4),Destination=new CrownCell(19,4),FormationSlots=new List<CrownFormationSlot>(),
                    ExpansionClosed=true,FormationRandom=(uint)id+1,Phase=attacking?ECrownSquadPhase.Active:ECrownSquadPhase.Assembling};
                for(int n=0;n<Math.Max(2,members);n++)
                {
                    var slot=new CrownFormationSlot{Position=position,Optional=n>=2};squad.FormationSlots.Add(slot);
                    if(n>=members)continue;
                    var unit=CrownEconomyRules.AddUnit(s,"Republic_SpearMilitia",0,
                        attacking?new CrownCell(14+n,6):new CrownCell(2+n+(id-1)*3,7),true);
                    slot.MemberId=unit.Id;slot.UnitId=unit.UnitId;squad.Members.Add(unit.Id);
                }
                var route=new CrownOperationRoute{SquadId=id};
                for(int x=10;x<=19;x++)route.Cells.Add(new CrownCell(x,4));route.Waypoints.Add(new CrownCell(19,4));
                var batch=new CrownFrontOperation{Id=id,Source="source",Target="neutral",Phase=attacking?ECrownOperationPhase.Attacking:ECrownOperationPhase.Assembling,
                    FrontRevision=army.Ai.AiCampaign.FrontRevision,ProductionAssigned=!attacking};
                if(!attacking)batch.ProductionBuildings.Add("source");batch.Routes.Add(route);
                army.Ai.Squads.Add(squad);army.Ai.AiCampaign.Operations.Add(batch);army.Ai.AiCampaign.NextOperationId=id+1;army.Ai.AiNextMobilizationId=id+1;
                return squad;
            }
            void Settle(CrownBattleComponent battle,CrownAction action)
            {
                string error=CrownActionRules.Execute(battle.State,action);Check(error==null,"ordinary action accepted: "+action.Kind);
                if(battle.State.Phase==CrownPhase.Presenting)CrownPresentation.Tick(battle,0,1,true);
            }
            long UnpaidPopulation(CrownBattleState s)
            {
                var army=s.Armies[0];var roster=CrownSetupRules.Role(army.Info.RoleId).UnitRoster;long total=0;
                foreach(var batch in army.Ai.AiCampaign.Operations.Where(b=>b.Phase==ECrownOperationPhase.Assembling))
                foreach(var route in batch.Routes)
                foreach(var slot in army.Ai.Squads.Single(q=>q.MobilizationId==route.SquadId).FormationSlots)
                    if(slot.MemberId==0 && slot.ProducerId==null)
                        total+=roster.Units.Where(u=>u.Positions.Contains(slot.Position)).Min(u=>CrownAttributeRules.ForPlayer(s,0,u.UnitId).Supply);
                return total;
            }
            try
            {
                var battle=Fixture(true);
                try
                {
                    var s=battle.State;Check(DataApi.GetData<CrownRulesData>().SettlementVision==3,"common settlement vision is three cells");
                    Check(CrownBoardRules.CellVisible(s,0,new CrownCell(14,3)),"unoccupied settlement reveals from its full footprint");
                    Check(!CrownBoardRules.CellVisible(s,0,new CrownCell(15,3)),"settlement does not reveal beyond its radius");
                    Check(CrownBoardRules.CellVisible(s,0,new CrownCell(0,0)),"vision clips safely at map boundary");
                    s.Armies[1].Info.Team=s.Armies[0].Info.Team;CrownBoardRules.UpdateVisibility(s);
                    Check(CrownBoardRules.CellVisible(s,1,new CrownCell(14,3)),"settlement vision is shared with teammates");
                    s.Armies[1].Info.Team=1;s.Buildings[1].Owner=-1;CrownBoardRules.UpdateVisibility(s);
                    Check(!CrownBoardRules.CellVisible(s,0,new CrownCell(14,3)) && s.Intel[0].ExploredCells.Contains(3*s.ActiveMap.Width+14),
                        "lost settlement stops live vision while exploration remains");
                    s.Buildings[1].Owner=1;CrownBoardRules.UpdateVisibility(s);
                    Check(CrownBoardRules.CellVisible(s,1,new CrownCell(14,3)) && !CrownBoardRules.CellVisible(s,0,new CrownCell(14,3)),
                        "new owner receives settlement vision without leaking it to the old owner");
                }
                finally{battle.CollectToPool();}
                battle=Fixture();
                try
                {
                    var s=battle.State;var army=s.Armies[0];AddFormation(s,1,2);AddFormation(s,2,2);
                    army.Ai.AiCampaign.PlanningTurn=army.Info.OwnTurn;
                    var action=CrownAiPlanner.Next(s);
                    Check(army.Ai.AiCampaign.Operations.Take(2).All(o=>o.Phase==ECrownOperationPhase.Assembling && o.ProductionBuildings.Count==0),
                        "filled formations release producers before physically reaching rally");
                    Check(army.Ai.AiCampaign.Operations.Any(o=>o.Id>2 && o.Source=="source" && o.Target=="neutral"),
                        "same source and route accept a successor in the same own turn despite multiple existing formations");
                    Check(action.Kind==CrownActionKind.Recruit && army.Ai.AiPlan.PendingSquadId>2,"successor submits scored ordinary recruitment");
                    Settle(battle,action);string producer=action.Building;
                    var next=CrownAiPlanner.Next(s);
                    Check(next.Kind!=CrownActionKind.Recruit || next.Building!=producer,"successor loop preserves each producer's once-per-turn allowance");
                    Check(CrownEconomyRules.SupplyUsed(s,0)+UnpaidPopulation(s)<=
                        CrownEconomyRules.SupplyCapacity(s,0)-CrownFrontOperations.DefenseReserve(s,0),"offensive commitments preserve defense population");
                    var memberIds=army.Ai.Squads.SelectMany(q=>q.Members).ToArray();
                    Check(memberIds.Distinct().Count()==memberIds.Length,"successor planning never assigns a member twice");
                }
                finally{battle.CollectToPool();}
                battle=Fixture();
                try
                {
                    var s=battle.State;var army=s.Armies[0];s.ActiveMap.Buildings[1].SupplyCapacity=0;CrownResourceRules.Changed(s);
                    AddFormation(s,1,0);AddFormation(s,2,4,true);army.Ai.AiCampaign.PlanningTurn=army.Info.OwnTurn;
                    CrownEconomyRules.AddUnit(s,"Empire_Knight",1,new CrownCell(3,2),false);CrownBoardRules.UpdateVisibility(s);
                    long limit=CrownEconomyRules.SupplyCapacity(s,0),reserve=CrownFrontOperations.DefenseReserve(s,0);
                    Check(CrownEconomyRules.SupplyUsed(s,0)+UnpaidPopulation(s)<=limit-reserve,"fixture leaves defense reserve behind offensive commitments");
                    var action=CrownAiPlanner.Next(s);
                    Check(action.Kind==CrownActionKind.Recruit && army.Ai.AiPlan.PendingKind==ECrownStrategicTask.Defend && army.Ai.AiPlan.PendingSquadId==0,
                        "threat recruits an independent defender while an offensive formation is assembling");
                    Check(army.Ai.AiPlan.Trace.Any(t=>t.Stage=="recruit" && t.TaskKey==CrownSetupRules.Role(army.Info.RoleId).UnitRoster.Unit(action.RecruitId).RecruitScoreTask),
                        "defender uses the role's configured unit score graph");
                    int nextUnit=s.NextUnitId;Settle(battle,action);var defender=s.Units.Find(u=>u.Id==nextUnit);
                    Check(defender!=null && defender.Strategy.Kind==ECrownStrategicTask.Defend && defender.Strategy.OperationId==0 &&
                        army.Ai.Squads.All(q=>!q.Members.Contains(defender.Id)),"spawned defender has a defense duty and no formation");
                    long committed=CrownEconomyRules.SupplyUsed(s,0)+UnpaidPopulation(s);
                    Check(committed>limit-reserve && committed<=limit,"defense can consume reserved population without displacing planned formations or exceeding capacity");
                    string producer=action.Building;var next=CrownAiPlanner.Next(s);
                    Check(next.Kind!=CrownActionKind.Recruit || next.Building!=producer,"defense and offense share the same per-turn producer limit");
                }
                finally{battle.CollectToPool();}
                return string.Join("\n",records);
            }
            catch(Exception error){records.Add("FAIL "+error);throw;}
            finally{Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllText(output,string.Join("\n",records));}
        }
        public static string RunBaronScoutUpgrade()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            const string output="AutoDoc/Temp/2026-11-02-BaronScoutUpgrade-Verification.txt";
            const string scout="Empire_ScoutCavalry";
            var records=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);records.Add("PASS "+label);}
            try
            {
                var role=CrownSetupRules.Role("empire-baron");var entry=role.UnitRoster.Unit(scout);
                Check(entry!=null && entry.MaxRecruitTier==2 && role.UnitRoster.Fits(scout,"前排"),"scout is an early-era frontline roster member");
                Check(role.Tactics.Unit(scout)!=null && role.AllowedUnits.Contains(scout),"scout retains shared tactics and role membership");
                foreach(int invalid in new[]{0,4})
                {
                    bool rejected=false;
                    try{entry.MaxRecruitTier=invalid;role.UnitRoster.Validate(role.Id);}catch(ArgumentException){rejected=true;}
                    finally{entry.MaxRecruitTier=2;}
                    Check(rejected,"invalid recruitment tier rejected: "+invalid);
                }
                CrownBattleState last=null;
                for(int tier=1;tier<=3;tier++)
                {
                    var map=new CrownMapDefinition{Id="baron-scout-tier-"+tier,Width=12,Height=9};
                    map.Buildings.Add(new CrownBuildingDefinition{Id="home",Headquarters=true,Owner=0,Tier=tier,Anchor=new CrownCell(1,3)});
                    map.Buildings.Add(new CrownBuildingDefinition{Id="enemy",Headquarters=true,Owner=1,Tier=1,Anchor=new CrownCell(9,3)});
                    var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,Fog=false,Phase=CrownPhase.Ready};last=state;
                    var army=state.Armies[0];army.Info.Faction=CrownFaction.Empire;army.Info.Control=CrownPlayerControl.RoleAi;
                    army.Info.RoleId=role.Id;army.Info.Team=0;army.Economy.Food=army.Economy.Gold=10000;army.Info.OwnTurn=1;
                    state.Armies[1].Info.Faction=CrownFaction.Empire;state.Armies[1].Info.Team=1;
                    foreach(var b in map.Buildings)state.Buildings.Add(new CrownBuildingState{Id=b.Id,Owner=b.Owner,Tier=b.Tier});
                    CrownBoardRules.UpdateVisibility(state);CrownResourceRules.Initialize(state);
                    var home=state.Buildings[0];var stats=CrownAttributeRules.ForPlayer(state,0,scout);
                    Check(CrownAiRecruitment.CanRecruit(state,0,scout)==(tier<3),"recruitment eligibility at tier "+tier);
                    Check((CrownEconomyRules.RecruitProblems(state,home,stats).Count==0)==(tier<3),"ordinary and emergency producer legality at tier "+tier);
                    int food=army.Economy.Food,gold=army.Economy.Gold;string error=CrownEconomyRules.Recruit(state,home,scout);
                    Check((error==null)==(tier<3),"authoritative recruitment command at tier "+tier);
                    if(tier==2)
                    {
                        home.Tier=3;home.Remaining=0;CrownEconomyRules.DeployCompleted(state);
                        Check(state.Units.Any(u=>u.Owner==0 && u.UnitId==scout),"paid scout order can deploy after advancement");
                    }
                    if(tier==3)
                    {
                        Check(home.Order==CrownOrderKind.None && army.Economy.Food==food && army.Economy.Gold==gold,"rejected scout order spends no resources");
                        Check(CrownAiRecruitment.Allowed(army,scout) && role.UnitRoster.Fits(scout,"前排"),"existing scouts remain valid members after advancement");
                        Check(CrownAiRecruitment.CanRecruit(state,0,"Empire_Knight"),"knights remain recruitable at tier three");
                    }
                }
                var context=TaskApi.CreateContext<TaskContextCrownAi>();
                try
                {
                    context.Initialize(last);double previous=0;int previousTurn=0;
                    foreach(string fact in new[]{"CompletedTechnologies","CompletedCurrentTierTechnologies","RequiredCurrentTierTechnologies","Affordable","IncomeGold","Emergency"})
                        context.SetBlackBoardDoubleValue("Ai.Fact."+fact,0);
                    var evaluate=typeof(CrownAiScoring).GetMethod("Evaluate",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
                    double Score()=>(double)evaluate.Invoke(null,new object[]{context,role.UpgradeScoreTask,"upgrade","tier:3","Ai.Score"});
                    double scale=role.Parameters.Double["Personality.UpgradeTurnScale"];
                    Check(double.IsFinite(scale) && scale>0,"positive finite upgrade turn scale");
                    foreach(int turn in new[]{1,10,50})
                    {
                        last.Armies[0].Info.OwnTurn=turn;context.SetBlackBoardDoubleValue("Ai.Fact.OwnTurn",turn);
                        context.SetBlackBoardDoubleValue("Ai.Fact.Emergency",0);
                        double score=Score();
                        var factor=last.Armies[0].Ai.AiPlan.Trace.Last(r=>r.FactorId=="upgrade_turns");
                        Check(Math.Abs(factor.Delta-turn*scale)<.000001,"logged turn bonus at own turn "+turn);
                        if(previousTurn>0)Check(Math.Abs(score-previous-(turn-previousTurn)*scale)<.000001,"upgrade score grows linearly through turn "+turn);
                        previous=score;previousTurn=turn;
                    }
                    context.SetBlackBoardDoubleValue("Ai.Fact.Emergency",1);
                    double emergency=Score();
                    Check(emergency<=-999,"late turn bonus does not override emergency exclusion");
                }
                finally{context.CollectToPool();}
                return "PASS "+records.Count+" baron scout and upgrade checks";
            }
            catch(Exception error){records.Add("FAIL "+error);throw;}
            finally{File.WriteAllLines(output,records);}
        }
        public static string RunBaronSoloCapture()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var records=new List<string>();
            void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);records.Add("PASS "+name);}
            var role=CrownSetupRules.Role("empire-baron");
            var front=role.Squads.Single(q=>q.Id=="baron-neutral-patrol");
            var rear=role.Squads.Single(q=>q.Id=="baron-neutral-archer");
            Check(role.Squads.Count(q=>q.Enabled && q.NeutralOnly)==2,"baron has two enabled neutral capture templates");
            foreach(var template in new[]{front,rear})
                Check(template.Base.Values.Sum()==1 && template.Optional.Count==0 && template.AssemblyPolicy==ECrownAssemblyPolicy.ImmediateWhenFull,
                    template.Id+" confirms one member with no optional expansion");
            Check(role.UnitRoster.Fits("Empire_PeasantLevy",front.Base.Keys.Single()) && role.UnitRoster.Fits("Empire_Knight",front.Base.Keys.Single()) &&
                role.UnitRoster.Fits("Empire_Archer",rear.Base.Keys.Single()),"solo templates use the configured frontline and rear positions");
            Check(role.Squads.Where(q=>!q.NeutralOnly).All(q=>q.ScoreBias==0),"ordinary baron templates retain neutral score bias");
            foreach(var other in new[]{"republic-mayor","republic-consul"})
            {
                var templates=CrownSetupRules.Role(other).Squads;
                var captures=templates.Where(q=>q.Enabled && q.NeutralOnly).ToArray();
                Check(captures.Length==2 && captures.All(q=>q.Base.Values.Sum()==1 && q.Optional.Count==0 &&
                    q.AssemblyPolicy==ECrownAssemblyPolicy.ImmediateWhenFull),other+" has two solo capture templates without expansion");
                Check(captures.Single(q=>q.Base.ContainsKey("前排")).ScoreBias==front.ScoreBias &&
                    captures.Single(q=>q.Base.ContainsKey("后排")).ScoreBias==rear.ScoreBias &&
                    templates.Where(q=>!q.NeutralOnly).All(q=>q.ScoreBias==0),other+" follows baron solo preferences and retains ordinary preferences");
            }
            double baseline=1/(1+Math.Exp((rear.ScoreBias-front.ScoreBias)/role.FrontPolicy.TemplateTemperature));
            Check(baseline>.69 && baseline<.71,"equal-context frontline probability is approximately seventy percent");
            records.Add("BASELINE frontline="+baseline.ToString("P4",System.Globalization.CultureInfo.InvariantCulture));
            var battle=ObjectPool<CrownBattleComponent>.Alloc();
            try
            {
                var map=new CrownMapDefinition{Id="baron-solo-capture",Width=18,Height=9};
                map.Buildings.Add(new CrownBuildingDefinition{Id="home",Headquarters=true,Owner=0,Tier=1,Anchor=new CrownCell(1,4)});
                map.Buildings.Add(new CrownBuildingDefinition{Id="neutral",Owner=-1,Tier=1,Anchor=new CrownCell(7,4),Food=20,Gold=10});
                map.Buildings.Add(new CrownBuildingDefinition{Id="enemy",Headquarters=true,Owner=1,Tier=1,Anchor=new CrownCell(16,4)});
                var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,Fog=false,Phase=CrownPhase.Ready,InitialSeed=20261101,RandomState=20261101};
                battle.State=state;
                for(int p=0;p<2;p++)
                {
                    var army=state.Armies[p];army.Info.Faction=CrownFaction.Empire;army.Info.Team=p;army.Info.OwnTurn=1;army.Economy.Food=army.Economy.Gold=10000;
                    army.Info.Control=p==0?CrownPlayerControl.RoleAi:CrownPlayerControl.Local;army.Info.RoleId=p==0?role.Id:null;
                    army.Ai.AiCampaign=new CrownAiCampaignState();army.Ai.AiPlan.DecisionTurn=army.Info.OwnTurn;
                }
                foreach(var b in map.Buildings)state.Buildings.Add(new CrownBuildingState{Id=b.Id,Owner=b.Owner,Tier=b.Tier});
                CrownEconomyRules.AddUnit(state,"Empire_PeasantLevy",1,new CrownCell(16,4),false);
                CrownBoardRules.UpdateVisibility(state);CrownFrontTopology.Initialize(state);CrownResourceRules.Initialize(state);
                var action=CrownAiPlanner.Next(state);
                var trace=state.Armies[0].Ai.AiPlan.Trace;
                Check(trace.Any(r=>r.Stage=="operation-template" && r.Candidate.EndsWith("/"+front.Id) && r.FactorId=="template_preference" && Math.Abs(r.Delta-front.ScoreBias)<.000001) &&
                    trace.Any(r=>r.Stage=="operation-template" && r.Candidate.EndsWith("/"+rear.Id) && r.FactorId=="template_preference" && Math.Abs(r.Delta-rear.ScoreBias)<.000001),
                    "real planner records each configured template bias without stale candidate facts");
                var f=trace.Last(r=>r.Stage=="operation-template" && r.Candidate.EndsWith("/"+front.Id) && (r.FactorId=="selected" || r.FactorId=="candidate"));
                var rearRecord=trace.Last(r=>r.Stage=="operation-template" && r.Candidate.EndsWith("/"+rear.Id) && (r.FactorId=="selected" || r.FactorId=="candidate"));
                double probability=f.Probability/(f.Probability+rearRecord.Probability);
                double expected=1/(1+Math.Exp((rearRecord.After-f.After)/role.FrontPolicy.TemplateTemperature));
                Check(Math.Abs(probability-expected)<.000001,"actual softmax probabilities follow configured score difference and temperature");
                Check(probability>.65 && probability<.75,"fresh neutral expansion selects frontline approximately seventy percent of the time");
                records.Add("PLANNER frontline="+probability.ToString("P4",System.Globalization.CultureInfo.InvariantCulture)+" scores="+f.After+"/"+rearRecord.After);
                Check(action.Kind==CrownActionKind.Recruit,"solo operation submits a normal recruitment command");
                Check(state.Armies[0].Ai.Squads.Count>0 && state.Armies[0].Ai.Squads.All(q=>q.FormationSlots.Count==1 && !q.FormationSlots[0].Optional),
                    "committed neutral squads contain exactly one confirmed slot");
                Check(CrownActionRules.Execute(state,action)==null,"solo recruitment is accepted by ordinary action rules");
                if(state.Phase==CrownPhase.Presenting)CrownPresentation.Tick(battle,0,1,true);
                var filledIds=state.Armies[0].Ai.Squads.Where(q=>q.FormationSlots.All(slot=>slot.MemberId>0)).Select(q=>q.MobilizationId).ToArray();
                Check(filledIds.Length>0,"solo recruitment fills its original formation");
                CrownAiPlanner.Next(state);
                Check(state.Armies[0].Ai.Squads.Where(q=>filledIds.Contains(q.MobilizationId)).All(q=>q.FormationSlots.Count==1 && q.ExpansionClosed),
                    "filled neutral squads close expansion without requesting companions while successor formations may still be empty");
                Check(state.Armies[0].Ai.AiCampaign.Operations.Any(b=>b.Target=="neutral" && b.Phase==ECrownOperationPhase.Attacking),
                    "single-member neutral operation leaves assembly without waiting for another role");
            }
            finally
            {
                battle.CollectToPool();
                File.WriteAllText("AutoDoc/Temp/2026-11-01-BaronSoloCapture-Verification.txt",string.Join("\n",records));
            }
            return records.Count(r=>r.StartsWith("PASS "))+" solo capture checks passed\n"+string.Join("\n",records.Where(r=>!r.StartsWith("PASS ")));
        }
        public static CrownBattleStageStartupData StandardInput(string mapId="forest-ridges",string left="republic-mayor",string right="republic-consul",uint seed=20261029,int first=0)
        {
            var players=new[]{CrownSetupRules.DefaultPlayer(0),CrownSetupRules.DefaultPlayer(1)};
            for(int p=0;p<players.Length;p++)
            {
                players[p].Control=CrownPlayerControl.RoleAi;players[p].RoleId=p==0?left:right;
                players[p].Faction=CrownSetupRules.Role(players[p].RoleId).Faction;
            }
            return new CrownBattleStageStartupData{MapId=mapId,Players=players,Seed=seed,FirstPlayer=first,Fog=true,AiEnabled=true,FullTechnology=false};
        }
        public static string BenchmarkTurnSnapshot(string statePath,string mapPath,string output)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            Directory.CreateDirectory(Path.GetDirectoryName(output));ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var battle=ObjectPool<CrownBattleComponent>.Alloc();var records=new List<string>{"decision,revision,kind,think_ms,march_searches,march_builds,template_scores"};
            double total=0,first=0,maximum=0;int calls=0,searches=0;
            try
            {
                var state=JsonUtility.FromJson<CrownBattleState>(File.ReadAllText(statePath));battle.State=state;
                state.ActiveMap=JsonUtility.FromJson<CrownMapDefinition>(File.ReadAllText(mapPath));CrownFrontTopology.Initialize(state);
                int player=state.CurrentPlayer,turn=state.Armies[player].Info.OwnTurn;
                while(state.Winner==-2 && state.CurrentPlayer==player && state.Armies[player].Info.OwnTurn==turn)
                {
                    if(calls>=512)throw new InvalidOperationException("Snapshot turn did not finish");
                    int revision=state.Revision,before=state.FrontTopology.MarchSearchCount,builds=state.FrontTopology.MarchBuildCount;
                    state.Armies[player].Ai.AiPlan.Trace.Clear();
                    var timer=System.Diagnostics.Stopwatch.StartNew();var action=CrownAiPlanner.Next(state);timer.Stop();
                    double ms=timer.Elapsed.TotalMilliseconds;total+=ms;maximum=Math.Max(maximum,ms);if(calls++==0)first=ms;
                    searches+=state.FrontTopology.MarchSearchCount-before;
                    records.Add(calls+","+revision+","+action.Kind+","+ms.ToString("F4",System.Globalization.CultureInfo.InvariantCulture)+","+
                        (state.FrontTopology.MarchSearchCount-before)+","+(state.FrontTopology.MarchBuildCount-builds)+","+
                        state.Armies[player].Ai.AiPlan.Trace.Count(r=>r.Stage=="operation-template" && r.Revision==revision));
                    string error=CrownActionRules.Execute(state,action);if(error!=null)throw new InvalidOperationException(error);
                    if(state.Phase==CrownPhase.Presenting)CrownPresentation.Tick(battle,0,1,true);
                }
                string result="decisions="+calls+" totalMs="+total.ToString("F3")+" coldFirstMs="+first.ToString("F3")+
                    " warmRemainderMs="+(total-first).ToString("F3")+" maxMs="+maximum.ToString("F3")+" marchSearches="+searches;
                File.WriteAllLines(output+".csv",records);File.WriteAllText(output+".txt",result);return result;
            }
            finally{battle.CollectToPool();}
        }
        public static string RunShortMatch(int rounds=30,uint seed=20261029,string left="republic-mayor",string right="republic-consul",string run="iter01")
        {
            Directory.CreateDirectory("AutoDoc/Temp/2026-10-29-front-rework/"+run);ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var input=StandardInput(left:left,right:right,seed:seed);
            return CrownRulesVerification.RunAiMatch(input,"AutoDoc/Temp/2026-10-29-front-rework/"+run+"/short-"+seed,recordPurchases:true,recordFronts:true,sampleRounds:rounds);
        }
    }
}
#endif
