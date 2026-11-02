using BbxCommon;
using System;
using System.Collections.Generic;

namespace HighLevelWar
{
    internal struct CrownAiStrategyIntent
    {
        public bool Ready,Keep,ClearWait;
        public int UnitId,Radius,Priority,PartnerId,WaypointCount;
        public ECrownStrategicTask Kind;
        public ECrownBattleStance Stance;
        public CrownCell Destination,FirstWaypoint,SecondWaypoint;
        public string Building;
        public List<CrownCell> Route;
        public int RouteIndex;
    }

    public static partial class CrownAiStrategy
    {
        internal static void PrepareIntent(TaskContextCrownAi c,ECrownStrategicTask kind,ECrownBattleStance stance,
            CrownCell destination,string building,int radius,int priority)
        {
            c.StrategyIntent=new CrownAiStrategyIntent{Ready=true,UnitId=c.StrategyUnit.Id,Kind=kind,Stance=stance,
                Destination=destination,Building=building,Radius=radius,Priority=priority};
        }

        internal static bool ApplyIntent(TaskContextCrownAi c)
        {
            var intent=c.StrategyIntent;var u=c.StrategyUnit;
            if(!intent.Ready || u==null || intent.UnitId!=u.Id)return false;
            if(!intent.Keep)Commit(c,intent);
            if(c.PartnerIntent.Ready)
            {
                var partner=c.Friendly.Find(x=>x.Id==c.PartnerIntent.UnitId && x.Hp>0);
                if(partner!=null)
                {
                    c.StrategyUnit=partner;
                    try{Commit(c,c.PartnerIntent);}
                    finally{c.StrategyUnit=u;}
                }
            }
            c.StrategyAssigned=true;
            c.StrategyIntent=default;c.PartnerIntent=default;
            return true;
        }

        private static void Commit(TaskContextCrownAi c,CrownAiStrategyIntent intent)
        {
            Set(c,intent.Kind,intent.Stance,intent.Destination,intent.Building,intent.Radius,intent.Priority);
            var task=c.StrategyUnit.Strategy;
            c.StrategyDestinations[c.StrategyUnit.Id]=intent.Destination;
            task.PartnerId=intent.PartnerId;
            if(intent.ClearWait)task.WaitStartedTurn=-1;
            if(intent.WaypointCount>0)
            {
                task.Waypoints.Clear();task.Waypoints.Add(intent.FirstWaypoint);
                if(intent.WaypointCount>1)task.Waypoints.Add(intent.SecondWaypoint);
            }
            else if(intent.Route!=null)
            {
                bool changed=task.WaypointIndex!=intent.RouteIndex || !SameRoute(task.Waypoints,intent.Route);
                task.Waypoints.Clear();task.Waypoints.AddRange(intent.Route);task.WaypointIndex=intent.RouteIndex;
                if(changed)task.LastDistance=int.MaxValue;
            }
            else if(task.Waypoints.Count>0)
            {task.Waypoints.Clear();task.WaypointIndex=0;task.LastDistance=int.MaxValue;}
        }

        private static bool SameRoute(List<CrownCell> first,List<CrownCell> second)
        {
            if(first.Count!=second.Count)return false;
            for(int i=0;i<first.Count;i++)if(!first[i].Equals(second[i]))return false;
            return true;
        }

        internal static void PrepareRoute(TaskContextCrownAi c,int spacing)
        {
            var u=c.StrategyUnit;var squad=CrownAiSquads.Find(c.State,u);
            if(squad==null || string.IsNullOrEmpty(squad.FrontId) || squad.TargetBuilding!=squad.FrontId)return;
            var front=c.State.Armies[u.Owner].Ai.AiCampaign?.Fronts?.Find(f=>f.TargetBuilding==squad.FrontId);
            var path=front?.Path;if(path==null || path.Count<2)return;
            var data=CrownBoardRules.UnitData(u);
            for(int i=0;i<path.Count;i++)
                if(CrownBoardRules.FootprintCost(c.State,data,path[i])<0 || i>0 && path[i-1].Distance(path[i])!=1)return;
            var route=c.StrategyRoute;route.Clear();int last=0;route.Add(path[0]);
            for(int i=1;i<path.Count;i++)
            {
                bool turn=i+1<path.Count && (path[i].X-path[i-1].X!=path[i+1].X-path[i].X || path[i].Y-path[i-1].Y!=path[i+1].Y-path[i].Y);
                if(i==path.Count-1 || i-last>=spacing || turn || path[i].Equals(front.Strongpoint))
                {route.Add(path[i]);last=i;}
            }
            var task=u.Strategy;int start=0;
            if(task.Kind==c.StrategyIntent.Kind && task.Owner==u.Owner && task.TargetBuilding==c.StrategyIntent.Building &&
                task.Destination.Equals(c.StrategyIntent.Destination) && SameRoute(task.Waypoints,route))start=task.WaypointIndex;
            else
            {
                // Terrain-only costs do not treat a temporary friendly occupant as a broken route.
                var map=CrownBoardRules.Map(c.State);
                var costs=CrownBoardRules.Reachable(c.State,u,out _,u.Owner,map.Width*map.Height*10,true);
                var infantryG=CrownAiPlanner.InfantryGField(c.State,u.Cell);
                int best=int.MaxValue;
                for(int i=0;i<route.Count;i++)
                {
                    if(!costs.ContainsKey(route[i]))continue;
                    int cost=CrownAiPlanner.InfantryTravelG(c.State,infantryG,u.Cell,route[i]);
                    if(cost<best){best=cost;start=i;}
                }
                if(best==int.MaxValue){route.Clear();return;}
            }
            while(start<route.Count && u.Cell.Equals(route[start]))start++;
            c.StrategyIntent.Route=route;c.StrategyIntent.RouteIndex=start;
        }

        internal static bool Assign(TaskContextCrownAi c,ECrownStrategyBranch branch,ECrownBattleStance stance)
            =>Prepare(c,branch,stance) && ApplyIntent(c);
    }

    [TaskComment("Find a candidate military target without modifying current unit tasks; eligibility belongs to conditions.")]
    public sealed class TaskOnceCrownFindStrategyTarget : TaskOnceBase
    {
        public ECrownStrategyBranch Branch;
        public ECrownBattleStance Stance;
        public int RouteWaypointSpacing;
        public ECrownSquadMemberRole AnchorRoles=ECrownSquadMemberRole.Tank|ECrownSquadMemberRole.Assault;
        public string CandidateTask;
        public ECrownTargetReference ReferenceSource;
        public int SupportDistance=2,HealerSupportDistance=1,ArrivalRadius=2;
        public enum EField { Branch,Stance,RouteWaypointSpacing,AnchorRoles,CandidateTask,ReferenceSource,SupportDistance,HealerSupportDistance,ArrivalRadius }
        protected override void RegisterFields()
        {
            RegisterField(EField.Branch,Branch,(f,c)=>Branch=ReadEnum<ECrownStrategyBranch>(f,c));
            RegisterField(EField.Stance,Stance,(f,c)=>Stance=ReadEnum<ECrownBattleStance>(f,c));
            RegisterField(EField.RouteWaypointSpacing,RouteWaypointSpacing,(f,c)=>RouteWaypointSpacing=ReadInt(f,c));
            RegisterField(EField.AnchorRoles,AnchorRoles,(f,c)=>AnchorRoles=ReadEnum<ECrownSquadMemberRole>(f,c));
            RegisterField(EField.CandidateTask,CandidateTask,(f,c)=>CandidateTask=ReadString(f,c));
            RegisterField(EField.ReferenceSource,ReferenceSource,(f,c)=>ReferenceSource=ReadEnum<ECrownTargetReference>(f,c));
            RegisterField(EField.SupportDistance,SupportDistance,(f,c)=>SupportDistance=ReadInt(f,c));
            RegisterField(EField.HealerSupportDistance,HealerSupportDistance,(f,c)=>HealerSupportDistance=ReadInt(f,c));
            RegisterField(EField.ArrivalRadius,ArrivalRadius,(f,c)=>ArrivalRadius=ReadInt(f,c));
        }
        protected override EOnceState OnExecute()
        {
            if(RouteWaypointSpacing<0)throw new ArgumentOutOfRangeException(nameof(RouteWaypointSpacing));
            if(Branch==ECrownStrategyBranch.Support || Branch==ECrownStrategyBranch.Reinforce || Branch==ECrownStrategyBranch.Objective)
            {
                if(string.IsNullOrWhiteSpace(CandidateTask))throw new ArgumentException("This military search requires CandidateTask");
                if(!Enum.IsDefined(typeof(ECrownTargetReference),ReferenceSource) || SupportDistance<0 || HealerSupportDistance<0 || ArrivalRadius<0 || ArrivalRadius>8)
                    throw new ArgumentException("Invalid military target geometry");
            }
            var c=(TaskContextCrownAi)TaskContext;
            if(!CrownAiStrategy.Prepare(c,Branch,Stance,AnchorRoles,this))return EOnceState.Failed;
            if(Branch==ECrownStrategyBranch.SquadAdvance && RouteWaypointSpacing>0)CrownAiStrategy.PrepareRoute(c,RouteWaypointSpacing);
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){Branch=default;Stance=default;RouteWaypointSpacing=0;AnchorRoles=ECrownSquadMemberRole.Tank|ECrownSquadMemberRole.Assault;CandidateTask=null;ReferenceSource=default;SupportDistance=ArrivalRadius=2;HealerSupportDistance=1;}
    }
}
