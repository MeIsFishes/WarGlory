using System;
using System.Collections.Generic;
using BbxCommon;
namespace HighLevelWar
{
    [Serializable]
    public sealed class CrownAiRecruitEvaluation
    {
        public string Building,UnitId;
        public long ExistingSupply,RequiredSupply;
        public int RemainingFood,RemainingGold;
        public bool SupplyAllowed,ReserveAllowed,Scored,HealerOverride;
        public bool SafetyChecked,CompletionSupported;
        public int CompletionTurns,ThreatArrivalTurns;
        public float Combat,Defense,BaseScore,CaptureBonus,Total;
    }
    /// <summary>Chooses ordinary commands using battlefield units and settlement ownership. Never samples combat RNG.</summary>
    public static class CrownAiPlanner
    {
        public const string DecisionTaskKey="AiFiveLayerDecision";
        private static readonly Unity.Profiling.ProfilerMarker decisionMarker=new("HighLevelWar.AI.Decision");
        private static readonly Unity.Profiling.ProfilerMarker distancesMarker=new("HighLevelWar.AI.Distances");
        public static CrownAction Next(CrownBattleState s)=>Next(s,null,out _);
        public static CrownAction Next(CrownBattleComponent battle)=>Next(battle.State,null,out _,battle);
        public static CrownAction Next(CrownBattleState s,Func<int,string> enemyLabelReader,out CrownAiBranch selectedBranch)
            =>Next(s,enemyLabelReader,out selectedBranch,null);
        private static CrownAction Next(CrownBattleState s,Func<int,string> enemyLabelReader,out CrownAiBranch selectedBranch,CrownBattleComponent scheduling)
        {
            using var profile=decisionMarker.Auto();
            if(s==null)throw new ArgumentNullException(nameof(s));
            if(scheduling!=null)
            {
                int ownTurn=s.Armies[s.CurrentPlayer].Info.OwnTurn;
                if(scheduling.AiDeferredPlayer!=s.CurrentPlayer || scheduling.AiDeferredTurn!=ownTurn || !CrownActionScheduling.HasPendingActions(scheduling))
                    scheduling.AiDeferredUnits.Clear();
                scheduling.AiDeferredPlayer=s.CurrentPlayer;scheduling.AiDeferredTurn=ownTurn;
            }
            CrownNavigationCache.For(s,true);
            var context=TaskApi.CreateContext<TaskContextCrownAi>();
            try
            {
                context.Initialize(s);
                context.Scheduling=scheduling;
                CrownAiObservation.ReadEnemies(s,context.Enemies,enemyLabelReader);
                ReadFriendly(s,context);
                var role=CrownSetupRules.Role(s.Armies[s.CurrentPlayer].Info.RoleId);
                if(role==null || string.IsNullOrWhiteSpace(role.GrandStrategyTask))throw new InvalidOperationException("AI role has no grand strategy tree");
                var status=TaskApi.RunImmediate(role.GrandStrategyTask,context);
                if(status!=ETaskRunState.Succeeded || !context.HasResult)
                    throw new InvalidOperationException("AI decision tree produced no action");
                selectedBranch=context.SelectedBranch;return context.Result;
            }
            finally {context.CollectToPool();}
        }
        internal static CrownAction NextPointAction(CrownBattleState state)
        {
            var context=TaskApi.CreateContext<TaskContextCrownAi>();
            try
            {
                context.Initialize(state);
                CrownAiObservation.ReadEnemies(state,context.Enemies);
                ReadFriendly(state,context);
                if(state.PointScenario?.IsExpansion==true && ShouldStartFullMoon(state.Armies[state.CurrentPlayer]))
                    return new CrownAction{Kind=CrownActionKind.FactionAbility,SkillId="full-moon",
                        Player=state.CurrentPlayer,Revision=state.Revision,Unit=-1,Target=-1};
                EnsureCandidates(context);
                return context.Candidate;
            }
            finally {context.CollectToPool();}
        }
        private static bool ShouldStartFullMoon(CrownArmyState army)
        {
            return army.Info.Faction==CrownFaction.Werewolf && army.Info.OwnTurn>=3 &&
                CrownFactionAbilityRules.Problem(army,"full-moon")==null;
        }

        private static void ReadFriendly(CrownBattleState s,TaskContextCrownAi context)
        {
            foreach(var unit in s.Units)
            {
                if(unit.Owner==s.CurrentPlayer)context.Friendly.Add(unit);
                if(unit.Hp>0 && CrownTeamRules.SameTeam(s,unit.Owner,s.CurrentPlayer))context.TeamSupport.Add(unit);
            }
        }
        internal static bool TryBranch(TaskContextCrownAi context,CrownAiBranch branch)
        {
            CrownAction? action=null;var s=context.State;
            switch(branch)
            {
                case CrownAiBranch.Deploy: action=Deploy(context);break;
                case CrownAiBranch.Command:break;
                case CrownAiBranch.Tactical:
                    EnsureCandidates(context);
                    if(context.Candidate.Kind!=CrownActionKind.Wait && context.Candidate.Kind!=CrownActionKind.EndTurn)action=context.Candidate;
                    break;
                case CrownAiBranch.Construction: action=Construction(context);break;
                case CrownAiBranch.Movement:
                    EnsureCandidates(context);
                    if(context.Candidate.Kind==CrownActionKind.Wait)action=context.Candidate;
                    break;
                case CrownAiBranch.EndTurn: action=New(s,CrownActionKind.EndTurn);break;
            }
            if(!action.HasValue)return false;
            context.Result=action.Value;context.HasResult=true;context.SelectedBranch=branch;return true;
        }
        private static CrownAction New(CrownBattleState s,CrownActionKind kind)
            =>new CrownAction{Kind=kind,Player=s.CurrentPlayer,Revision=s.Revision};
        private static CrownAction? Deploy(TaskContextCrownAi context)
        {
            var s=context.State;int p=s.CurrentPlayer;var map=CrownBoardRules.Map(s);var enemies=context.Enemies;
            var waitingDeployments=context.WaitingDeployments;waitingDeployments.Clear();
            CrownAction New(CrownActionKind kind)=>CrownAiPlanner.New(s,kind);
            foreach(var b in s.Buildings)
            {
                if(b.Owner!=p || b.Order!=CrownOrderKind.Recruit || b.Remaining!=0)continue;
                var def=map.Buildings.Find(x=>x.Id==b.Id);
                if(enemies.Exists(u=>u.Footprint.Intersects(def)))continue;
                if(CrownEconomyRules.DeploymentCell(s,b,out var cell))
                {
                    var action=New(CrownActionKind.Deploy);action.Building=b.Id;action.Destination=cell;return action;
                }
                // A finished order still needs an observer and an unoccupied exit. Approach
                // from outside the footprint instead of parking on its last spawn cell.
                waitingDeployments.Add(def);
            }
            return null;
        }
        private static void EnsureCandidates(TaskContextCrownAi context,Action<CrownAction,float> trace=null)
            =>CrownAiSystem.BuildUnitActions(context,trace);

#if UNITY_EDITOR
        [Serializable] public sealed class TacticalEvaluation
        {
            public string Action;
            public float Score;
        }
        // Trace the final target/position choice per unit before actor priority selection.
        public static void ExplainTactics(CrownBattleState state,List<TacticalEvaluation> records)
        {
            records.Clear();var context=TaskApi.CreateContext<TaskContextCrownAi>();
            try
            {
                context.Initialize(state);CrownAiObservation.ReadEnemies(state,context.Enemies);
                ReadFriendly(state,context);
                Deploy(context);
                EnsureCandidates(context,(action,score)=>records.Add(new TacticalEvaluation{Action=UnityEngine.JsonUtility.ToJson(action),Score=score}));
            }
            finally{context.CollectToPool();}
        }

#endif
        private static CrownAction? Construction(TaskContextCrownAi context,List<CrownAiRecruitEvaluation> records=null)
        { context.ProductionTrace=records;return CrownAiRecruitment.Choose(context); }
        internal static (bool supported,int arrival) CompletionSupported(TaskContextCrownAi context,CrownBuildingDefinition building,int turns)
        {
            var key=(building.Id,turns);
            if(context.ConstructionSafety.TryGetValue(key,out var cached))return cached;
            var s=context.State;
            const int horizon=3;
            int earliest=int.MaxValue;
            var arriving=SimplePool<List<(CrownAiUnitInfo enemy,int turn)>>.Alloc();
            try
            {
                foreach(var enemy in context.Enemies)
                {
                    if(!context.ConstructionApproaches.TryGetValue(enemy.Id,out var costs))
                    {costs=CrownAiObservation.ReadConstructionApproach(s,enemy.Id,horizon);context.ConstructionApproaches.Add(enemy.Id,costs);}
                    if(costs==null)continue;
                    int minimum=int.MaxValue;
                    foreach(var cell in costs)
                        if(cell.Value<minimum && new CrownUnitFootprint(cell.Key,enemy.Footprint.Width,enemy.Footprint.Height).Intersects(building))minimum=cell.Value;
                    if(minimum==int.MaxValue)continue;
                    int arrival=Math.Max(1,(minimum+enemy.Move-1)/enemy.Move);earliest=Math.Min(earliest,arrival);
                    if(arrival<=turns)arriving.Add((enemy,arrival));
                }
                bool supported=arriving.Count==0;
                // A conservative hold estimate: use only garrisons already at the building,
                // current HP/shields and generic damage. Do not assume future repairs,
                // reinforcements, hidden enemies or a favorable random scatter landing.
                foreach(var defender in context.Friendly)
                {
                    if(supported)break;
                    var d=CrownBoardRules.UnitData(defender);
                    if(defender.Hp<=0 || d.Strikes<=0 || d.MinRange>1 || d.Indirect || !CrownBoardRules.Footprint(defender).Intersects(building))continue;
                    double incoming=0,clearance=0;
                    foreach(var threat in arriving)
                    {
                        var enemy=threat.enemy;int exchanges=turns-threat.turn+1;
                        incoming+=CrownAiObservation.ExpectedEngagementDamage(enemy,d,CrownCombatRules.Armor(s,defender),exchanges,threat.turn,defender.Hp);
                        double output=(double)CrownAiObservation.ExpectedGroupDamage(d,enemy);
                        if(output<=0){clearance=int.MaxValue;break;}
                        clearance+=Math.Ceiling(((double)enemy.Hp+enemy.Shield)/output);
                    }
                    supported=(double)defender.Hp+defender.Shield>incoming && clearance<=1;
                }
                var result=(supported,earliest);context.ConstructionSafety.Add(key,result);return result;
            }
            finally {arriving.CollectToPool();}
        }

        internal static int[] InfantryGField(CrownBattleState s,CrownCell goal)
        {
            var goals=SimplePool<List<CrownCell>>.Alloc();goals.Clear();goals.Add(goal);
            try{return Distances(s,goals);}
            finally{goals.Clear();goals.CollectToPool();}
        }
        // Reverse fields include the goal's terrain cost. Correct the endpoint terms
        // when using an origin-centered field to score forward travel to a candidate.
        internal static int InfantryTravelG(CrownBattleState s,int[] originField,CrownCell origin,CrownCell destination)
        {
            var map=CrownBoardRules.Map(s);int g=originField[destination.Y*map.Width+destination.X];if(g==int.MaxValue)return g;
            var nav=CrownNavigationCache.For(s);
            return g+nav.TerrainCost(CrownMovement.Foot,destination)-nav.TerrainCost(CrownMovement.Foot,origin);
        }
        internal static int[] Distances(CrownBattleState s,List<CrownCell> goals,bool firingPositions=false,int minRange=0,int maxRange=0)
        {
            using var profile=distancesMarker.Auto();
            return CrownNavigationCache.For(s).FootDistances(goals,firingPositions,minRange,maxRange);
        }
    }
}
