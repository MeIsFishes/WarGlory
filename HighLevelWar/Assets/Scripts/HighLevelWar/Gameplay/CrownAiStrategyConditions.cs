using System;
using BbxCommon;

namespace HighLevelWar
{
    public enum ECrownTaskMaintenance { Invalid,AdvanceWaypoints,FollowPartner,BeginWait,ReleasePartner,Rewrite,Invalidate,HoldArrival,ObserveTaskProgress }

    [TaskComment("Apply one explicitly selected maintenance operation to the existing unit task; never chooses a transition.")]
    public sealed class TaskOnceCrownTaskMaintenance : TaskOnceBase
    {
        public ECrownTaskMaintenance Operation;
        public ECrownStrategicTask Kind;
        public ECrownBattleStance Stance;
        public bool ChangeStance;
        public int Radius,Cooldown;
        public ECrownUnitTaskOutcome Outcome;
        public enum EField { Operation,Kind,Stance,ChangeStance,Radius,Cooldown,Outcome }
        protected override void RegisterFields()
        {
            RegisterField(EField.Operation,Operation,(f,c)=>Operation=ReadEnum<ECrownTaskMaintenance>(f,c));
            RegisterField(EField.Kind,Kind,(f,c)=>Kind=ReadEnum<ECrownStrategicTask>(f,c));
            RegisterField(EField.Stance,Stance,(f,c)=>Stance=ReadEnum<ECrownBattleStance>(f,c));
            RegisterField(EField.ChangeStance,ChangeStance,(f,c)=>ChangeStance=ReadBool(f,c));
            RegisterField(EField.Radius,Radius,(f,c)=>Radius=ReadInt(f,c));
            RegisterField(EField.Cooldown,Cooldown,(f,c)=>Cooldown=ReadInt(f,c));
            RegisterField(EField.Outcome,Outcome,(f,c)=>Outcome=ReadEnum<ECrownUnitTaskOutcome>(f,c));
        }
        protected override EOnceState OnExecute()
        {
            if(Cooldown<0 || !Enum.IsDefined(typeof(ECrownBattleStance),Stance) || !Enum.IsDefined(typeof(ECrownUnitTaskOutcome),Outcome))
                throw new InvalidOperationException("Invalid task maintenance parameters");
            CrownAiStrategy.MaintainTask((TaskContextCrownAi)TaskContext,Operation,Kind,Stance,ChangeStance,Radius,Cooldown,Outcome);
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){Operation=default;Kind=default;Stance=default;ChangeStance=false;Radius=Cooldown=0;Outcome=default;}
    }

    public static partial class CrownAiStrategy
    {
        internal static bool StrategyCondition(TaskContextCrownAi c, ECrownStrategyCondition condition, int threshold,ECrownStrategicTask kind=default,int movementMultiplier=0,bool allowHomeGuard=false,ECrownSquadMemberRole memberRoles=ECrownSquadMemberRole.Tank|ECrownSquadMemberRole.Assault)
        {
            var s=c.State; var u=c.StrategyUnit;
            if(u==null)return false;
            var t=u.Strategy;var d=CrownBoardRules.UnitData(u);int turn=s.Armies[u.Owner].Info.OwnTurn;
            switch(condition)
            {
                case ECrownStrategyCondition.TaskKind:return t.Kind==kind;
                case ECrownStrategyCondition.TaskPriorityAtLeast:return t.Priority>=threshold;
                case ECrownStrategyCondition.TaskOwnerValid:return t.Owner==u.Owner;
                case ECrownStrategyCondition.HasBuildingTarget:return !string.IsNullOrEmpty(t.TargetBuilding);
                case ECrownStrategyCondition.BuildingExists:return Definition(s,t.TargetBuilding)!=null;
                case ECrownStrategyCondition.BuildingFriendly:
                    var friendlyTarget=Definition(s,t.TargetBuilding);return friendlyTarget!=null && CrownTeamRules.SameTeam(s,KnownOwner(s,friendlyTarget,u.Owner),u.Owner);
                case ECrownStrategyCondition.BuildingOwned:
                    var ownTarget=Definition(s,t.TargetBuilding);return ownTarget!=null && KnownOwner(s,ownTarget,u.Owner)==u.Owner;
                case ECrownStrategyCondition.BuildingKnown:
                    var knownTarget=Definition(s,t.TargetBuilding);return knownTarget!=null && KnownOwner(s,knownTarget,u.Owner)!=-2;
                case ECrownStrategyCondition.HasPartner:return t.PartnerId>0;
                case ECrownStrategyCondition.PartnerAlive:return c.Friendly.Exists(x=>x.Id==t.PartnerId && x.Hp>0);
                case ECrownStrategyCondition.ReciprocalPartner:return c.Friendly.Exists(x=>x.Id==t.PartnerId && x.Hp>0 && x.Strategy!=null && x.Strategy.PartnerId==u.Id);
                case ECrownStrategyCondition.PartnerArrived:
                    var partner=c.Friendly.Find(x=>x.Id==t.PartnerId && x.Hp>0);return partner!=null && Arrived(s,partner,partner.Cell);
                case ECrownStrategyCondition.TaskArrived:return Arrived(s,u,u.Cell);
                case ECrownStrategyCondition.AssignedThisTurn:return t.AssignedTurn==turn;
                case ECrownStrategyCondition.CanCapture:return true;
                case ECrownStrategyCondition.WaitingExpired:
                    if(threshold<0)throw new ArgumentOutOfRangeException(nameof(threshold));
                    return t.WaitStartedTurn>=0 && turn-t.WaitStartedTurn>=threshold;
                case ECrownStrategyCondition.TaskReachable:
                    if(!c.TaskProgressObserved)throw new InvalidOperationException("Observe task progress before testing reachability");
                    return c.TaskDistance<int.MaxValue;
                case ECrownStrategyCondition.TaskStalled:
                    if(!c.TaskProgressObserved || threshold<0)throw new InvalidOperationException("Task stall check requires observed progress and a nonnegative threshold");
                    return c.TaskDistance>0 && turn-t.LastProgressTurn>=threshold;
                case ECrownStrategyCondition.EnemyWithinDistance:
                    if(threshold<0)throw new ArgumentOutOfRangeException(nameof(threshold));
                    return c.Enemies.Exists(e=>e.Footprint.DistanceTo(u.Cell)<=threshold);
                case ECrownStrategyCondition.FlankRouteValid:
                    var from=u.Cell;
                    for(int i=t.WaypointIndex;i<t.Waypoints.Count;i++)
                    {if(!KnownRoute(c,u,from,t.Waypoints[i]))return false;from=t.Waypoints[i];}
                    return true;
                case ECrownStrategyCondition.YieldedThisTurn:
                    return t.Kind==ECrownStrategicTask.Yield && t.Outcome==ECrownUnitTaskOutcome.Arrived && t.OutcomeTurn==turn;
                case ECrownStrategyCondition.ReplenishmentClosed:return CrownAiSquads.Find(s,u)?.ReplenishmentClosed==true;
                case ECrownStrategyCondition.HealthBelowFraction:return threshold>0 && (long)u.Hp*threshold<d.Hp;
                case ECrownStrategyCondition.CaptureInProgress:return u.CaptureProgress>0 && !string.IsNullOrEmpty(u.CaptureBuilding);
                case ECrownStrategyCondition.CaptureTargetHostile:
                    var capture=Definition(s,u.CaptureBuilding);
                    return capture!=null && !CrownTeamRules.SameTeam(s,KnownOwner(s,capture,u.Owner),u.Owner);
                case ECrownStrategyCondition.ReplanReady:return turn>=t.ReplanAfterTurn;
                case ECrownStrategyCondition.EnemyInMoveAttackReach:return c.Enemies.Exists(e=>e.Footprint.DistanceTo(u.Cell)<=(long)d.Move+d.MaxRange+threshold);
                case ECrownStrategyCondition.HomeExists:return c.StrategyHome!=null;
                case ECrownStrategyCondition.HomeGuard:return c.GuardUnitIds.Contains(u.Id);
                case ECrownStrategyCondition.YieldTask:return t.Kind==ECrownStrategicTask.Yield;
                case ECrownStrategyCondition.SupportUnit:return IsSupport(u);
                case ECrownStrategyCondition.HasTask:return t.Kind!=ECrownStrategicTask.None;
                case ECrownStrategyCondition.LocalGuardTask:return t.Kind==ECrownStrategicTask.Guard && t.TargetBuilding==null;
                case ECrownStrategyCondition.ObsoleteEmergencyTask:return t.Priority>=threshold && c.StrategyEmergency==null;
                case ECrownStrategyCondition.ObjectiveExists:return c.StrategyTarget!=null;
                case ECrownStrategyCondition.SquadRetreatOrder:return CrownAiSquads.Find(s,u)?.Order==ECrownSquadOrder.Retreat;
                case ECrownStrategyCondition.SquadScreenOrder:return CrownAiSquads.Find(s,u)?.Order==ECrownSquadOrder.Screen;
                case ECrownStrategyCondition.SquadMedicalOrder:return CrownAiSquads.Find(s,u)?.Order==ECrownSquadOrder.Medical;
                case ECrownStrategyCondition.SquadDefends:
                    var squad=CrownAiSquads.Find(s,u);
                    return squad!=null && CrownAiSquads.Template(squad).Mission==ECrownSquadMission.Defend;
                case ECrownStrategyCondition.MemberRole:
                    CrownAiSquads.ValidateRoleMask(memberRoles);return u.Hp>0 && CrownAiSquads.Find(s,u)!=null && (u.SquadRole&memberRoles)!=0;
                case ECrownStrategyCondition.SquadHasFront:return CrownAiSquads.Front(c,memberRoles)!=null;
                case ECrownStrategyCondition.SquadMemberShouldFollow:
                    var front=CrownAiSquads.Front(c,memberRoles,true);var q=CrownAiSquads.Find(s,u);
                    return front!=null && q!=null && u.Cell.Distance(front.Cell)>CrownAiSquads.Template(q).CohesionRadius;
                case ECrownStrategyCondition.EmergencyResponder:return c.StrategyEmergency!=null && c.EmergencyUnitIds.Contains(u.Id);
                case ECrownStrategyCondition.OtherHeadquartersContested:
                    var ownGuard=Definition(s,t.TargetBuilding);
                    return t.Kind==ECrownStrategicTask.Guard && ownGuard!=null && ownGuard!=c.StrategyEmergency && c.Enemies.Exists(e=>e.Footprint.Intersects(ownGuard));
                case ECrownStrategyCondition.EmergencyWithinReach:
                    if(threshold<0 || movementMultiplier<0)throw new ArgumentOutOfRangeException("Emergency range must be nonnegative");
                    return c.StrategyEmergency!=null && (allowHomeGuard && c.GuardUnitIds.Contains(u.Id) ||
                        u.Cell.Distance(c.StrategyEmergency.Anchor)<=Math.Max(threshold,(long)d.Move*movementMultiplier));
                default:return false;
            }
        }
    }
}
