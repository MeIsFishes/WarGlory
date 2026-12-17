using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    // Rebuilt for one mover. Never store this in the static terrain cache.
    internal sealed class CrownMovementOccupancy
    {
        private const byte Occupied=1,Enemy=2;
        private byte[] cells=Array.Empty<byte>();
        private int width;

        public void Rebuild(CrownBattleState state,CrownUnitState mover)
        {
            var map=CrownBoardRules.Map(state);
            width=map.Width;
            int length=width*map.Height;
            if(cells.Length<length)cells=new byte[length];else Array.Clear(cells,0,length);
            if(!state.UntrackedUnitPositions)state.Occupancy.Read(state,map);
            for(int i=0;i<state.Units.Count;i++)
            {
                var other=state.Units[i];
                if(other==mover || state.HpAt(i)<=0)continue;
                var footprint=state.UntrackedUnitPositions?CrownBoardRules.Footprint(other):state.Occupancy.Body(i,other);
                byte flags=CrownTeamRules.SameTeam(state,state.OwnerAt(i),mover.Owner)?Occupied:(byte)(Occupied|Enemy);
                int left=Math.Max(0,footprint.Anchor.X),right=Math.Min(width-1,footprint.Right);
                int bottom=Math.Min(map.Height-1,footprint.Bottom);
                for(int y=Math.Max(0,footprint.Top);y<=bottom;y++)
                    for(int x=left;x<=right;x++)cells[y*width+x]|=flags;
            }
        }

        // Navigation admits only anchors with room for the whole footprint.
        public bool Blocks(CrownUnitFootprint footprint,bool enemiesOnly)
        {
            byte mask=enemiesOnly?Enemy:Occupied;
            for(int y=footprint.Top;y<=footprint.Bottom;y++)
                for(int x=footprint.Anchor.X;x<=footprint.Right;x++)
                    if((cells[y*width+x]&mask)!=0)return true;
            return false;
        }
    }

    // A slot stores the unit's list index + 1. During transit two units may share a
    // cell, so mark just that cell ambiguous and resolve it in original list order.
    internal struct CrownBattleOccupancy
    {
        private int[] slots;
        private CrownUnitFootprint[] bodies;
        internal CrownUnitFootprint Body(int index,CrownUnitState unit)
        {
            if(index<count && bodies[index].Width>0 && bodies[index].Anchor.Equals(unit.Cell))return bodies[index];
            return CrownBoardRules.Footprint(unit);
        }
        private int width,height,count;

        internal void Invalidate()=>count=-1;

        internal int[] Read(CrownBattleState state,CrownMapDefinition map)
        {
            var units=state.Units;
            if(slots!=null && count==units.Count && width==map.Width && height==map.Height)return slots;
            int length=checked(map.Width*map.Height);
            if(slots==null || slots.Length<length)slots=new int[length];
            else Array.Clear(slots,0,length);
            width=map.Width;height=map.Height;
            if(bodies==null || bodies.Length<units.Count)bodies=new CrownUnitFootprint[Math.Max(8,units.Count*2)];
            for(int i=0;i<units.Count;i++)
            {
                var unit=units[i];
                if(unit.Hp<=0){bodies[i]=default;continue;}
                var body=bodies[i]=CrownBoardRules.Footprint(unit);
                for(int y=Math.Max(0,body.Top);y<=Math.Min(height-1,body.Bottom);y++)
                for(int x=Math.Max(0,body.Anchor.X);x<=Math.Min(width-1,body.Right);x++)
                {
                    int index=y*width+x;
                    slots[index]=slots[index]==0?i+1:-1;
                }
            }
            count=units.Count;
            return slots;
        }
    }

    public static partial class CrownBoardRules
    {
        private static readonly Unity.Profiling.ProfilerMarker reachableMarker=new("HighLevelWar.Logic.Reachable");
        public static CrownMapDefinition Map(CrownBattleState s)
        {
            if(s.ActiveMap==null || s.ActiveMap.Id!=s.MapId)s.ActiveMap=CrownSetupRules.ActiveMap(DataApi.GetData<CrownMapCatalogData>().Find(s.MapId),s.Armies);
            return s.ActiveMap;
        }
        public static CrownUnitStats UnitData(CrownUnitState u) => CrownAttributeRules.ForUnit(u);
        public static CrownUnitFootprint Footprint(CrownUnitState unit) => Footprint(unit,unit.Cell);
        public static CrownUnitFootprint Footprint(CrownUnitState unit,CrownCell anchor) => new(anchor,unit.AttributesReady?unit.Attributes:UnitData(unit));
        internal static bool HorizontalFacing(bool left,float deltaX)=>deltaX==0?left:deltaX<0;
        internal static void FaceHorizontally(CrownUnitState unit,float deltaX)
        {
            if(deltaX!=0)unit.FacingLeft=CrownUnitModelRules.Poses(UnitData(unit).VisualId).ResolveFacing(HorizontalFacing(unit.FacingLeft,deltaX));
        }
        internal static void FaceToward(CrownUnitState unit,CrownUnitState target)
            =>FaceHorizontally(unit,Footprint(target).Center.x-Footprint(unit).Center.x);
        public static CrownUnitState UnitAt(CrownBattleState s,CrownCell c)
            =>Occupant(s,null,new CrownUnitFootprint(c),false);
        public static int Distance(CrownUnitState a,CrownCell origin,CrownUnitState b)=>Footprint(a,origin).DistanceTo(Footprint(b));
        internal static bool CanTraverseEnemyUnits(ICrownUnitStats unit)
            =>(unit.Tags&ECrownUnitTag.Flying)!=0 || (unit.TagFlags&CrownUnitFlags.TraverseEnemies)!=0;
        public static CrownUnitState Occupant(CrownBattleState s,CrownUnitState unit,CrownCell anchor,bool enemiesOnly=false)
            =>Occupant(s,unit,Footprint(unit,anchor),enemiesOnly);

        private static CrownUnitState Occupant(CrownBattleState s,CrownUnitState unit,CrownUnitFootprint footprint,bool enemiesOnly)
        {
            var map=s.ActiveMap;
            if(!s.UntrackedUnitPositions && s.Units.Count>1 && map!=null && footprint.InBounds(map))
            {
                var slots=s.Occupancy.Read(s,map);
                int first=int.MaxValue;
                for(int y=footprint.Top;y<=footprint.Bottom;y++)
                for(int x=footprint.Anchor.X;x<=footprint.Right;x++)
                {
                    int slot=slots[y*map.Width+x];
                    if(slot<0)return ScanOccupant(s,unit,footprint,enemiesOnly);
                    if(slot==0 || slot>=first)continue;
                    var other=s.Units[slot-1];
                    if(other!=unit && other.Hp>0 && (!enemiesOnly || !CrownTeamRules.SameTeam(s,other.Owner,unit.Owner)))
                        first=slot;
                }
                return first==int.MaxValue?null:s.Units[first-1];
            }
            return ScanOccupant(s,unit,footprint,enemiesOnly);
        }

        private static CrownUnitState ScanOccupant(CrownBattleState s,CrownUnitState unit,CrownUnitFootprint footprint,bool enemiesOnly)
        {
            foreach(var other in s.Units)
                if(other!=unit && other.Hp>0 && (!enemiesOnly || !CrownTeamRules.SameTeam(s,other.Owner,unit.Owner)) &&
                    footprint.Overlaps(Footprint(other)))return other;
            return null;
        }
        public static int FootprintCost(CrownBattleState s,ICrownUnitStats data,CrownCell anchor)
            =>CrownNavigationCache.For(s).Cost(data,anchor);
        public static int FootprintCost(CrownMapDefinition map,ICrownUnitStats data,CrownCell anchor)
        {
            var footprint=new CrownUnitFootprint(anchor,data);if(!footprint.InBounds(map))return -1;
            int maximum=0;for(int i=0;i<footprint.Width*footprint.Height;i++)
            {int cost=CrownBattleSystem.TerrainMovementCost(map,data,footprint.CellAt(i));if(cost<0)return -1;maximum=Math.Max(maximum,cost);}
            return maximum;
        }
        public static CrownBuildingDefinition BuildingAt(CrownBattleState s,CrownCell c)
        {var map=Map(s);if(!map.InBounds(c))return null;int index=CrownNavigationCache.For(s).MapInfo.Cells[c.Y*map.Width+c.X].SettlementIndex;return index<0?null:map.Buildings[index];}
        public static CrownBuildingDefinition BuildingUnder(CrownBattleState s,CrownUnitState unit,CrownCell anchor)
        {
            if(unit==null)return null;var primary=BuildingAt(s,anchor);if(primary!=null)return primary;
            var footprint=Footprint(unit,anchor);foreach(var building in Map(s).Buildings)if(footprint.Intersects(building))return building;
            return null;
        }
        public static CrownBuildingState Building(CrownBattleState s,string id) => s.Buildings.Find(b=>b.Id==id);
        internal static string SettlementEntryProblem(CrownBattleState state,int owner,CrownUnitFootprint footprint)
        {
            var buildings=Map(state).Buildings;
            for(int i=0;i<state.Buildings.Count;i++)
                if(CrownSettlementDefenseRules.Blocks(state,owner,i) && footprint.Intersects(buildings[i]))
                    return CrownSettlementDefenseRules.NoEntryKey;
            return CrownMythicRitualRules.BlocksEntry(state,owner,footprint)?CrownMythicRitualRules.NoEntryKey:null;
        }
        public static int TerrainArmor(CrownBattleState s,CrownCell c)
        {
            if(BuildingAt(s,c)!=null) return 0;
            var map=Map(s);if(!map.InBounds(c))return 0;
            switch(CrownNavigationCache.For(s).MapInfo.Cells[c.Y*map.Width+c.X].Terrain) { case CrownTerrain.Forest:return 2; case CrownTerrain.Hill:return 1; case CrownTerrain.Mountain:return 3; default:return 0; }
        }
        public static int TerrainArmor(CrownBattleState s,CrownUnitState unit)=>TerrainArmor(s,unit,unit.Cell);
        public static int TerrainArmor(CrownBattleState s,CrownUnitState unit,CrownCell anchor)
        {
            if(Footprint(unit).IsMultiCell || CrownBattleSystem.IgnoresTerrain(UnitData(unit)))return 0;
            return TerrainArmor(s,anchor);
        }
        public static CrownBuildingDefinition FriendlyBuilding(CrownBattleState s,CrownUnitState unit)
            =>FriendlyBuilding(s,unit,unit.Cell);
        public static CrownBuildingDefinition FriendlyBuilding(CrownBattleState s,CrownUnitState unit,CrownCell anchor)
        {
            if(unit.Owner<0)return null;
            var building=BuildingAt(s,anchor);
            if(building==null)return null;
            int owner=Building(s,building.Id)?.Owner??-2;
            if(!CrownTeamRules.SameTeam(s,owner,unit.Owner))return null;
            return building;
        }
        public static int BuildingArmor(CrownBattleState s,CrownUnitState u)
            =>BuildingArmor(s,u,u.Cell);
        public static int BuildingArmor(CrownBattleState s,CrownUnitState u,CrownCell anchor)
        {
            if(Footprint(u).IsMultiCell || CrownBattleSystem.IgnoresTerrain(UnitData(u)))return 0;
            var building=FriendlyBuilding(s,u,anchor);
            if(building==null)return 0;
            var r=DataApi.GetData<CrownRulesData>();
            var garrison=building.Headquarters?null:CrownTechnologyRules.Capability(s,u.Owner,UnitData(u),"GarrisonArmor");
            return checked(r.VillageArmor+(garrison?.EffectAmount??0));
        }
        public static int AreaRegeneration(CrownBattleState s,CrownUnitState unit,bool nextOwnTurn=false)
        {
            int territoryHealing=0;
            if(unit.Owner>=0 && s.Territory!=null)
            {
                int amount=CrownTechnologyRules.Capability(s,unit.Owner,UnitData(unit),"TerritoryRegeneration")?.EffectAmount??0;
                if(amount>0)
                {
                    var footprint=Footprint(unit);
                    for(int i=0;i<footprint.Width*footprint.Height;i++)
                        if(s.Territory.OwnerAt(footprint.CellAt(i))==unit.Owner){territoryHealing=amount;break;}
                }
            }
            // Multiple cells/buildings grant the settlement benefit only once.
            foreach(var building in Map(s).Buildings)
                if(Footprint(unit).Intersects(building) && CrownTeamRules.SameTeam(s,
                    nextOwnTurn?CrownActionRules.NextHolding(s,building,unit.Owner).Owner:Building(s,building.Id)?.Owner??-2,unit.Owner))
                    return checked(territoryHealing+DataApi.GetData<CrownRulesData>().VillageRegeneration);
            return territoryHealing;
        }
        public static int Cost(CrownBattleState s,CrownCell c,CrownMovement movement)
            =>CrownNavigationCache.For(s).TerrainCost(movement,c);
        public static int Cost(CrownMapDefinition map,CrownCell c,CrownMovement movement)
        {
            if(!map.InBounds(c)) return -1;
            if(map.Buildings.Exists(b=>b.Contains(c))) return 1;
            return Cost(map.BaseTerrain(c),movement);
        }
        internal static int Cost(CrownTerrain terrain,CrownMovement movement)
        {
            switch(terrain)
            {
                case CrownTerrain.Water:return -1;
                case CrownTerrain.Forest:return movement==CrownMovement.Mounted?3:2;
                case CrownTerrain.Mountain:return -1;
                case CrownTerrain.Shoal:return movement==CrownMovement.Mounted?3:2;
                case CrownTerrain.Hill:return -1;
                case CrownTerrain.Plain:return 1;
                default:return 1;
            }
        }
        /// <summary>Planning may override movement and ignore future unit occupancy.
        /// Committed paths always use ValidatePath and ordinary occupancy rules.</summary>
        public static Dictionary<CrownCell,int> Reachable(CrownBattleState s,CrownUnitState u,out Dictionary<CrownCell,CrownCell> parents,int? movementBudget=null,bool ignoreUnitOccupancy=false,ISet<CrownCell> reserved=null)
        {
            parents=new Dictionary<CrownCell,CrownCell>();
            return ReachableCosts(s,u,null,parents,movementBudget,ignoreUnitOccupancy,reserved);
        }

        internal static Dictionary<CrownCell,int> ReachableCosts(CrownBattleState s,CrownUnitState u,CrownMovementOccupancy occupancy=null,
            Dictionary<CrownCell,CrownCell> parents=null,int? movementBudget=null,bool ignoreUnitOccupancy=false,ISet<CrownCell> reserved=null)
        {
            using var work=ObjectPool<CrownReachableSearch>.Alloc();
            FillReachable(work,s,u,movementBudget,occupancy,parents,ignoreUnitOccupancy,reserved);
            var result=new Dictionary<CrownCell,int>(work.Count);
            foreach(var cell in work.Keys)result.Add(cell,work[cell]);
            return result;
        }

        internal static CrownReachableSearch ReachableCells(CrownBattleState s,CrownUnitState u,int? movementBudget=null,
            bool ignoreUnitOccupancy=false,ISet<CrownCell> reserved=null,CrownCell[] predecessors=null)
        {
            var work=ObjectPool<CrownReachableSearch>.Alloc();
            try{FillReachable(work,s,u,movementBudget,ignoreUnitOccupancy:ignoreUnitOccupancy,reserved:reserved,predecessors:predecessors);return work;}
            catch{work.CollectToPool();throw;}
        }

        internal static void FillReachable(CrownReachableSearch work,CrownBattleState s,CrownUnitState u,int? movementBudget=null,
            CrownMovementOccupancy occupancy=null,Dictionary<CrownCell,CrownCell> parents=null,bool ignoreUnitOccupancy=false,ISet<CrownCell> reserved=null,CrownCell[] predecessors=null)
        {
            using var profile=reachableMarker.Auto();
            var data=UnitData(u);bool ignoreTransitOccupancy=ignoreUnitOccupancy || CanTraverseEnemyUnits(data);
            var shape=new CrownNavigationQuery(data);var navigation=CrownNavigationCache.For(s);var map=Map(s);
            work.Reset(map,u.Cell);
            if(!map.InBounds(u.Cell))return;
            var pending=work.Pending;var distance=work.Distance;
            int size=1,origin=u.Cell.Y*map.Width+u.Cell.X,budget=movementBudget??MovementRemaining(u);
            pending[0]=origin;distance[origin]=0;
            while(size>0)
            {
                int best=0; for(int i=1;i<size;i++) if(distance[pending[i]]<distance[pending[best]]) best=i;
                int index=pending[best];
                // Keep FIFO ordering on ties, including when a pending cost decreases.
                size--;if(best<size)Array.Copy(pending,best+1,pending,best,size-best);
                var c=new CrownCell(index%map.Width,index/map.Width);
                for(int n=0;n<4;n++)
                {
                    int nextIndex=navigation.Neighbor(index,n);if(nextIndex<0)continue;
                    var next=new CrownCell(nextIndex%map.Width,nextIndex/map.Width);int cost=navigation.Cost(shape,next);
                    if(cost<0 || (long)distance[index]+cost>budget)continue;
                    int total=distance[index]+cost;
                    int old=distance[nextIndex];if(old>=0 && old<=total)continue;
                    var footprint=shape.At(next);
                    if(footprint.Intersects(reserved) || SettlementEntryProblem(s,u.Owner,footprint)!=null)continue;
                    if(!ignoreTransitOccupancy && (occupancy!=null?occupancy.Blocks(footprint,true):Occupant(s,u,footprint,true)!=null))continue;
                    if(parents!=null)parents[next]=c;
                    if(predecessors!=null)predecessors[nextIndex]=c;
                    distance[nextIndex]=total;
                    if(old<0){pending[size++]=nextIndex;work.Keys.Add(next);}
                }
            }
        }
        public static int MovementRemaining(CrownUnitState unit)
        {
            return unit.Acted || CrownChannelRules.BlocksActions(unit) || CrownSummonRules.ActionBlocked(unit) || CrownBuffRules.IsFrozen(unit)?0:(int)Math.Clamp((long)UnitData(unit).Move+unit.TemporaryMove-unit.MovementSpent,0,int.MaxValue);
        }
        public static int MovementTotal(CrownUnitState unit,int bonus=0)
            =>(int)Math.Clamp((long)UnitData(unit).Move+unit.TemporaryMove+bonus,0,int.MaxValue);
        public static CrownCell Neighbor(CrownCell c,int n) => new(c.X+(n==0?1:n==1?-1:0),c.Y+(n==2?1:n==3?-1:0));
        /// <summary>Immediate B*: direct target probes, obstacle branches and deferred recovery.
        /// Returns the first affordable route; it does not promise a minimum-cost route.</summary>
        public static List<CrownCell> Path(CrownBattleState s,CrownUnitState u,CrownCell destination,int? movementBudget=null,ISet<CrownCell> reserved=null,bool nearestReachable=false)
        {
            var search=ObjectPool<CrownBStarSearch>.Alloc();
            try{return search.Find(s,u,destination,movementBudget??MovementRemaining(u),reserved,nearestReachable,limitToMovementFrontier:true);}
            finally{search.CollectToPool();}
        }
        public static List<CrownCell> PathAStar(CrownBattleState s,CrownUnitState u,CrownCell destination,int? movementBudget=null,ISet<CrownCell> reserved=null,bool nearestReachable=false)
            => PathAStarQuery(s,UnitData(u),new[]{u.Cell},new[]{destination},movementBudget??MovementRemaining(u),
                u,reserved,nearestReachable,false,null);
        public static bool AttackPosition(CrownBattleState s,CrownUnitState unit,CrownUnitState target,out CrownCell origin,string attackId=null,bool healing=false,ISet<CrownCell> reserved=null)
        {
            origin=unit.Cell;
            string Error(CrownCell cell)=>healing?CrownHealingRules.Error(s,unit,cell,target,attackId):CrownCombatRules.AttackError(s,unit,cell,target,attackId);
            if(!Footprint(unit,origin).Intersects(reserved) && Error(origin)==null)return true;
            if(target==null || (healing?!CrownTeamRules.SameTeam(s,target.Owner,unit.Owner):!CrownTeamRules.IsEnemy(s,target.Owner,unit.Owner)))return false;
            using var cells=ReachableCells(s,unit,reserved:reserved);int best=int.MaxValue;bool found=false;
            foreach(var pair in cells)
            {
                if(pair.Value>best || Occupant(s,unit,pair.Key)!=null || Error(pair.Key)!=null)continue;
                if(pair.Value==best && (pair.Key.Y>origin.Y || pair.Key.Y==origin.Y && pair.Key.X>=origin.X))continue;
                best=pair.Value;origin=pair.Key;found=true;
            }
            return found;
        }
        public static string ValidatePath(CrownBattleState s,CrownUnitState u,List<CrownCell> path,CrownCell destination)
        {
            if(CrownBuffRules.IsFrozen(u) && (path?.Count>0 || !destination.Equals(u.Cell)))return BbxCommon.LocApi.GetLocText("CROWN_STATUS_FROZEN_DESC");
            if((CrownChannelRules.BlocksActions(u) || CrownSummonRules.ActionBlocked(u)) && (path?.Count>0 || !destination.Equals(u.Cell)))return BbxCommon.LocApi.GetLocText("CROWN_CHANNEL_BUSY");
            var d=UnitData(u);bool canTraverse=CanTraverseEnemyUnits(d);var c=u.Cell;int budget=MovementRemaining(u);
            if(path==null) return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0158");
            foreach(var next in path)
            {
                string entryProblem=SettlementEntryProblem(s,u.Owner,new CrownUnitFootprint(next,d));
                if(entryProblem!=null)return LocApi.GetLocText(entryProblem);
                int cost=FootprintCost(s,d,next);
                if(c.Distance(next)!=1 || cost<0 || (budget-=cost)<0) return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0159");
                if(!canTraverse && Occupant(s,u,next,true)!=null) return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0160");
                c=next;
            }
            if(!c.Equals(destination)) return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0161");
            if(FootprintCost(s,d,c)<0)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0162");
            return Occupant(s,u,c)!=null?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0163"):null;
        }
    }
    // Only coordinates leave the search. Distances are scratch data used by planners during this lease.
    internal sealed class CrownReachableSearch : PooledObject,IDisposable
    {
        internal int[] Pending=Array.Empty<int>(),Distance=Array.Empty<int>();
        internal readonly List<CrownCell> Keys=new();
        private int width,height;
        private CrownCell origin;
        internal int Count=>Keys.Count;
        internal bool ContainsKey(CrownCell cell)=>cell.Equals(origin) ||
            (uint)cell.X<(uint)width && (uint)cell.Y<(uint)height && Distance[cell.Y*width+cell.X]>=0;
        internal int this[CrownCell cell]=>cell.Equals(origin)?0:Distance[cell.Y*width+cell.X];
        internal void Reset(CrownMapDefinition map,CrownCell origin)
        {
            width=map.Width;height=map.Height;
            int count=checked(width*map.Height);
            if(Distance.Length<count){Pending=new int[count];Distance=new int[count];}
            Array.Fill(Distance,-1,0,count);this.origin=origin;Keys.Clear();Keys.Add(origin);
        }
        public Enumerator GetEnumerator()=>new(this);
        internal struct Enumerator
        {
            private readonly CrownReachableSearch search;
            private int index;
            internal Enumerator(CrownReachableSearch search){this.search=search;index=-1;}
            public bool MoveNext()=>++index<search.Count;
            public KeyValuePair<CrownCell,int> Current
            {
                get{var cell=search.Keys[index];return new KeyValuePair<CrownCell,int>(cell,search[cell]);}
            }
        }
        public void Dispose()=>CollectToPool();
        protected override void OnCollect()=>Keys.Clear();
    }

    /// <summary>Pooled per-query workspace. Arrays survive collection; battle and unit references do not.</summary>
    internal sealed class CrownBStarSearch : PooledObject
    {
        private int[] marks=Array.Empty<int>(),g=Array.Empty<int>(),parent=Array.Empty<int>();
        private const byte Occupied=1,Blocked=2;
        private byte[] obstacles=Array.Empty<byte>();
        private CrownNavigationQuery shape;
        private CrownMapDefinition map;
        private CrownCell anchor;
        private readonly Queue<(int cell,int cost)> branches=new(),recovery=new();
        private int stamp,width,height;
        private int[] lowerBounds;
        private ICrownUnitStats data;
        private CrownNavigationCache navigation;
        private ISet<CrownCell> reserved;
        private CrownCell goal;
        private int budget,endpoint,nearestDistance,nearestCost,start;
        private bool nearest,footprintRange;
        private int arrivalRadius;
        protected override void OnCollect()
        {map=null;data=null;navigation=null;reserved=null;lowerBounds=null;branches.Clear();recovery.Clear();}
        private CrownCell Cell(int index)=>new(index%width,index/width);
        private bool Free(int index)=>(obstacles[index]&Occupied)==0 && !shape.At(Cell(index)).Intersects(reserved);
        private int Step(int index)
        {
            if(index<0 || (obstacles[index]&Blocked)!=0)return -1;
            return navigation.Cost(shape,Cell(index));
        }
        private void Consider(int index,int cost)
        {
            var cell=Cell(index);int distance=footprintRange?shape.At(cell).DistanceTo(goal):cell.Distance(goal);
            if(!Free(index) || (!nearest && distance>arrivalRadius))return;
            if(distance<nearestDistance || distance==nearestDistance && (cost<nearestCost || cost==nearestCost && (endpoint<0 || index<endpoint)))
            {endpoint=index;nearestDistance=distance;nearestCost=cost;}
        }
        private bool Admit(int index,int cost,int from)
        {
            if(!nearest && ((long)cost+Math.Max(0,Cell(index).Distance(goal)-arrivalRadius)>budget || lowerBounds!=null && (lowerBounds[index]==int.MaxValue || (long)cost+lowerBounds[index]>budget)))return false;
            if(marks[index]==stamp && g[index]<=cost)return false;
            marks[index]=stamp;g[index]=cost;parent[index]=from;return true;
        }
        private bool AtMovementFrontier(int index,int cost)
        {
            if(cost>=budget)return true;
            for(int n=0;n<4;n++)
            {
                int next=navigation.Neighbor(index,n),value=Step(next);
                if(value>=0 && (long)cost+value<=budget && !shape.At(Cell(next)).Intersects(reserved))return false;
            }
            return true;
        }
        public List<CrownCell> Find(CrownBattleState s,CrownUnitState u,CrownCell target,int movement,ISet<CrownCell> reservations,bool closest,CrownCell? origin=null,bool ignoreUnitOccupancy=false,int radius=0,bool useFootprintRange=false,bool materialize=true,bool limitToMovementFrontier=false)
        {
            Prepare(s,u,ignoreUnitOccupancy);
            return FindPrepared(target,movement,reservations,closest,origin,radius,useFootprintRange,materialize,limitToMovementFrontier);
        }

        // Valid only for one mover and an unchanged board. Reservations are checked per route.
        internal void Prepare(CrownBattleState s,CrownUnitState u,bool ignoreUnitOccupancy=false)
        {
            data=CrownBoardRules.UnitData(u);shape=new CrownNavigationQuery(data);anchor=u.Cell;
            navigation=CrownNavigationCache.For(s);map=CrownBoardRules.Map(s);
            width=map.Width;height=map.Height;int count=checked(width*height);
            if(marks.Length<count)
            {
                marks=new int[count];g=new int[count];parent=new int[count];obstacles=new byte[count];stamp=0;
            }
            else Array.Clear(obstacles,0,count);
            // Project every known unit cell onto all anchors whose footprint would overlap it.
            for(int i=0;i<s.Buildings.Count;i++)
            {
                var order=s.Buildings[i];
                bool ritual=order.Order==CrownOrderKind.Ritual && CrownTeamRules.SameTeam(s,u.Owner,order.Owner);
                if(!ritual && !CrownSettlementDefenseRules.Blocks(s,u.Owner,i))continue;
                var home=map.Buildings[i];
                for(int n=-1;n<home.Members.Count;n++)
                {
                    var cell=n<0?home.Anchor:home.Members[n];
                    for(int y=cell.Y;y<=Math.Min(height-1,cell.Y+data.FootprintHeight-1);y++)
                    for(int x=Math.Max(0,cell.X-data.FootprintWidth+1);x<=cell.X;x++)
                        obstacles[y*width+x]=Occupied|Blocked;
                }
            }
            if(ignoreUnitOccupancy)return;
            bool canTraverse=CrownBoardRules.CanTraverseEnemyUnits(data);
            for(int i=0;i<s.Units.Count;i++)
            {
                var other=s.Units[i];
                if(other==u || s.HpAt(i)<=0)continue;
                var footprint=s.UntrackedUnitPositions?CrownBoardRules.Footprint(other):s.Occupancy.Body(i,other);
                bool blocksTransit=!canTraverse && !CrownTeamRules.SameTeam(s,u.Owner,s.OwnerAt(i));
                for(int y=Math.Max(0,footprint.Top);y<=Math.Min(height-1,footprint.Bottom+data.FootprintHeight-1);y++)
                for(int x=Math.Max(0,footprint.Anchor.X-data.FootprintWidth+1);x<=Math.Min(width-1,footprint.Right);x++)
                    obstacles[y*width+x]|=blocksTransit?(byte)(Occupied|Blocked):Occupied;
            }
        }

        internal List<CrownCell> FindPrepared(CrownCell target,int movement,ISet<CrownCell> reservations,bool closest=false,
            CrownCell? origin=null,int radius=0,bool useFootprintRange=false,bool materialize=true,bool limitToMovementFrontier=false)
        {
            branches.Clear();recovery.Clear();reserved=reservations;navigation.LastExpandedCells=0;
            if(stamp==int.MaxValue){Array.Clear(marks,0,marks.Length);stamp=0;}
            stamp++;
            goal=target;arrivalRadius=radius;footprintRange=useFootprintRange;budget=Math.Max(0,movement);nearest=closest;lowerBounds=nearest || arrivalRadius>0 || footprintRange?null:navigation.CachedLowerBounds(data,target);endpoint=-1;nearestDistance=nearestCost=int.MaxValue;
            var source=origin??anchor;start=source.Y*width+source.X;
            if(!map.InBounds(source))return null;
            if(limitToMovementFrontier && nearest && map.InBounds(goal) && navigation.Cost(shape,goal)<0 &&
                navigation.TryNearestAvailable(data,goal,out var land) && navigation.SameRegion(data,source,land))goal=land;
            bool remote=limitToMovementFrontier && nearest && (long)source.Distance(goal)>budget;
            if(!nearest && arrivalRadius==0 && !footprintRange && (!map.InBounds(target) || Step(target.Y*width+target.X)<0 || !Free(target.Y*width+target.X)))return null;
            if(!Admit(start,0,-1))return null;branches.Enqueue((start,0));
            while(branches.Count>0 || recovery.Count>0)
            {
                var probe=branches.Count>0?branches.Dequeue():recovery.Dequeue();
                int current=probe.cell,cost=probe.cost;
                if(g[current]!=cost)continue;
                while(true)
                {
                    navigation.LastExpandedCells++;
                    Consider(current,cost);
                    if(endpoint==current && nearestDistance<=arrivalRadius)return materialize?Build():null;
                    if(remote && current!=start && Free(current) && AtMovementFrontier(current,cost))return materialize?Build():null;
                    var at=Cell(current);int dx=goal.X-at.X,dy=goal.Y-at.Y;
                    int direction=Math.Abs(dx)>=Math.Abs(dy) && dx!=0?(dx>0?0:1):(dy>0?2:3);
                    int preferred=navigation.Neighbor(current,direction),step=Step(preferred);
                    bool direct=step>=0 && (long)cost+step<=budget && !shape.At(Cell(preferred)).Intersects(reserved);
                    // A probe travels freely toward the goal; only collisions activate the branching queue.
                    // Deferred side exits guarantee recovery from concave obstacles and cheaper weighted routes.
                    for(int turn=1;turn<=3;turn++)
                    {
                        int n=(direction+turn)%4,next=navigation.Neighbor(current,n),value=Step(next);
                        if(value<0 || (long)cost+value>budget || shape.At(Cell(next)).Intersects(reserved))continue;
                        int total=cost+value;
                        if(Admit(next,total,current))
                        {if(direct)recovery.Enqueue((next,total));else branches.Enqueue((next,total));}
                    }
                    if(!direct || !Admit(preferred,cost+step,current))break;
                    current=preferred;cost+=step;
                }
            }
            return endpoint<0 || !materialize?null:Build();
        }
        public bool TryMeasure(out CrownPathMetrics result)
        {
            result=default;if(endpoint<0)return false;
            int current=endpoint,steps=0;long cost=0;
            while(current!=start && steps<marks.Length)
            {cost+=navigation.Cost(shape,Cell(current));steps++;current=parent[current];}
            if(current!=start)throw new InvalidOperationException("Invalid B* metric parent chain");
            result=new CrownPathMetrics{Cost=cost,Steps=steps,Endpoint=Cell(endpoint)};return true;
        }
        private List<CrownCell> Build()
        {
            var path=new List<CrownCell>();int current=endpoint;
            for(int remaining=marks.Length;current!=start && remaining>0;remaining--)
            {path.Add(Cell(current));current=parent[current];}
            if(current!=start)throw new InvalidOperationException("Invalid B* parent chain");
            path.Reverse();return path;
        }
    }

}
