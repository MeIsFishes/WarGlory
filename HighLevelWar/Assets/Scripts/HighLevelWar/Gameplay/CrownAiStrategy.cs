using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Assigns persistent intentions from observed facts; never submits a unit command.</summary>
    public static partial class CrownAiStrategy
    {
        internal static void Observe(TaskContextCrownAi c)
        {
            var s=c.State;int p=s.CurrentPlayer;var map=CrownBoardRules.Map(s);
            c.StrategyRole=CrownSetupRules.Role(s.Armies[p].Info.RoleId);
            if(c.StrategyRole==null)throw new InvalidOperationException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0044"));
            c.StrategyHome=null;c.StrategyEmergency=null;c.StrategyTarget=null;c.GuardUnitIds.Clear();c.EmergencyUnitIds.Clear();c.StrategyDestinations.Clear();
            foreach(var b in map.Buildings)
            {
                if(!b.Headquarters || CrownBoardRules.Building(s,b.Id).Owner!=p)continue;
                if(c.StrategyHome==null)c.StrategyHome=b;

            }
        }
        internal static void RefreshTasks(TaskContextCrownAi c,string taskKey)
        {
            var previous=c.StrategyUnit;var units=SimplePool<List<CrownUnitState>>.Alloc();units.Clear();units.AddRange(c.Friendly);
            units.Sort((a,b)=>a.Id.CompareTo(b.Id));
            try
            {
                foreach(var u in units)
                {
                    if(u.Hp<=0)continue;
                    if(u.Strategy==null)u.Strategy=new CrownStrategicTask();
                    c.StrategyUnit=u;c.TaskProgressObserved=false;c.TaskDistance=int.MaxValue;
                    if(TaskApi.RunImmediate(taskKey,c)!=ETaskRunState.Succeeded)throw new InvalidOperationException("Task refresh tree failed: "+taskKey);
                }
            }
            finally{c.StrategyUnit=previous;c.TaskProgressObserved=false;c.TaskDistance=int.MaxValue;units.Clear();units.CollectToPool();}
        }
        internal static void Garrison(TaskContextCrownAi c,int count,int frontlinePenalty,bool keepExisting,bool allowSupport,bool allowFlying,bool allowFieldSquads)
        {
            c.GuardUnitIds.Clear();
            bool Eligible(CrownUnitState u)
            {
                if(u.Hp<=0 || !allowSupport && IsSupport(u) || !allowFlying && (CrownBoardRules.UnitData(u).Tags & ECrownUnitTag.Flying)!=0)return false;
                var squad=CrownAiSquads.Find(c.State,u);
                return allowFieldSquads || squad==null || CrownAiSquads.Template(squad).Mission==ECrownSquadMission.Defend;
            }
            if(c.StrategyHome!=null)
            {
                var map=CrownBoardRules.Map(c.State);
                var field=CrownNavigationCache.For(c.State).BuildingField(map.Buildings.IndexOf(c.StrategyHome));
                if(keepExisting)foreach(var u in c.Friendly)
                    if(Eligible(u) && u.Strategy.Kind==ECrownStrategicTask.Guard && u.Strategy.TargetBuilding==c.StrategyHome.Id && c.GuardUnitIds.Count<count)c.GuardUnitIds.Add(u.Id);
                while(c.GuardUnitIds.Count<count)
                {
                    CrownUnitState best=null;long score=long.MaxValue;
                    foreach(var u in c.Friendly)
                    {
                        if(!Eligible(u) || c.GuardUnitIds.Contains(u.Id))continue;
                        int distance=field[u.Cell.Y*map.Width+u.Cell.X];if(distance==int.MaxValue)continue;
                        var d=CrownBoardRules.UnitData(u);long value=(long)distance+(CrownAiRecruitment.IsFrontline(d)?0:frontlinePenalty);
                        if(value<score || value==score && (best==null || u.Id<best.Id)){best=u;score=value;}
                    }
                    if(best==null)break;c.GuardUnitIds.Add(best.Id);
                }
            }
        }
        internal static bool Objective(TaskContextCrownAi c,ECrownMilitaryObjective source,int frontIndex)
        {
            c.StrategyTarget=null;
            var s=c.State;int p=s.CurrentPlayer;var map=CrownBoardRules.Map(s);
            if(source==ECrownMilitaryObjective.Clear)return true;
            if(source==ECrownMilitaryObjective.SelectedFront)
            {
                var fronts=s.Armies[p].Ai.AiCampaign?.Fronts;
                if(fronts==null || frontIndex>=fronts.Count)return false;
                c.StrategyTarget=map.Buildings.Find(b=>b.Id==fronts[frontIndex].TargetBuilding);
                if(c.StrategyTarget!=null && CrownTeamRules.SameTeam(s,s.Intel[p].BuildingOwners[map.Buildings.IndexOf(c.StrategyTarget)],p))c.StrategyTarget=null;
                return c.StrategyTarget!=null;
            }
            if(c.StrategyHome==null && c.Friendly.Count==0)return false;
            var origin=c.StrategyHome?.Anchor??c.Friendly[0].Cell;
            var goals=SimplePool<List<CrownCell>>.Alloc();goals.Clear();int targetDistance=int.MaxValue;
            try
            {
            foreach(var b in map.Buildings)
            {
                int index=map.Buildings.IndexOf(b),owner=s.Intel[p].BuildingOwners[index];
                if(CrownTeamRules.SameTeam(s,owner,p))continue;
                goals.Clear();goals.Add(b.Anchor);goals.AddRange(b.Members);
                var costs=CrownAiPlanner.Distances(s,goals);int distance=costs[origin.Y*map.Width+origin.X];
                if(distance<int.MaxValue && (distance<targetDistance || distance==targetDistance && string.CompareOrdinal(b.Id,c.StrategyTarget?.Id)<0))
                {c.StrategyTarget=b;targetDistance=distance;}
            }
            return c.StrategyTarget!=null;
            }
            finally{goals.Clear();goals.CollectToPool();}
        }
        internal static void AssignMembers(TaskContextCrownAi c,string taskKey)
        {
            var previous=c.StrategyUnit;
            try
            {
            foreach(var u in c.Friendly)
            {
                if(u.Hp<=0)continue;c.StrategyUnit=u;c.StrategyAssigned=false;
                var status=TaskApi.RunImmediate(taskKey,c);
                if(status!=ETaskRunState.Succeeded || !c.StrategyAssigned)throw new InvalidOperationException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0045")+taskKey);
            }
            }
            finally{c.StrategyUnit=previous;c.StrategyIntent=default;c.PartnerIntent=default;c.StrategyRoute.Clear();}
        }
        private static void Invalidate(CrownStrategicTask task,int turn,int cooldown=1,ECrownUnitTaskOutcome outcome=ECrownUnitTaskOutcome.InvalidTarget)
        {
            int next=Math.Max(task.ReplanAfterTurn,turn+cooldown);task.Clear();task.ReplanAfterTurn=next;
            task.Outcome=outcome;task.OutcomeTurn=turn;
        }
        internal static void MaintainTask(TaskContextCrownAi c,ECrownTaskMaintenance operation,ECrownStrategicTask kind,
            ECrownBattleStance stance,bool changeStance,int radius,int cooldown,ECrownUnitTaskOutcome outcome)
        {
            var u=c.StrategyUnit;var t=u?.Strategy;
            if(t==null || t.Kind==ECrownStrategicTask.None)throw new InvalidOperationException("Task maintenance requires a current task");
            var s=c.State;int turn=s.Armies[u.Owner].Info.OwnTurn;
            if(operation!=ECrownTaskMaintenance.ObserveTaskProgress){c.TaskProgressObserved=false;c.TaskDistance=int.MaxValue;}
            switch(operation)
            {
                case ECrownTaskMaintenance.AdvanceWaypoints:
                    while(t.WaypointIndex<t.Waypoints.Count && u.Cell.Distance(t.Waypoints[t.WaypointIndex])<=(t.Kind==ECrownStrategicTask.Flank?1:0))
                    {t.WaypointIndex++;t.LastDistance=int.MaxValue;}
                    break;
                case ECrownTaskMaintenance.FollowPartner:
                    var partner=c.Friendly.Find(x=>x.Id==t.PartnerId && x.Hp>0);
                    if(partner==null)throw new InvalidOperationException("Following task has no living partner");
                    t.Destination=partner.Cell;break;
                case ECrownTaskMaintenance.BeginWait:
                    if(t.WaitStartedTurn<0)t.WaitStartedTurn=turn;break;
                case ECrownTaskMaintenance.ReleasePartner:
                    t.PartnerId=0;t.WaitStartedTurn=-1;t.ReplanAfterTurn=Math.Max(t.ReplanAfterTurn,turn+cooldown);
                    t.Waypoints.Clear();t.WaypointIndex=0;t.LastDistance=int.MaxValue;break;
                case ECrownTaskMaintenance.Rewrite:
                    if(kind==ECrownStrategicTask.None || !Enum.IsDefined(typeof(ECrownStrategicTask),kind) || radius<0 || radius>8)
                        throw new InvalidOperationException("Invalid rewritten task kind or radius");
                    t.Kind=kind;t.Radius=radius;if(changeStance)t.Stance=stance;t.LastDistance=int.MaxValue;break;
                case ECrownTaskMaintenance.Invalidate:Invalidate(t,turn,cooldown,outcome);break;
                case ECrownTaskMaintenance.HoldArrival:
                    t.Stance=stance;t.ReplanAfterTurn=Math.Max(t.ReplanAfterTurn,turn+cooldown);
                    if(t.Outcome!=ECrownUnitTaskOutcome.Arrived || t.OutcomeTurn!=turn){t.Outcome=ECrownUnitTaskOutcome.Arrived;t.OutcomeTurn=turn;}
                    break;
                case ECrownTaskMaintenance.ObserveTaskProgress:
                    c.TaskDistance=Distance(s,u,u.Cell);c.TaskProgressObserved=true;
                    t.LastDistance=c.TaskDistance;t.LastCheckedTurn=turn;break;
                default:throw new InvalidOperationException("Task maintenance operation must be configured");
            }
        }
        internal static bool Prepare(TaskContextCrownAi c,ECrownStrategyBranch branch,ECrownBattleStance stance,ECrownSquadMemberRole anchorRoles=ECrownSquadMemberRole.Tank|ECrownSquadMemberRole.Assault,TaskOnceCrownFindStrategyTarget policy=null)
        {
            c.StrategyIntent=default;c.PartnerIntent=default;c.StrategyRoute.Clear();
            var s=c.State;var u=c.StrategyUnit;var t=u.Strategy;var d=CrownBoardRules.UnitData(u);int turn=s.Armies[u.Owner].Info.OwnTurn;
            switch(branch)
            {
                case ECrownStrategyBranch.SquadTemporaryObjective:
                case ECrownStrategyBranch.SquadRally:
                case ECrownStrategyBranch.SquadGuard:
                case ECrownStrategyBranch.SquadFollow:
                case ECrownStrategyBranch.SquadWithdraw:
                case ECrownStrategyBranch.SquadScreen:
                case ECrownStrategyBranch.SquadMedical:
                case ECrownStrategyBranch.SquadAdvance:return CrownAiSquads.PrepareMember(c,branch,stance,anchorRoles);
                case ECrownStrategyBranch.SquadDefense:
                    var post=c.DefensePositions.TryGetValue(u.Id,out var position)?position:u.Cell;
                    PrepareIntent(c,ECrownStrategicTask.Guard,stance,post,null,0,CrownAiSquads.Template(CrownAiSquads.Find(s,u)).Priority);
                    break;
                case ECrownStrategyBranch.Emergency:
                    PrepareIntent(c,ECrownStrategicTask.Reinforce,stance,c.StrategyEmergency.Anchor,c.StrategyEmergency.Id,3,100);break;
                case ECrownStrategyBranch.Retreat:
                    if(!SafeMove(c,u,true,out var retreat))return false;
                    PrepareIntent(c,ECrownStrategicTask.Retreat,stance,retreat,null,0,80);break;
                case ECrownStrategyBranch.ContinueCapture:
                    var capture=Definition(s,u.CaptureBuilding);
                    PrepareIntent(c,ECrownStrategicTask.Capture,stance,u.Cell,capture.Id,0,70);break;
                case ECrownStrategyBranch.Yield:
                    var building=CrownBoardRules.Map(s).Buildings.Find(b=>CrownBoardRules.Footprint(u).Intersects(b) && s.Buildings.Exists(x=>x.Id==b.Id && x.Owner==u.Owner && x.Order==CrownOrderKind.Recruit && x.Remaining==0));
                    CrownCell? blockedPoint=null;
                    if(building==null)
                    {
                        if(c.GuardUnitIds.Contains(u.Id))return false;
                        foreach(var other in c.Friendly)
                        {
                            if(other==u || other.Hp<=0 || other.Strategy==null || other.Strategy.Kind==ECrownStrategicTask.None)continue;
                            var plan=other.Strategy;var point=plan.WaypointIndex<plan.Waypoints.Count?plan.Waypoints[plan.WaypointIndex]:plan.Destination;
                            if(CrownBoardRules.Footprint(u).Contains(point) && other.Cell.Distance(point)<=(long)CrownBoardRules.UnitData(other).Move+1){blockedPoint=point;break;}
                        }
                        if(!blockedPoint.HasValue)return false;
                    }
                    if(!SafeMove(c,u,false,out var exit,building,blockedPoint))return false;
                    PrepareIntent(c,ECrownStrategicTask.Yield,stance,exit,null,0,60);break;
                case ECrownStrategyBranch.Guard:
                    PrepareIntent(c,ECrownStrategicTask.Guard,stance,c.StrategyHome.Anchor,c.StrategyHome.Id,2,50);break;
                case ECrownStrategyBranch.Support:
                    if(!AssignSupport(c,stance,policy))return false;break;
                case ECrownStrategyBranch.Keep:
                    c.StrategyIntent=new CrownAiStrategyIntent{Ready=true,Keep=true,UnitId=u.Id};return true;
                case ECrownStrategyBranch.Flank:
                    if(c.StrategyRole.MaxFlanks==0 || c.StrategyTarget==null || IsSupport(u) || turn<t.ReplanAfterTurn || u.CaptureProgress>0 || t.PartnerId>0 || t.Priority>=50)return false;
                    int living=0,fronts=0;foreach(var friend in c.Friendly)if(friend.Hp>0){living++;var data=CrownBoardRules.UnitData(friend);if(CrownAiRecruitment.IsFrontline(data))fronts++;}
                    if(living<4 || fronts<2)return false;
                    int flanks=0;foreach(var friend in c.Friendly)if(friend!=u && friend.Hp>0 && friend.Strategy.Kind==ECrownStrategicTask.Flank)flanks++;
                    if(flanks>=c.StrategyRole.MaxFlanks)return false;
                    if(!AssignFlank(c,stance))return false;break;
                case ECrownStrategyBranch.Reinforce:
                    var candidates=RankAllies(c,policy);
                    var reinforcementGoals=SimplePool<List<CrownCell>>.Alloc();reinforcementGoals.Clear();
                    try
                    {
                        foreach(var candidate in candidates)
                        {
                            var front=candidate.unit;reinforcementGoals.Clear();reinforcementGoals.Add(front.Cell);
                            var field=CrownAiPlanner.Distances(s,reinforcementGoals,policy.ArrivalRadius>0,0,policy.ArrivalRadius);
                            if(field[u.Cell.Y*CrownBoardRules.Map(s).Width+u.Cell.X]==int.MaxValue)continue;
                            PrepareIntent(c,ECrownStrategicTask.Reinforce,stance,front.Cell,null,policy.ArrivalRadius,35);c.StrategyIntent.PartnerId=front.Id;return true;
                        }
                        return false;
                    }
                    finally{reinforcementGoals.Clear();reinforcementGoals.CollectToPool();candidates.Clear();candidates.CollectToPool();}
                case ECrownStrategyBranch.Objective:
                    if(!AssignObjective(c,stance,policy))return false;break;
                case ECrownStrategyBranch.Fallback:
                    PrepareIntent(c,ECrownStrategicTask.Guard,stance,u.Cell,null,1,0);break;
                default:return false;
            }
            return c.StrategyIntent.Ready;
        }
        private static bool IsSupport(CrownUnitState u)
        {
            var d=CrownBoardRules.UnitData(u);return d.Healer || d.Indirect || d.MaxRange>1;
        }
        private static bool BehindFront(TaskContextCrownAi c,CrownUnitState u,CrownUnitState front,CrownCell cell)
        {
            var footprint=CrownBoardRules.Footprint(u,cell);
            var target=c.StrategyTarget;
            var origin=c.StrategyHome?.Anchor??front.Cell;
            var toward=target?.Anchor??front.Cell;
            int dx=toward.X-origin.X,dy=toward.Y-origin.Y;
            if(dx==0 && dy==0){dx=front.Cell.X-origin.X;dy=front.Cell.Y-origin.Y;}
            int rearEdge=front.Cell.X*dx+front.Cell.Y*dy;
            
            {var point=footprint.Anchor;if(point.X*dx+point.Y*dy>rearEdge)return false;}
            if(target!=null && footprint.DistanceTo(target.Anchor)<CrownBoardRules.Footprint(front).DistanceTo(target.Anchor))return false;
            foreach(var enemy in c.Enemies)
                if(footprint.DistanceTo(enemy.Footprint)<CrownBoardRules.Footprint(front).DistanceTo(enemy.Footprint))return false;
            return true;
        }
        private static List<(CrownUnitState unit,double score)> RankAllies(TaskContextCrownAi c,TaskOnceCrownFindStrategyTarget policy)
        {
            var ranked=SimplePool<List<(CrownUnitState unit,double score)>>.Alloc();ranked.Clear();
            try
            {
                if(policy==null || string.IsNullOrWhiteSpace(policy.CandidateTask))throw new ArgumentException("Military ally search requires candidate policy");
                if(!CrownAiMilitaryTargets.Reference(c,policy.ReferenceSource,out var reference))return ranked;
                foreach(var friend in c.Friendly)
                {
                    if(friend==c.StrategyUnit || friend.Hp<=0 || friend.Owner!=c.State.CurrentPlayer)continue;
                    if(CrownAiMilitaryTargets.Evaluate(c,policy.CandidateTask,friend,null,reference,out double score))ranked.Add((friend,score));
                }
                ranked.Sort((a,b)=>{int comparison=b.score.CompareTo(a.score);return comparison!=0?comparison:a.unit.Id.CompareTo(b.unit.Id);});return ranked;
            }
            catch{ranked.Clear();ranked.CollectToPool();throw;}
        }
        private static bool AssignSupport(TaskContextCrownAi c,ECrownBattleStance stance,TaskOnceCrownFindStrategyTarget policy)
        {
            var u=c.StrategyUnit;var t=u.Strategy;var s=c.State;var candidates=RankAllies(c,policy);
            try
            {
                var map=CrownBoardRules.Map(s);var data=CrownBoardRules.UnitData(u);
                var reachable=CrownBoardRules.Reachable(s,u,out _,u.Owner,map.Width*map.Height*10);
                var infantryG=CrownAiPlanner.InfantryGField(s,u.Cell);
                foreach(var candidate in candidates)
                {
                    var front=candidate.unit;CrownCell goal=u.Cell;bool found=false;int score=int.MaxValue;
                    foreach(var pair in reachable)
                    {
                        var footprint=CrownBoardRules.Footprint(u,pair.Key);
                        int distance=CrownBoardRules.Footprint(front).DistanceTo(footprint);
                        if(distance<1 || distance>(data.Healer?policy.HealerSupportDistance:policy.SupportDistance) || !BehindFront(c,u,front,pair.Key) ||
                            !CrownAiRecruitment.FullyVisible(s,footprint) || CrownBoardRules.Occupant(s,u,pair.Key,false,true,u.Owner)!=null)continue;
                        float damage=Math.Max(0,Danger(c,u,pair.Key)-u.Shield);
                        if(damage>=u.Hp || damage*100>u.Hp*c.StrategyRole.CautiousRiskPercent)continue;
                        int travel=CrownAiPlanner.InfantryTravelG(s,infantryG,u.Cell,pair.Key);if(travel==int.MaxValue)continue;
                        int value=pair.Key.Equals(t.Destination)&&t.Kind==ECrownStrategicTask.Support? -1:travel;
                        if(value<score){score=value;goal=pair.Key;found=true;}
                    }
                    if(!found)continue;
                    PrepareIntent(c,ECrownStrategicTask.Support,stance,goal,null,0,35);
                    c.StrategyIntent.PartnerId=front.Id;c.StrategyIntent.ClearWait=true;return true;
                }
                return false;
            }
            finally{candidates.Clear();candidates.CollectToPool();}
        }
        internal static void Set(TaskContextCrownAi c,ECrownStrategicTask kind,ECrownBattleStance stance,CrownCell destination,string building,int radius,int priority)
        {
            var u=c.StrategyUnit;var t=u.Strategy;int turn=c.State.Armies[u.Owner].Info.OwnTurn;
            if(t.Kind==kind && t.Owner==u.Owner && t.TargetBuilding==building && t.Destination.Equals(destination))
            {t.Priority=priority;t.Stance=stance;t.Radius=radius;return;}
            int cooldown=t.ReplanAfterTurn;t.Clear(true);t.ReplanAfterTurn=cooldown;t.Kind=kind;t.Stance=stance;t.Owner=u.Owner;t.Destination=destination;t.TargetBuilding=building;t.Radius=radius;t.Priority=priority;
            t.AssignedTurn=t.LastCheckedTurn=t.LastProgressTurn=turn;
        }
        private static CrownBuildingDefinition Definition(CrownBattleState s,string id)=>string.IsNullOrEmpty(id)?null:CrownBoardRules.Map(s).Buildings.Find(b=>b.Id==id);
        private static bool AssignObjective(TaskContextCrownAi c,ECrownBattleStance stance,TaskOnceCrownFindStrategyTarget policy)
        {
            var s=c.State;var u=c.StrategyUnit;var d=CrownBoardRules.UnitData(u);var candidates=SimplePool<List<(CrownBuildingDefinition building,double score)>>.Alloc();candidates.Clear();
            try
            {
                if(policy==null || string.IsNullOrWhiteSpace(policy.CandidateTask))throw new ArgumentException("Military objective search requires candidate policy");
                if(!CrownAiMilitaryTargets.Reference(c,policy.ReferenceSource,out var reference))return false;
                foreach(var b in CrownBoardRules.Map(s).Buildings)
                {
                    if(CrownTeamRules.SameTeam(s,KnownOwner(s,b,u.Owner),u.Owner))continue;
                    if(CrownAiMilitaryTargets.Evaluate(c,policy.CandidateTask,null,b,reference,out double score))candidates.Add((b,score));
                }
                candidates.Sort((a,b)=>{int result=b.score.CompareTo(a.score);return result!=0?result:string.CompareOrdinal(a.building.Id,b.building.Id);});
                foreach(var candidate in candidates)
                {
                    var b=candidate.building;
                    int owner=KnownOwner(s,b,u.Owner);
                    PrepareIntent(c,owner==-2?ECrownStrategicTask.Scout:ECrownStrategicTask.Capture,stance,b.Anchor,b.Id,owner==-2?Math.Max(1,d.Vision-1):0,30);
                    var goals=SimplePool<List<CrownCell>>.Alloc();goals.Clear();
                    try
                    {
                        goals.Add(b.Anchor);goals.AddRange(b.Members);int radius=c.StrategyIntent.Radius;
                        var field=CrownAiPlanner.Distances(s,goals,radius>0,0,radius);
                        if(field[u.Cell.Y*CrownBoardRules.Map(s).Width+u.Cell.X]!=int.MaxValue)return true;
                    }
                    finally{goals.Clear();goals.CollectToPool();}
                }
                c.StrategyIntent=default;return false;
            }
            finally {candidates.Clear();candidates.CollectToPool();}
        }
        private static int KnownOwner(CrownBattleState s,CrownBuildingDefinition b,int player)=>s.Intel[player].BuildingOwners[CrownBoardRules.Map(s).Buildings.IndexOf(b)];
        internal static bool Arrived(CrownBattleState s,CrownUnitState u,CrownCell cell)
        {
            var t=u.Strategy;if(t==null || t.Kind==ECrownStrategicTask.None)return false;
            if(t.OperationId>0)
            {
                var operation=s.Armies[u.Owner].Ai.AiCampaign?.Operations.Find(op=>op.Id==t.OperationId);
                // A reconnaissance member has left the assembly duty until the garrison is known.
                // Treating its source rally as arrival makes the ordinary position tree hold it there.
                if(operation?.Phase==ECrownOperationPhase.Assembling && t.Reconnaissance)return false;
                if(operation?.Phase==ECrownOperationPhase.Assembling)
                    return CrownBoardRules.Footprint(u,cell).DistanceTo(t.Destination)<=t.Radius;
            }
            // Final arrival is separate from touching an intermediate waypoint. Evaluate
            // pending points locally so another unit's refresh order cannot end the route.
            int next=t.WaypointIndex;
            while(next<t.Waypoints.Count && CrownBoardRules.Footprint(u,cell).DistanceTo(t.Waypoints[next])<=(t.OperationId>0?CrownFrontOperations.Policy(s,u.Owner).WaypointArrivalRadius:t.Kind==ECrownStrategicTask.Flank?1:0))next++;
            if(next<t.Waypoints.Count)return false;
            if(t.Kind==ECrownStrategicTask.Flank)return cell.Distance(t.Destination)<=1;
            var b=Definition(s,t.TargetBuilding);var footprint=CrownBoardRules.Footprint(u,cell);
            if(b==null)return footprint.DistanceTo(t.Destination)<=t.Radius;
            if(footprint.Intersects(b))return true;
            if(footprint.DistanceTo(b.Anchor)<=t.Radius)return true;
            return b.Members.Exists(point=>footprint.DistanceTo(point)<=t.Radius);
        }
        internal static int[] DistanceField(CrownBattleState s,CrownUnitState u)
        {
            var goals=SimplePool<List<CrownCell>>.Alloc();goals.Clear();
            try
            {
                var t=u.Strategy;var map=CrownBoardRules.Map(s);var b=Definition(s,t.TargetBuilding);
                if(t.OperationId>0)
                {
                    var guide=CrownFrontOperations.Guide(s,u,out int arrivalRadius);goals.Add(guide);
                    return CrownAiPlanner.Distances(s,goals,arrivalRadius>0,0,arrivalRadius);
                }
                if(t.WaypointIndex<t.Waypoints.Count)goals.Add(t.Waypoints[t.WaypointIndex]);
                else if(b!=null && t.Kind!=ECrownStrategicTask.Flank){goals.Add(b.Anchor);goals.AddRange(b.Members);}
                else goals.Add(t.Destination);
                int radius=t.Kind==ECrownStrategicTask.Flank?1:t.WaypointIndex<t.Waypoints.Count?0:t.Radius;
                return CrownAiPlanner.Distances(s,goals,radius>0,0,radius);
            }
            finally {goals.Clear();goals.CollectToPool();}
        }
        private static int Distance(CrownBattleState s,CrownUnitState u,CrownCell cell)=>DistanceField(s,u)[cell.Y*CrownBoardRules.Map(s).Width+cell.X];
        internal static float Danger(TaskContextCrownAi c,CrownUnitState u,CrownCell cell)
        {
            float damage=0;var d=CrownBoardRules.UnitData(u);
            foreach(var e in c.Enemies)
            {
                int distance=e.Footprint.DistanceTo(CrownBoardRules.Footprint(u,cell));
                if(distance>(long)e.MaxRange+e.Move)continue;
                damage+=(float)CrownAiObservation.ExpectedGroupDamage(e,d,CrownCombatRules.Armor(c.State,u,cell,u.Owner),0,u.Hp);
            }
            return damage;
        }
        private static bool SafeMove(TaskContextCrownAi c,CrownUnitState u,bool retreat,out CrownCell destination,CrownBuildingDefinition leave=null,CrownCell? blockedPoint=null)
        {
            destination=u.Cell;float original=Danger(c,u,u.Cell);if(retreat && original<=0)return false;
            var cells=CrownBoardRules.Reachable(c.State,u,out _);int best=int.MaxValue;bool found=false;
            var infantryG=CrownAiPlanner.InfantryGField(c.State,u.Cell);
            foreach(var pair in cells)
            {
                if(pair.Key.Equals(u.Cell))continue;var footprint=CrownBoardRules.Footprint(u,pair.Key);
                if(leave!=null && footprint.Intersects(leave) || blockedPoint.HasValue && footprint.Contains(blockedPoint.Value) || !CrownAiRecruitment.FullyVisible(c.State,footprint) || CrownBoardRules.Occupant(c.State,u,pair.Key,false,true,u.Owner)!=null)continue;
                float danger=Danger(c,u,pair.Key);if(danger>=u.Hp || retreat && danger>=original || !retreat && danger>0)continue;
                int travel=CrownAiPlanner.InfantryTravelG(c.State,infantryG,u.Cell,pair.Key);if(travel==int.MaxValue)continue;
                int score=(int)Math.Min(int.MaxValue,(double)danger*100+travel);
                if(score<best){best=score;destination=pair.Key;found=true;}
            }
            return found;
        }
        private static bool AssignFlank(TaskContextCrownAi c,ECrownBattleStance stance)
        {
            var s=c.State;var u=c.StrategyUnit;var map=CrownBoardRules.Map(s);var target=c.StrategyTarget;
            var partner=c.Friendly.Find(x=>x!=u && EligiblePartner(c,x));
            if(partner==null)return false;
            int dx=target.Anchor.X-u.Cell.X,dy=target.Anchor.Y-u.Cell.Y;
            for(int side=-1;side<=1;side+=2)
            {
                var bend=Math.Abs(dx)>=Math.Abs(dy)?new CrownCell(u.Cell.X,u.Cell.Y+side*3):new CrownCell(u.Cell.X+side*3,u.Cell.Y);
                var flank=Math.Abs(dx)>=Math.Abs(dy)?new CrownCell(target.Anchor.X,target.Anchor.Y+side*3):new CrownCell(target.Anchor.X+side*3,target.Anchor.Y);
                if(!KnownRoute(c,u,u.Cell,bend) || !KnownRoute(c,u,bend,flank))continue;
                PrepareIntent(c,ECrownStrategicTask.Flank,stance,flank,target.Id,2,40);
                c.StrategyIntent.WaypointCount=2;c.StrategyIntent.FirstWaypoint=bend;c.StrategyIntent.SecondWaypoint=flank;c.StrategyIntent.PartnerId=partner.Id;
                c.PartnerIntent=new CrownAiStrategyIntent{Ready=true,UnitId=partner.Id,Kind=ECrownStrategicTask.Attack,Stance=ECrownBattleStance.Cautious,
                    Destination=target.Anchor,Building=target.Id,Radius=2,Priority=35,PartnerId=u.Id};return true;
            }
            return false;
        }
        private static bool EligiblePartner(TaskContextCrownAi c,CrownUnitState u)
        {
            var d=CrownBoardRules.UnitData(u);var t=u.Strategy;var s=c.State;
            if(u.Hp<=0 || u.Hp*3<d.Hp || !CrownAiRecruitment.IsFrontline(d) || u.CaptureProgress>0 || c.GuardUnitIds.Contains(u.Id) ||
                t.Priority>=50 || t.PartnerId!=0 || t.ReplanAfterTurn>s.Armies[u.Owner].Info.OwnTurn)return false;
            if(t.Kind!=ECrownStrategicTask.None && t.Kind!=ECrownStrategicTask.Capture && t.Kind!=ECrownStrategicTask.Attack && t.Kind!=ECrownStrategicTask.Scout)return false;
            foreach(var b in s.Buildings)
                if(b.Owner==u.Owner && b.Order==CrownOrderKind.Recruit && b.Remaining==0 && CrownBoardRules.Footprint(u).Intersects(Definition(s,b.Id)))return false;
            return true;
        }
        private static bool KnownRoute(TaskContextCrownAi c,CrownUnitState unit,CrownCell from,CrownCell to)
        {
            var s=c.State;var map=CrownBoardRules.Map(s);var d=CrownBoardRules.UnitData(unit);
            if(!map.InBounds(from) || !map.InBounds(to) || CrownBoardRules.FootprintCost(s,d,from)<0 || CrownBoardRules.FootprintCost(s,d,to)<0)return false;
            var proxy=ObjectPool<CrownUnitState>.Alloc();
            try
            {
                proxy.Id=unit.Id;proxy.UnitId=unit.UnitId;proxy.Owner=unit.Owner;proxy.Hp=unit.Hp;proxy.Cell=from;
                CrownAttributeRules.CopySnapshot(unit,proxy);
                CrownHeroRules.CopyProgression(unit,proxy);
                var costs=CrownBoardRules.Reachable(s,proxy,out var parents,unit.Owner,map.Width*map.Height*10);
                if(!costs.ContainsKey(to))return false;
                var cell=to;
                while(true)
                {
                    var footprint=CrownBoardRules.Footprint(unit,cell);
                    for(int i=0;i<footprint.Width*footprint.Height;i++){var point=footprint.CellAt(i);if(!s.Intel[unit.Owner].ExploredCells.Contains(point.Y*map.Width+point.X))return false;}
                    if(cell.Equals(from))break;cell=parents[cell];
                }
                return true;
            }
            finally {proxy.CollectToPool();}
        }
        internal static bool ShouldCommand(TaskContextCrownAi c)
        {
            int benefiting=0;var s=c.State;var map=CrownBoardRules.Map(s);
            foreach(var u in c.Friendly)
            {
                var d=CrownBoardRules.UnitData(u);
                if(u.Hp<=0 || u.Acted || d.Movement!=CrownMovement.Foot || u.Strategy==null || u.Strategy.Kind==ECrownStrategicTask.None || Arrived(s,u,u.Cell))continue;
                var field=DistanceField(s,u);int ordinary=int.MaxValue,boosted=int.MaxValue;
                var cells=CrownBoardRules.Reachable(s,u,out _,u.Owner,CrownBoardRules.MovementTotal(u,1));
                foreach(var pair in cells)
                {
                    if(!CrownAiRecruitment.FullyVisible(s,CrownBoardRules.Footprint(u,pair.Key)) || CrownBoardRules.Occupant(s,u,pair.Key,false,true,u.Owner)!=null || Danger(c,u,pair.Key)>=u.Hp)continue;
                    int distance=field[pair.Key.Y*map.Width+pair.Key.X];boosted=Math.Min(boosted,distance);
                    if(pair.Value<=CrownBoardRules.MovementTotal(u))ordinary=Math.Min(ordinary,distance);
                }
                if(boosted<ordinary)benefiting++;
            }
            return benefiting>=(c.StrategyEmergency!=null?1:2);
        }

        public static void Validate(CrownBattleState s,CrownUnitState u)
        {
            var t=u.Strategy;var map=CrownBoardRules.Map(s);
            if(string.IsNullOrEmpty(t.TargetBuilding))t.TargetBuilding=null;
            if(!Enum.IsDefined(typeof(ECrownStrategicTask),t.Kind) || !Enum.IsDefined(typeof(ECrownBattleStance),t.Stance) || !Enum.IsDefined(typeof(ECrownUnitTaskOutcome),t.Outcome) || t.OutcomeTurn<0)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0046"));
            if(t.Kind==ECrownStrategicTask.None)return;
            if(t.Owner!=u.Owner || t.Waypoints==null || t.Waypoints.Count>map.Width*map.Height || t.WaypointIndex<0 || t.WaypointIndex>t.Waypoints.Count ||
                !map.InBounds(t.Destination) || t.Radius<0 || t.Radius>8 || t.AssignedTurn<0 || t.LastCheckedTurn<0 || t.LastProgressTurn<0 || t.LastDistance<0 || t.WaitStartedTurn< -1 || t.ReplanAfterTurn<0 || t.PartnerId<0)
                throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0047"));
            foreach(var point in t.Waypoints)if(!map.InBounds(point))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0048"));
            if(t.TargetBuilding!=null && Definition(s,t.TargetBuilding)==null)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0049"));
            var partner=s.Units.Find(x=>x.Id==t.PartnerId);
            if(partner!=null && partner.Owner!=u.Owner)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0050"));
        }
    }

    [TaskComment("Apply the prepared military intent to its unit; performs no target search or eligibility selection.")]
    public sealed class TaskOnceCrownAssignStrategy : TaskOnceBase
    {
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()=>CrownAiStrategy.ApplyIntent((TaskContextCrownAi)TaskContext)?EOnceState.Succeeded:EOnceState.Failed;
    }
}
