using System;
using BbxCommon;

namespace HighLevelWar
{
    public enum ECrownTargetReference { Objective,Emergency,Self }
    public enum ECrownMilitaryTargetCondition { Frontline,Support,Guard,Retreating,ExistingPartner,HealthAtLeastFraction,DistanceWithin,DistanceAbove,ObjectiveDistanceWithin,EnemyWithin,HasSquad,MemberRole }
    public enum ECrownMilitaryTargetMetric { Distance,ObjectiveDistance,AssignedUnits,EnemiesNearby,ExistingPartner }

    internal struct CrownAiTargetCandidate
    {
        public CrownUnitState Unit;
        public CrownBuildingDefinition Building;
        public CrownCell Reference;
        public double Score;
        public bool Valid=>(Unit!=null)!=(Building!=null);
        public CrownCell Point=>Unit!=null?Unit.Cell:Building.Anchor;
    }

    internal static class CrownAiMilitaryTargets
    {
        internal static bool Reference(TaskContextCrownAi c,ECrownTargetReference source,out CrownCell point)
        {
            point=default;
            switch(source)
            {
                case ECrownTargetReference.Self:point=c.StrategyUnit.Cell;return true;
                case ECrownTargetReference.Objective:if(c.StrategyTarget==null)return false;point=c.StrategyTarget.Anchor;return true;
                case ECrownTargetReference.Emergency:if(c.StrategyEmergency==null)return false;point=c.StrategyEmergency.Anchor;return true;
                default:throw new ArgumentOutOfRangeException(nameof(source));
            }
        }
        internal static bool Evaluate(TaskContextCrownAi c,string task,CrownUnitState unit,CrownBuildingDefinition building,CrownCell reference,out double score)
        {
            if(string.IsNullOrWhiteSpace(task))throw new ArgumentException("Military target search requires CandidateTask");
            var previous=c.TargetCandidate;c.TargetCandidate=new CrownAiTargetCandidate{Unit=unit,Building=building,Reference=reference};
            try
            {
                if(!c.TargetCandidate.Valid)throw new ArgumentException("Military target candidate must identify exactly one object");
                bool accepted=TaskApi.RunImmediate(task,c)==ETaskRunState.Succeeded;score=c.TargetCandidate.Score;
                if(double.IsNaN(score) || double.IsInfinity(score))throw new InvalidOperationException("Military target score must be finite");
                return accepted;
            }
            finally{c.TargetCandidate=previous;}
        }
        internal static bool Condition(TaskContextCrownAi c,ECrownMilitaryTargetCondition condition,int threshold,ECrownSquadMemberRole roles)
        {
            var target=c.TargetCandidate;if(!target.Valid)throw new InvalidOperationException("Military target condition requires a candidate scope");
            if(condition==ECrownMilitaryTargetCondition.DistanceWithin || condition==ECrownMilitaryTargetCondition.DistanceAbove || condition==ECrownMilitaryTargetCondition.ObjectiveDistanceWithin || condition==ECrownMilitaryTargetCondition.EnemyWithin)
            {
                if(threshold<0)throw new ArgumentOutOfRangeException(nameof(threshold));
                switch(condition)
                {
                    case ECrownMilitaryTargetCondition.DistanceWithin:return c.StrategyUnit.Cell.Distance(target.Point)<=threshold;
                    case ECrownMilitaryTargetCondition.DistanceAbove:return c.StrategyUnit.Cell.Distance(target.Point)>threshold;
                    case ECrownMilitaryTargetCondition.ObjectiveDistanceWithin:return target.Point.Distance(target.Reference)<=threshold;
                    default:return c.Enemies.Exists(e=>e.Footprint.DistanceTo(target.Point)<=threshold);
                }
            }
            var u=target.Unit;if(u==null)throw new ArgumentException("Unit target condition cannot inspect a building");
            var d=CrownBoardRules.UnitData(u);
            switch(condition)
            {
                case ECrownMilitaryTargetCondition.Frontline:return CrownAiRecruitment.IsFrontline(d);
                case ECrownMilitaryTargetCondition.Support:return d.Healer || d.Indirect || d.MaxRange>1;
                case ECrownMilitaryTargetCondition.Guard:return c.GuardUnitIds.Contains(u.Id);
                case ECrownMilitaryTargetCondition.Retreating:return u.Strategy?.Kind==ECrownStrategicTask.Retreat;
                case ECrownMilitaryTargetCondition.ExistingPartner:return c.StrategyUnit.Strategy?.PartnerId==u.Id;
                case ECrownMilitaryTargetCondition.HealthAtLeastFraction:
                    if(threshold<=0)throw new ArgumentOutOfRangeException(nameof(threshold));return (long)u.Hp*threshold>=d.Hp;
                case ECrownMilitaryTargetCondition.HasSquad:return CrownAiSquads.Find(c.State,u)!=null;
                case ECrownMilitaryTargetCondition.MemberRole:CrownAiSquads.ValidateRoleMask(roles);return CrownAiSquads.Find(c.State,u)!=null && (u.SquadRole&roles)!=0;
                default:throw new ArgumentOutOfRangeException(nameof(condition));
            }
        }
        internal static double Metric(TaskContextCrownAi c,ECrownMilitaryTargetMetric metric,int radius)
        {
            var target=c.TargetCandidate;if(!target.Valid)throw new InvalidOperationException("Military target score requires a candidate scope");
            switch(metric)
            {
                case ECrownMilitaryTargetMetric.Distance:return c.StrategyUnit.Cell.Distance(target.Point);
                case ECrownMilitaryTargetMetric.ObjectiveDistance:return target.Point.Distance(target.Reference);
                case ECrownMilitaryTargetMetric.AssignedUnits:
                    if(target.Building==null)throw new ArgumentException("AssignedUnits requires a building candidate");
                    int assigned=0;foreach(var friend in c.Friendly)if(friend!=c.StrategyUnit && friend.Hp>0 && friend.Strategy?.TargetBuilding==target.Building.Id)assigned++;return assigned;
                case ECrownMilitaryTargetMetric.EnemiesNearby:
                    if(radius<0)throw new ArgumentOutOfRangeException(nameof(radius));
                    int count=0;foreach(var enemy in c.Enemies)if(enemy.Footprint.DistanceTo(target.Point)<=radius)count++;return count;
                case ECrownMilitaryTargetMetric.ExistingPartner:return Condition(c,ECrownMilitaryTargetCondition.ExistingPartner,0,default)?1:0;
                default:throw new ArgumentOutOfRangeException(nameof(metric));
            }
        }
    }

    [TaskComment("Read one fact about the current military target candidate; does not replace the requesting unit.")]
    public sealed class TaskConditionCrownMilitaryTarget : TaskConditionBase
    {
        public ECrownMilitaryTargetCondition Condition;
        public int Threshold;
        public bool Invert;
        public ECrownSquadMemberRole MemberRoles;
        public enum EField { Condition,Threshold,Invert,MemberRoles }
        protected override void RegisterFields()
        {
            RegisterField(EField.Condition,Condition,(f,c)=>Condition=ReadEnum<ECrownMilitaryTargetCondition>(f,c));
            RegisterField(EField.Threshold,Threshold,(f,c)=>Threshold=ReadInt(f,c));
            RegisterField(EField.Invert,Invert,(f,c)=>Invert=ReadBool(f,c));
            RegisterField(EField.MemberRoles,MemberRoles,(f,c)=>MemberRoles=ReadEnum<ECrownSquadMemberRole>(f,c));
        }
        protected override EConditionState OnConditionUpdate(float dt)=>(CrownAiMilitaryTargets.Condition((TaskContextCrownAi)TaskContext,Condition,Threshold,MemberRoles)!=Invert)?EConditionState.Succeeded:EConditionState.Failed;
        protected override void OnConditionCollect(){Condition=default;Threshold=0;Invert=false;MemberRoles=default;}
    }

    [TaskComment("Add one weighted observed metric to the current military target score.")]
    public sealed class TaskOnceCrownMilitaryTargetScore : TaskOnceBase
    {
        public ECrownMilitaryTargetMetric Metric;
        public double Weight;
        public int Radius;
        public enum EField { Metric,Weight,Radius }
        protected override void RegisterFields()
        {
            RegisterField(EField.Metric,Metric,(f,c)=>Metric=ReadEnum<ECrownMilitaryTargetMetric>(f,c));
            RegisterField(EField.Weight,Weight,(f,c)=>Weight=ReadDouble(f,c));
            RegisterField(EField.Radius,Radius,(f,c)=>Radius=ReadInt(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownAi)TaskContext;double next=c.TargetCandidate.Score+CrownAiMilitaryTargets.Metric(c,Metric,Radius)*Weight;
            if(double.IsNaN(Weight) || double.IsInfinity(Weight) || double.IsNaN(next) || double.IsInfinity(next))throw new ArgumentException("Military target score and weight must be finite");
            c.TargetCandidate.Score=next;return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){Metric=default;Weight=0;Radius=0;}
    }
}
