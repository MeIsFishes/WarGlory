using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public partial class CrownAiSystem
    {
        private static readonly string[] MobilizationFacts={"Mobilization.Fact.Distance","Mobilization.Fact.HomeDistance","Mobilization.Fact.NeutralNearBase","Mobilization.Fact.EnemyVillage","Mobilization.Fact.FriendlyBaseProximity","Mobilization.Fact.EnemyHomeSeparation","Mobilization.Fact.OwnerRelation","Mobilization.Fact.NeutralVillage","Mobilization.Fact.FoodIncome","Mobilization.Fact.GoldIncome","Mobilization.Fact.IncomeValue","Mobilization.Fact.Busy","Mobilization.Fact.FriendlyPower","Mobilization.Fact.EnemyPower","Mobilization.Fact.EnemyCount","Mobilization.Fact.PowerRatio","Mobilization.Fact.EnemyAttack","Mobilization.Fact.EnemyArmor","Mobilization.Fact.AssignedPower","Mobilization.Fact.AssignedSquads","Mobilization.Fact.GuardPower","Mobilization.Fact.BudgetFood","Mobilization.Fact.BudgetGold","Mobilization.Fact.CostFood","Mobilization.Fact.CostGold","Mobilization.Fact.FoodBurden","Mobilization.Fact.GoldBurden","Mobilization.Fact.UpkeepBurden","Mobilization.Fact.BudgetAttainable","Mobilization.Fact.TierAllowed","Mobilization.Fact.MaintenanceAllowed","Mobilization.Fact.CapacityAllowed","Mobilization.Fact.RequiredUnits"};
        private static void ClearMobilizationFacts(TaskContextCrownAi c)
        {
            foreach(string key in MobilizationFacts)c.SetBlackBoardDoubleValue(key,0);
            foreach(var fact in TagFacts)c.SetBlackBoardDoubleValue(fact.enemyKey,0);
            c.SetBlackBoardDoubleValue("Mobilization.Score",0);c.SetBlackBoardDoubleValue("Mobilization.Scratch",0);
            c.SetBlackBoardDoubleValue("Mobilization.RequiredPower",0);c.SetBlackBoardDoubleValue("Mobilization.CaptureNeeded",0);
        }
        // Separate from combat randomness. Caller commits this state only together with a new plan.
        internal static int Softmax(IReadOnlyList<double> scores,double temperature,double minimum,ref uint random,double retention=.95)
        {
            if(double.IsNaN(temperature) || double.IsInfinity(temperature) || temperature<=0 || double.IsNaN(minimum) || double.IsInfinity(minimum))throw new ArgumentException("Invalid softmax policy");
            double max=double.NegativeInfinity;int last=-1;
            for(int i=0;i<scores.Count;i++)
            {
                if(double.IsNaN(scores[i]) || double.IsInfinity(scores[i]))throw new ArgumentException("Nonfinite candidate score");
                if(scores[i]>=minimum){max=Math.Max(max,scores[i]);last=i;}
            }
            if(last<0)return -1;
            var probabilities=SimplePool<List<double>>.Alloc();probabilities.Clear();
            var order=SimplePool<List<int>>.Alloc();order.Clear();
            try
            {
                double sum=0;
                for(int i=0;i<scores.Count;i++)
                {
                    double weight=scores[i]>=minimum?Math.Exp((scores[i]-max)/temperature):0;
                    probabilities.Add(weight);sum+=weight;if(weight>0)order.Add(i);
                }
                order.Sort((a,b)=>scores[a]==scores[b]?a.CompareTo(b):scores[b].CompareTo(scores[a]));
                if(!double.IsFinite(retention) || retention<=0 || retention>1)throw new ArgumentOutOfRangeException(nameof(retention));
                double retained=0;int count=0;
                while(count<order.Count && retained<sum*retention)retained+=probabilities[order[count++]];
                for(int i=count;i<order.Count;i++)probabilities[order[i]]=0;
                for(int i=0;i<count;i++)probabilities[order[i]]/=retained;
                random=unchecked(random*1664525u+1013904223u);double pick=((double)random+.5)/4294967296d;
                for(int i=0;i<probabilities.Count;i++){pick-=probabilities[i];if(pick<0)return i;}
                return order[count-1];
            }
            finally{order.Clear();order.CollectToPool();probabilities.Clear();probabilities.CollectToPool();}
        }
        private static int Distance(CrownUnitFootprint unit,CrownBuildingDefinition building)
        {
            int distance=unit.DistanceTo(building.Anchor);
            foreach(var cell in building.Members)distance=Math.Min(distance,unit.DistanceTo(cell));
            return distance;
        }
        private static double Score(TaskContextCrownAi c,string task)
        {
            c.SetBlackBoardDoubleValue("Mobilization.Score",0);c.SetBlackBoardDoubleValue("Mobilization.Scratch",0);
            if(TaskApi.RunImmediate(task,c)!=ETaskRunState.Succeeded)throw new InvalidOperationException("Mobilization score tree failed: "+task);
            double score=c.GetBlackBoardDoubleValue("Mobilization.Score");
            if(double.IsNaN(score) || double.IsInfinity(score))throw new InvalidOperationException("Invalid mobilization score: "+task);
            return score;
        }
        private static void PointFacts(TaskContextCrownAi c,CrownAiFront front,CrownBuildingState source,int radius)
        {
            ClearMobilizationFacts(c);
            var s=c.State;var map=CrownBoardRules.Map(s);var target=map.Buildings.Find(b=>b.Id==front.TargetBuilding);int index=map.Buildings.IndexOf(target);
            int owner=s.Buildings[index].Owner;
            c.SetBlackBoardDoubleValue("Mobilization.Fact.Distance",front.Distance);var home=CrownTechnologyRules.Headquarters(s,s.CurrentPlayer);
            var homeDef=home==null?null:map.Buildings.Find(b=>b.Id==home.Id);
            var goals=SimplePool<List<CrownCell>>.Alloc();goals.Clear();goals.Add(target.Anchor);goals.AddRange(target.Members);
            try{var field=CrownAiPlanner.Distances(s,goals);c.SetBlackBoardDoubleValue("Mobilization.Fact.HomeDistance",homeDef==null?map.Width+map.Height:Math.Min(map.Width*map.Height,field[homeDef.Anchor.Y*map.Width+homeDef.Anchor.X]));}
            finally{goals.Clear();goals.CollectToPool();}
            c.SetBlackBoardDoubleValue("Mobilization.Fact.OwnerRelation",CrownTeamRules.SameTeam(s,owner,s.CurrentPlayer)?0:owner>=0?1:2);
            c.SetBlackBoardDoubleValue("Mobilization.Fact.NeutralVillage",owner==-1 && !target.Headquarters?1:0);
            c.SetBlackBoardDoubleValue("Mobilization.Fact.NeutralNearBase",CrownAiExpansion.NearbyNeutral(s,target.Id,s.Armies[s.CurrentPlayer].Ai.AiCampaign.NeutralExpansionRange)?1:0);
            int ownDistance=int.MaxValue,enemyHomeDistance=int.MaxValue;
            foreach(var building in map.Buildings)
            {
                int known=CrownBoardRules.Building(s,building.Id).Owner;
                if(CrownBoardRules.Building(s,building.Id).Owner==s.CurrentPlayer)ownDistance=Math.Min(ownDistance,CrownAiExpansion.Distance(target,building));
                if(building.Headquarters && known>=0 && CrownTeamRules.IsEnemy(s,known,s.CurrentPlayer))enemyHomeDistance=Math.Min(enemyHomeDistance,CrownAiExpansion.Distance(target,building));
            }
            c.SetBlackBoardDoubleValue("Mobilization.Fact.EnemyVillage",owner>=0 && CrownTeamRules.IsEnemy(s,owner,s.CurrentPlayer) && !target.Headquarters?1:0);
            c.SetBlackBoardDoubleValue("Mobilization.Fact.FriendlyBaseProximity",ownDistance==int.MaxValue?0:1d/(1+ownDistance));
            c.SetBlackBoardDoubleValue("Mobilization.Fact.EnemyHomeSeparation",enemyHomeDistance==int.MaxValue?0:enemyHomeDistance/(1d+enemyHomeDistance));
            var income=CrownEconomyRules.DisplayedBuildingIncome(s,s.CurrentPlayer,target);
            c.SetBlackBoardDoubleValue("Mobilization.Fact.FoodIncome",income.Food);c.SetBlackBoardDoubleValue("Mobilization.Fact.GoldIncome",income.Gold);c.SetBlackBoardDoubleValue("Mobilization.Fact.IncomeValue",CrownEconomyRules.BuildingIncomeValue(s,s.CurrentPlayer,target));
            c.SetBlackBoardDoubleValue("Mobilization.Fact.Busy",CrownAiMobilization.Busy(s,source)?1:0);
            double assignedPower=0,guardPower=0;int assignedSquads=0;
            var counted=SimplePool<HashSet<int>>.Alloc();counted.Clear();
            try
            {
                foreach(var q in s.Armies[s.CurrentPlayer].Ai.Squads)
                {
                    if((q.AssemblyObjective??q.FrontId)!=front.TargetBuilding || q.Order==ECrownSquadOrder.Retreat)continue;
                    bool hasMembers=false;
                    foreach(int id in q.Members)
                    {
                        var u=s.Units.Find(unit=>unit.Id==id && unit.Owner==s.CurrentPlayer && unit.Hp>0);
                        if(u==null || !counted.Add(id))continue;
                        hasMembers=true;assignedPower+=CrownCombatPowerRules.Evaluate(CrownBoardRules.UnitData(u),u.Hp,u.Shield,CrownCombatRules.Armor(s,u));
                    }
                    if(hasMembers)assignedSquads++;
                }
            }
            finally{counted.Clear();counted.CollectToPool();}
            foreach(var e in c.Enemies)if(e.Hp>0 && Distance(e.Footprint,target)==0)guardPower+=e.CombatPower;
            c.SetBlackBoardDoubleValue("Mobilization.Fact.AssignedPower",assignedPower);c.SetBlackBoardDoubleValue("Mobilization.Fact.AssignedSquads",assignedSquads);c.SetBlackBoardDoubleValue("Mobilization.Fact.GuardPower",guardPower);
            double friendly=0,enemy=0,attack=0,armor=0;int enemies=0;
            foreach(var fact in TagFacts)c.SetBlackBoardDoubleValue(fact.enemyKey,0);
            foreach(var u in c.TeamSupport)if(u.Hp>0 && Distance(CrownBoardRules.Footprint(u),target)<=radius)friendly+=CrownCombatPowerRules.Evaluate(CrownBoardRules.UnitData(u),u.Hp,u.Shield,CrownCombatRules.Armor(s,u));
            foreach(var e in c.Enemies)if(e.Hp>0 && Distance(e.Footprint,target)<=radius)
            {
                enemy+=e.CombatPower;attack+=(double)e.Attack*e.Strikes;armor+=e.EffectiveArmor;enemies++;
                foreach(var (tag,_,enemyKey) in TagFacts)if(tag!=ECrownUnitTag.None && (e.Tags&tag)!=0)
                    c.SetBlackBoardDoubleValue(enemyKey,c.GetBlackBoardDoubleValue(enemyKey)+1);
            }
            c.SetBlackBoardDoubleValue("Mobilization.Fact.FriendlyPower",friendly);c.SetBlackBoardDoubleValue("Mobilization.Fact.EnemyPower",enemy);c.SetBlackBoardDoubleValue("Mobilization.Fact.EnemyCount",enemies);
            c.SetBlackBoardDoubleValue("Mobilization.Fact.PowerRatio",enemy>0?friendly/enemy:friendly>0?100:0);
            c.SetBlackBoardDoubleValue("Mobilization.Fact.EnemyAttack",enemies>0?attack/enemies:0);c.SetBlackBoardDoubleValue("Mobilization.Fact.EnemyArmor",enemies>0?armor/enemies:0);
        }
        internal static void PlanMobilization(TaskContextCrownAi c,string pointTask,double temperature,double minimum,int assemblyTurns,int radius)
        {throw new InvalidOperationException("Legacy concrete mobilization is obsolete; use the role front operation PlanningTask");}
    }
    [TaskComment("Run the system's persistent mobilization planner using configured candidate score trees and softmax policy.")]
    public sealed class TaskOnceCrownMobilization : TaskOnceBase
    {
        public string PointScoreTask;
        public double Temperature,MinimumScore;
        public int MaximumAssemblyTurns,ObservationRadius;
        public enum EField { PointScoreTask,Temperature,MinimumScore,MaximumAssemblyTurns,ObservationRadius }
        protected override void RegisterFields()
        {
            RegisterField(EField.PointScoreTask,PointScoreTask,(f,c)=>PointScoreTask=ReadString(f,c));
            RegisterField(EField.Temperature,Temperature,(f,c)=>Temperature=ReadDouble(f,c));
            RegisterField(EField.MinimumScore,MinimumScore,(f,c)=>MinimumScore=ReadDouble(f,c));
            RegisterField(EField.MaximumAssemblyTurns,MaximumAssemblyTurns,(f,c)=>MaximumAssemblyTurns=ReadInt(f,c));
            RegisterField(EField.ObservationRadius,ObservationRadius,(f,c)=>ObservationRadius=ReadInt(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownAi)TaskContext;if(!c.MilitarySquadsReady || c.MilitaryFrontsDispatched || c.MilitaryOrdersReady)return EOnceState.Failed;
            CrownAiSystem.PlanMobilization(c,PointScoreTask,Temperature,MinimumScore,MaximumAssemblyTurns,ObservationRadius);return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){PointScoreTask=null;Temperature=MinimumScore=0;MaximumAssemblyTurns=ObservationRadius=0;}
    }
}
