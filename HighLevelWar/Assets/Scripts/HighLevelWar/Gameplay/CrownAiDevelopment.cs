using System;
using BbxCommon;

namespace HighLevelWar
{
    internal struct CrownAiDevelopmentPlan
    {
        public string Goal;
        public CrownTechnologyCsvData Technology;
        public bool Upgrade,Pending,Threatened,Contested;
        public int Weight,Food,Gold,Turns,ReserveFood,ReserveGold,IncomeFood,IncomeGold;
        public long GoalFood,GoalGold;
        public double OwnPower,EnemyPower;
        public int Living,Frontline,Ranged;
        public bool EnemyHeadquartersSeen;
    }

    /// <summary>Observed development milestones. No payments, hidden opponents or independent ledger.</summary>
    internal static class CrownAiDevelopment
    {
        internal static CrownAiDevelopmentPlan Observe(TaskContextCrownAi c)
        {
            var p=new CrownAiDevelopmentPlan();var s=c.State;var a=s.Armies[s.CurrentPlayer];
            int living=0,front=0,ranged=0;double ownPower=0,enemyPower=0;
            foreach(var u in c.Friendly)if(u.Hp>0)
            {
                var d=CrownBoardRules.UnitData(u);living++;
                if(CrownAiRecruitment.IsFrontline(d))front++;if(d.MaxRange>1)ranged++;
                ownPower+=(double)u.Hp*(1+(double)Math.Max(0,d.Attack)*Math.Max(1,d.Strikes));
            }
            bool headquartersSeen=false;
            var map=CrownBoardRules.Map(s);
            foreach(var b in map.Buildings)
            {
                var state=s.Buildings.Find(x=>x.Id==b.Id);
                if(state.Owner==s.CurrentPlayer && CrownAiThreatPlanning.Threatened(c,b.Id))p.Threatened=true;
                if(b.Headquarters && CrownBoardRules.CellVisible(s,s.CurrentPlayer,b.Anchor) && b.Members.TrueForAll(cell=>CrownBoardRules.CellVisible(s,s.CurrentPlayer,cell)) && CrownTeamRules.IsEnemy(s,state.Owner,s.CurrentPlayer))headquartersSeen=true;
                // A known objective is contested only when both forces can affect it;
                // an undiscovered village or a remote target alone is not a conflict.
                if(c.Enemies.Exists(e=>e.Footprint.DistanceTo(b.Anchor)<=(long)e.Move+2) &&
                   c.Friendly.Exists(u=>u.Hp>0 && u.Cell.Distance(b.Anchor)<=(long)CrownBoardRules.UnitData(u).Move+2))p.Contested=true;
            }
            foreach(var e in c.Enemies)if(e.Owner>=0)enemyPower+=(double)e.Hp*(1+(double)Math.Max(0,e.Attack)*Math.Max(1,e.Strikes));
            p.Living=living;p.Frontline=front;p.Ranged=ranged;p.OwnPower=ownPower;p.EnemyPower=enemyPower;p.EnemyHeadquartersSeen=headquartersSeen;
            return p;
        }
        internal static bool Goal(TaskContextCrownAi c,int targetTier,string technologyId,string prerequisite,int weight)
        {
            var s=c.State;var a=s.Armies[s.CurrentPlayer];var home=CrownTechnologyRules.Headquarters(s,s.CurrentPlayer);
            var role=CrownSetupRules.Role(a.Info.RoleId);if(home==null || role==null)return false;
            bool research=!string.IsNullOrEmpty(technologyId);
            if(research && (targetTier!=0 || !string.IsNullOrEmpty(prerequisite)))return false;
            var technology=research?DataApi.GetData<CrownTechnologyCsvData>(technologyId):null;
            if(research && (technology==null || technology.Faction!=a.Info.Faction || technology.Placeholder || CrownTechnologyRules.Completed(a,technologyId)))return false;
            if(!research && (targetTier<=home.Tier || targetTier>role.MaxBaseTier || targetTier>3))return false;
            int tier=research?technology.Tier:targetTier;
            if(tier>role.MaxBaseTier)return false;
            var p=c.Development;var rules=DataApi.GetData<CrownRulesData>();
            p.Goal=research?technologyId:"tier:"+targetTier;p.Pending=true;p.Weight=weight;
            p.Technology=null;p.Upgrade=false;p.GoalFood=p.GoalGold=0;p.Food=p.Gold=p.Turns=0;
            bool Paid(string id)=>CrownTechnologyRules.Completed(a,id) || a.Progression.Research.TechnologyId==id;
            void AddTechnology(CrownTechnologyCsvData t)
            {
                if(t==null || Paid(t.Id))return;
                p.GoalFood+=t.Food;p.GoalGold+=t.Gold;
                if(p.Technology==null && !p.Upgrade){p.Technology=t;p.Food=t.Food;p.Gold=t.Gold;p.Turns=t.Turns;}
            }
            if(!research && !string.IsNullOrEmpty(prerequisite))
            {
                var pre=DataApi.GetData<CrownTechnologyCsvData>(prerequisite);
                if(pre==null || pre.Tier>home.Tier || pre.Faction!=a.Info.Faction || pre.Placeholder)return false;
                AddTechnology(pre);
            }
            for(int i=home.Tier+(home.Order==CrownOrderKind.Upgrade?1:0);i<tier;i++)
            {
                p.GoalFood+=rules.UpgradeFood[i-1];p.GoalGold+=rules.UpgradeGold[i-1];
                if(p.Technology==null && !p.Upgrade)
                {p.Upgrade=true;p.Food=rules.UpgradeFood[i-1];p.Gold=rules.UpgradeGold[i-1];p.Turns=rules.UpgradeTurns[i-1];}
            }
            if(research)AddTechnology(technology);
            if(a.Ai.AiDevelopmentGoal!=p.Goal){a.Ai.AiDevelopmentGoal=p.Goal;a.Ai.AiDevelopmentSinceTurn=a.Info.OwnTurn;}
            c.Development=p;return true;
        }
        internal static void FinalizeBudget(TaskContextCrownAi c)
        {
            var p=c.Development;var a=c.State.Armies[c.State.CurrentPlayer];
            if(!p.Pending){a.Ai.AiDevelopmentGoal=null;a.Ai.AiDevelopmentSinceTurn=a.Info.OwnTurn;p.Weight=0;}
            p.Weight=Math.Clamp(p.Weight,0,100);
            p.ReserveFood=Weighted(p.GoalFood,p.Weight);p.ReserveGold=Weighted(p.GoalGold,p.Weight);
            p.IncomeFood=Weighted(Math.Min(p.GoalFood,Math.Max(0,a.Economy.IncomeFood)),p.Weight);
            p.IncomeGold=Weighted(Math.Min(p.GoalGold,Math.Max(0,a.Economy.IncomeGold)),p.Weight);
            c.Development=p;
        }
        private static int Weighted(long value,int weight)=>(int)Math.Min(int.MaxValue,(value*weight+99)/100);
    }

    public enum ECrownDevelopmentCondition { Pending, Calm, Contested, Threatened, StrongAdvantage, BasicForceNeeded, WeightAtLeast, BasicForceReady, NetFoodIncomeAtLeast, NetGoldIncomeAtLeast, HeadquartersTierAtLeast,HasUnpaidCost,NetIncomeMarginBelowPercent }
    public enum ECrownDevelopmentWeight { Add, Set, WaitingTurns, ClampMaximum }

    [TaskComment("选择一个未完成的发展目标，计算前置项目与未付款成本")]
    public sealed class TaskOnceCrownDevelopmentGoal : TaskOnceBase
    {
        public int TargetTier,Weight;
        public string TechnologyId,PrerequisiteTechnology;
        public enum EField { TargetTier,Weight,TechnologyId,PrerequisiteTechnology }
        protected override void RegisterFields()
        {
            RegisterField(EField.TargetTier,TargetTier,(f,c)=>TargetTier=ReadInt(f,c));
            RegisterField(EField.Weight,Weight,(f,c)=>Weight=ReadInt(f,c));
            RegisterField(EField.TechnologyId,TechnologyId,(f,c)=>TechnologyId=ReadString(f,c));
            RegisterField(EField.PrerequisiteTechnology,PrerequisiteTechnology,(f,c)=>PrerequisiteTechnology=ReadString(f,c));
        }
        protected override EOnceState OnExecute()=>CrownAiDevelopment.Goal((TaskContextCrownAi)TaskContext,TargetTier,TechnologyId,PrerequisiteTechnology,Weight)?EOnceState.Succeeded:EOnceState.Failed;
        protected override void OnTaskCollect(){TargetTier=Weight=0;TechnologyId=PrerequisiteTechnology=null;}
    }
    [TaskComment("按图配置增减、设置或限制发展权重，可按目标等待回合增长")]
    public sealed class TaskOnceCrownDevelopmentWeight : TaskOnceBase
    {
        public ECrownDevelopmentWeight Operation;
        public int Amount;
        public enum EField { Operation,Amount }
        protected override void RegisterFields()
        {
            RegisterField(EField.Operation,Operation,(f,c)=>Operation=ReadEnum<ECrownDevelopmentWeight>(f,c));
            RegisterField(EField.Amount,Amount,(f,c)=>Amount=ReadInt(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownAi)TaskContext;var p=c.Development;var a=c.State.Armies[c.State.CurrentPlayer];
            long weight=p.Weight;
            switch(Operation)
            {
                case ECrownDevelopmentWeight.Add:weight+=Amount;break;
                case ECrownDevelopmentWeight.Set:weight=Amount;break;
                case ECrownDevelopmentWeight.WaitingTurns:weight+=Math.Max(0,(long)a.Info.OwnTurn-a.Ai.AiDevelopmentSinceTurn)*Amount;break;
                case ECrownDevelopmentWeight.ClampMaximum:weight=Math.Min(weight,Amount);break;
                default:return EOnceState.Failed;
            }
            p.Weight=(int)Math.Clamp(weight,int.MinValue,int.MaxValue);c.Development=p;return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){Operation=default;Amount=0;}
    }
    [TaskComment("查询发展预算、可见威胁、争夺、军力和权重阈值")]
    public sealed class TaskConditionCrownDevelopment : TaskConditionBase
    {
        public ECrownDevelopmentCondition Condition;
        public int Threshold,MinimumUnits,MinimumFrontline,MinimumRanged;
        public enum EField { Condition,Threshold,MinimumUnits,MinimumFrontline,MinimumRanged }
        protected override void RegisterFields()
        {
            RegisterField(EField.Condition,Condition,(f,c)=>Condition=ReadEnum<ECrownDevelopmentCondition>(f,c));
            RegisterField(EField.Threshold,Threshold,(f,c)=>Threshold=ReadInt(f,c));
            RegisterField(EField.MinimumUnits,MinimumUnits,(f,c)=>MinimumUnits=ReadInt(f,c));
            RegisterField(EField.MinimumFrontline,MinimumFrontline,(f,c)=>MinimumFrontline=ReadInt(f,c));
            RegisterField(EField.MinimumRanged,MinimumRanged,(f,c)=>MinimumRanged=ReadInt(f,c));
        }
        protected override EConditionState OnConditionUpdate(float deltaTime)
        {
            var c=(TaskContextCrownAi)TaskContext;var p=c.Development;var a=c.State.Armies[c.State.CurrentPlayer];bool result;
            switch(Condition)
            {
                case ECrownDevelopmentCondition.Pending:result=p.Pending;break;
                case ECrownDevelopmentCondition.NetIncomeMarginBelowPercent:
                    long used=CrownEconomyRules.SupplyUsed(c.State,c.State.CurrentPlayer),capacity=CrownEconomyRules.SupplyCapacity(c.State,c.State.CurrentPlayer);
                    result=used>0 && (decimal)(capacity-used)*100<=(decimal)used*Threshold;break;
                case ECrownDevelopmentCondition.HasUnpaidCost:result=p.Pending && (p.GoalFood>0 || p.GoalGold>0);break;
                case ECrownDevelopmentCondition.Calm:result=!p.Threatened && !p.Contested;break;
                case ECrownDevelopmentCondition.Contested:result=p.Contested;break;
                case ECrownDevelopmentCondition.Threatened:result=p.Threatened;break;
                case ECrownDevelopmentCondition.StrongAdvantage:result=p.Living>=MinimumUnits && p.EnemyHeadquartersSeen && p.EnemyPower>0 && p.OwnPower>=p.EnemyPower*Math.Max(1,Threshold);break;
                case ECrownDevelopmentCondition.BasicForceNeeded:result=p.Living<MinimumUnits || p.Frontline<MinimumFrontline || p.Ranged<MinimumRanged;break;
                case ECrownDevelopmentCondition.BasicForceReady:result=p.Living>=MinimumUnits && p.Frontline>=MinimumFrontline && p.Ranged>=MinimumRanged;break;
                case ECrownDevelopmentCondition.WeightAtLeast:result=p.Pending && p.Weight>=Threshold;break;
                case ECrownDevelopmentCondition.NetFoodIncomeAtLeast:result=(long)a.Economy.IncomeFood-p.IncomeFood>=Threshold;break;
                case ECrownDevelopmentCondition.NetGoldIncomeAtLeast:result=(long)a.Economy.IncomeGold-p.IncomeGold>=Threshold;break;
                case ECrownDevelopmentCondition.HeadquartersTierAtLeast:
                    if(Threshold<1 || Threshold>3)throw new ArgumentOutOfRangeException(nameof(Threshold));
                    result=CrownEconomyRules.HeadquartersTier(c.State,c.State.CurrentPlayer)>=Threshold;break;
                default:result=false;break;
            }
            return result?EConditionState.Succeeded:EConditionState.Failed;
        }
        protected override void OnConditionCollect(){Condition=default;Threshold=MinimumUnits=MinimumFrontline=MinimumRanged=0;}
    }
}
