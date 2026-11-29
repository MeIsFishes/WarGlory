using System;
using System.Collections.Generic;
using System.IO;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownNavigationPersistenceVerification
    {
        private static CrownBattleState State(string id,int width=18,int height=14)
        {
            var map=new CrownMapDefinition{Id=id,Width=width,Height=height};
            var state=new CrownBattleState{ActiveMap=map,MapId=id,Phase=CrownPhase.Ready};state.Armies[0].Info.Team=1;state.Armies[1].Info.Team=2;return state;
        }
        private static CrownBattleState Fixture(string id)
        {
            var state=State(id);var map=state.ActiveMap;
            for(int y=0;y<map.Height;y++)map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(9,y),Terrain=y==6?CrownTerrain.Forest:CrownTerrain.Water});
            map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(4,4),Terrain=CrownTerrain.Hill});
            map.Buildings.Add(new CrownBuildingDefinition{Id="west",Anchor=new CrownCell(2,4)});
            map.Buildings.Add(new CrownBuildingDefinition{Id="east",Anchor=new CrownCell(15,9)});
            foreach(var b in map.Buildings)state.Buildings.Add(new CrownBuildingState{Id=b.Id,Owner=0});return state;
        }
        public static string Run(string output="AutoDoc/Temp/2026-11-01-NavigationPersistence")
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            string root=Path.GetFullPath(output+"-CacheTest/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
            var records=new List<string>();var states=new List<CrownBattleState>();
            void Check(bool ok,string label){records.Add((ok?"PASS ":"FAIL ")+label);if(!ok)throw new InvalidOperationException(label);}
            CrownBattleState Keep(CrownBattleState state){states.Add(state);return state;}
            var foot=DataApi.GetData<CrownUnitCsvData>("Empire_Spearman");
            try
            {
                var cold=Keep(Fixture("cache-fixture"));var nav=CrownNavigationCache.Prepare(cold,root);
                Check(nav.BuildCount==1 && !nav.LoadedFromDisk,"cold map builds one runtime cell hierarchy");
                Check(nav.MapInfo.Cells.Length==18*14 && nav.MapInfo.Settlements.Count==2,"map, cell and settlement structures exist independently");
                Check(nav.MapInfo.Cells[4*18+2].SettlementIndex==0 && CrownBoardRules.BuildingAt(cold,new CrownCell(2,4)).Id=="west","UI/rules settlement lookup shares cell data");
                var wide=new CrownUnitCsvData{Movement=CrownMovement.Foot,FootprintWidth=2,FootprintHeight=2};
                foreach(var data in new ICrownUnitStats[]{foot,wide,DataApi.GetData<CrownUnitCsvData>("Empire_WyvernKnight")})
                {
                    bool exact=true;var layer=new int[18*14];for(int i=0;i<layer.Length;i++)layer[i]=nav.Cost(data,new CrownCell(i%18,i/18));
                    for(int i=0;i<layer.Length && exact;i++)
                    {
                        var target=new CrownCell(i%18,i/18);bool found=nav.TryNearestAvailable(data,target,out var near);int distance=int.MaxValue;
                        for(int j=0;j<layer.Length;j++)if(layer[j]>=0)distance=Math.Min(distance,target.Distance(new CrownCell(j%18,j/18)));
                        exact=found==(distance!=int.MaxValue) && (!found || nav.Cost(data,near)>=0 && near.Distance(target)==distance);
                    }
                    Check(exact,"nearest available matches brute force for "+data.Movement+" "+data.FootprintWidth+"x"+data.FootprintHeight);
                }
                Check(nav.MapInfo.MovementLayers.Count==3,"unit footprints never create additional navigation layers");
                Check(nav.SameRegion(foot,new CrownCell(2,6),new CrownCell(15,9)) && !nav.SameRegion(wide,new CrownCell(2,6),new CrownCell(15,9)),"single-cell passage does not connect large-footprint regions");
                Check(new List<CrownAiFrontPolicyData>(DataApi.GetEnumerator<CrownAiFrontPolicyData>()).Count>0,"AI policy fixtures loaded through DataApi");
                Check(nav.MapInfo.Cells[4*18+4].NearestLandIndex>=0 && nav.MapInfo.Cells[4*18+4].NearestLandIndex!=4*18+4,"blocked cell has precomputed nearest land");
                int distanceG=nav.BuildingDistance(0,1);var field=(int[])nav.BuildingField(1).Clone();
                var reference=CrownBoardRules.PathAStarQuery(cold,foot,new[]{cold.ActiveMap.Buildings[0].Anchor},new[]{cold.ActiveMap.Buildings[1].Anchor});
                Check(CrownBoardRules.PathCost(cold,foot,reference,true)==distanceG,"cached directed G equals independent A* travel cost");
                var army=(int[])((int[])nav.ArmyCosts9()).Clone();nav.Save();
                CrownFrontTopology.Initialize(cold);var topology=cold.FrontTopology;
                Check(topology.Ready && !topology.LoadedFromDisk && topology.Pairs.Count==2,"cold AI graph builds directed connections");
                var warm=Keep(Fixture("cache-fixture"));var warmNav=CrownNavigationCache.Prepare(warm,root);
                Check(warmNav.LoadedFromDisk && warmNav.BuildCount==0 && warmNav.SearchCount==0,"warm navigation reads without rebuilding/searching");
                Check(warmNav.BuildingDistance(0,1)==distanceG && Equal(field,warmNav.BuildingField(1)) && warmNav.SearchCount==0,"directed G fields and settlement distances survive disk roundtrip");
                Check(Equal(army,(int[])warmNav.ArmyCosts9()) && warmNav.ArmyCostBuildCount==0,"army movement layer survives disk roundtrip");
                Check(!ReferenceEquals(nav.MapInfo,warmNav.MapInfo) && !ReferenceEquals(nav.BuildingField(1),warmNav.BuildingField(1)),"battles never share mutable runtime arrays");
                CrownFrontTopology.Initialize(warm);
                Check(warm.FrontTopology.LoadedFromDisk && warm.FrontTopology.SearchCount==0 && warmNav.SearchCount==0,"warm AI graph loads without A* or G searches");
                bool graphEqual=topology.Pairs.Count==warm.FrontTopology.Pairs.Count;
                foreach(var pair in topology.Pairs)
                {
                    var a=pair.Value;var b=warm.FrontTopology.Pairs[pair.Key];
                    graphEqual&=a.Cost==b.Cost && a.ArmyCost9==b.ArmyCost9 && EqualCells(a.Cells,b.Cells) && string.Join("|",a.Contacts)==string.Join("|",b.Contacts);
                }
                Check(graphEqual,"all AI paths, contacts, A* G and army G roundtrip exactly");
                warm.Buildings[0].Owner=1;warm.Revision++;
                Check(CrownNavigationCache.For(warm).LoadedFromDisk && warmNav.NearestBuildingDistance(warm,1,1)==distanceG,"ownership remains live and does not invalidate static map data");
                var info=warmNav.MapInfo;warm.Revision++;
                Check(ReferenceEquals(CrownNavigationCache.For(warm).MapInfo,info),"ordinary battle revision does not rebuild cells");
                warm.ActiveMap.Terrain[warm.ActiveMap.Terrain.Count-1].Terrain=CrownTerrain.Plain;warm.Revision++;
                Check(!CrownNavigationCache.For(warm).LoadedFromDisk && warmNav.Cost(foot,new CrownCell(4,4))==1,"in-place terrain edit invalidates runtime and disk content");warmNav.Save();
                CrownFrontTopology.Initialize(warm);
                Check(!warm.FrontTopology.LoadedFromDisk,"map content edit invalidates AI graph");
                var versionState=Keep(Fixture("cache-fixture"));var versionNav=CrownNavigationCache.Prepare(versionState,root);CrownFrontTopology.Initialize(versionState);
                string navigationFile=Path.Combine(versionNav.CacheDirectory,"navigation.bin");
                using(var file=File.Open(navigationFile,FileMode.Open,FileAccess.Write))using(var writer=new BinaryWriter(file)){file.Position=4;writer.Write(CrownMapCacheStorage.LogicVersion-1);}
                var stale=Keep(Fixture("cache-fixture"));var staleNav=CrownNavigationCache.Prepare(stale,root);
                Check(!staleNav.LoadedFromDisk && staleNav.BuildCount==1,"old logic version is regenerated");
                using(var file=File.OpenRead(navigationFile))using(var reader=new BinaryReader(file)){reader.ReadUInt32();Check(reader.ReadInt32()==CrownMapCacheStorage.LogicVersion,"old version is atomically replaced");}
                // An obsolete cell order can have a valid checksum and version.
                staleNav.MapInfo.Cells[0].DrawOrder=1;
                staleNav.BuildingField(0);
                staleNav.Save();
                var corrected=CrownNavigationCache.Prepare(Keep(Fixture("cache-fixture")),root);
                Check(!corrected.LoadedFromDisk && corrected.MapInfo.Cells[0].DrawOrder==CrownSpriteOrder.UnitCell(0,0,18),"stale cell drawing order is regenerated");
                Check(CrownNavigationCache.Prepare(Keep(Fixture("cache-fixture")),root).LoadedFromDisk,"corrected cell drawing order roundtrips");
                var bytes=File.ReadAllBytes(navigationFile);bytes[bytes.Length-1]^=0x5a;File.WriteAllBytes(navigationFile,bytes);
                var corrupt=Keep(Fixture("cache-fixture"));var repaired=CrownNavigationCache.Prepare(corrupt,root);
                Check(!repaired.LoadedFromDisk && repaired.BuildCount==1,"checksum corruption rebuilds navigation");
                string topologyFile=Path.Combine(repaired.CacheDirectory,"front-topology.bin");File.WriteAllBytes(topologyFile,new byte[]{1,2,3});CrownFrontTopology.Initialize(corrupt);
                Check(!corrupt.FrontTopology.LoadedFromDisk && corrupt.FrontTopology.Ready,"truncated AI graph rebuilds safely");
                var afterRepair=Keep(Fixture("cache-fixture"));var afterNav=CrownNavigationCache.Prepare(afterRepair,root);CrownFrontTopology.Initialize(afterRepair);
                Check(afterNav.LoadedFromDisk && afterRepair.FrontTopology.LoadedFromDisk,"repaired files are reusable on next load");
                using(var file=File.Open(topologyFile,FileMode.Open,FileAccess.Write))using(var writer=new BinaryWriter(file)){file.Position=4;writer.Write(CrownMapCacheStorage.LogicVersion-1);}
                var oldGraph=Keep(Fixture("cache-fixture"));CrownNavigationCache.Prepare(oldGraph,root);CrownFrontTopology.Initialize(oldGraph);
                Check(!oldGraph.FrontTopology.LoadedFromDisk && oldGraph.FrontTopology.Ready,"old topology logic version is rebuilt");
                var policies=new List<CrownAiFrontPolicyData>(DataApi.GetEnumerator<CrownAiFrontPolicyData>());
                try
                {
                    foreach(var policy in policies)policy.ContactRadius++;
                    CrownFrontTopology.Initialize(oldGraph);
                    Check(!oldGraph.FrontTopology.LoadedFromDisk,"AI contact policy edit invalidates topology snapshot");
                }
                finally{foreach(var policy in policies)policy.ContactRadius--;}
                CrownFrontTopology.Initialize(oldGraph);
                int oldWidth=foot.FootprintWidth;
                try
                {
                    foot.FootprintWidth=2;var changedProfile=Keep(Fixture("cache-fixture"));
                    var unchanged=CrownNavigationCache.Prepare(changedProfile,root);
                    Check(unchanged.LoadedFromDisk && unchanged.MapInfo.MovementLayers.Count==3,"unit footprint configuration no longer affects static map cache identity");
                    CrownFrontTopology.Initialize(changedProfile);
                    Check(changedProfile.FrontTopology.LoadedFromDisk && changedProfile.FrontTopology.SearchCount==0 && unchanged.SearchCount==0,"AI graph uses fixed walking even when unit configuration becomes multi-cell");
                }
                finally{foot.FootprintWidth=oldWidth;}
                string obstruction=Path.Combine(root,"read-only-root");File.WriteAllText(obstruction,"a file cannot be a directory");
                var fallback=Keep(Fixture("io-fallback"));var fallbackNav=CrownNavigationCache.Prepare(fallback,obstruction);
                Check(fallbackNav.BuildCount==1 && fallbackNav.Cost(foot,new CrownCell(0,0))==1 && fallbackNav.DiskWriteCount==0,"cache IO failure leaves valid in-memory navigation");
                var traversal=State("../../unsafe:name");
                Check(Path.GetFullPath(CrownMapCacheStorage.DirectoryFor(traversal.ActiveMap,root)).StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),"map ID cannot escape its cache root");

                var remote=Keep(State("far",160,120));var unit=CrownEconomyRules.AddUnit(remote,"Empire_Spearman",0,new CrownCell(1,1),false);unit.TemporaryMove=20;
                var goal=new CrownCell(150,110);var path=CrownBoardRules.Path(remote,unit,goal,8,nearestReachable:true);var remoteNav=CrownNavigationCache.For(remote);
                Check(path!=null && path.Count==8 && remoteNav.LastExpandedCells<=9,"remote open-map query stops at movement frontier, not its entire reachable area");
                Check(CrownBoardRules.ValidatePath(remote,unit,path,path[path.Count-1])==null,"remote frontier path is legal");
                var endpoint=path[path.Count-1];CrownEconomyRules.AddUnit(remote,"Empire_Spearman",0,endpoint,false);
                path=CrownBoardRules.Path(remote,unit,goal,8,nearestReachable:true);endpoint=path.Count>0?path[path.Count-1]:unit.Cell;
                Check(CrownBoardRules.Occupant(remote,unit,endpoint)==null && CrownBoardRules.ValidatePath(remote,unit,path,endpoint)==null,"remote frontier cannot end on another unit");
                var reserved=new HashSet<CrownCell>{endpoint};path=CrownBoardRules.Path(remote,unit,goal,8,reserved,nearestReachable:true);
                Check(path!=null && !path.Exists(c=>CrownBoardRules.Footprint(unit,c).Intersects(reserved)),"remote frontier respects reserved cells");
                remote.ActiveMap.Terrain.Add(new CrownTerrainPlacement{Cell=goal,Terrain=CrownTerrain.Water});remote.Revision++;
                path=CrownBoardRules.Path(remote,unit,goal,8,nearestReachable:true);
                Check(path!=null && path.Count>0 && CrownBoardRules.PathCost(remote,foot,path)<=8 && !path.Contains(goal),"remote blocked target uses nearest-cell cache within movement budget");
                var island=Keep(State("islands",14,10));for(int y=0;y<10;y++)island.ActiveMap.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(6,y),Terrain=CrownTerrain.Water});
                var walker=CrownEconomyRules.AddUnit(island,"Empire_Spearman",0,new CrownCell(2,4),false);walker.TemporaryMove=20;
                island.ActiveMap.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(10,4),Terrain=CrownTerrain.Water});
                path=CrownBoardRules.Path(island,walker,new CrownCell(10,4),8,nearestReachable:true);
                Check(path!=null && !path.Exists(c=>c.X>=6),"nearest cell on disconnected island never creates an illegal crossing");
                var wideState=Keep(State("wide",40,30));var rider=CrownEconomyRules.AddUnit(wideState,"Empire_WyvernKnight",0,new CrownCell(2,5),false);rider.TemporaryMove=20;
                var other=CrownEconomyRules.AddUnit(wideState,"Empire_WyvernKnight",0,new CrownCell(10,5),false);
                var wideReserve=new HashSet<CrownCell>{new CrownCell(9,5)};path=CrownBoardRules.Path(wideState,rider,new CrownCell(35,20),8,wideReserve,nearestReachable:true);
                var wideEnd=path.Count>0?path[path.Count-1]:rider.Cell;
                Check(!CrownBoardRules.Footprint(rider,wideEnd).Overlaps(CrownBoardRules.Footprint(other)) && !path.Exists(c=>CrownBoardRules.Footprint(rider,c).Intersects(wideReserve)),"wide unit endpoints and paths respect complete footprints");
                var allWater=Keep(State("all-water",4,4));for(int y=0;y<4;y++)for(int x=0;x<4;x++)allWater.ActiveMap.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,y),Terrain=CrownTerrain.Water});
                Check(!CrownNavigationCache.For(allWater).TryNearestAvailable(foot,new CrownCell(2,2),out _),"all-blocked map reports no nearest land");
                records.Add("CacheRoot="+root);records.Add("playing="+EditorApplication.isPlaying);
            }
            finally
            {
                foreach(var state in states)foreach(var unit in state.Units)unit.CollectToPool();
                File.WriteAllLines(output+"-Verification.txt",records);
            }
            return records.Count+" records\n"+string.Join("\n",records);
        }
        private static bool Equal(int[] a,int[] b)
        {if(a.Length!=b.Length)return false;for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;return true;}
        private static bool EqualCells(List<CrownCell> a,List<CrownCell> b)
        {if(a==null || b==null)return a==b;if(a.Count!=b.Count)return false;for(int i=0;i<a.Count;i++)if(!a[i].Equals(b[i]))return false;return true;}

        private static IEnumerator<bool> authoredJob;
        private static string authoredOutput;
        public static string StartAuthored(string output="AutoDoc/Temp/2026-11-01-NavigationPersistence",bool useMapCache=false)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            if(authoredJob!=null)throw new InvalidOperationException("Authored navigation check already running");
            authoredOutput=output;File.WriteAllText(output+"-Authored.txt","RUNNING\n");authoredJob=AuthoredSteps(output,useMapCache).GetEnumerator();
            EditorApplication.update+=TickAuthored;AssemblyReloadEvents.beforeAssemblyReload+=CancelAuthored;return output+"-Authored.txt";
        }
        private static void TickAuthored()
        {
            try
            {
                if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Editor mode changed");
                if(!authoredJob.MoveNext())FinishAuthored();
            }
            catch(Exception error){File.AppendAllText(authoredOutput+"-Authored.txt","FAIL "+error+"\n");FinishAuthored();}
        }
        private static void CancelAuthored()
        {File.AppendAllText(authoredOutput+"-Authored.txt","INTERRUPTED assembly reload\n");FinishAuthored();}
        private static void FinishAuthored()
        {EditorApplication.update-=TickAuthored;AssemblyReloadEvents.beforeAssemblyReload-=CancelAuthored;authoredJob?.Dispose();authoredJob=null;}
        private static IEnumerable<bool> AuthoredSteps(string output,bool useMapCache)
        {
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            string root=useMapCache?null:Path.GetFullPath(output+"-AuthoredCache/"+Guid.NewGuid().ToString("N"));
            foreach(var map in DataApi.GetData<CrownMapCatalogData>().Maps)
            {
                var cold=new CrownBattleState{MapId=map.Id,ActiveMap=map};var watch=System.Diagnostics.Stopwatch.StartNew();
                var navigation=CrownNavigationCache.Prepare(cold,root);double coldNavigation=watch.Elapsed.TotalMilliseconds,cpu=0;
                using(var job=CrownFrontTopology.Build(cold).GetEnumerator())
                {
                    bool more;
                    do{var active=System.Diagnostics.Stopwatch.StartNew();more=job.MoveNext();cpu+=active.Elapsed.TotalMilliseconds;if(more)yield return true;}while(more);
                }
                double coldTotal=watch.Elapsed.TotalMilliseconds;
                File.AppendAllText(output+"-Authored.txt",$"COLD {map.Id} nav={coldNavigation:F2}ms topologyCPU={cpu:F2}ms totalWall={coldTotal:F2}ms AStar={cold.FrontTopology.SearchCount} G={navigation.SearchCount}\n");
                var warm=new CrownBattleState{MapId=map.Id,ActiveMap=map};watch.Restart();var loaded=CrownNavigationCache.Prepare(warm,root);double warmNavigation=watch.Elapsed.TotalMilliseconds;
                foreach(bool step in CrownFrontTopology.Build(warm))yield return step;
                double warmTotal=watch.Elapsed.TotalMilliseconds;
                if(!loaded.LoadedFromDisk || !warm.FrontTopology.LoadedFromDisk || loaded.SearchCount!=0 || warm.FrontTopology.SearchCount!=0)throw new InvalidOperationException("Authored warm load rebuilt data: "+map.Id);
                int expected=map.Buildings.Count*Math.Max(0,map.Buildings.Count-1);
                if(cold.FrontTopology.Pairs.Count!=expected || navigation.SearchCount!=(navigation.LoadedFromDisk?0:map.Buildings.Count) || navigation.MapInfo.MovementLayers.Count!=3)throw new InvalidOperationException("Preparation is not single walking: "+map.Id);
                bool equal=cold.FrontTopology.Pairs.Count==warm.FrontTopology.Pairs.Count;
                foreach(var entry in cold.FrontTopology.Pairs)
                {
                    var a=entry.Value;var b=warm.FrontTopology.Pairs[entry.Key];
                    equal&=a.Cost==b.Cost && a.ArmyCost9==b.ArmyCost9 && EqualCells(a.Cells,b.Cells) && string.Join("|",a.Contacts)==string.Join("|",b.Contacts);
                }
                foreach(var site in navigation.MapInfo.Settlements)
                {
                    int index=navigation.MapInfo.Settlements.IndexOf(site);var restored=loaded.MapInfo.Settlements[index];
                    equal&=Equal(site.GField,restored.GField) && Equal(site.Connections.Distances,restored.Connections.Distances) && Equal(site.Connections.Order,restored.Connections.Order);
                }
                if(!equal)throw new InvalidOperationException("Authored snapshot differs: "+map.Id);
                long bytes=0;foreach(string file in Directory.GetFiles(loaded.CacheDirectory))bytes+=new FileInfo(file).Length;
                File.AppendAllText(output+"-Authored.txt",$"PASS {map.Id} warmNav={warmNavigation:F2}ms warmTotal={warmTotal:F2}ms AStar=0 G=0 pairs={warm.FrontTopology.Pairs.Count} bytes={bytes} directory={loaded.CacheDirectory}\n");
            }
            File.AppendAllText(output+"-Authored.txt","COMPLETE playing="+EditorApplication.isPlaying+"\nCacheRoot="+root+"\n");
        }
    }
}
