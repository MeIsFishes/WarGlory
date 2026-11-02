using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Derived, battle-owned static topology. Ownership is never stored in this graph.</summary>
    public sealed partial class CrownFrontTopology
    {
        public sealed class Connection
        {
            public string Source,Target;
            public List<CrownCell> Cells;
            public long Cost;
            public long ArmyCost9;
            public readonly List<string> Contacts=new();
        }
        public readonly Dictionary<(string source,string target),Connection> Pairs=new();
        public readonly Dictionary<string,HashSet<string>> Neighbors=new();
        public readonly Dictionary<string,int> UpgradePotential=new();
        // Ownership-dependent march alternatives belong to this battle, separately from static topology.
        public readonly Dictionary<(int player,string source,string target),List<CrownOperationRoute>> MarchRoutes=new();
        public readonly Dictionary<int,int> MarchOwnershipRevisions=new();
        public int MarchSearchCount,MarchBuildCount;
        public double MarchBuildMilliseconds;
        public int SearchCount,NavigationBuild;
        public double BuildMilliseconds;
        public long PathCells;
        public bool Ready;
        public bool LoadedFromDisk;
        public bool UseArmyAverageCosts=true;
        public int ArmyBlockedCostMultiplier=2,ArmyCostBuilds;
        public long ArmyCostCells;
        public static int Gap(CrownCell cell,CrownBuildingDefinition b)
        {int distance=cell.Distance(b.Anchor);foreach(var part in b.Members)distance=Math.Min(distance,cell.Distance(part));return distance;}
        public static int Gap(CrownUnitFootprint footprint,CrownBuildingDefinition b)
        {int distance=footprint.DistanceTo(b.Anchor);foreach(var part in b.Members)distance=Math.Min(distance,footprint.DistanceTo(part));return distance;}
        public static List<CrownCell> Endpoints(CrownBattleState s,CrownBuildingDefinition b)
        {
            var result=new List<CrownCell>();var map=CrownBoardRules.Map(s);var nav=CrownNavigationCache.For(s);
            void Add(CrownCell cell){if(map.InBounds(cell) && nav.TerrainCost(CrownMovement.Foot,cell)>=0)result.Add(cell);}
            Add(b.Anchor);foreach(var cell in b.Members)Add(cell);
            result.Sort((a,c)=>a.Y!=c.Y?a.Y.CompareTo(c.Y):a.X.CompareTo(c.X));return result;
        }
        public static IEnumerable<bool> Build(CrownBattleState state)
        {
            var topology=new CrownFrontTopology();state.FrontTopology=topology;
            var timer=System.Diagnostics.Stopwatch.StartNew();var map=CrownBoardRules.Map(state);
            int contactRadius=-1;bool? armyAverage=null;int blockedMultiplier=-1;
            foreach(var policy in DataApi.GetEnumerator<CrownAiFrontPolicyData>())
            {
                policy.Validate();
                if(contactRadius>=0 && contactRadius!=policy.ContactRadius)throw new InvalidOperationException("Static front policies must share ContactRadius");
                contactRadius=policy.ContactRadius;
                if(armyAverage.HasValue && (armyAverage.Value!=policy.UseArmyAverageCosts || blockedMultiplier!=policy.ArmyBlockedCostMultiplier))
                    throw new InvalidOperationException("Static front policies must share army navigation settings");
                armyAverage=policy.UseArmyAverageCosts;blockedMultiplier=policy.ArmyBlockedCostMultiplier;
            }
            foreach(var b in map.Buildings)topology.UpgradePotential[b.Id]=CountUpgradePotential(b);
            topology.UseArmyAverageCosts=armyAverage??true;topology.ArmyBlockedCostMultiplier=blockedMultiplier<1?2:blockedMultiplier;
            var cache=CrownNavigationCache.For(state);
            // One walking field per destination and one army layer, independent of unit/role rosters.
            for(int target=0;target<map.Buildings.Count;target++)cache.BuildingDistance(0,target);
            var armyCosts=topology.UseArmyAverageCosts?cache.ArmyCosts9(topology.ArmyBlockedCostMultiplier):null;
            string cacheKey=SnapshotKey(cache,topology,contactRadius);
            var restored=ReadSnapshot(cache,topology,cacheKey,map);
            if(restored!=null)
            {
                // A missing/corrupt navigation file can be repaired independently of
                // the much more expensive site graph. Ordinary warm loads do no searches.
                cache.Save();restored.ArmyCostBuilds=cache.ArmyCostBuildCount;restored.ArmyCostCells=cache.ArmyCostCells;
                restored.NavigationBuild=cache.BuildCount;restored.BuildMilliseconds=timer.Elapsed.TotalMilliseconds;
                state.FrontTopology=restored;yield break;
            }
            var query=CrownNavigationQuery.Foot;
            var endpoints=new Dictionary<string,List<CrownCell>>();
            foreach(var b in map.Buildings)endpoints[b.Id]=Endpoints(state,b);
            var navigation=CrownNavigationCache.For(state);
            foreach(var source in map.Buildings)foreach(var target in map.Buildings)
            {
                if(source==target)continue;
                var path=CrownBoardRules.PathAStarQuery(state,query,endpoints[source.Id],endpoints[target.Id],
                    stepCosts:armyCosts,minimumStepCost:armyCosts==null?1:9);topology.SearchCount++;
                var edge=new Connection{Source=source.Id,Target=target.Id,Cells=path,
                    Cost=CrownBoardRules.PathCost(state,query,path,true),ArmyCost9=path==null?long.MaxValue:0};
                topology.Pairs.Add((source.Id,target.Id),edge);
                if(path!=null)
                {
                    for(int i=1;i<path.Count;i++)edge.ArmyCost9+=armyCosts==null?(long)navigation.Cost(query,path[i])*9:armyCosts[path[i].Y*map.Width+path[i].X];
                    topology.PathCells+=path.Count;edge.Contacts.Add(source.Id);
                    // A nearby site counts only if a short legal connecting segment reaches its footprint.
                    foreach(var cell in path)
                    {
                        var contacts=new List<(CrownBuildingDefinition site,int distance)>();
                        foreach(var b in map.Buildings)
                        {
                            if(b==source || b==target || edge.Contacts.Contains(b.Id))continue;
                            int gap=Gap(query.At(cell),b);if(gap>contactRadius)continue;
                            var connector=CrownBoardRules.PathAStarQuery(state,query,new[]{cell},endpoints[b.Id],contactRadius,countSteps:true);
                            topology.SearchCount++;
                            if(connector!=null)contacts.Add((b,gap));
                        }
                        contacts.Sort((a,b)=>{int n=a.distance.CompareTo(b.distance);return n==0?string.CompareOrdinal(a.site.Id,b.site.Id):n;});
                        foreach(var contact in contacts)edge.Contacts.Add(contact.site.Id);
                    }
                    edge.Contacts.Add(target.Id);
                    for(int i=1;i<edge.Contacts.Count;i++)
                    {
                        var key=edge.Contacts[i-1];
                        if(!topology.Neighbors.TryGetValue(key,out var neighbors))topology.Neighbors[key]=neighbors=new HashSet<string>();
                        if(edge.Contacts[i]!=edge.Contacts[i-1])neighbors.Add(edge.Contacts[i]);
                    }
                }
                yield return true;
            }
            topology.NavigationBuild=CrownNavigationCache.For(state).BuildCount;
            topology.ArmyCostBuilds=CrownNavigationCache.For(state).ArmyCostBuildCount;topology.ArmyCostCells=CrownNavigationCache.For(state).ArmyCostCells;
            timer.Stop();topology.BuildMilliseconds=timer.Elapsed.TotalMilliseconds;topology.Ready=true;
            cache.Save();WriteSnapshot(cache,topology,cacheKey);
        }
        public static void Initialize(CrownBattleState s){foreach(bool step in Build(s)){} }
        public static int CountUpgradePotential(CrownBuildingDefinition building)
        {
            var template=CrownSettlementConstructionRules.Template(building);var menu=building.SettlementMenu;
            if(template==null || menu?.Routes==null)return 0;
            int limit=Math.Min(menu.MaxRoutes,template.ConstructionRouteLimit),budget=template.BuildLimit;
            // Independent groups compete for slots. Each group permits one legal stage prefix.
            var groups=new Dictionary<string,List<int>>();
            foreach(var route in menu.Routes)
            {
                string key=string.IsNullOrEmpty(route.MutexGroup)?"route:"+route.Id:"mutex:"+route.MutexGroup;
                if(!groups.TryGetValue(key,out var choices))groups[key]=choices=new List<int>();
                int length=0;string previous=null;
                foreach(var stage in route.Stages)
                {if(stage.Level!=length+1 || length>0 && stage.PreviousStageId!=previous)break;length++;previous=stage.Id;choices.Add(length);}
            }
            var possible=new bool[limit+1,budget+1];possible[0,0]=true;
            foreach(var group in groups.Values)
            {
                var next=(bool[,])possible.Clone();
                for(int slots=0;slots<limit;slots++)for(int builds=0;builds<=budget;builds++)if(possible[slots,builds])
                    foreach(int length in group)if(builds+length<=budget)next[slots+1,builds+length]=true;
                possible=next;
            }
            for(int builds=budget;builds>=0;builds--)for(int slots=0;slots<=limit;slots++)if(possible[slots,builds])return builds;
            return 0;
        }
    }
}
