using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownForestComponentVerification
    {
        public const string Output="AutoDoc/Temp/GoblinShrubsSpacing/Validation/";
        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            Directory.CreateDirectory(Output);var records=new List<string>();
            void Check(bool condition,string message){records.Add((condition?"PASS ":"FAIL ")+message);if(!condition)throw new InvalidOperationException(message);}
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var goblin=CrownFactionCsvData.Get(CrownFaction.Goblin).TerrainDocument;
            var authored=goblin.Forest;
            var material=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_TerrainSurface.mat"))
                {name="Crown component verification material",hideFlags=HideFlags.DontSave};
            try
            {
                var a=new CrownForestTreeProfile{Id="a",MinSpacing=.3f};var b=new CrownForestTreeProfile{Id="b",MinSpacing=.8f};
                Check(a.SpacingTo(b)==.8f && b.SpacingTo(a)==.8f,"legacy components use the larger fallback spacing symmetrically");
                a.SpacingRules=new[]{new CrownForestSpacingRule{OtherId="*",Distance=0}};
                Check(a.SpacingTo(b)==0 && b.SpacingTo(a)==0,"an explicit zero overrides the partner's fallback spacing");
                a.SpacingRules=new[]{new CrownForestSpacingRule{OtherId="*",Distance=0},new CrownForestSpacingRule{OtherId="b",Distance=.45f}};
                Check(a.SpacingTo(b)==.45f && b.SpacingTo(a)==.45f,"an exact component ID takes precedence over its wildcard");
                b.SpacingRules=new[]{new CrownForestSpacingRule{OtherId="a",Distance=.6f}};
                Check(a.SpacingTo(b)==.6f && b.SpacingTo(a)==.6f,"conflicting explicit pair rules resolve to the larger distance");
                Check(authored.Trees.Length==12,"Goblin keeps its eight base trees plus four additional components");
                var shrubs=authored.Trees.Skip(8).ToArray();
                Check(shrubs.Length==4 && shrubs.All(t=>!string.IsNullOrWhiteSpace(t.SpriteKey) && ResourceApi.LoadSprite(t.SpriteKey)!=null),"all four shrub sprite references load through ResourceApi");
                Check(shrubs.Select(t=>t.SourceUv).Distinct().Count()==4,"four shrubs use distinct authored atlas regions");
                Check(shrubs.All(t=>t.Weight<authored.Trees.Take(8).Min(tree=>tree.Weight)),"each shrub has a low authored selection weight");
                foreach(var shrub in shrubs)
                {
                    foreach(var tree in authored.Trees.Take(8))
                        Check(shrub.SpacingTo(tree)==0 && tree.SpacingTo(shrub)==0,"no shrub/tree separation: "+shrub.Id+" / "+tree.Id);
                    foreach(var other in shrubs)
                        if(shrub.SpacingTo(other)<=0)throw new InvalidOperationException("Shrubs require mutual spacing");
                }
                Check(true,"all shrub variants reserve spacing from all other shrub variants");
                var map=new CrownMapDefinition{Id="goblin-component-proof",Width=28,Height=18};
                for(int y=3;y<=14;y++)for(int x=2;x<=25;x++)map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,y),Terrain=CrownTerrain.Forest});
                for(int y=2;y<map.Height;y+=5)for(int x=2;x<map.Width;x+=5)
                    map.Buildings.Add(new CrownBuildingDefinition{Id=$"proof-{x}-{y}",TemplateId="village-spawn-4",Anchor=new CrownCell(x,y),Owner=0,Headquarters=true});
                var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,Armies=new[]{new CrownArmyState{Info={Faction=CrownFaction.Goblin}}}};
                foreach(var building in map.Buildings)state.Buildings.Add(new CrownBuildingState{Id=building.Id,Owner=0,Prosperity=3});
                var catalog=DataApi.GetData<CrownMapCatalogData>();string first;
                using(var layout=CrownTerrainAdapter.Build(map,catalog))
                {
                    CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);var placements=layout.Forests.Placements;
                    var bushes=placements.Where(t=>!string.IsNullOrEmpty(t.Profile.SpriteKey)).ToArray();
                    Check(bushes.Select(t=>t.ProfileId).Distinct().Count()==4,"all four shrub variants occur with the authored low weights");
                    Check(bushes.Length>0 && bushes.Length<placements.Count*.12f,"shrubs remain a small fraction of the forest");
                    Check(bushes.All(t=>map.BaseTerrain(t.Cell)==CrownTerrain.Forest),"shrub origins occur only in forest terrain");
                    for(int i=0;i<placements.Count;i++)for(int j=i+1;j<placements.Count;j++)
                        if(Vector2.Distance(placements[i].Position,placements[j].Position)+.00001f<placements[i].Profile.SpacingTo(placements[j].Profile))
                            throw new InvalidOperationException("A configured component pair distance was violated");
                    Check(true,"generated positions respect every resolved component pair distance");
                    first=Snapshot(placements);int baked=layout.Forests.BakeCount;layout.Bind(material);layout.PrepareSurface(material);layout.PrepareSurface(material);
                    Check(layout.Forests.BakeCount==baked && layout.BakeCount==1,"mixed sprite batches reuse the existing forest and terrain caches");
                    Capture(material,map,"goblin-shrubs-forest-1x",48);Capture(material,map,"goblin-shrubs-forest",96);Capture(material,map,"goblin-shrubs-forest-6x",288);
                    records.Add($"INFO shrub count={bushes.Length}, total components={placements.Count}");
                    File.WriteAllText(Output+"placements.csv","Id,CellX,CellY,FootX,FootY,Size\n"+string.Join("\n",placements.Select(t=>$"{t.ProfileId},{t.Cell.X},{t.Cell.Y},{t.Position.x},{t.Position.y},{t.Size}")));
                }
                using(var repeat=CrownTerrainAdapter.Build(map,catalog))
                {
                    CrownTerritoryRules.Refresh(state);repeat.Factions.Update(state);repeat.Bind(material);
                    Check(Snapshot(repeat.Forests.Placements)==first,"additional components preserve deterministic regeneration");
                }
                // Increasing tree-only spacing must not accidentally push shrubs away from trees.
                var roomy=JsonUtility.FromJson<CrownForestProfileDocument>(JsonUtility.ToJson(authored));
                foreach(var tree in roomy.Trees.Take(8))tree.MinSpacing=1.2f;goblin.Forest=roomy;
                using(var contact=CrownTerrainAdapter.Build(map,catalog))
                {
                    CrownTerritoryRules.Refresh(state);contact.Factions.Update(state);contact.Bind(material);var placements=contact.Forests.Placements;
                    var trees=placements.Where(t=>string.IsNullOrEmpty(t.Profile.SpriteKey)).ToArray();
                    Check(placements.Where(t=>!string.IsNullOrEmpty(t.Profile.SpriteKey)).Any(shrub=>trees.Any(tree=>Vector2.Distance(shrub.Position,tree.Position)<tree.MinSpacing)),
                        "explicit shrub/tree zero permits contact inside a tree's otherwise reserved radius");
                }
                goblin.Forest=authored;
                var invalid=JsonUtility.FromJson<CrownForestProfileDocument>(JsonUtility.ToJson(authored));invalid.Trees[8].SpacingRules[0].Distance=-1;
                bool rejected=false;try{invalid.Validate();}catch(ArgumentException){rejected=true;}Check(rejected,"negative pair spacing rejected");
                invalid=JsonUtility.FromJson<CrownForestProfileDocument>(JsonUtility.ToJson(authored));invalid.Trees[8].SourceUv=new CrownTextureRegion(0,0,0,1);
                rejected=false;try{invalid.Validate();}catch(ArgumentException){rejected=true;}Check(rejected,"invalid additional-component UV rejected");
                Check(!ShaderUtil.ShaderHasError(Shader.Find("Crown/ForestComposition")),"mixed-component compositor shader compiles");
            }
            catch(Exception error){records.Add("FAIL "+error);throw;}
            finally{goblin.Forest=authored;UnityEngine.Object.DestroyImmediate(material);File.WriteAllLines(Output+"verification.txt",records);}
            return string.Join("\n",records);
        }
        private static string Snapshot(IReadOnlyList<CrownForestTreePlacement> trees)
            =>string.Join(";",trees.Select(t=>$"{t.ProfileId}:{t.Position.x:R}:{t.Position.y:R}:{t.Size:R}"));
        private static void Capture(Material material,CrownMapDefinition map,string name,int pixels)
        {
            var target=RenderTexture.GetTemporary(map.Width*pixels,map.Height*pixels,0,RenderTextureFormat.ARGB32);var previous=RenderTexture.active;
            bool srgb=GL.sRGBWrite;var image=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);
            try
            {
                material.SetFloat("_UseBakedSurface",0);material.SetVector("_PreviewCell",new Vector4(0,0,0,2));material.SetColor("_Color",Color.white);
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;Graphics.Blit(Texture2D.whiteTexture,target,material);
                RenderTexture.active=target;image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();File.WriteAllBytes(Output+name+".png",image.EncodeToPNG());
            }
            finally{RenderTexture.active=previous;GL.sRGBWrite=srgb;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.DestroyImmediate(image);}
        }
    }
}
