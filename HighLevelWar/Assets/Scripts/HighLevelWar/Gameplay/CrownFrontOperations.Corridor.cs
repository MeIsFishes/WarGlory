using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static partial class CrownFrontOperations
    {
        /// <summary>Query-local movement corridor. Tactical attack/heal positions remain unrestricted.
        /// A displaced unit gets a legal connector back to its remaining route, never to a consumed start.</summary>
        private static HashSet<CrownCell> CorridorReservations(CrownBattleState s,CrownUnitState unit)
        {
            var q=CrownAiSquads.Find(s,unit);if(q==null || q.OperationId<=0)return null;
            var batch=s.Armies[unit.Owner].Ai.AiCampaign?.Operations.Find(b=>b.Id==q.OperationId);
            if(batch==null || batch.Phase!=ECrownOperationPhase.Attacking && !unit.Strategy.Reconnaissance)return null;
            var route=batch.Routes[q.OperationRoute];var policy=Policy(s,unit.Owner);var map=CrownBoardRules.Map(s);var data=CrownBoardRules.UnitData(unit);
            var allowed=SimplePool<HashSet<CrownCell>>.Alloc();allowed.Clear();
            var reserved=SimplePool<HashSet<CrownCell>>.Alloc();reserved.Clear();
            try
            {
                void Around(CrownCell anchor,int radius)
                {
                    var footprint=new CrownUnitFootprint(anchor,data);
                    for(int y=Math.Max(0,footprint.Top-radius);y<=Math.Min(map.Height-1,footprint.Bottom+radius);y++)
                    for(int x=Math.Max(0,footprint.Anchor.X-radius);x<=Math.Min(map.Width-1,footprint.Right+radius);x++)
                    {var cell=new CrownCell(x,y);if(footprint.DistanceTo(cell)<=radius)allowed.Add(cell);}
                }
                foreach(var cell in route.Cells)Around(cell,policy.CorridorWidth);
                foreach(string id in new[]{batch.Source,batch.Target})
                {var b=Building(s,id);Around(b.Anchor,policy.EndpointSharedRadius);foreach(var cell in b.Members)Around(cell,policy.EndpointSharedRadius);}
                bool inside=true;var current=CrownBoardRules.Footprint(unit);
                for(int i=0;i<current.Width*current.Height;i++)inside&=allowed.Contains(current.CellAt(i));
                if(!inside && route.Cells.Count>0)
                {
                    int first=unit.Strategy.WaypointIndex>=route.Waypoints.Count?route.Cells.Count-1:
                        Math.Max(0,unit.Strategy.WaypointIndex*policy.WaypointSpacing-policy.WaypointArrivalRadius);
                    int index=first,distance=int.MaxValue;
                    for(int i=first;i<route.Cells.Count;i++)
                    {int gap=CrownBoardRules.Footprint(unit).DistanceTo(route.Cells[i]);if(gap<distance){index=i;distance=gap;}}
                    var connector=CrownBoardRules.PathBStarQuery(s,unit,unit.Cell,route.Cells[index],ignoreUnitOccupancy:true);
                    if(connector!=null)foreach(var cell in connector)Around(cell,policy.CorridorWidth);
                }
                if(unit.Strategy.AlternativeWaypoint.HasValue)
                {
                    var connector=CrownBoardRules.PathBStarQuery(s,unit,unit.Cell,unit.Strategy.AlternativeWaypoint.Value);
                    if(connector!=null)foreach(var cell in connector)Around(cell,policy.CorridorWidth);
                }
                Around(unit.Cell,0);
                for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
                {var cell=new CrownCell(x,y);if(!allowed.Contains(cell))reserved.Add(cell);}
                return reserved;
            }
            catch{reserved.Clear();reserved.CollectToPool();throw;}
            finally{allowed.Clear();allowed.CollectToPool();}
        }
    }
}
