using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    internal sealed class CrownTacticalRoutes : PooledObject
    {
        internal struct Entry
        {
            internal List<CrownCell> Action,March;
            internal int DistancePlusOne;
        }
        private Entry[] cells=Array.Empty<Entry>();
        private int width,height;
        internal void Reset(CrownMapDefinition map)
        {
            width=map.Width;height=map.Height;
            if(cells.Length<width*height)cells=new Entry[checked(width*height)];
        }
        internal ref Entry At(CrownCell cell)=>ref cells[cell.Y*width+cell.X];
        internal bool HasMarch(CrownCell cell)=>(uint)cell.X<(uint)width && (uint)cell.Y<(uint)height && At(cell).March!=null;
        protected override void OnCollect()=>Array.Clear(cells,0,width*height);
    }

    public static partial class CrownFrontOperations
    {
        private static int TouchedWaypointIndex(CrownStrategicTask duty,ICrownUnitStats data,CrownCell cell,int index,int radius)
        {
            var footprint=new CrownUnitFootprint(cell,data);
            while(index<duty.Waypoints.Count && (footprint.DistanceTo(duty.Waypoints[index])<=radius ||
                index==duty.WaypointIndex && duty.AlternativeWaypoint.HasValue && cell.Equals(duty.AlternativeWaypoint.Value)))index++;
            return index;
        }
        internal static void RecordMovementCell(CrownBattleState s,CrownUnitState u,CrownCell cell)
        {
            var duty=u.Strategy;if(duty.OperationId<=0 || duty.WaypointIndex>=duty.Waypoints.Count)return;
            int next=TouchedWaypointIndex(duty,CrownBoardRules.UnitData(u),cell,duty.WaypointIndex,Policy(s,u.Owner).WaypointArrivalRadius);
            if(next!=duty.WaypointIndex){duty.WaypointIndex=next;duty.AlternativeWaypoint=null;duty.LastProgressTurn=s.Armies[u.Owner].Info.OwnTurn;}
        }
        internal static void AdvanceWaypoint(CrownBattleState s,CrownUnitState u,CrownFrontOperation batch,CrownOperationRoute route,CrownAiFrontPolicyData policy)
        {
            var duty=u.Strategy;var footprint=CrownBoardRules.Footprint(u);var data=CrownBoardRules.UnitData(u);var nav=CrownNavigationCache.For(s);
            while(duty.WaypointIndex<route.Waypoints.Count)
            {
                var goal=route.Waypoints[duty.WaypointIndex];
                if(footprint.DistanceTo(goal)<=policy.WaypointArrivalRadius)
                {duty.WaypointIndex++;duty.AlternativeWaypoint=null;continue;}
                bool available=CrownBoardRules.MeasureBStar(s,u,u.Cell,goal,out _,arrivalRadius:policy.WaypointArrivalRadius,footprintRange:true);
                if(available){duty.AlternativeWaypoint=null;route.Blocked=false;break;}
                // Distinguish occupied legal berths from unreachable terrain and insufficient turn movement.
                var map=CrownBoardRules.Map(s);bool anyLegal=false,anyFree=false;
                int radius=policy.WaypointArrivalRadius;
                for(int y=Math.Max(0,goal.Y-radius);y<=Math.Min(map.Height-1,goal.Y+radius+data.FootprintHeight-1);y++)
                for(int x=Math.Max(0,goal.X-radius-data.FootprintWidth+1);x<=Math.Min(map.Width-1,goal.X+radius);x++)
                {
                    var cell=new CrownCell(x,y);
                    if(new CrownUnitFootprint(cell,data).DistanceTo(goal)>radius || nav.Cost(data,cell)<0)continue;
                    // Static reachability establishes a berth independently of current occupants.
                    if(!CrownBoardRules.MeasureBStar(s,u,u.Cell,cell,out _,ignoreUnitOccupancy:true))continue;anyLegal=true;
                    if(CrownBoardRules.Occupant(s,u,cell)==null){anyFree=true;break;}
                }
                if(anyFree || !anyLegal){duty.AlternativeWaypoint=null;route.Blocked=!anyLegal;break;}
                if(!CrownBoardRules.MeasureBStar(s,u,u.Cell,goal,out var alternative,nearestReachable:true,footprintRange:true)){route.Blocked=true;break;}
                var endpoint=alternative.Endpoint;
                duty.AlternativeWaypoint=endpoint;
                if(!u.Cell.Equals(endpoint))break;
                duty.WaypointIndex++;duty.AlternativeWaypoint=null;
            }
        }
        internal static CrownCell Guide(CrownBattleState s,CrownUnitState u,out int radius)
        {
            var duty=u.Strategy;var policy=Policy(s,u.Owner);radius=0;
            var batch=s.Armies[u.Owner].Ai.AiCampaign?.Operations.Find(b=>b.Id==duty.OperationId);
            if(batch?.Phase==ECrownOperationPhase.Assembling){radius=policy.AssemblyRadius;return duty.Destination;}
            if(duty.AlternativeWaypoint.HasValue)return duty.AlternativeWaypoint.Value;
            if(duty.WaypointIndex<duty.Waypoints.Count){radius=policy.WaypointArrivalRadius;return duty.Waypoints[duty.WaypointIndex];}
            var target=Building(s,duty.TargetBuilding);
            if(target==null)return duty.Destination;
            CrownCell closest=target.Anchor;int gap=CrownBoardRules.Footprint(u).DistanceTo(closest);
            foreach(var cell in target.Members){int n=CrownBoardRules.Footprint(u).DistanceTo(cell);if(n<gap){closest=cell;gap=n;}}
            return closest;
        }
        internal static void MarchPositions(CrownBattleState s,CrownUnitState u,List<CrownCell> cells,
            CrownTacticalRoutes routes)
        {
            if(cells.Count==0)return;
            var search=ObjectPool<CrownBStarSearch>.Alloc();
            HashSet<CrownCell> corridor=null;
            try
            {
                corridor=CorridorReservations(s,u);
                bool hasMarch=false;search.Prepare(s,u);int budget=CrownBoardRules.MovementRemaining(u);
                foreach(var cell in cells)
                {
                    var path=search.FindPrepared(cell,budget,null,limitToMovementFrontier:true);if(path==null || CrownBoardRules.ValidatePath(s,u,path,cell)!=null)continue;
                    routes.At(cell).Action=path;
                    if(CrownBoardRules.Footprint(u,cell).Intersects(corridor))continue;
                    var march=path;
                    if(corridor!=null && path.Exists(at=>CrownBoardRules.Footprint(u,at).Intersects(corridor)))
                    {
                        march=search.FindPrepared(cell,budget,corridor,limitToMovementFrontier:true);
                        if(march==null || CrownBoardRules.ValidatePath(s,u,march,cell)!=null)continue;
                    }
                    routes.At(cell).March=march;hasMarch=true;
                }
                if(!hasMarch)return;
                var guide=Guide(s,u,out _);var reverseStart=guide;var data=CrownBoardRules.UnitData(u);
                List<CrownCell> reverse=null;
                if(CrownBoardRules.Map(s).InBounds(guide) && CrownNavigationCache.For(s).Cost(data,guide)>=0)
                    reverse=CrownBoardRules.PathBStarQuery(s,u,guide,u.Cell,reserved:corridor,ignoreUnitOccupancy:true);
                // An impassable target cannot be a B* origin. Reuse the formal nearest-reachable
                // endpoint before applying exactly the same reverse-path selection.
                if(reverse==null && CrownBoardRules.MeasureBStar(s,u,u.Cell,guide,out var nearest,
                    reserved:corridor,nearestReachable:true,ignoreUnitOccupancy:true))
                {
                    reverseStart=nearest.Endpoint;
                    reverse=CrownBoardRules.PathBStarQuery(s,u,reverseStart,u.Cell,reserved:corridor,ignoreUnitOccupancy:true);
                }
                if(reverse==null)return;
                CrownCell? reference=routes.HasMarch(reverseStart)?reverseStart:null;
                // B* excludes its origin from the returned path; inspect it before walking toward the unit.
                if(!reference.HasValue)foreach(var cell in reverse)if(routes.HasMarch(cell)){reference=cell;break;}
                if(reference.HasValue)foreach(var cell in cells)
                    if(routes.HasMarch(cell))routes.At(cell).DistancePlusOne=1+cell.Distance(reference.Value);
            }
            finally{search.CollectToPool();if(corridor!=null){corridor.Clear();corridor.CollectToPool();}}
        }
        internal static bool AssemblyHolding(CrownBattleState s,CrownUnitState u,CrownCell cell)
            =>cell.Equals(u.Cell) && AssemblyAreaContains(s,u,cell);
        internal static bool AssemblyAreaContains(CrownBattleState s,CrownUnitState u,CrownCell cell)
        {
            if(u.Strategy.OperationId==0)return false;
            var batch=s.Armies[u.Owner].Ai.AiCampaign?.Operations.Find(b=>b.Id==u.Strategy.OperationId);
            return batch?.Phase==ECrownOperationPhase.Assembling &&
                CrownFrontTopology.Gap(CrownBoardRules.Footprint(u,cell),Building(s,batch.Source))<=Policy(s,u.Owner).AssemblyRadius;
        }
    }
}
