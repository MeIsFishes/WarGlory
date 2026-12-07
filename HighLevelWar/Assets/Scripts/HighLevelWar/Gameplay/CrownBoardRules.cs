using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    // Rebuilt for one mover and its visibility observer. Never store this in the static terrain cache.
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
            foreach(var other in state.Units)
            {
                if(other==mover || other.Hp<=0 || other.Owner!=mover.Owner && !CrownBoardRules.UnitVisible(state,mover.Owner,other))continue;
                var footprint=CrownBoardRules.Footprint(other);
                byte flags=CrownTeamRules.SameTeam(state,other.Owner,mover.Owner)?Occupied:(byte)(Occupied|Enemy);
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

    public static partial class CrownBoardRules
    {
        private static readonly Unity.Profiling.ProfilerMarker reachableMarker=new("HighLevelWar.Logic.Reachable");
        private static readonly Unity.Profiling.ProfilerMarker visibilityMarker=new("HighLevelWar.Visibility.Update");
        public static CrownMapDefinition Map(CrownBattleState s)
        {
            if(s.ActiveMap==null || s.ActiveMap.Id!=s.MapId)s.ActiveMap=CrownSetupRules.ActiveMap(DataApi.GetData<CrownMapCatalogData>().Find(s.MapId),s.Armies);
            return s.ActiveMap;
        }
        public static CrownUnitStats UnitData(CrownUnitState u) => CrownAttributeRules.ForUnit(u);
        public static CrownUnitFootprint Footprint(CrownUnitState unit) => Footprint(unit,unit.Cell);
        public static CrownUnitFootprint Footprint(CrownUnitState unit,CrownCell anchor) => new(anchor,UnitData(unit));
        internal static bool HorizontalFacing(bool left,float deltaX)=>deltaX==0?left:deltaX<0;
        internal static void FaceHorizontally(CrownUnitState unit,float deltaX)
        {
            if(deltaX!=0)unit.FacingLeft=CrownUnitModelRules.Poses(UnitData(unit).VisualId).ResolveFacing(HorizontalFacing(unit.FacingLeft,deltaX));
        }
        internal static void FaceToward(CrownUnitState unit,CrownUnitState target)
            =>FaceHorizontally(unit,Footprint(target).Center.x-Footprint(unit).Center.x);
        public static CrownUnitState UnitAt(CrownBattleState s,CrownCell c)
        {foreach(var unit in s.Units)if(unit.Hp>0 && Footprint(unit).Contains(c))return unit;return null;}
        public static int Distance(CrownUnitState a,CrownCell origin,CrownUnitState b)=>Footprint(a,origin).DistanceTo(Footprint(b));
        internal static bool CanTraverseEnemyUnits(ICrownUnitStats unit)
            =>(unit.Tags&ECrownUnitTag.Flying)!=0 || (unit.TagFlags&CrownUnitFlags.TraverseEnemies)!=0;
        public static CrownUnitState Occupant(CrownBattleState s,CrownUnitState unit,CrownCell anchor,bool enemiesOnly=false,bool knownOnly=false,int? observer=null)
        {
            var footprint=Footprint(unit,anchor);
            int player=observer??unit.Owner;
            foreach(var other in s.Units)
                if(other!=unit && other.Hp>0 && (!enemiesOnly || !CrownTeamRules.SameTeam(s,other.Owner,unit.Owner)) &&
                    footprint.Overlaps(Footprint(other)) && (!knownOnly || other.Owner==player || UnitVisible(s,player,other)))return other;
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
        internal static string SettlementEntryProblem(CrownBattleState state,int owner,CrownUnitFootprint footprint,
            bool knownOnly=false)
        {
            var buildings=Map(state).Buildings;
            for(int i=0;i<state.Buildings.Count;i++)
                if(CrownSettlementDefenseRules.Blocks(state,owner,i,knownOnly) && footprint.Intersects(buildings[i]))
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
        public static CrownBuildingDefinition FriendlyBuilding(CrownBattleState s,CrownUnitState unit,CrownCell anchor,int? observer=null)
        {
            if(unit.Owner<0)return null;
            var building=BuildingAt(s,anchor);
            if(building==null)return null;
            int owner;
            if(observer.HasValue)
            {
                int index=Map(s).Buildings.IndexOf(building);var known=s.Intel[observer.Value].BuildingOwners;
                owner=index>=0 && index<known.Count?known[index]:-2;
            }
            else owner=Building(s,building.Id)?.Owner??-2;
            if(!CrownTeamRules.SameTeam(s,owner,unit.Owner))return null;
            return building;
        }
        public static int BuildingArmor(CrownBattleState s,CrownUnitState u)
            =>BuildingArmor(s,u,u.Cell);
        public static int BuildingArmor(CrownBattleState s,CrownUnitState u,CrownCell anchor,int? observer=null)
        {
            if(Footprint(u).IsMultiCell || CrownBattleSystem.IgnoresTerrain(UnitData(u)))return 0;
            var building=FriendlyBuilding(s,u,anchor,observer);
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
                    nextOwnTurn?CrownActionRules.NextHolding(s,building,unit.Owner,s.Fog).Owner:Building(s,building.Id)?.Owner??-2,unit.Owner))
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
        public static bool CellVisible(CrownBattleState s,int player,CrownCell c) => !s.Fog || s.Intel[player].VisibleCells.Contains(c.Y*Map(s).Width+c.X);
        public static bool UnitVisible(CrownBattleState s,int player,CrownUnitState u)
        {
            if(CrownTeamRules.SameTeam(s,u.Owner,player) || !s.Fog)return true;
            for(int p=0;p<s.Armies.Length;p++)
                if(CrownTeamRules.IsAlive(s,p) && CrownTeamRules.SameTeam(s,p,player) && s.Intel[p].RevealedUnits.Contains(u.Id))return true;
            bool visible=false;var footprint=Footprint(u);for(int i=0;i<footprint.Width*footprint.Height;i++)if(CellVisible(s,player,footprint.CellAt(i))){visible=true;break;}
            if(!visible) return false;
            if(footprint.IsMultiCell || CrownBattleSystem.IgnoresTerrain(UnitData(u)) || BuildingAt(s,u.Cell)!=null || Map(s).BaseTerrain(u.Cell)!=CrownTerrain.Forest) return true;
            return s.Units.Exists(a=>CrownTeamRules.IsAlive(s,a.Owner) && CrownTeamRules.SameTeam(s,a.Owner,player) && a.Hp>0 && Distance(a,a.Cell,u)<=1);
        }
        public static int VisionRadius(CrownBattleState s,CrownUnitState unit,CrownCell origin)
        {
            if(unit.Summon?.Completed==false)return 0;
            var data=UnitData(unit);long radius=data.Vision;
            if(!Footprint(unit).IsMultiCell && data.Movement==CrownMovement.Foot && BuildingAt(s,origin)==null && Map(s).BaseTerrain(origin)==CrownTerrain.Mountain)radius+=CrownBattleSystem.TerrainBonus(data,1);
            return (int)Math.Clamp(radius,0,int.MaxValue);
        }
        public static bool UnitVisibleAfterMove(CrownBattleState s,CrownUnitState observer,CrownCell origin,CrownUnitState target)
            =>UnitVisibleAfterMove(s,observer,origin,target,out _);

        internal static bool UnitVisibleAfterMove(CrownBattleState s,CrownUnitState observer,CrownCell origin,CrownUnitState target,out bool visibleNow)
        {
            visibleNow=UnitVisible(s,observer.Owner,target);
            if(!visibleNow)return false;
            if(!s.Fog || origin.Equals(observer.Cell))return true;
            for(int p=0;p<s.Armies.Length;p++)
                if(CrownTeamRules.IsAlive(s,p) && CrownTeamRules.SameTeam(s,p,observer.Owner) && s.Intel[p].RevealedUnits.Contains(target.Id))return true;
            bool concealed=!Footprint(target).IsMultiCell && !CrownBattleSystem.IgnoresTerrain(UnitData(target)) && BuildingAt(s,target.Cell)==null && Map(s).BaseTerrain(target.Cell)==CrownTerrain.Forest;
            var footprint=Footprint(target);
            foreach(var ally in s.Units)
            {
                if(ally.Hp<=0 || !CrownTeamRules.IsAlive(s,ally.Owner) || !CrownTeamRules.SameTeam(s,ally.Owner,observer.Owner))continue;
                var cell=ally==observer?origin:ally.Cell;
                int distance=Footprint(ally,cell).DistanceTo(footprint);
                if(distance<=VisionRadius(s,ally,cell) && (!concealed || distance<=1))return true;
            }
            return false;
        }
        public static void UpdateVisibility(CrownBattleState s)
        {
            // Point battles initialize full-map intel once. With no fog or settlements it stays valid.
            if(s.PointScenario!=null && !s.Fog && s.Buildings.Count==0)return;
            RebuildVisibility(s);
        }
        internal static void RebuildVisibility(CrownBattleState s)
        {
            using var profile=visibilityMarker.Auto();
            var map=Map(s);
            var explored=SimplePool<HashSet<int>>.Alloc();
            try
            {
                for(int p=0;p<s.Armies.Length;p++)
                {
                    var intel=s.Intel[p];intel.VisibleCells.Clear();
                    explored.Clear();foreach(int cell in intel.ExploredCells)explored.Add(cell);
                    var seen=new bool[map.Width*map.Height];
                    int settlementVision=DataApi.GetData<CrownRulesData>().SettlementVision;
                    for(int buildingIndex=0;buildingIndex<s.Buildings.Count;buildingIndex++)
                    {
                        int owner=s.Buildings[buildingIndex].Owner;
                        if(!CrownTeamRules.IsAlive(s,owner) || !CrownTeamRules.SameTeam(s,owner,p))continue;
                        var definition=map.Buildings[buildingIndex];
                        for(int member=-1;member<definition.Members.Count;member++)
                        {
                            var origin=member<0?definition.Anchor:definition.Members[member];
                            for(int y=(int)Math.Max(0,(long)origin.Y-settlementVision);y<=Math.Min(map.Height-1,(long)origin.Y+settlementVision);y++)
                            for(int x=(int)Math.Max(0,(long)origin.X-settlementVision);x<=Math.Min(map.Width-1,(long)origin.X+settlementVision);x++)
                                if(origin.Distance(new CrownCell(x,y))<=settlementVision)seen[y*map.Width+x]=true;
                        }
                    }
                    foreach(var u in s.Units)
                    {
                        if(u.Hp<=0 || !CrownTeamRules.IsAlive(s,u.Owner) || !CrownTeamRules.SameTeam(s,u.Owner,p))continue;
                        int radius=VisionRadius(s,u,u.Cell);var footprint=Footprint(u);
                        for(int y=(int)Math.Max(0,(long)footprint.Top-radius);y<=Math.Min(map.Height-1,(long)footprint.Bottom+radius);y++)
                        for(int x=(int)Math.Max(0,(long)u.Cell.X-radius);x<=Math.Min(map.Width-1,(long)footprint.Right+radius);x++)
                        {var c=new CrownCell(x,y);if(footprint.DistanceTo(c)<=radius)seen[y*map.Width+x]=true;}
                    }
                    for(int i=0;i<seen.Length;i++)
                        if(CrownTeamRules.IsParticipant(s,p) && (seen[i] || !s.Fog))
                        {intel.VisibleCells.Add(i);if(explored.Add(i))intel.ExploredCells.Add(i);}
                    while(intel.BuildingOwners.Count<s.Buildings.Count)
                    {
                        // Public starting map, never a live query through fog after initialization.
                        var initial=map.Buildings[intel.BuildingOwners.Count];
                        intel.BuildingOwners.Add(initial.Owner);intel.HeadquartersTiers.Add(initial.Tier);intel.CaptureProgress.Add(0);
                    }
                    while(intel.BuildingObservedRevision.Count<s.Buildings.Count)intel.BuildingObservedRevision.Add(-1);
                    while(intel.CapturePlayers.Count<s.Buildings.Count)intel.CapturePlayers.Add(-1);
                    while(intel.Prosperity.Count<s.Buildings.Count)intel.Prosperity.Add(0);
                    while(intel.Settlements.Count<s.Buildings.Count)
                    {
                        var initial=s.Buildings[intel.Settlements.Count];
                        intel.Settlements.Add(new CrownSettlementKnowledge{Defense=initial.Defense,MaxDefense=initial.MaxDefense});
                    }
                    for(int i=0;i<s.Buildings.Count;i++)
                    {
                        var def=map.Buildings[i];
                        if(!CellVisible(s,p,def.Anchor) && !def.Members.Exists(c=>CellVisible(s,p,c)))continue;
                        if(intel.BuildingOwners[i]!=s.Buildings[i].Owner)intel.OwnershipRevision++;
                        intel.BuildingOwners[i]=s.Buildings[i].Owner;intel.HeadquartersTiers[i]=s.Buildings[i].Tier;
                        intel.BuildingObservedRevision[i]=s.Revision;
                        intel.CaptureProgress[i]=s.Buildings[i].CapturePoints;intel.CapturePlayers[i]=s.Buildings[i].CaptureOwner;
                        intel.Prosperity[i]=s.Buildings[i].Prosperity;
                        CrownSettlementConstructionRules.ReadKnowledge(s.Buildings[i],intel.Settlements[i]);
                    }
                }
                // Only recorded knowledge is shared. A retired member keeps historical
                // exploration, but contributes neither units nor real-time revelation.
                for(int p=0;p<s.Armies.Length;p++)
                {
                    if(!CrownTeamRules.IsParticipant(s,p))continue;
                    var intel=s.Intel[p];
                    explored.Clear();foreach(int cell in intel.ExploredCells)explored.Add(cell);
                    for(int ally=0;ally<s.Armies.Length;ally++)
                        if(ally!=p && CrownTeamRules.SameTeam(s,p,ally))
                            foreach(int cell in s.Intel[ally].ExploredCells)
                                if(explored.Add(cell))intel.ExploredCells.Add(cell);
                    for(int i=0;i<s.Buildings.Count;i++)
                    {
                        int source=-1,revision=-2;
                        for(int ally=0;ally<s.Armies.Length;ally++)
                            if(CrownTeamRules.SameTeam(s,p,ally) && s.Intel[ally].BuildingObservedRevision[i]>revision)
                            {source=ally;revision=s.Intel[ally].BuildingObservedRevision[i];}
                        if(source<0)continue;var known=s.Intel[source];
                        if(intel.BuildingOwners[i]!=known.BuildingOwners[i])intel.OwnershipRevision++;
                        intel.BuildingOwners[i]=known.BuildingOwners[i];intel.HeadquartersTiers[i]=known.HeadquartersTiers[i];
                        intel.CaptureProgress[i]=known.CaptureProgress[i];intel.CapturePlayers[i]=known.CapturePlayers[i];intel.BuildingObservedRevision[i]=revision;intel.Prosperity[i]=known.Prosperity[i];
                        CrownSettlementConstructionRules.CopyKnowledge(known.Settlements[i],intel.Settlements[i]);
                    }
                }
            }
            finally{explored.Clear();explored.CollectToPool();}
            CrownUnitChanges.Notify(s,CrownUnitChangeKind.Visibility);
        }
        /// <summary>Planning may override movement and ignore future unit occupancy.
        /// Committed paths always use ValidatePath and ordinary occupancy rules.</summary>
        public static Dictionary<CrownCell,int> Reachable(CrownBattleState s,CrownUnitState u,out Dictionary<CrownCell,CrownCell> parents,int? visibilityPlayer=null,int? movementBudget=null,bool ignoreUnitOccupancy=false,ISet<CrownCell> reserved=null)
        {
            parents=new Dictionary<CrownCell,CrownCell>();
            return ReachableCosts(s,u,null,parents,visibilityPlayer,movementBudget,ignoreUnitOccupancy,reserved);
        }

        internal static Dictionary<CrownCell,int> ReachableCosts(CrownBattleState s,CrownUnitState u,CrownMovementOccupancy occupancy=null,
            Dictionary<CrownCell,CrownCell> parents=null,int? visibilityPlayer=null,int? movementBudget=null,bool ignoreUnitOccupancy=false,ISet<CrownCell> reserved=null)
        {
            using var profile=reachableMarker.Auto();
            var data=UnitData(u);bool ignoreTransitOccupancy=ignoreUnitOccupancy || CanTraverseEnemyUnits(data);
            var shape=new CrownNavigationQuery(data);var navigation=CrownNavigationCache.For(s);var map=Map(s); var result=new Dictionary<CrownCell,int>{{u.Cell,0}};
            var pending=new List<CrownCell>{u.Cell};
            int budget=movementBudget??(MovementRemaining(u));
            while(pending.Count>0)
            {
                int best=0; for(int i=1;i<pending.Count;i++) if(result[pending[i]]<result[pending[best]]) best=i;
                var c=pending[best]; pending.RemoveAt(best);
                for(int n=0;n<4;n++)
                {
                    int nextIndex=navigation.Neighbor(c.Y*map.Width+c.X,n);if(nextIndex<0)continue;
                    var next=new CrownCell(nextIndex%map.Width,nextIndex/map.Width);int cost=navigation.Cost(shape,next);
                    if(cost<0 || (long)result[c]+cost>budget)continue;
                    int total=result[c]+cost;
                    if(result.TryGetValue(next,out int old) && old<=total)continue;
                    var footprint=shape.At(next);
                    if(footprint.Intersects(reserved) || SettlementEntryProblem(s,u.Owner,footprint,knownOnly:true)!=null)continue;
                    if(!ignoreTransitOccupancy && (occupancy!=null?occupancy.Blocks(footprint,true):Occupant(s,u,next,true,true,visibilityPlayer)!=null))continue;
                    result[next]=total;
                    if(parents!=null)parents[next]=c;
                    if(!pending.Contains(next)) pending.Add(next);
                }
            }
            return result;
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
            if(target==null || (healing?!CrownTeamRules.SameTeam(s,target.Owner,unit.Owner):!CrownTeamRules.IsEnemy(s,target.Owner,unit.Owner)) || !UnitVisible(s,unit.Owner,target))return false;
            var cells=Reachable(s,unit,out _,reserved:reserved);int best=int.MaxValue;bool found=false;
            foreach(var pair in cells)
            {
                if(pair.Value>best || Occupant(s,unit,pair.Key,false,true)!=null || Error(pair.Key)!=null)continue;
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
                string entryProblem=SettlementEntryProblem(s,u.Owner,new CrownUnitFootprint(next,d),knownOnly:true);
                if(entryProblem!=null)return LocApi.GetLocText(entryProblem);
                int cost=FootprintCost(s,d,next);
                if(c.Distance(next)!=1 || cost<0 || (budget-=cost)<0) return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0159");
                if(!canTraverse && Occupant(s,u,next,true,true)!=null) return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0160");
                c=next;
            }
            if(!c.Equals(destination)) return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0161");
            if(FootprintCost(s,d,c)<0)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0162");
            return Occupant(s,u,c,false,true)!=null?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0163"):null;
        }
    }
    /// <summary>Pooled per-query workspace. Arrays survive collection; battle and unit references do not.</summary>
    internal sealed class CrownBStarSearch : PooledObject
    {
        private int[] marks=Array.Empty<int>(),g=Array.Empty<int>(),parent=Array.Empty<int>(),blocked=Array.Empty<int>(),occupied=Array.Empty<int>();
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
        {data=null;navigation=null;reserved=null;lowerBounds=null;branches.Clear();recovery.Clear();}
        private CrownCell Cell(int index)=>new(index%width,index/width);
        private bool Free(int index)=>occupied[index]!=stamp && !new CrownUnitFootprint(Cell(index),data).Intersects(reserved);
        private int Step(int index)
        {
            if(index<0 || blocked[index]==stamp)return -1;
            return navigation.Cost(data,Cell(index));
        }
        private void Consider(int index,int cost)
        {
            var cell=Cell(index);int distance=footprintRange?new CrownUnitFootprint(cell,data).DistanceTo(goal):cell.Distance(goal);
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
                if(value>=0 && (long)cost+value<=budget && !new CrownUnitFootprint(Cell(next),data).Intersects(reserved))return false;
            }
            return true;
        }
        public List<CrownCell> Find(CrownBattleState s,CrownUnitState u,CrownCell target,int movement,ISet<CrownCell> reservations,bool closest,CrownCell? origin=null,bool ignoreUnitOccupancy=false,int radius=0,bool useFootprintRange=false,bool materialize=true,bool limitToMovementFrontier=false)
        {
            data=CrownBoardRules.UnitData(u);navigation=CrownNavigationCache.For(s);reserved=reservations;
            navigation.LastExpandedCells=0;
            var map=CrownBoardRules.Map(s);width=map.Width;height=map.Height;int count=width*height;
            if(marks.Length!=count){marks=new int[count];g=new int[count];parent=new int[count];blocked=new int[count];occupied=new int[count];stamp=0;}
            if(stamp==int.MaxValue){Array.Clear(marks,0,count);Array.Clear(blocked,0,count);Array.Clear(occupied,0,count);stamp=0;}stamp++;
            goal=target;arrivalRadius=radius;footprintRange=useFootprintRange;budget=Math.Max(0,movement);nearest=closest;lowerBounds=nearest || arrivalRadius>0 || footprintRange?null:navigation.CachedLowerBounds(data,target);endpoint=-1;nearestDistance=nearestCost=int.MaxValue;
            var source=origin??u.Cell;start=source.Y*width+source.X;
            if(!map.InBounds(source))return null;
            if(limitToMovementFrontier && nearest && map.InBounds(goal) && navigation.Cost(data,goal)<0 &&
                navigation.TryNearestAvailable(data,goal,out var land) && navigation.SameRegion(data,source,land))goal=land;
            bool remote=limitToMovementFrontier && nearest && (long)source.Distance(goal)>budget;
            // Project every known unit cell onto all anchors whose footprint would overlap it.
            for(int i=0;i<s.Buildings.Count;i++)
            {
                var order=s.Buildings[i];
                bool ritual=order.Order==CrownOrderKind.Ritual && CrownTeamRules.SameTeam(s,u.Owner,order.Owner);
                if(!ritual && !CrownSettlementDefenseRules.Blocks(s,u.Owner,i,knownOnly:true))continue;
                var home=map.Buildings[i];
                for(int n=-1;n<home.Members.Count;n++)
                {
                    var cell=n<0?home.Anchor:home.Members[n];
                    for(int y=cell.Y;y<=Math.Min(height-1,cell.Y+data.FootprintHeight-1);y++)
                    for(int x=Math.Max(0,cell.X-data.FootprintWidth+1);x<=cell.X;x++)
                        occupied[y*width+x]=blocked[y*width+x]=stamp;
                }
            }
            bool canTraverse=CrownBoardRules.CanTraverseEnemyUnits(data);
            foreach(var other in s.Units)
            {
                if(ignoreUnitOccupancy || other==u || other.Hp<=0 || !CrownBoardRules.UnitVisible(s,u.Owner,other))continue;
                var footprint=CrownBoardRules.Footprint(other);bool blocksTransit=!canTraverse && !CrownTeamRules.SameTeam(s,u.Owner,other.Owner);
                for(int y=Math.Max(0,footprint.Top);y<=Math.Min(height-1,footprint.Bottom+data.FootprintHeight-1);y++)
                for(int x=Math.Max(0,footprint.Anchor.X-data.FootprintWidth+1);x<=Math.Min(width-1,footprint.Right);x++)
                {int index=y*width+x;occupied[index]=stamp;if(blocksTransit)blocked[index]=stamp;}
            }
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
                    bool direct=step>=0 && (long)cost+step<=budget && !new CrownUnitFootprint(Cell(preferred),data).Intersects(reserved);
                    // A probe travels freely toward the goal; only collisions activate the branching queue.
                    // Deferred side exits guarantee recovery from concave obstacles and cheaper weighted routes.
                    for(int turn=1;turn<=3;turn++)
                    {
                        int n=(direction+turn)%4,next=navigation.Neighbor(current,n),value=Step(next);
                        if(value<0 || (long)cost+value>budget || new CrownUnitFootprint(Cell(next),data).Intersects(reserved))continue;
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
            {cost+=navigation.Cost(data,Cell(current));steps++;current=parent[current];}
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
