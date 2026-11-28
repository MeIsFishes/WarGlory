using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public enum CrownAiBranch { Deploy, Command, Tactical, Construction, Movement, EndTurn }

    public sealed class TaskContextCrownAi : TaskContextBase
    {
        internal CrownBattleState State;
        internal CrownBattleComponent Scheduling;
        internal CrownOperationProposal OperationProposal;
        internal string ScoreStage,ScoreCandidate,ScoreTask;
        internal double ScoreLast;
        internal int ScoreEvaluation;
        public void Initialize(CrownBattleState state)
        {
            if(State!=null)throw new InvalidOperationException("AI context is already initialized");
            if(state==null)throw new ArgumentNullException(nameof(state));
            var role=CrownSetupRules.Role(state.Armies[state.CurrentPlayer].Info.RoleId);
            if(role==null && state.PointScenario==null)throw new ArgumentException("AI context requires a configured role or point scenario");
            State=state;
            if(role!=null)ApplyBlackBoardInjection(role.Blackboard);
            if(state.PointScenario!=null || !string.IsNullOrEmpty(role?.FrontPolicyId))
                ApplyBlackBoardInjection(CrownFrontOperations.Policy(state,state.CurrentPlayer).Blackboard);
            SetBlackBoardDoubleValue("Front.Fact.InfantryPlainG",CrownBoardRules.Cost(CrownTerrain.Plain,CrownMovement.Foot));
        }
        internal readonly List<CrownAiUnitInfo> Enemies=new();
        internal readonly List<CrownUnitState> Friendly=new();
        internal readonly List<CrownUnitState> TeamSupport=new();
        internal readonly List<CrownBuildingDefinition> WaitingDeployments=new();
        internal readonly Dictionary<int,Dictionary<CrownCell,int>> ConstructionApproaches=new();
        internal readonly Dictionary<(string building,int turns),(bool supported,int arrival)> ConstructionSafety=new();
        internal CrownAction Candidate,Result;
        internal bool CandidatesReady,HasResult;
        internal CrownAiBranch SelectedBranch;
        internal CrownAiRoleData ProductionRole;
        internal CrownBuildingState ProductionBuilding;
        internal readonly Dictionary<string,int> ProductionCounts=new();
        internal int ProductionTotal,ProductionCapturers,ProductionFrontline,LivingUnits,LivingFrontline,LivingRanged;
        internal bool EmergencyProduction,HasProductionResult;
        internal ECrownResourcePhase ResourcePhase;
        internal bool SavingResources;
        internal CrownAiDevelopmentPlan Development;
        internal ECrownRecruitGroup RecruitGroup;
        internal string RecruitCandidateTask,RecruitCandidateId;
        internal double RecruitScore;
        internal CrownAction ProductionResult;
        internal List<CrownAiRecruitEvaluation> ProductionTrace;
        internal CrownUnitState StrategyUnit;
        internal CrownBuildingDefinition StrategyHome,StrategyTarget,StrategyEmergency;
        internal CrownAiRoleData StrategyRole;
        internal readonly HashSet<int> GuardUnitIds=new();
        internal readonly HashSet<int> EmergencyUnitIds=new();
        internal readonly HashSet<int> AssemblyProtectedUnits=new();
        internal readonly Dictionary<string,int> ThreatenedBuildings=new();
        internal bool ThreatsReady,ThreatObserved,ThreatInvaded;
        internal CrownBuildingDefinition ThreatBuilding;
        internal int ThreatArrival=int.MaxValue;
        internal long ThreatHostilePower,ThreatFriendlyPower;
        internal readonly Dictionary<int,CrownCell> DefensePositions=new();
        internal readonly Dictionary<int,CrownCell> StrategyDestinations=new();
        internal bool StrategyAssigned;
        internal bool MilitaryObserved,MilitaryRefreshed,MilitarySquadsReady,MilitaryDefenseReady,MilitaryMembersReady;
        internal bool MilitaryFrontsDispatched,MilitaryOrdersReady,MilitaryTacticsReady;
        internal readonly Dictionary<CrownSquadState,CrownAiFront> SquadAssignments=new();
        internal bool TaskProgressObserved;
        internal int TaskDistance=int.MaxValue;
        internal CrownAiStrategyIntent StrategyIntent,PartnerIntent;
        internal CrownAiTargetCandidate TargetCandidate;
        internal readonly List<CrownCell> StrategyRoute=new();
        internal readonly List<CrownAiFront> FrontCandidates=new();
        internal CrownSquadState StrategySquad;
        internal CrownAiFront SquadFront;
        internal readonly List<double> SquadFrontScores=new();
        internal int ScreenSquads,SquadTargetId;
        internal CrownCell SquadTargetPoint;
        public enum EField { SquadCommandTask,MilitaryStrategyTask,SquadSelectionTask,SquadStrategyTask,MaxWaitTurns,StalledTurns,FrontPolicyId }
        public override Type GetFieldEnumType()=>typeof(EField);
        protected override void RegisterFields()
        {
            var role=State==null?null:CrownSetupRules.Role(State.Armies[State.CurrentPlayer].Info.RoleId);
            var squad=State==null || StrategyUnit==null?StrategySquad:CrownAiSquads.Find(State,StrategyUnit);
            RegisterString(EField.FrontPolicyId,role?.FrontPolicyId);
            RegisterString(EField.SquadCommandTask,squad?.CommandTask);
            RegisterString(EField.MilitaryStrategyTask,role?.StrategyTask);
            RegisterString(EField.SquadSelectionTask,role?.SquadTask);
            RegisterString(EField.SquadStrategyTask,squad?.BehaviorTask);
            RegisterInt(EField.MaxWaitTurns,role?.MaxWaitTurns??0);
            RegisterInt(EField.StalledTurns,role?.StalledTurns??0);
        }
        protected override void OnContextCollect()
        {
            OperationProposal=null;State=null;Scheduling=null;Enemies.Clear();Friendly.Clear();TeamSupport.Clear();WaitingDeployments.Clear();TargetCandidate=default;
            ScoreStage=ScoreCandidate=ScoreTask=null;ScoreLast=0;ScoreEvaluation=0;
            ConstructionApproaches.Clear();ConstructionSafety.Clear();
            Candidate=default;Result=default;CandidatesReady=false;HasResult=false;SelectedBranch=default;
            ProductionRole=null;ProductionBuilding=null;ProductionCounts.Clear();
            ProductionTotal=ProductionCapturers=ProductionFrontline=LivingUnits=LivingFrontline=LivingRanged=0;
            EmergencyProduction=HasProductionResult=false;ProductionResult=default;
            ResourcePhase=default;SavingResources=false;
            Development=default;
            RecruitGroup=default;RecruitScore=0;RecruitCandidateTask=RecruitCandidateId=null;
            ProductionTrace=null;
            StrategyUnit=null;StrategyHome=StrategyTarget=StrategyEmergency=null;StrategyRole=null;GuardUnitIds.Clear();DefensePositions.Clear();StrategyAssigned=false;
            StrategyIntent=default;PartnerIntent=default;StrategyDestinations.Clear();StrategyRoute.Clear();
            EmergencyUnitIds.Clear();AssemblyProtectedUnits.Clear();ThreatenedBuildings.Clear();ThreatsReady=false;ThreatBuilding=null;CrownAiThreatPlanning.ClearFacts(this);
            MilitaryObserved=MilitaryRefreshed=MilitarySquadsReady=MilitaryDefenseReady=MilitaryMembersReady=false;
            MilitaryFrontsDispatched=MilitaryOrdersReady=MilitaryTacticsReady=false;SquadAssignments.Clear();
            TaskProgressObserved=false;TaskDistance=int.MaxValue;
            CrownAiFrontPlanning.Clear(this);
            StrategySquad=null;SquadFront=null;SquadFrontScores.Clear();ScreenSquads=SquadTargetId=0;SquadTargetPoint=default;
        }
    }

    [TaskComment("战棋 AI：尝试一个通用属性决策分支，无可用动作时失败并继续选择器")]
    public sealed class TaskOnceCrownAiBranch : TaskOnceBase
    {
        public CrownAiBranch Branch;
        public enum EField { Branch }
        protected override void RegisterFields()
            =>RegisterField(EField.Branch,Branch,(field,context)=>Branch=ReadEnum<CrownAiBranch>(field,context));
        protected override EOnceState OnExecute()
            =>CrownAiPlanner.TryBranch((TaskContextCrownAi)TaskContext,Branch)?EOnceState.Succeeded:EOnceState.Failed;
        protected override void OnTaskCollect()=>Branch=default;
    }
}
