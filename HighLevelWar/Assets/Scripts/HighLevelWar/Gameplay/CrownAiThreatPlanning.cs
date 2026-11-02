using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public enum ECrownThreatAnalysis { Invalid,Scan,Observe,Mark,SelectHome }
    public enum ECrownThreatCondition { Invaded,ArrivalWithin,HostilePowerAtLeast,HostileToFriendlyRatioAbove }

    internal static class CrownAiThreatPlanning
    {
        internal static void ClearFacts(TaskContextCrownAi c)
        {c.ThreatObserved=c.ThreatInvaded=false;c.ThreatArrival=int.MaxValue;c.ThreatHostilePower=c.ThreatFriendlyPower=0;}

        internal static void Scan(TaskContextCrownAi c,string taskKey)
        {
            if(string.IsNullOrWhiteSpace(taskKey) || c.ThreatBuilding!=null)throw new InvalidOperationException("Threat scan requires a graph and cannot be nested");
            c.ThreatsReady=false;c.ThreatenedBuildings.Clear();c.EmergencyUnitIds.Clear();
            c.ConstructionSafety.Clear();c.ConstructionApproaches.Clear();
            bool complete=false;
            try
            {
                foreach(var b in CrownBoardRules.Map(c.State).Buildings)
                {
                    if(CrownBoardRules.Building(c.State,b.Id).Owner!=c.State.CurrentPlayer)continue;
                    c.ThreatBuilding=b;ClearFacts(c);
                    if(TaskApi.RunImmediate(taskKey,c)!=ETaskRunState.Succeeded)throw new InvalidOperationException("Building threat tree failed: "+taskKey);
                }
                complete=c.ThreatsReady=true;
            }
            finally{c.ThreatBuilding=null;ClearFacts(c);if(!complete)c.ThreatenedBuildings.Clear();}
        }

        internal static void Observe(TaskContextCrownAi c,int turns,int enemyBonus,int friendlyBonus)
        {
            var b=c.ThreatBuilding;if(b==null)throw new InvalidOperationException("Building threat observation requires a building scope");
            ClearFacts(c);
            // Reuse terrain arrival calculation; the defensive-support policy is not used here.
            c.ThreatArrival=CrownAiPlanner.CompletionSupported(c,b,turns).arrival;
            foreach(var e in c.Enemies)
            {
                if(e.Footprint.Intersects(b))c.ThreatInvaded=true;
                if(e.Footprint.DistanceTo(b.Anchor)<=(long)e.Move+enemyBonus)c.ThreatHostilePower+=(long)e.Hp+e.Shield;
            }
            foreach(var u in c.Friendly)
                if(u.Hp>0 && u.Cell.Distance(b.Anchor)<=(long)CrownBoardRules.UnitData(u).Move+friendlyBonus)c.ThreatFriendlyPower+=(long)u.Hp+u.Shield;
            c.ThreatObserved=true;
        }

        internal static void SelectHome(TaskContextCrownAi c)
        {
            if(!c.ThreatsReady || !c.MilitaryObserved)throw new InvalidOperationException("Select emergency headquarters after threat scan and military observation");
            c.StrategyEmergency=null;int priority=-1;
            foreach(var b in CrownBoardRules.Map(c.State).Buildings)
                if(b.Headquarters && CrownBoardRules.Building(c.State,b.Id).Owner==c.State.CurrentPlayer && c.ThreatenedBuildings.TryGetValue(b.Id,out int value) &&
                   (value>priority || value==priority && string.CompareOrdinal(b.Id,c.StrategyEmergency?.Id)<0))
                {c.StrategyEmergency=b;priority=value;}
        }

        internal static void Responders(TaskContextCrownAi c,string candidateKey,int minimum,int reserve,int perThreat,int bonus)
        {
            if(!c.ThreatsReady || !c.MilitaryObserved || string.IsNullOrWhiteSpace(candidateKey))throw new InvalidOperationException("Emergency roster requires observations and a candidate graph");
            c.EmergencyUnitIds.Clear();var home=c.StrategyEmergency;if(home==null)return;
            var candidates=SimplePool<List<(CrownUnitState unit,int cost,int move)>>.Alloc();candidates.Clear();
            var goals=SimplePool<List<CrownCell>>.Alloc();goals.Clear();goals.Add(home.Anchor);goals.AddRange(home.Members);
            var previous=c.StrategyUnit;
            try
            {
                int living=0,threats=0;
                foreach(var enemy in c.Enemies)if(enemy.Footprint.DistanceTo(home.Anchor)<=(long)enemy.Move+bonus)threats++;
                foreach(var u in c.Friendly)
                {
                    if(u.Hp<=0)continue;living++;c.StrategyUnit=u;
                    var result=TaskApi.RunImmediate(candidateKey,c);
                    if(result==ETaskRunState.Failed)continue;
                    if(result!=ETaskRunState.Succeeded)throw new InvalidOperationException("Emergency candidate tree must complete synchronously");
                    var d=CrownBoardRules.UnitData(u);var costs=CrownAiPlanner.Distances(c.State,goals);
                    int cost=costs[u.Cell.Y*c.State.ActiveMap.Width+u.Cell.X];
                    if(cost==int.MaxValue || d.Move<=0 && cost>0)continue;
                    candidates.Add((u,cost,Math.Max(1,d.Move)));
                }
                long desired=Math.Max(minimum,(long)threats*perThreat);
                int count=(int)Math.Min(candidates.Count,Math.Min(desired,Math.Max(1,(long)living-reserve)));
                candidates.Sort((a,b)=>{int cmp=((long)a.cost*b.move).CompareTo((long)b.cost*a.move);return cmp!=0?cmp:a.unit.Id.CompareTo(b.unit.Id);});
                for(int i=0;i<count;i++)c.EmergencyUnitIds.Add(candidates[i].unit.Id);
            }
            finally{c.StrategyUnit=previous;candidates.Clear();candidates.CollectToPool();goals.Clear();goals.CollectToPool();}
        }

        internal static bool Threatened(TaskContextCrownAi c,string id)
        {
            if(!c.ThreatsReady)throw new InvalidOperationException("Run the configured threat scan before reading building threats");
            return c.ThreatenedBuildings.ContainsKey(id);
        }
    }

    [TaskComment("Perform one explicit building threat analysis phase; graph conditions choose which facts warrant a threat mark.")]
    public sealed class TaskOnceCrownThreatAnalysis : TaskOnceBase
    {
        public ECrownThreatAnalysis Operation;
        public string TaskKey;
        public int Turns,EnemyReachBonus,FriendlyReachBonus,Priority;
        public enum EField { Operation,TaskKey,Turns,EnemyReachBonus,FriendlyReachBonus,Priority }
        protected override void RegisterFields()
        {
            RegisterField(EField.Operation,Operation,(f,c)=>Operation=ReadEnum<ECrownThreatAnalysis>(f,c));
            RegisterField(EField.TaskKey,TaskKey,(f,c)=>TaskKey=ReadString(f,c));
            RegisterField(EField.Turns,Turns,(f,c)=>Turns=ReadInt(f,c));
            RegisterField(EField.EnemyReachBonus,EnemyReachBonus,(f,c)=>EnemyReachBonus=ReadInt(f,c));
            RegisterField(EField.FriendlyReachBonus,FriendlyReachBonus,(f,c)=>FriendlyReachBonus=ReadInt(f,c));
            RegisterField(EField.Priority,Priority,(f,c)=>Priority=ReadInt(f,c));
        }
        protected override EOnceState OnExecute()
        {
            if(Turns<0 || EnemyReachBonus<0 || FriendlyReachBonus<0 || Priority<0)throw new ArgumentOutOfRangeException("Threat parameters must be nonnegative");
            var c=(TaskContextCrownAi)TaskContext;
            switch(Operation)
            {
                case ECrownThreatAnalysis.Scan:CrownAiThreatPlanning.Scan(c,TaskKey);break;
                case ECrownThreatAnalysis.Observe:CrownAiThreatPlanning.Observe(c,Turns,EnemyReachBonus,FriendlyReachBonus);break;
                case ECrownThreatAnalysis.Mark:
                    if(c.ThreatBuilding==null || !c.ThreatObserved)throw new InvalidOperationException("Observe a building before marking its threat");
                    if(!c.ThreatenedBuildings.TryGetValue(c.ThreatBuilding.Id,out int old) || Priority>old)c.ThreatenedBuildings[c.ThreatBuilding.Id]=Priority;
                    break;
                case ECrownThreatAnalysis.SelectHome:CrownAiThreatPlanning.SelectHome(c);break;
                default:throw new InvalidOperationException("Threat analysis operation must be configured");
            }
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){Operation=default;TaskKey=null;Turns=EnemyReachBonus=FriendlyReachBonus=Priority=0;}
    }

    [TaskComment("Read facts for the currently observed building; never scans or changes a threat mark.")]
    public sealed class TaskConditionCrownThreat : TaskConditionBase
    {
        public ECrownThreatCondition Condition;
        public int Threshold,RatioPercent;
        public bool Invert;
        public enum EField { Condition,Threshold,RatioPercent,Invert }
        protected override void RegisterFields()
        {
            RegisterField(EField.Condition,Condition,(f,c)=>Condition=ReadEnum<ECrownThreatCondition>(f,c));
            RegisterField(EField.Threshold,Threshold,(f,c)=>Threshold=ReadInt(f,c));
            RegisterField(EField.RatioPercent,RatioPercent,(f,c)=>RatioPercent=ReadInt(f,c));
            RegisterField(EField.Invert,Invert,(f,c)=>Invert=ReadBool(f,c));
        }
        protected override EConditionState OnConditionUpdate(float deltaTime)
        {
            var c=(TaskContextCrownAi)TaskContext;
            if(c.ThreatBuilding==null || !c.ThreatObserved || Threshold<0 || RatioPercent<0)throw new InvalidOperationException("Threat condition requires observed facts and valid thresholds");
            bool ok=Condition switch
            {
                ECrownThreatCondition.Invaded=>c.ThreatInvaded,
                ECrownThreatCondition.ArrivalWithin=>c.ThreatArrival<int.MaxValue && c.ThreatArrival<=Threshold,
                ECrownThreatCondition.HostilePowerAtLeast=>c.ThreatHostilePower>=Threshold,
                ECrownThreatCondition.HostileToFriendlyRatioAbove=>(decimal)c.ThreatHostilePower*100>(decimal)c.ThreatFriendlyPower*RatioPercent,
                _=>throw new InvalidOperationException("Unknown threat condition")
            };
            return ok!=Invert?EConditionState.Succeeded:EConditionState.Failed;
        }
        protected override void OnConditionCollect(){Condition=default;Threshold=RatioPercent=0;Invert=false;}
    }

    [TaskComment("Select eligible reachable emergency responders using an explicit candidate tree and configured headcount limits.")]
    public sealed class TaskOnceCrownEmergencyResponders : TaskOnceBase
    {
        public string CandidateTaskKey;
        public int MinimumCount,ReserveCount,UnitsPerThreat,ThreatReachBonus;
        public enum EField { CandidateTaskKey,MinimumCount,ReserveCount,UnitsPerThreat,ThreatReachBonus }
        protected override void RegisterFields()
        {
            RegisterField(EField.CandidateTaskKey,CandidateTaskKey,(f,c)=>CandidateTaskKey=ReadString(f,c));
            RegisterField(EField.MinimumCount,MinimumCount,(f,c)=>MinimumCount=ReadInt(f,c));
            RegisterField(EField.ReserveCount,ReserveCount,(f,c)=>ReserveCount=ReadInt(f,c));
            RegisterField(EField.UnitsPerThreat,UnitsPerThreat,(f,c)=>UnitsPerThreat=ReadInt(f,c));
            RegisterField(EField.ThreatReachBonus,ThreatReachBonus,(f,c)=>ThreatReachBonus=ReadInt(f,c));
        }
        protected override EOnceState OnExecute()
        {
            if(MinimumCount<0 || ReserveCount<0 || UnitsPerThreat<0 || ThreatReachBonus<0)throw new ArgumentOutOfRangeException("Response counts and range must be nonnegative");
            CrownAiThreatPlanning.Responders((TaskContextCrownAi)TaskContext,CandidateTaskKey,MinimumCount,ReserveCount,UnitsPerThreat,ThreatReachBonus);
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){CandidateTaskKey=null;MinimumCount=ReserveCount=UnitsPerThreat=ThreatReachBonus=0;}
    }
}
