using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Query-local movement shape; never registered, prebaked or serialized as a unit configuration.</summary>
    public readonly struct CrownNavigationQuery
    {
        public static readonly CrownNavigationQuery Foot=new((int)CrownMovement.Foot,1,1);
        public readonly int Layer,Width,Height;
        public readonly bool ForestPassage;
        public bool IsSingleCell=>Width==1 && Height==1;
        private CrownNavigationQuery(int layer,int width,int height,bool forestPassage=false){Layer=layer;Width=width;Height=height;ForestPassage=forestPassage;}
        public CrownNavigationQuery(ICrownUnitStats unit):this(CrownBattleSystem.IgnoresTerrain(unit)?(int)CrownMovement.Mounted+1:(int)unit.Movement,
            Math.Max(1,unit.FootprintWidth),Math.Max(1,unit.FootprintHeight),CrownAttributeRules.FinalValue(unit,ECrownAttribute.ForestPassage)>0){}
        public CrownUnitFootprint At(CrownCell cell)=>new(cell,Width,Height);
    }

    /// <summary>Battle-owned static map information with versioned disk snapshots; dynamic occupancy is never cached.</summary>
    public sealed partial class CrownNavigationCache
    {
        private CrownMapDefinition map;
        private int revision=-1,width,height;
        private readonly List<(bool present,CrownCell cell,CrownTerrain terrain)> terrain=new();
        private const int TerrainProfileCount=(int)CrownMovement.Mounted+1;
        public CrownMapRuntimeInfo MapInfo {get;private set;}
        private List<CrownCellNavigationLayer> layers=>MapInfo.MovementLayers;
        private List<CrownSettlementNavigationInfo> buildings=>MapInfo.Settlements;
        public int LastExpandedCells {get;internal set;}
        public int BuildCount {get;private set;}
        public int SearchCount {get;private set;}
        public int ArmyCostBuildCount {get;private set;}
        public long ArmyCostCells {get;private set;}

        public static CrownNavigationCache For(CrownBattleState state,bool validate=false)
        {
            var current=CrownBoardRules.Map(state);
            state.Navigation??=new CrownNavigationCache();
            state.Navigation.Ensure(current,state.Revision,validate);
            return state.Navigation;
        }
        private void Ensure(CrownMapDefinition current,int currentRevision,bool validate)
        {
            if(!ReferenceEquals(map,current) || width!=current.Width || height!=current.Height ||
                terrain.Count!=current.Terrain.Count || buildings.Count!=current.Buildings.Count ||
                ((validate || revision!=currentRevision) && !Matches(current)))
            {
                footFields.Clear();
                if(!TryRestore(current))Build(current);
            }
            revision=currentRevision;
        }
        private bool Matches(CrownMapDefinition current)
        {
            for(int i=0;i<terrain.Count;i++)
            {
                var cell=current.Terrain[i];var old=terrain[i];
                if(old.present!=(cell!=null) || cell!=null && (!old.cell.Equals(cell.Cell) || old.terrain!=cell.Terrain))return false;
            }
            for(int i=0;i<buildings.Count;i++)
            {
                var building=current.Buildings[i];var old=buildings[i];
                if(old.Id!=building.Id || old.Cells.Length!=building.Members.Count+1 || !old.Cells[0].Equals(building.Anchor))return false;
                for(int j=0;j<building.Members.Count;j++)if(!old.Cells[j+1].Equals(building.Members[j]))return false;
            }
            return true;
        }
        private void Build(CrownMapDefinition current)
        {
            map=current;width=map.Width;height=map.Height;terrain.Clear();
            MapInfo=new CrownMapRuntimeInfo{Width=width,Height=height,Cells=new CrownCellRuntimeInfo[checked(width*height)]};
            ArmyCostCells=0;LoadedFromDisk=false;dirty=true;
            int count=width*height;
            for(int i=0;i<count;i++)
            {
                var cell=new CrownCell(i%width,i/width);
                int Neighbor(int direction){var next=CrownBoardRules.Neighbor(cell,direction);return map.InBounds(next)?next.Y*width+next.X:-1;}
                MapInfo.Cells[i]=new CrownCellRuntimeInfo{Position=cell,Terrain=CrownTerrain.Plain,SettlementIndex=-1,NearestLandIndex=-1,
                    Right=Neighbor(0),Left=Neighbor(1),Down=Neighbor(2),Up=Neighbor(3)};
            }
            for(int profile=0;profile<=TerrainProfileCount;profile++)
            {
                var layer=new CrownCellNavigationLayer{Costs=new int[count]};
                Array.Fill(layer.Costs,profile==TerrainProfileCount?1:CrownBoardRules.Cost(CrownTerrain.Plain,(CrownMovement)profile));layers.Add(layer);
            }
            foreach(var placement in map.Terrain)
            {
                terrain.Add(placement==null?(false,default,default):(true,placement.Cell,placement.Terrain));
                if(placement==null || !map.InBounds(placement.Cell))continue;
                int index=placement.Cell.Y*width+placement.Cell.X;
                MapInfo.Cells[index].Terrain=placement.Terrain;
                for(int profile=0;profile<TerrainProfileCount;profile++)layers[profile].Costs[index]=CrownBoardRules.Cost(placement.Terrain,(CrownMovement)profile);
            }
            foreach(var building in map.Buildings)
            {
                var cells=new CrownCell[building.Members.Count+1];cells[0]=building.Anchor;building.Members.CopyTo(cells,1);buildings.Add(new CrownSettlementNavigationInfo{Id=building.Id,Cells=cells});
                foreach(var cell in cells)if(map.InBounds(cell))
                {int index=cell.Y*width+cell.X;if(MapInfo.Cells[index].SettlementIndex<0)MapInfo.Cells[index].SettlementIndex=buildings.Count-1;
                    for(int profile=0;profile<TerrainProfileCount;profile++)layers[profile].Costs[index]=1;}
            }
            for(int profile=0;profile<=TerrainProfileCount;profile++)PrepareLayer(layers[profile]);
            for(int i=0;i<count;i++)MapInfo.Cells[i].NearestLandIndex=layers[(int)CrownMovement.Foot].NearestAvailable[i];
            MapInfo.PrepareDrawing();BuildCount++;
        }
        private void PrepareLayer(CrownCellNavigationLayer layer)
        {
            int count=width*height;layer.NearestAvailable=new int[count];layer.Regions=new int[count];
            Array.Fill(layer.NearestAvailable,-1);Array.Fill(layer.Regions,-1);layer.MaximumCost=1;
            var queue=SimplePool<Queue<int>>.Alloc();queue.Clear();
            try
            {
                // Multi-source Manhattan distance transform. Invalid terrain is traversed
                // only for this lookup, never for an actual movement path.
                for(int i=0;i<count;i++)if(layer.Costs[i]>=0)
                {layer.MaximumCost=Math.Max(layer.MaximumCost,layer.Costs[i]);layer.NearestAvailable[i]=i;queue.Enqueue(i);}
                while(queue.Count>0)
                {
                    int current=queue.Dequeue();
                    for(int n=0;n<4;n++){int next=Neighbor(current,n);if(next<0 || layer.NearestAvailable[next]>=0)continue;
                        layer.NearestAvailable[next]=layer.NearestAvailable[current];queue.Enqueue(next);}
                }
                int region=0;
                for(int i=0;i<count;i++)
                {
                    if(layer.Costs[i]<0 || layer.Regions[i]>=0)continue;
                    layer.Regions[i]=region;queue.Enqueue(i);
                    while(queue.Count>0)
                    {
                        int current=queue.Dequeue();
                        for(int n=0;n<4;n++){int next=Neighbor(current,n);if(next<0 || layer.Costs[next]<0 || layer.Regions[next]>=0)continue;
                            layer.Regions[next]=region;queue.Enqueue(next);}
                    }
                    region++;
                }
            }
            finally{queue.Clear();queue.CollectToPool();}
        }
        public bool TryNearestAvailable(ICrownUnitStats unit,CrownCell target,out CrownCell available)
        {
            available=target;if(!map.InBounds(target))return false;
            var query=new CrownNavigationQuery(unit);
            if(query.IsSingleCell)
            {
                int index=layers[query.Layer].NearestAvailable[target.Y*width+target.X];
                if(index<0)return false;available=new CrownCell(index%width,index/width);return true;
            }
            // Large footprints have no map-wide layer. This fallback is only used to project a blocked goal.
            int best=int.MaxValue;
            for(int i=0;i<width*height;i++)
            {
                var cell=new CrownCell(i%width,i/width);int gap=target.Distance(cell);
                if(gap>=best || Cost(query,cell)<0)continue;best=gap;available=cell;
            }
            return best!=int.MaxValue;
        }
        public bool SameRegion(ICrownUnitStats unit,CrownCell first,CrownCell second)
        {
            var query=new CrownNavigationQuery(unit);
            if(Cost(query,first)<0 || Cost(query,second)<0)return false;
            var regions=layers[query.Layer].Regions;
            if(regions[first.Y*width+first.X]!=regions[second.Y*width+second.X])return false;
            if(query.IsSingleCell || first.Equals(second))return true;
            // A single-cell corridor may split a large unit's region. Check only when this optimization is requested.
            var seen=SimplePool<HashSet<int>>.Alloc();var queue=SimplePool<Queue<int>>.Alloc();seen.Clear();queue.Clear();
            try
            {
                int target=second.Y*width+second.X,start=first.Y*width+first.X;queue.Enqueue(start);seen.Add(start);
                while(queue.Count>0)
                {
                    int current=queue.Dequeue();
                    for(int n=0;n<4;n++)
                    {
                        int next=Neighbor(current,n);if(next<0 || seen.Contains(next) || Cost(query,new CrownCell(next%width,next/width))<0)continue;
                        if(next==target)return true;seen.Add(next);queue.Enqueue(next);
                    }
                }
                return false;
            }
            finally{seen.Clear();seen.CollectToPool();queue.Clear();queue.CollectToPool();}
        }
        public int Cost(ICrownUnitStats unit,CrownCell cell)=>Cost(new CrownNavigationQuery(unit),cell);
        public int Cost(CrownNavigationQuery query,CrownCell cell)
        {
            if(!map.InBounds(cell) || query.Width>width-cell.X || query.Height>cell.Y+1)return -1;
            var source=layers[query.Layer].Costs;
            int EntryCost(int index)=>query.ForestPassage && MapInfo.Cells[index].Terrain==CrownTerrain.Forest ? 1 : source[index];
            if(query.IsSingleCell)return EntryCost(cell.Y*width+cell.X);
            int maximum=0;
            for(int dy=0;dy<query.Height;dy++)for(int dx=0;dx<query.Width;dx++)
            {int next=EntryCost((cell.Y-dy)*width+cell.X+dx);if(next<0)return -1;maximum=Math.Max(maximum,next);}
            return maximum;
        }
        public int TerrainCost(CrownMovement movement,CrownCell cell)=>map.InBounds(cell)?layers[(int)movement].Costs[cell.Y*width+cell.X]:-1;
        /// <summary>Borrow the single-cell walking costs used by strategic AI.</summary>
        public IReadOnlyList<int> FootCosts=>layers[(int)CrownMovement.Foot].Costs;
        /// <summary>Prebaked 3x3 army cost numerator, with denominator nine.
        /// A blocked center remains blocked; blocked/outside neighbors add finite formation resistance.</summary>
        public IReadOnlyList<int> ArmyCosts9(int blockedMultiplier=2)
        {
            int profile=(int)CrownMovement.Foot;
            if(layers[profile].ArmyCosts9.TryGetValue(blockedMultiplier,out var cached))return cached;
            long blocked=(long)layers[profile].MaximumCost*blockedMultiplier;
            if(blockedMultiplier<1 || blocked>int.MaxValue/9L)throw new ArgumentOutOfRangeException(nameof(blockedMultiplier));
            var raw=layers[profile].Costs;var values=new int[raw.Length];
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
            {
                int index=y*width+x;if(raw[index]<0){values[index]=-1;continue;}
                int sum=0;
                for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)
                {
                    int nx=x+dx,ny=y+dy;
                    int value=nx<0 || nx>=width || ny<0 || ny>=height?-1:raw[ny*width+nx];
                    sum+=value<0?(int)blocked:value;
                }
                values[index]=sum;
            }
            layers[profile].ArmyCosts9.Add(blockedMultiplier,values);dirty=true;ArmyCostBuildCount++;ArmyCostCells+=values.Length;return values;
        }
        public int Neighbor(int index,int direction) => MapInfo.Cells[index].Neighbor(direction);

        public int[] Distances(ICrownUnitStats unit,List<CrownCell> goals,bool firing,int? minimum=null,int? maximum=null)
            =>Distances(new CrownNavigationQuery(unit),goals,firing,firing?(minimum??unit.MinRange):0,firing?(maximum??unit.MaxRange):0);
        // Terrain-only fields are shared read-only. Bound both the number of goals and retained cell data.
        private readonly Dictionary<(CrownCell goal,bool firing,int minimum,int maximum),int[]> footFields=new();
        public int[] FootDistances(List<CrownCell> goals,bool firing=false,int minimum=0,int maximum=0)
        {
            const int maxFields=32,maxCells=1024*1024/sizeof(int);
            int cells=width*height;
            if(goals.Count!=1 || cells>maxCells)return Distances(CrownNavigationQuery.Foot,goals,firing,minimum,maximum);
            var key=(goals[0],firing,minimum,maximum);
            if(footFields.TryGetValue(key,out var field))return field;
            field=Distances(CrownNavigationQuery.Foot,goals,firing,minimum,maximum);
            if(footFields.Count>=maxFields || (footFields.Count+1)*cells>maxCells)footFields.Clear();
            footFields.Add(key,field);
            return field;
        }
        private int[] Distances(CrownNavigationQuery query,List<CrownCell> goals,bool firing,int minimum,int maximum)
        {
            if(!firing && !query.ForestPassage && query.IsSingleCell && query.Layer==(int)CrownMovement.Foot)
                for(int i=0;i<buildings.Count;i++)
                {
                    var cells=buildings[i].Cells;if(cells.Length!=goals.Count)continue;
                    bool same=true;foreach(var cell in cells)if(!goals.Contains(cell)){same=false;break;}
                    if(same)return BuildingField(i);
                }
            return Search(query,goals,firing,minimum,maximum);
        }
        private int[] Search(CrownNavigationQuery query,IEnumerable<CrownCell> goals,bool firing,int minimum,int range)
        {
            SearchCount++;var distance=new int[width*height];Array.Fill(distance,int.MaxValue);
            var buckets=SimplePool<List<Queue<(int cell,int g)>>>.Alloc();buckets.Clear();
            int bucketCount=layers[query.Layer].MaximumCost+1,pending=0,minimumG=0;
            try
            {
                for(int i=0;i<bucketCount;i++){var queue=SimplePool<Queue<(int cell,int g)>>.Alloc();queue.Clear();buckets.Add(queue);}
                foreach(var goal in goals)
                    for(int y=Math.Max(0,goal.Y-range);y<=Math.Min(height-1,goal.Y+range+query.Height-1);y++)
                    for(int x=Math.Max(0,goal.X-range-query.Width+1);x<=Math.Min(width-1,goal.X+range);x++)
                    {
                        int index=y*width+x,gap=new CrownUnitFootprint(new CrownCell(x,y),query.Width,query.Height).DistanceTo(goal);
                        if(gap>range || firing && gap<minimum || Cost(query,new CrownCell(x,y))<0 || distance[index]==0)continue;
                        distance[index]=0;buckets[0].Enqueue((index,0));pending++;
                    }
                // Integer-cost buckets visit the globally smallest G first, without a heap or open-list scan.
                while(pending>0)
                {
                    var bucket=buckets[minimumG%bucketCount];
                    if(bucket.Count==0){minimumG++;continue;}
                    var current=bucket.Dequeue();pending--;
                    if(distance[current.cell]!=current.g)continue;
                    int value=current.g+Cost(query,new CrownCell(current.cell%width,current.cell/width));
                    for(int n=0;n<4;n++)
                    {
                        int next=Neighbor(current.cell,n);if(next<0 || Cost(query,new CrownCell(next%width,next/width))<0 || value>=distance[next])continue;
                        distance[next]=value;buckets[value%bucketCount].Enqueue((next,value));pending++;
                    }
                }
                return distance;
            }
            finally
            {
                foreach(var queue in buckets){queue.Clear();queue.CollectToPool();}
                buckets.Clear();buckets.CollectToPool();
            }
        }

        /// <summary>Borrow an existing static G field as an admissible lower bound to a cell inside its building.
        /// B* never builds a map-wide field just to serve one immediate request.</summary>
        public int[] CachedLowerBounds(ICrownUnitStats unit,CrownCell target)
        {
            var query=new CrownNavigationQuery(unit);
            if(query.ForestPassage || !query.IsSingleCell || query.Layer!=(int)CrownMovement.Foot)return null;
            for(int i=0;i<buildings.Count;i++)
                if(Array.IndexOf(buildings[i].Cells,target)>=0)return buildings[i].GField;
            return null;
        }
        public int[] BuildingField(int target)
        {
            var site=buildings[target];
            if(site.GField==null){site.GField=Search(CrownNavigationQuery.Foot,site.Cells,false,0,0);dirty=true;}
            return site.GField;
        }
        private CrownSettlementConnections BuildingRow(int target)
        {
            var site=buildings[target];if(site.Connections!=null)return site.Connections;
            var field=BuildingField(target);var distances=new int[buildings.Count];var order=new int[buildings.Count];
            for(int source=0;source<buildings.Count;source++)
            {
                int best=int.MaxValue;foreach(var cell in buildings[source].Cells)if(map.InBounds(cell))best=Math.Min(best,field[cell.Y*width+cell.X]);
                distances[source]=best;order[source]=source;
            }
            Array.Sort(order,(a,b)=>distances[a]!=distances[b]?distances[a].CompareTo(distances[b]):a.CompareTo(b));
            site.Connections=new CrownSettlementConnections{Distances=distances,Order=order};dirty=true;return site.Connections;
        }
        public int BuildingDistance(int source,int target)=>BuildingRow(target).Distances[source];
        public int NearestBuildingDistance(CrownBattleState state,int target,int owner)
        {
            var row=BuildingRow(target);
            foreach(int source in row.Order)
            {
                if(row.Distances[source]==int.MaxValue)break;
                var building=state.Buildings.Find(b=>b.Id==buildings[source].Id);
                if(building!=null && building.Owner==owner)return row.Distances[source];
            }
            return int.MaxValue;
        }
        public int NearestBuilding(int target)
        {
            var row=BuildingRow(target);
            foreach(int source in row.Order)if(source!=target && row.Distances[source]!=int.MaxValue)return source;
            return -1;
        }
    }
}
