using System;
using BbxCommon;

namespace HighLevelWar
{
    public enum ECrownArmyPosture { Expansion, Offensive, Defensive, Emergency }

    [Serializable]
    public sealed class CrownAiCampaignState
    {
        public System.Collections.Generic.List<CrownFrontOperation> Operations=new();
        public System.Collections.Generic.List<CrownObservedFront> ObservedFronts=new();
        public int FrontRevision,ObservedOwnershipRevision=-1,PlanningTurn=-1,NextOperationId=1;
        public uint PlanningRandom;
        [NonSerialized] internal CrownFormationPopulationCache FormationPopulation;
        public int BudgetTurn = -1;
        public int OpeningFood, OpeningGold;
        public long SpentFood, SpentGold;
        public long RecruitFood, RecruitGold;
        public long NeutralFood,NeutralGold,NeutralSpentFood,NeutralSpentGold;
        public int NeutralExpansionRange;
        public long GrantedFood,GrantedGold;
        public long CarryFood,CarryGold,TargetFood,TargetGold,ProtectedFood,ProtectedGold;
        public bool StrictSaving,ReleaseDevelopmentReserve,AllowMaintenanceDeficit;
        public bool ReserveFullDevelopment;
        public int SurplusDeficitHorizon,ActiveFrontCount;
        public int DesiredSquads, MaximumReplenishing;
        public ECrownArmyPosture Posture;
        public System.Collections.Generic.List<CrownAiFront> Fronts=new System.Collections.Generic.List<CrownAiFront>();
    }

    internal static class CrownAiGrandStrategy
    {
        internal static void Budget(TaskContextCrownAi c, int percent, int desiredSquads, int maximumReplenishing,
            bool strictSaving=false,bool releaseDevelopmentReserve=false,bool allowMaintenanceDeficit=false,
            bool reserveFullDevelopment=false,int surplusDeficitHorizon=0)
        {
            if(surplusDeficitHorizon<0)throw new ArgumentOutOfRangeException(nameof(surplusDeficitHorizon));
            if(strictSaving && (releaseDevelopmentReserve || allowMaintenanceDeficit))throw new InvalidOperationException("Strict saving cannot also release emergency reserves");
            var a = c.State.Armies[c.State.CurrentPlayer];
            var plan = a.Ai.AiCampaign ??= new CrownAiCampaignState();
            if (plan.BudgetTurn != a.Info.OwnTurn)
            {
                plan.CarryFood=Math.Min(a.Economy.Food,Math.Max(0,Math.Max(plan.GrantedFood,plan.RecruitFood)-plan.SpentFood));
                plan.CarryGold=Math.Min(a.Economy.Gold,Math.Max(0,Math.Max(plan.GrantedGold,plan.RecruitGold)-plan.SpentGold));
                plan.BudgetTurn = a.Info.OwnTurn;
                plan.OpeningFood = a.Economy.Food; plan.OpeningGold = a.Economy.Gold;
                plan.SpentFood = plan.SpentGold = 0;plan.NeutralSpentFood=plan.NeutralSpentGold=0;
                plan.GrantedFood=plan.CarryFood;plan.GrantedGold=plan.CarryGold;
            }
            var development = c.Development;
            plan.StrictSaving=strictSaving;plan.ReleaseDevelopmentReserve=releaseDevelopmentReserve;plan.AllowMaintenanceDeficit=allowMaintenanceDeficit;
            plan.ReserveFullDevelopment=reserveFullDevelopment;plan.SurplusDeficitHorizon=surplusDeficitHorizon;
            long targetFood=strictSaving || reserveFullDevelopment?development.GoalFood:development.ReserveFood,targetGold=strictSaving || reserveFullDevelopment?development.GoalGold:development.ReserveGold;
            plan.TargetFood=targetFood;plan.TargetGold=targetGold;
            plan.ProtectedFood=(releaseDevelopmentReserve?0:targetFood);
            plan.ProtectedGold=(releaseDevelopmentReserve?0:targetGold);
            // Replanning may change policy, but never restores already spent quota.
            // Paid research/upgrade costs reduce actual stock; pending costs remain reserved.
            long food = Math.Min(plan.OpeningFood, (long)a.Economy.Food + plan.SpentFood);
            long gold = Math.Min(plan.OpeningGold, (long)a.Economy.Gold + plan.SpentGold);
            // A reserve can temporarily suspend carry, but only real spending removes its funding.
            plan.CarryFood=Math.Min(plan.CarryFood,food);plan.CarryGold=Math.Min(plan.CarryGold,gold);
            plan.GrantedFood=Math.Min(plan.GrantedFood,food);plan.GrantedGold=Math.Min(plan.GrantedGold,gold);
            food = Math.Max(0, food - plan.ProtectedFood);
            gold = Math.Max(0, gold - plan.ProtectedGold);
            long carryFood=Math.Min(plan.CarryFood,food),carryGold=Math.Min(plan.CarryGold,gold);
            plan.RecruitFood = carryFood+(food-carryFood) * Math.Clamp(percent, 0, 100) / 100;
            plan.RecruitGold = carryGold+(gold-carryGold) * Math.Clamp(percent, 0, 100) / 100;
            plan.GrantedFood=Math.Max(plan.GrantedFood,plan.RecruitFood);plan.GrantedGold=Math.Max(plan.GrantedGold,plan.RecruitGold);
            plan.DesiredSquads = Math.Max(0, desiredSquads);
            plan.MaximumReplenishing = Math.Clamp(maximumReplenishing, 0, 2);
        }

        internal static bool WithinQuota(CrownArmyState army, int food, int gold)
        {
            var plan = army.Ai.AiCampaign;
            return plan == null || plan.BudgetTurn != army.Info.OwnTurn ||
                !plan.StrictSaving && (long)food <= Math.Max(0, plan.RecruitFood - plan.SpentFood) &&
                (long)gold <= Math.Max(0, plan.RecruitGold - plan.SpentGold);
        }

        internal static void DevelopmentCash(TaskContextCrownAi c,out long food,out long gold)
        {
            var a=c.State.Armies[c.State.CurrentPlayer];var p=a.Ai.AiCampaign;
            bool current=p!=null && p.BudgetTurn==a.Info.OwnTurn;
            food=current && p.ReserveFullDevelopment?c.Development.GoalFood:c.Development.ReserveFood;
            gold=current && p.ReserveFullDevelopment?c.Development.GoalGold:c.Development.ReserveGold;
            if(current && p.ReleaseDevelopmentReserve)food=gold=0;
        }

        internal static void RecordRecruitment(CrownArmyState army, int food, int gold)
        {
            var plan = army.Ai.AiCampaign;
            if (plan == null || plan.BudgetTurn != army.Info.OwnTurn) return;
            plan.SpentFood += food; plan.SpentGold += gold;
        }

        internal static void Validate(CrownArmyState army)
        {
            var p=army.Ai.AiCampaign;if(p==null)return;
            if(p.BudgetTurn< -1 || p.BudgetTurn>army.Info.OwnTurn || p.OpeningFood<0 || p.OpeningGold<0 ||
                p.SpentFood<0 || p.SpentGold<0 || p.RecruitFood<0 || p.RecruitGold<0 || p.GrantedFood<0 || p.GrantedGold<0 ||
                p.CarryFood<0 || p.CarryGold<0 || p.TargetFood<0 || p.TargetGold<0 || p.ProtectedFood<0 || p.ProtectedGold<0 ||
                p.ProtectedFood>p.TargetFood || p.ProtectedGold>p.TargetGold ||
                p.StrictSaving && (p.ReleaseDevelopmentReserve || p.AllowMaintenanceDeficit) ||
                p.SurplusDeficitHorizon<0 || p.ActiveFrontCount<0 || p.Fronts==null || p.ActiveFrontCount>p.Fronts.Count ||
                p.DesiredSquads<0 || p.MaximumReplenishing<0 || p.MaximumReplenishing>2 || !Enum.IsDefined(typeof(ECrownArmyPosture),p.Posture))
                throw new ArgumentException("Invalid AI campaign budget");
        }
    }

    [TaskComment("Apply the army posture selected by explicit score comparisons; performs no policy selection.")]
    public sealed class TaskOnceCrownArmyPosture : TaskOnceBase
    {
        public ECrownArmyPosture Posture;
        public enum EField { Posture }
        protected override void RegisterFields()
            => RegisterField(EField.Posture, Posture, (f, c) => Posture = ReadEnum<ECrownArmyPosture>(f, c));
        protected override EOnceState OnExecute()
        {
            var c = (TaskContextCrownAi)TaskContext;
            var a = c.State.Armies[c.State.CurrentPlayer];
            (a.Ai.AiCampaign ??= new CrownAiCampaignState()).Posture = Posture;
            c.SetBlackBoardDoubleValue("Ai.Posture",(int)Posture);
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect() => Posture = default;
    }

    [TaskComment("Set this turn's recruitment ceiling after development and maintenance reserves, retaining actual spending.")]
    public sealed class TaskOnceCrownArmyBudget : TaskOnceBase
    {
        public int RecruitPercent, DesiredSquads, MaximumReplenishing;
        public int NeutralExpansionRange,NeutralBudgetFood,NeutralBudgetGold;
        public bool StrictSaving,ReleaseDevelopmentReserve,AllowMaintenanceDeficit;
        public bool ReserveFullDevelopment;
        public int SurplusDeficitHorizon;
        public enum EField { RecruitPercent, DesiredSquads, MaximumReplenishing,StrictSaving,ReleaseDevelopmentReserve,AllowMaintenanceDeficit,ReserveFullDevelopment,SurplusDeficitHorizon,NeutralExpansionRange,NeutralBudgetFood,NeutralBudgetGold }
        protected override void RegisterFields()
        {
            RegisterField(EField.NeutralExpansionRange,NeutralExpansionRange,(f,c)=>NeutralExpansionRange=ReadInt(f,c));
            RegisterField(EField.NeutralBudgetFood,NeutralBudgetFood,(f,c)=>NeutralBudgetFood=ReadInt(f,c));
            RegisterField(EField.NeutralBudgetGold,NeutralBudgetGold,(f,c)=>NeutralBudgetGold=ReadInt(f,c));
            RegisterField(EField.RecruitPercent, RecruitPercent, (f, c) => RecruitPercent = ReadInt(f, c));
            RegisterField(EField.DesiredSquads, DesiredSquads, (f, c) => DesiredSquads = ReadInt(f, c));
            RegisterField(EField.MaximumReplenishing, MaximumReplenishing, (f, c) => MaximumReplenishing = ReadInt(f, c));
            RegisterField(EField.StrictSaving,StrictSaving,(f,c)=>StrictSaving=ReadBool(f,c));
            RegisterField(EField.ReleaseDevelopmentReserve,ReleaseDevelopmentReserve,(f,c)=>ReleaseDevelopmentReserve=ReadBool(f,c));
            RegisterField(EField.AllowMaintenanceDeficit,AllowMaintenanceDeficit,(f,c)=>AllowMaintenanceDeficit=ReadBool(f,c));
            RegisterField(EField.ReserveFullDevelopment,ReserveFullDevelopment,(f,c)=>ReserveFullDevelopment=ReadBool(f,c));
            RegisterField(EField.SurplusDeficitHorizon,SurplusDeficitHorizon,(f,c)=>SurplusDeficitHorizon=ReadInt(f,c));
        }
        protected override EOnceState OnExecute()
        {
            CrownAiGrandStrategy.Budget((TaskContextCrownAi)TaskContext, RecruitPercent, DesiredSquads, MaximumReplenishing,StrictSaving,ReleaseDevelopmentReserve,AllowMaintenanceDeficit,ReserveFullDevelopment,SurplusDeficitHorizon);
            CrownAiExpansion.Budget((TaskContextCrownAi)TaskContext,NeutralExpansionRange,NeutralBudgetFood,NeutralBudgetGold);
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){NeutralExpansionRange=NeutralBudgetFood=NeutralBudgetGold=0;RecruitPercent=DesiredSquads=MaximumReplenishing=SurplusDeficitHorizon=0;StrictSaving=ReleaseDevelopmentReserve=AllowMaintenanceDeficit=ReserveFullDevelopment=false;}
    }

    public enum ECrownMilitaryPlanning { Invalid,Observe,Refresh,Squads,Members,FormSquads,SquadOrders,SquadTactics,AssemblyObjectives }
    public enum ECrownMilitaryObjective { SelectedFront,NearestHostile,Clear }

    [TaskComment("Execute one military lifecycle stage; ordering and subgraph keys are configured by the tree.")]
    public sealed class TaskOnceCrownMilitaryPlanning : TaskOnceBase
    {
        public ECrownMilitaryPlanning Operation;
        public string TaskKey;
        public enum EField { Operation,TaskKey }
        protected override void RegisterFields()
        {
            RegisterField(EField.Operation,Operation,(f,c)=>Operation=ReadEnum<ECrownMilitaryPlanning>(f,c));
            RegisterField(EField.TaskKey,TaskKey,(f,c)=>TaskKey=ReadString(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownAi)TaskContext;
            switch(Operation)
            {
                case ECrownMilitaryPlanning.Observe:
                    c.MilitaryObserved=c.MilitaryRefreshed=c.MilitarySquadsReady=c.MilitaryDefenseReady=c.MilitaryMembersReady=false;
                    c.MilitaryFrontsDispatched=c.MilitaryOrdersReady=c.MilitaryTacticsReady=false;c.SquadAssignments.Clear();
                    CrownAiStrategy.Observe(c);c.MilitaryObserved=true;break;
                case ECrownMilitaryPlanning.Refresh:
                    if(!c.MilitaryObserved || c.MilitaryRefreshed)return EOnceState.Failed;
                    if(string.IsNullOrEmpty(TaskKey))throw new InvalidOperationException("Task refresh graph key is required");
                    CrownAiStrategy.RefreshTasks(c,TaskKey);c.MilitaryRefreshed=true;break;
                case ECrownMilitaryPlanning.Squads:
                case ECrownMilitaryPlanning.FormSquads:
                    if(!c.MilitaryRefreshed || c.MilitarySquadsReady)return EOnceState.Failed;
                    CrownAiSquads.Update(c,TaskKey,Operation==ECrownMilitaryPlanning.Squads);c.MilitarySquadsReady=true;
                    c.MilitaryOrdersReady=Operation==ECrownMilitaryPlanning.Squads;break;
                case ECrownMilitaryPlanning.SquadOrders:
                    if(!c.MilitarySquadsReady || !c.MilitaryFrontsDispatched || c.MilitaryOrdersReady)return EOnceState.Failed;
                    CrownAiSquads.AssignOrders(c);c.MilitaryOrdersReady=true;break;
                case ECrownMilitaryPlanning.Members:
                    if(!c.MilitaryDefenseReady || c.MilitaryMembersReady)return EOnceState.Failed;
                    if(string.IsNullOrEmpty(TaskKey))throw new InvalidOperationException("Member military task key is required");
                    CrownAiStrategy.AssignMembers(c,TaskKey);c.MilitaryMembersReady=true;break;
                case ECrownMilitaryPlanning.AssemblyObjectives:
                    if(!c.MilitaryOrdersReady)return EOnceState.Failed;
                    var prior=c.StrategySquad;
                    try{foreach(var q in c.State.Armies[c.State.CurrentPlayer].Ai.Squads){c.StrategySquad=q;if(TaskApi.RunImmediate(TaskKey,c)!=ETaskRunState.Succeeded)return EOnceState.Failed;}}
                    finally{c.StrategySquad=prior;}
                    CrownAiMobilization.AllocateBudget(c);break;
                case ECrownMilitaryPlanning.SquadTactics:
                    if(!c.MilitaryOrdersReady || c.MilitaryTacticsReady)return EOnceState.Failed;
                    CrownAiSystem.PlanSquadTactics(c);c.MilitaryTacticsReady=true;break;
                default:throw new InvalidOperationException("Military planning operation must be configured");
            }
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){Operation=default;TaskKey=null;}
    }

    [TaskComment("Choose headquarters sentries with explicit count, category and continuity preferences.")]
    public sealed class TaskOnceCrownGarrison : TaskOnceBase
    {
        public int Count,FrontlinePenalty;
        public bool KeepExisting,AllowSupport,AllowFlying,AllowFieldSquads;
        public enum EField { Count,FrontlinePenalty,KeepExisting,AllowSupport,AllowFlying,AllowFieldSquads }
        protected override void RegisterFields()
        {
            RegisterField(EField.Count,Count,(f,c)=>Count=ReadInt(f,c));
            RegisterField(EField.FrontlinePenalty,FrontlinePenalty,(f,c)=>FrontlinePenalty=ReadInt(f,c));
            RegisterField(EField.KeepExisting,KeepExisting,(f,c)=>KeepExisting=ReadBool(f,c));
            RegisterField(EField.AllowSupport,AllowSupport,(f,c)=>AllowSupport=ReadBool(f,c));
            RegisterField(EField.AllowFlying,AllowFlying,(f,c)=>AllowFlying=ReadBool(f,c));
            RegisterField(EField.AllowFieldSquads,AllowFieldSquads,(f,c)=>AllowFieldSquads=ReadBool(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownAi)TaskContext;if(!c.MilitaryObserved)return EOnceState.Failed;
            if(Count<0 || FrontlinePenalty<0)throw new ArgumentOutOfRangeException("Garrison parameters must be nonnegative");
            CrownAiStrategy.Garrison(c,Count,FrontlinePenalty,KeepExisting,AllowSupport,AllowFlying,AllowFieldSquads);return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){Count=FrontlinePenalty=0;KeepExisting=AllowSupport=AllowFlying=AllowFieldSquads=false;}
    }

    [TaskComment("Choose a common military objective from an explicit source; failure allows the next selector branch.")]
    public sealed class TaskOnceCrownMilitaryObjective : TaskOnceBase
    {
        public ECrownMilitaryObjective Source;
        public int FrontIndex;
        public enum EField { Source,FrontIndex }
        protected override void RegisterFields()
        {
            RegisterField(EField.Source,Source,(f,c)=>Source=ReadEnum<ECrownMilitaryObjective>(f,c));
            RegisterField(EField.FrontIndex,FrontIndex,(f,c)=>FrontIndex=ReadInt(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownAi)TaskContext;if(!c.MilitaryObserved)return EOnceState.Failed;
            if(FrontIndex<0 || !Enum.IsDefined(typeof(ECrownMilitaryObjective),Source))throw new ArgumentOutOfRangeException("Invalid military objective source");
            return CrownAiStrategy.Objective(c,Source,FrontIndex)?EOnceState.Succeeded:EOnceState.Failed;
        }
        protected override void OnTaskCollect(){Source=default;FrontIndex=0;}
    }
}
