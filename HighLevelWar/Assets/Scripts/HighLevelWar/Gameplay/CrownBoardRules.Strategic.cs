using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public struct CrownPathMetrics { public long Cost;public int Steps;public CrownCell Endpoint; }
    public static partial class CrownBoardRules
    {
        /// <summary>One A* implementation for ordinary and static multi-endpoint queries.
        /// Added entry costs affect G only. Static queries never inspect units or fog.</summary>
        public static List<CrownCell> PathAStarQuery(CrownBattleState s,ICrownUnitStats data,
            IReadOnlyList<CrownCell> starts,IReadOnlyList<CrownCell> goals,int budget=int.MaxValue,
            CrownUnitState unit=null,ISet<CrownCell> reserved=null,bool nearestReachable=false,
            bool ignoreUnitOccupancy=true,IReadOnlyDictionary<CrownCell,int> entryCosts=null,bool countSteps=false,
            IReadOnlyList<int> stepCosts=null,int minimumStepCost=1)
            =>PathAStarQuery(s,new CrownNavigationQuery(data),starts,goals,budget,unit,reserved,nearestReachable,
                ignoreUnitOccupancy,entryCosts,countSteps,stepCosts,minimumStepCost);
        public static List<CrownCell> PathAStarQuery(CrownBattleState s,CrownNavigationQuery query,
            IReadOnlyList<CrownCell> starts,IReadOnlyList<CrownCell> goals,int budget=int.MaxValue,
            CrownUnitState unit=null,ISet<CrownCell> reserved=null,bool nearestReachable=false,
            bool ignoreUnitOccupancy=true,IReadOnlyDictionary<CrownCell,int> entryCosts=null,bool countSteps=false,
            IReadOnlyList<int> stepCosts=null,int minimumStepCost=1)
        {
            if(starts==null || starts.Count==0 || goals==null || goals.Count==0)return null;
            var nav=CrownNavigationCache.For(s);var map=Map(s);
            if(minimumStepCost<1)throw new ArgumentOutOfRangeException(nameof(minimumStepCost));
            if(stepCosts!=null && (stepCosts.Count!=map.Width*map.Height || countSteps))throw new ArgumentException("Invalid A* cost layer",nameof(stepCosts));
            var costs=SimplePool<Dictionary<CrownCell,int>>.Alloc();
            var parents=SimplePool<Dictionary<CrownCell,CrownCell>>.Alloc();
            var open=SimplePool<List<CrownCell>>.Alloc();var sources=SimplePool<HashSet<CrownCell>>.Alloc();
            int Distance(CrownCell cell){int d=int.MaxValue;foreach(var goal in goals)d=Math.Min(d,cell.Distance(goal));return d;}
            bool canFlyOver=!ignoreUnitOccupancy && unit!=null && CanFlyOverUnits(UnitData(unit));
            bool Occupied(CrownCell cell,bool transit)=>!ignoreUnitOccupancy && (!transit || !canFlyOver) && Occupant(s,unit,cell,transit,true)!=null;
            bool Free(CrownCell cell)=>nav.Cost(query,cell)>=0 && !query.At(cell).Intersects(reserved) && !Occupied(cell,false);
            try
            {
                costs.Clear();parents.Clear();open.Clear();sources.Clear();
                foreach(var source in starts)if(map.InBounds(source) && nav.Cost(query,source)>=0 && sources.Add(source))
                {costs[source]=0;open.Add(source);}
                CrownCell? endpoint=null;int nearestDistance=int.MaxValue,nearestCost=int.MaxValue;
                while(open.Count>0)
                {
                    int best=0;
                    for(int i=1;i<open.Count;i++)
                    {
                        long f=(long)costs[open[i]]+(long)Distance(open[i])*minimumStepCost,prior=(long)costs[open[best]]+(long)Distance(open[best])*minimumStepCost;
                        if(f<prior || f==prior && (open[i].Y<open[best].Y || open[i].Y==open[best].Y && open[i].X<open[best].X))best=i;
                    }
                    var cell=open[best];open.RemoveAt(best);int distance=Distance(cell),cost=costs[cell];
                    if((nearestReachable || distance==0) && Free(cell) &&
                        (distance<nearestDistance || distance==nearestDistance && (cost<nearestCost || cost==nearestCost &&
                        (!endpoint.HasValue || cell.Y<endpoint.Value.Y || cell.Y==endpoint.Value.Y && cell.X<endpoint.Value.X))))
                    {endpoint=cell;nearestDistance=distance;nearestCost=cost;}
                    if(distance==0 && Free(cell))break;
                    for(int n=0;n<4;n++)
                    {
                        int index=nav.Neighbor(cell.Y*map.Width+cell.X,n);if(index<0)continue;
                        var next=new CrownCell(index%map.Width,index/map.Width);int step=nav.Cost(query,next);
                        if(step<0 || query.At(next).Intersects(reserved) || Occupied(next,true))continue;
                        int queryStep=countSteps?1:stepCosts==null?step:stepCosts[index];
                        if(queryStep<minimumStepCost)throw new ArgumentOutOfRangeException(nameof(stepCosts),"A* entry cost is below its declared heuristic bound");
                        int extra=entryCosts!=null && entryCosts.TryGetValue(next,out int value)?value:0;
                        if(extra<0)throw new ArgumentOutOfRangeException(nameof(entryCosts));
                        long total=(long)cost+queryStep+extra;
                        if(total>budget)continue;
                        if(costs.TryGetValue(next,out int old) && old<=total)continue;
                        costs[next]=(int)total;parents[next]=cell;if(!open.Contains(next))open.Add(next);
                    }
                }
                if(!endpoint.HasValue)return null;
                var path=new List<CrownCell>();var at=endpoint.Value;path.Add(at);
                while(parents.TryGetValue(at,out var previous)){at=previous;path.Add(at);}
                path.Reverse();
                // Ordinary paths exclude their source; static queries retain it for topology tracing.
                if(unit!=null && path.Count>0)path.RemoveAt(0);
                return path;
            }
            finally{costs.Clear();costs.CollectToPool();parents.Clear();parents.CollectToPool();open.Clear();open.CollectToPool();sources.Clear();sources.CollectToPool();}
        }

        /// <summary>Full B* continuation from a candidate anchor, with the same probing semantics as Path.</summary>
        public static List<CrownCell> PathBStarQuery(CrownBattleState s,CrownUnitState unit,CrownCell origin,
            CrownCell goal,int budget=int.MaxValue,ISet<CrownCell> reserved=null,bool nearestReachable=false,bool ignoreUnitOccupancy=false,int arrivalRadius=0,bool footprintRange=false)
        {
            var search=ObjectPool<CrownBStarSearch>.Alloc();
            try{return search.Find(s,unit,goal,budget,reserved,nearestReachable,origin,ignoreUnitOccupancy,arrivalRadius,footprintRange);}
            finally{search.CollectToPool();}
        }
        /// <summary>Measures the same B* result without allocating a path list for a score-only query.</summary>
        public static bool MeasureBStar(CrownBattleState s,CrownUnitState unit,CrownCell origin,CrownCell goal,out CrownPathMetrics result,
            int budget=int.MaxValue,ISet<CrownCell> reserved=null,bool nearestReachable=false,bool ignoreUnitOccupancy=false,int arrivalRadius=0,bool footprintRange=false)
        {
            var search=ObjectPool<CrownBStarSearch>.Alloc();
            try
            {
                search.Find(s,unit,goal,budget,reserved,nearestReachable,origin,ignoreUnitOccupancy,arrivalRadius,footprintRange,false);
                return search.TryMeasure(out result);
            }
            finally{search.CollectToPool();}
        }
        public static long PathCost(CrownBattleState s,ICrownUnitStats data,IReadOnlyList<CrownCell> path,bool includesStart=false)
            =>PathCost(s,new CrownNavigationQuery(data),path,includesStart);
        public static long PathCost(CrownBattleState s,CrownNavigationQuery query,IReadOnlyList<CrownCell> path,bool includesStart=false)
        {
            if(path==null)return long.MaxValue;long cost=0;var nav=CrownNavigationCache.For(s);
            for(int i=includesStart?1:0;i<path.Count;i++){int step=nav.Cost(query,path[i]);if(step<0)return long.MaxValue;cost+=step;}
            return cost;
        }
    }
}
