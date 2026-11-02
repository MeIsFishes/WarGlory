using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownForestCompositionVerification
    {
        public const string Output="AutoDoc/Temp/TerrainDensityForest/Validation/";
        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            Directory.CreateDirectory(Output);var records=new List<string>();
            void Check(bool condition,string message){records.Add((condition?"PASS ":"FAIL ")+message);if(!condition)throw new InvalidOperationException(message);}
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var catalog=DataApi.GetData<CrownMapCatalogData>();
            var material=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_TerrainSurface.mat"));
            var republic=CrownFactionCsvData.Get(CrownFaction.Republic).TerrainDocument;
            var authored=republic.Forest;
            try
            {
                foreach(CrownFaction faction in Enum.GetValues(typeof(CrownFaction)))
                {
                    var document=CrownFactionCsvData.Get(faction).TerrainDocument;document.Validate(faction);
                    Check(document.Forest.Trees.Length>=8,"eight base trees and optional configured components: "+faction);
                }
                Check(republic.GrassDetailOpacity==0,"Republic suppresses separate weed sprites");
                Check(Mathf.Abs(republic.ForestScale-1.3f*1.1f)<.0001f && Mathf.Abs(CrownFactionCsvData.Get(CrownFaction.Goblin).TerrainDocument.ForestScale-1.2f*1.1f)<.0001f,
                    "Republic and Goblin size multipliers increase by ten percent");
                var map=Map(24,16);
                for(int y=3;y<=12;y++)for(int x=2;x<=21;x++)map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,y),Terrain=CrownTerrain.Forest});
                // A lone tree cell, a thin strip, a corner, and a hole beside the main wood.
                map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(0,1),Terrain=CrownTerrain.Forest});
                for(int x=4;x<9;x++)map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,1),Terrain=CrownTerrain.Forest});
                map.Terrain.RemoveAll(t=>t.Cell.Equals(new CrownCell(10,8)));
                for(int faction=-1;faction<Enum.GetValues(typeof(CrownFaction)).Length;faction++)
                {
                    var sampleMap=new CrownMapDefinition{Id="forest-position-proof",Width=map.Width,Height=map.Height};
                    sampleMap.Terrain.AddRange(map.Terrain);
                    if(faction>=0)sampleMap.Buildings.AddRange(map.Buildings);
                    var sampleState=State(sampleMap);
                    if(faction>=0)sampleState.Armies[0].Info.Faction=(CrownFaction)faction;
                    using var sample=CrownTerrainAdapter.Build(sampleMap,catalog);
                    CrownTerritoryRules.Refresh(sampleState);sample.Factions.Update(sampleState);sample.Bind(material);
                    var feet=sample.Forests.Placements;
                    Check(sample.Forests.BoundaryTreeCount>0 && feet.Count(t=>t.Boundary)==sample.Forests.BoundaryTreeCount,
                        "first-pass boundary trees remain after centre filling: "+faction);
                    Check(faction<0?feet.All(t=>sample.Factions.FactionAt(t.Cell)<0):feet.Any(t=>sample.Factions.FactionAt(t.Cell)==faction),
                        "footpoint verification includes the requested faction ownership: "+faction);
                    Check(feet.All(t=>t.Position.y-Mathf.Floor(t.Position.y)>=CrownForestLayout.TopFootpointInset-.00001f),
                        "no footpoints enter the top exclusion strip: "+faction);
                    CheckBoundaryCoverage(sampleMap,feet,faction<0?"neutral":((CrownFaction)faction).ToString().ToLowerInvariant());
                    Check(true,"boundary probes remain within maximum tree distance: "+faction);
                    int top=feet.Count(t=>t.Position.y-t.Cell.Y-t.Profile.AnchorOffset.y<.25f);
                    int bottom=feet.Count(t=>t.Position.y-t.Cell.Y-t.Profile.AnchorOffset.y>.75f);
                    Check(feet.Count>0 && bottom>top && feet.Average(t=>t.Position.y-t.Cell.Y-t.Profile.AnchorOffset.y)>.52f,
                        "shared footpoint distribution favours lower cells: "+(faction<0?"Neutral":((CrownFaction)faction).ToString()));
                }
                var state=State(map);string snapshot;int authoredGiantCount;
                using(var layout=CrownTerrainAdapter.Build(map,catalog))
                {
                    CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);
                    var trees=layout.Forests.Placements;
                    Check(trees.Count>0,"individual tree placements generated");
                    foreach(var tree in trees)
                    {
                        int owner=layout.Factions.FactionAt(tree.Cell);
                        if(owner!=(int)CrownFaction.Republic)continue;
                        var profile=authored.Trees[tree.Variant];
                        CheckRange(tree,profile,republic.ForestScale);
                        foreach(var rule in profile.RequiredCells)
                            if(!map.InBounds(new CrownCell(tree.Cell.X+rule.Offset.x,tree.Cell.Y+rule.Offset.y)) ||
                                map.BaseTerrain(new CrownCell(tree.Cell.X+rule.Offset.x,tree.Cell.Y+rule.Offset.y))!=rule.Type)
                                throw new InvalidOperationException("A configured terrain prerequisite was ignored");
                    }
                    Check(true,"every tree respects its size range and configured terrain prerequisites");
                    for(int a=0;a<trees.Count;a++)for(int b=a+1;b<trees.Count;b++)
                        if(Vector2.Distance(trees[a].Position,trees[b].Position)+.00001f<trees[a].Profile.SpacingTo(trees[b].Profile))
                            throw new InvalidOperationException("Reserved trunk spacing violated");
                    Check(true,"reserved trunk spacing holds across cell borders and offset trees");
                    authoredGiantCount=trees.Count(t=>t.ProfileId==authored.Trees[7].Id);
                    Check(authoredGiantCount>0,"authored low-weight giant appears among companion trees");
                    Check(trees.Any(t=>t.Variant==6 && layout.Factions.FactionAt(t.Cell)==(int)CrownFaction.Republic),"second Southern European tree species participates");
                    snapshot=Snapshot(trees);int bakes=layout.Forests.BakeCount;
                    layout.Bind(material);layout.PrepareSurface(material);layout.PrepareSurface(material);
                    Check(layout.Forests.BakeCount==bakes && layout.BakeCount==1,"unchanged placements and forest pixels are reused by the terrain cache");
                    Capture(material,map,"republic-connected-forest",96);
                    File.WriteAllText(Output+"placements.csv","Id,CellX,CellY,FootX,FootY,Size,MinSpacing\n"+string.Join("\n",trees.Select(t=>$"{t.ProfileId},{t.Cell.X},{t.Cell.Y},{t.Position.x},{t.Position.y},{t.Size},{t.MinSpacing}")));
                }
                using(var repeat=CrownTerrainAdapter.Build(map,catalog))
                {
                    CrownTerritoryRules.Refresh(state);repeat.Factions.Update(state);repeat.Bind(material);
                    Check(Snapshot(repeat.Forests.Placements)==snapshot,"same map and configuration reproduce identical trees without consuming battle RNG");
                }
                var forced=JsonUtility.FromJson<CrownForestProfileDocument>(JsonUtility.ToJson(authored));
                foreach(var profile in forced.Trees)profile.Weight=0;forced.Trees[7].Weight=1;republic.Forest=forced;
                using(var constrained=CrownTerrainAdapter.Build(map,catalog))
                {
                    CrownTerritoryRules.Refresh(state);constrained.Factions.Update(state);constrained.Bind(material);
                    Check(constrained.Forests.Placements.Any(t=>t.ProfileId==forced.Trees[7].Id),"configured large-tree condition admits valid forest blocks");
                    Check(constrained.Forests.Placements.Where(t=>t.ProfileId==forced.Trees[7].Id).All(t=>t.Cell.Y!=1),"lone cells and one-cell-wide strips reject the large tree");
                    var giants=constrained.Forests.Placements.Where(t=>t.ProfileId==forced.Trees[7].Id).ToArray();
                    for(int a=0;a<giants.Length;a++)for(int b=a+1;b<giants.Length;b++)
                        if(Vector2.Distance(giants[a].Position,giants[b].Position)+.00001f<forced.Trees[7].SpacingTo(forced.Trees[7]))
                            throw new InvalidOperationException("Long-range spacing between giant components was ignored");
                    Check(giants.Length>1,"multiple large components respect their configured long-range pair spacing");
                }
                forced.Trees[7].RequiredCells=new[]{new CrownForestCellRequirement{Offset=new Vector2Int(1,0),Terrain="Road"}};
                var besideRoad=Map(6,6);besideRoad.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(2,2),Terrain=CrownTerrain.Forest});
                besideRoad.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(3,2),Terrain=CrownTerrain.Road});
                using(var generic=CrownTerrainAdapter.Build(besideRoad,catalog))
                {
                    generic.Factions.Update(State(besideRoad));generic.Bind(material);
                    Check(generic.Forests.Placements.Any(t=>t.ProfileId==forced.Trees[7].Id),"generic prerequisite interpreter supports a configured Road neighbour without a forest-block special case");
                }
                republic.Forest=authored;
                var converted=Map(24,16);converted.Terrain.AddRange(map.Terrain.Where(t=>!t.Cell.Equals(new CrownCell(11,8))));
                using(var rebuilt=CrownTerrainAdapter.Build(converted,catalog))
                {
                    rebuilt.Factions.Update(State(converted));rebuilt.Bind(material);
                    Check(rebuilt.Forests.Placements.All(t=>!t.Cell.Equals(new CrownCell(11,8))),"converted terrain rebuild removes former tree origins");
                    Check(rebuilt.Forests.Placements.Where(t=>t.ProfileId==authored.Trees[7].Id).All(t=>t.Cell.X!=10 || t.Cell.Y!=7),"conversion re-evaluates neighbouring tree prerequisites");
                    int bakes=rebuilt.Forests.BakeCount;rebuilt.Bind(material);Check(rebuilt.Forests.BakeCount==bakes,"converted layout is cached after its initial assembly");
                }
                var invalid=JsonUtility.FromJson<CrownForestProfileDocument>(JsonUtility.ToJson(authored));invalid.Trees[0].MinSize=float.NaN;
                bool rejected=false;try{invalid.Validate();}catch(ArgumentException){rejected=true;}
                Check(rejected,"non-finite per-tree configuration rejected");
                Check(!ShaderUtil.ShaderHasError(material.shader) && !ShaderUtil.ShaderHasError(Shader.Find("Crown/ForestComposition")),"terrain and individual-tree compositor shaders compile");
                records.Add("INFO authored giant count="+authoredGiantCount);
            }
            catch(Exception error){records.Add("FAIL "+error);throw;}
            finally{republic.Forest=authored;UnityEngine.Object.DestroyImmediate(material);File.WriteAllLines(Output+"verification.txt",records);}
            return string.Join("\n",records);
        }
        public static string RunBoundaryCases()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var goblin=CrownFactionCsvData.Get(CrownFaction.Goblin).TerrainDocument;var authored=goblin.Forest;
            var material=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_TerrainSurface.mat"));
            int boundaryTotal=0;var records=new List<string>();
            try
            {
                // Deliberately sparser than the authored forest, so the boundary-first placement must do work.
                var sparse=JsonUtility.FromJson<CrownForestProfileDocument>(JsonUtility.ToJson(authored));
                foreach(var tree in sparse.Trees.Take(8))tree.MinSpacing=.55f;goblin.Forest=sparse;
                for(int sample=0;sample<8;sample++)
                {
                    var map=Map(12+sample,10);
                    for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
                        if(x%4==0 || y%3==0 || x==map.Width-1)map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,y),Terrain=CrownTerrain.Forest});
                    var state=State(map);state.Armies[0].Info.Faction=CrownFaction.Goblin;CrownTerritoryRules.Refresh(state);
                    string first;int boundaryCount;
                    using(var layout=CrownTerrainAdapter.Build(map,DataApi.GetData<CrownMapCatalogData>()))
                    {
                        layout.Factions.Update(state);layout.Bind(material);var trees=layout.Forests.Placements;
                        CheckBoundaryCoverage(map,trees,"sparse-"+sample);boundaryCount=layout.Forests.BoundaryTreeCount;boundaryTotal+=boundaryCount;
                        if(trees.Any(t=>t.Position.y-Mathf.Floor(t.Position.y)<CrownForestLayout.TopFootpointInset-.00001f))throw new InvalidOperationException("Top exclusion violated by boundary-first placement");
                        for(int a=0;a<trees.Count;a++)for(int b=a+1;b<trees.Count;b++)
                            if(Vector2.Distance(trees[a].Position,trees[b].Position)+.00001f<trees[a].Profile.SpacingTo(trees[b].Profile))throw new InvalidOperationException("Boundary-first placement violated minimum pair spacing");
                        first=Snapshot(trees);int bakes=layout.Forests.BakeCount;layout.Bind(material);
                        if(layout.Forests.BakeCount!=bakes)throw new InvalidOperationException("Boundary-first placement bypassed the existing cache");
                    }
                    using(var repeat=CrownTerrainAdapter.Build(map,DataApi.GetData<CrownMapCatalogData>()))
                    {
                        repeat.Factions.Update(state);repeat.Bind(material);
                        if(Snapshot(repeat.Forests.Placements)!=first)throw new InvalidOperationException("Boundary-first placement is not deterministic");
                    }
                    records.Add($"PASS sparse case {sample}: boundary={boundaryCount}; coverage, exclusion, pair spacing, determinism and cache");
                }
                if(boundaryTotal==0)throw new InvalidOperationException("Boundary-first placement branch was not exercised");
                records.Add("PASS actual boundary trees="+boundaryTotal);
            }
            catch(Exception error){records.Add("FAIL "+error);throw;}
            finally{goblin.Forest=authored;UnityEngine.Object.DestroyImmediate(material);Directory.CreateDirectory("AutoDoc/Temp/ForestEdgeFirst/Validation/");File.WriteAllLines("AutoDoc/Temp/ForestEdgeFirst/Validation/sparse-cases.txt",records);}
            return string.Join("\n",records);
        }
        public static string RunAuthoredMaps()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            const string output="AutoDoc/Temp/ForestEdgeFirst/Validation/";Directory.CreateDirectory(output);
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var catalog=DataApi.GetData<CrownMapCatalogData>();var records=new List<string>();
            var material=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_TerrainSurface.mat"));
            try
            {
                foreach(var map in catalog.Maps)for(int faction=-1;faction<Enum.GetValues(typeof(CrownFaction)).Length;faction++)
                {
                    var armies=Enumerable.Range(0,Math.Max(1,map.Buildings.Max(b=>b.Owner)+1)).Select(_=>new CrownArmyState{Info={Faction=(CrownFaction)Math.Max(0,faction)}}).ToArray();
                    var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,Armies=armies};
                    foreach(var building in map.Buildings)state.Buildings.Add(new CrownBuildingState{Id=building.Id,Owner=faction<0?-1:building.Owner,Prosperity=3});
                    CrownTerritoryRules.Refresh(state);
                    using var layout=CrownTerrainAdapter.Build(map,catalog);layout.Factions.Update(state);layout.Bind(material);
                    var trees=layout.Forests.Placements;string label=map.Id+"-"+(faction<0?"neutral":((CrownFaction)faction).ToString().ToLowerInvariant());
                    CheckBoundaryCoverage(map,trees,label);
                    if(trees.Count(t=>t.Boundary)!=layout.Forests.BoundaryTreeCount || trees.Any(t=>t.Position.y-Mathf.Floor(t.Position.y)<CrownForestLayout.TopFootpointInset-.00001f))
                        throw new InvalidOperationException("Boundary lock or exclusion failed: "+label);
                    if(faction==(int)CrownFaction.Goblin)Capture(material,map,label,48,output);
                    records.Add($"PASS {label}: boundary={layout.Forests.BoundaryTreeCount}, total={trees.Count}; same-cell boundary bands and exclusion");
                }
            }
            catch(Exception error){records.Add("FAIL "+error);throw;}
            finally{UnityEngine.Object.DestroyImmediate(material);File.WriteAllLines(output+"authored-maps.txt",records);}
            return string.Join("\n",records);
        }
        private static void CheckBoundaryCoverage(CrownMapDefinition map,IReadOnlyList<CrownForestTreePlacement> placements,string label)
        {
            const string output="AutoDoc/Temp/ForestEdgeFirst/Validation/";Directory.CreateDirectory(output);
            var svg=new System.Text.StringBuilder();float maximum=0;int probes=0;
            string Number(float value)=>value.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture);
            svg.Append($"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 {map.Width*48} {map.Height*48+28}'>");
            svg.Append("<rect width='100%' height='100%' fill='#19232c'/><g stroke-width='1'>");
            bool Forest(int x,int y)=>x>=0 && y>=0 && x<map.Width && y<map.Height && map.BaseTerrain(new CrownCell(x,y))==CrownTerrain.Forest;
            void Probe(CrownCell cell,int edge,float x,float y)
            {
                var point=new Vector2(x,y);float distance=float.PositiveInfinity;
                foreach(var tree in placements)
                {
                    if(!tree.Boundary || !tree.Cell.Equals(cell) || !string.IsNullOrEmpty(tree.Profile.SpriteKey))continue;
                    float localX=tree.Position.x-cell.X,localY=tree.Position.y-cell.Y;
                    float inset=edge==0?localY:edge==1?1-localY:edge==2?localX:1-localX;
                    if(localX<0 || localX>1 || localY<0 || localY>1 || inset>CrownForestLayout.BoundaryBandWidth)continue;
                    distance=Mathf.Min(distance,Vector2.Distance(tree.Position,point));
                }
                maximum=Mathf.Max(maximum,distance);probes++;
                if(distance>CrownForestLayout.MaximumBoundaryTreeDistance+.00001f)
                    throw new InvalidOperationException($"Uncovered {label} forest boundary at {point}: {distance}");
                svg.Append($"<circle cx='{Number(x*48)}' cy='{Number(y*48)}' r='2' fill='#69caff'/>");
            }
            for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
            {
                if(!Forest(x,y))continue;
                svg.Append($"<rect x='{x*48}' y='{y*48}' width='48' height='48' fill='#426346' stroke='#8a9d8c'/>");
                svg.Append($"<rect x='{x*48}' y='{y*48}' width='48' height='{Number(48*CrownForestLayout.TopFootpointInset)}' fill='#d85959' opacity='.5'/>");
                for(int i=0;i<2;i++)
                {
                    float along=.25f+i*.5f;
                    var cell=new CrownCell(x,y);
                    if(!Forest(x,y-1))Probe(cell,0,x+along,y);
                    if(!Forest(x,y+1))Probe(cell,1,x+along,y+1);
                    if(!Forest(x-1,y))Probe(cell,2,x,y+along);
                    if(!Forest(x+1,y))Probe(cell,3,x+1,y+along);
                }
            }
            foreach(var tree in placements)
                svg.Append($"<circle cx='{Number(tree.Position.x*48)}' cy='{Number(tree.Position.y*48)}' r='2.5' fill='{(tree.Boundary?"#ffac49":string.IsNullOrEmpty(tree.Profile.SpriteKey)?"#fff2a8":"#90e770")}' stroke='#17211a'/>");
            svg.Append($"</g><text x='8' y='{map.Height*48+20}' fill='white' font-size='13'>{label}: red = forbidden; orange = boundary trees; yellow = interior; blue = edge probes; max={Number(maximum)}</text></svg>");
            File.WriteAllText(output+label+"-footpoints.svg",svg.ToString());
            File.WriteAllText(output+label+"-coverage.txt",$"PASS boundary probes={probes}; maximum distance={maximum}; limit={CrownForestLayout.MaximumBoundaryTreeDistance}");
        }
        private static CrownMapDefinition Map(int width,int height)
        {
            var map=new CrownMapDefinition{Id="individual-tree-proof",Width=width,Height=height};
            for(int y=2;y<height;y+=5)for(int x=2;x<width;x+=5)
                map.Buildings.Add(new CrownBuildingDefinition{Id=$"proof-{x}-{y}",TemplateId="village-spawn-4",Anchor=new CrownCell(x,y),Owner=0,Headquarters=true});
            return map;
        }
        private static CrownBattleState State(CrownMapDefinition map)
        {
            var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,Armies=new[]{new CrownArmyState{Info={Faction=CrownFaction.Republic}}}};
            foreach(var building in map.Buildings)state.Buildings.Add(new CrownBuildingState{Id=building.Id,Owner=0,Prosperity=3});
            CrownTerritoryRules.Refresh(state);return state;
        }
        private static void CheckRange(CrownForestTreePlacement tree,CrownForestTreeProfile profile,float scale)
        {if(tree.Size<profile.MinSize*scale-.00001f || tree.Size>profile.MaxSize*scale+.00001f)throw new InvalidOperationException("Tree size outside authored range");}
        private static string Snapshot(IReadOnlyList<CrownForestTreePlacement> trees)
            =>string.Join(";",trees.Select(t=>$"{t.ProfileId}:{t.Cell.X}:{t.Cell.Y}:{t.Position.x:R}:{t.Position.y:R}:{t.Size:R}:{t.Boundary}"));
        private static void Capture(Material material,CrownMapDefinition map,string name,int pixels,string outputDirectory=null)
        {
            var target=RenderTexture.GetTemporary(map.Width*pixels,map.Height*pixels,0,RenderTextureFormat.ARGB32);
            var previous=RenderTexture.active;bool srgb=GL.sRGBWrite;var image=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);
            try
            {
                material.SetFloat("_UseBakedSurface",0);material.SetVector("_PreviewCell",new Vector4(0,0,0,2));material.SetColor("_Color",Color.white);
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;Graphics.Blit(Texture2D.whiteTexture,target,material);
                RenderTexture.active=target;image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();File.WriteAllBytes((outputDirectory??Output)+name+".png",image.EncodeToPNG());
            }
            finally{RenderTexture.active=previous;GL.sRGBWrite=srgb;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.DestroyImmediate(image);}
        }
    }
}
