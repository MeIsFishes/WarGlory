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
        public const string Output="AutoDoc/Temp/ForestTemplates/Validation/";
        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            Directory.CreateDirectory(Output);var records=new List<string>();
            void Check(bool condition,string message){records.Add((condition?"PASS ":"FAIL ")+message);if(!condition)throw new InvalidOperationException(message);}
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var catalog=DataApi.GetData<CrownMapCatalogData>();
            var material=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_TerrainSurface.mat"));
            var republic=CrownFactionCsvData.Get(CrownFaction.Republic).TerrainDocument;var authored=republic.Forest;
            try
            {
                foreach(CrownFaction faction in Enum.GetValues(typeof(CrownFaction)))
                {
                    var doc=CrownFactionCsvData.Get(faction).TerrainDocument;doc.Validate(faction);
                    Check(doc.ForestTemplates.Templates.Length>=8,"at least eight whole groves: "+faction);
                    Check(ResourceApi.LoadSprite(doc.ForestTemplates.AtlasSpriteKey)!=null,"atlas loads through ResourceApi: "+faction);
                    Check(!doc.Textures.Any(t=>t.Type==CrownTerrain.Forest),"no individual-tree terrain override: "+faction);
                }
                var map=new CrownMapDefinition{Id="forest-template-proof",Width=14,Height=12};
                for(int y=2;y<10;y++)for(int x=1;x<13;x++)
                    if(x!=6 || y!=5)map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,y),Terrain=CrownTerrain.Forest});
                map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(6,5),Terrain=CrownTerrain.Road});
                // Thin strip, map edge and isolated cell supplement the connected block and its internal hole.
                for(int x=0;x<5;x++)map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,0),Terrain=CrownTerrain.Forest});
                map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(13,11),Terrain=CrownTerrain.Forest});
                for(int y=1;y<12;y+=4)for(int x=1;x<14;x+=4)
                    map.Buildings.Add(new CrownBuildingDefinition{Id="proof-"+x+"-"+y,TemplateId="village-spawn-4",Anchor=new CrownCell(x,y),Owner=0,Headquarters=true});
                int forestCount=map.Terrain.Count(t=>t.Terrain==CrownTerrain.Forest);
                for(int faction=-1;faction<3;faction++)
                {
                    var state=State(map,faction);string snapshot;
                    using(var layout=CrownTerrainAdapter.Build(map,catalog))
                    {
                        CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);
                        Check(layout.Forests.Placements.Count==forestCount,"exactly one grove per forest cell: "+faction);
                        ValidatePlacements(layout,map);
                        Check(true,"shared-edge uniqueness, boundary and terrain requirements: "+faction);
                        if(faction==1)Check(layout.Forests.Placements.Any(p=>p.Template.Id=="grove-08"),"interior oak grove is represented");
                        snapshot=Snapshot(layout.Forests.Placements);
                        int bakes=layout.Forests.BakeCount;var active=RenderTexture.active;
                        layout.Forests.Prepare(material);layout.PrepareSurface(material);
                        Check(layout.Forests.BakeCount==bakes && RenderTexture.active==active,"unchanged data reuses forest cache and restores render target: "+faction);
                        Check(PaintedPixels(layout.Forests.Surface,true)>100,"composition contains visible forest pixels and black contours: "+faction);
                        Capture(layout.Forests.Surface,"atlas-map-"+faction);
                        layout.Forests.Surface.Release();layout.Forests.Prepare(material);
                        Check(layout.Forests.BakeCount==bakes+1 && PaintedPixels(layout.Forests.Surface)>100,"lost GPU surface recreates visible forest: "+faction);
                        if(faction>=0)
                        {
                            foreach(var b in state.Buildings)b.Owner=-1;
                            CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Forests.Prepare(material);
                            Check(layout.Forests.BakeCount==bakes+2 && layout.Forests.Placements.Count==forestCount && PaintedPixels(layout.Forests.Surface)>100,
                                "capture/observed faction change rebuilds once without disappearing: "+faction);
                            ValidatePlacements(layout,map);
                        }
                    }
                    using(var repeat=CrownTerrainAdapter.Build(map,catalog))
                    {
                        var repeated=State(map,faction);CrownTerritoryRules.Refresh(repeated);repeat.Factions.Update(repeated);repeat.Bind(material);
                        Check(Snapshot(repeat.Forests.Placements)==snapshot,"deterministic template choice: "+faction);
                    }
                }
                // A real data-only neighbour condition: oak grove now requires a Road on its right.
                var conditional=JsonUtility.FromJson<CrownForestTemplateDocument>(JsonUtility.ToJson(authored));
                conditional.Templates[7].Weight=100;conditional.Templates[7].AllowBoundary=true;
                conditional.Templates[7].RequiredCells=new[]{new CrownForestCellRequirement{Offset=new Vector2Int(1,0),Terrain="Road"}};
                conditional.Validate();republic.Forest=conditional;
                using(var layout=CrownTerrainAdapter.Build(map,catalog))
                {
                    var state=State(map,1);CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);
                    ValidatePlacements(layout,map);
                    Check(layout.Forests.Placements.Any(p=>p.Template.Id=="grove-08" && p.Cell.Equals(new CrownCell(5,5))),"generic custom Road condition selects an eligible grove");
                }
                republic.Forest=authored;
                var impossible=JsonUtility.FromJson<CrownForestTemplateDocument>(JsonUtility.ToJson(authored));
                foreach(var template in impossible.Templates)template.Weight=0;
                impossible.Templates[0].Weight=1;republic.Forest=impossible;
                bool impossibleRejected=false;
                try
                {
                    using var layout=CrownTerrainAdapter.Build(map,catalog);
                    var state=State(map,1);CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);
                }
                catch(InvalidOperationException error){impossibleRejected=error.Message.Contains("shared-edge uniqueness");}
                Check(impossibleRejected,"unsatisfiable palette reports an error instead of repeating a shared-edge template");
                republic.Forest=authored;
                Check(CrownSpriteOrder.BuildingBase+127*129<CrownSpriteOrder.Forest && CrownSpriteOrder.Forest<1 && 16511<CrownSpriteOrder.Fog,
                    "building, forest, unit and fog sorting ranges do not overlap on the maximum map");
                var invalid=JsonUtility.FromJson<CrownForestTemplateDocument>(JsonUtility.ToJson(authored));
                invalid.Templates[0].DrawOffset=new Vector2(-.5f,0);bool rejected=false;
                try{invalid.Validate();}catch(ArgumentException){rejected=true;}
                Check(rejected,"excessive tile overhang rejected");
                invalid=JsonUtility.FromJson<CrownForestTemplateDocument>(JsonUtility.ToJson(authored));invalid.Templates[1].Id=invalid.Templates[0].Id;rejected=false;
                try{invalid.Validate();}catch(ArgumentException){rejected=true;}
                Check(rejected,"duplicate template IDs rejected");
                foreach(var actual in catalog.Maps)
                using(var layout=CrownTerrainAdapter.Build(actual,catalog))
                {
                    layout.Bind(material);ValidatePlacements(layout,actual);
                    Check(layout.Forests.Placements.Count==actual.Terrain.Count(t=>t.Terrain==CrownTerrain.Forest),"authored map "+actual.Id);
                }
                Check(!ShaderUtil.ShaderHasError(Shader.Find("Crown/ForestComposition")),"whole-grove compositor shader compiles");
            }
            catch(Exception error){records.Add("FAIL "+error);throw;}
            finally{republic.Forest=authored;UnityEngine.Object.DestroyImmediate(material);File.WriteAllLines(Output+"verification.txt",records);}
            return string.Join("\n",records);
        }
        public static string RunMeadows()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            const string output="AutoDoc/Temp/MeadowTemplates16/Validation/";
            Directory.CreateDirectory(output);var records=new List<string>();
            void Check(bool condition,string message){records.Add((condition?"PASS ":"FAIL ")+message);if(!condition)throw new InvalidOperationException(message);}
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var catalog=DataApi.GetData<CrownMapCatalogData>();
            var material=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_TerrainSurface.mat"));
            var map=new CrownMapDefinition{Id="meadow-templates-proof",Width=18,Height=14};
            for(int x=0;x<map.Width;x++)map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,8),Terrain=CrownTerrain.Road});
            for(int x=0;x<map.Width;x++)map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,1),Terrain=CrownTerrain.Water});
            for(int x=1;x<5;x++)map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,4),Terrain=CrownTerrain.Forest});
            map.Buildings.Add(new CrownBuildingDefinition{Id="headquarters",TemplateId="village-spawn-4",Anchor=new CrownCell(8,6),Members=new(){new CrownCell(9,6)},Owner=0,Headquarters=true});
            void Ground(string name,int pixels,Vector2? closeup=null)
            {
                int width=(closeup.HasValue?1:map.Width)*pixels,height=(closeup.HasValue?1:map.Height)*pixels;
                var target=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32);var prior=RenderTexture.active;bool srgb=GL.sRGBWrite;
                var image=new Texture2D(width,height,TextureFormat.RGBA32,false);
                try
                {
                    material.SetFloat("_UseBakedSurface",0);material.SetColor("_Color",Color.white);
                    material.SetVector("_PreviewCell",closeup.HasValue?new Vector4(closeup.Value.x,closeup.Value.y,0,1):new Vector4(0,0,0,2));
                    GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;Graphics.Blit(Texture2D.whiteTexture,target,material);
                    RenderTexture.active=target;image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();File.WriteAllBytes(output+name+".png",image.EncodeToPNG());
                }
                finally{RenderTexture.active=prior;GL.sRGBWrite=srgb;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.DestroyImmediate(image);}
            }
            try
            {
                string emptySnapshot=null;
                for(int f=-1;f<Enum.GetValues(typeof(CrownFaction)).Length;f++)
                {
                    string name=f<0?"Neutral":((CrownFaction)f).ToString();
                    var document=f<0?JsonUtility.FromJson<CrownForestTemplateDocument>(ResourceApi.LoadTextAsset("CrownMeadowTemplates_Neutral").text):CrownFactionCsvData.Get((CrownFaction)f).TerrainDocument.MeadowTemplates;
                    Check(document!=null && document.Templates.Length==16 && Mathf.Abs(document.EmptyProbability-.4f)<.00001f,"sixteen templates and forty-percent empty probability: "+name);
                    document.Validate();Check(ResourceApi.LoadSprite(document.AtlasSpriteKey)!=null,"dedicated meadow atlas loads: "+name);
                    float totalWeight=document.Templates.Sum(t=>t.Weight);
                    Check(document.Templates.Take(8).All(t=>Mathf.Approximately(t.Weight,10)) && document.Templates.Skip(8).Take(4).All(t=>Mathf.Approximately(t.Weight,7)) && document.Templates.Skip(12).All(t=>Mathf.Approximately(t.Weight,8)),"JSON weights distinguish eight small and four medium accents from two small and two large earth patches: "+name);
                    Check(document.Templates.Skip(8).Take(4).All(t=>Mathf.Abs((1-document.EmptyProbability)*t.Weight/totalWeight-.03f)<.00001f),"each earth variant targets three percent of eligible cells before neighbour constraints: "+name);
                    var state=State(map,f);uint random=state.RandomState;
                    using var layout=CrownTerrainAdapter.Build(map,catalog);
                    CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);
                    var byCell=layout.Meadows.Placements.ToDictionary(p=>p.Cell);
                    int eligible=map.Width*map.Height-map.Terrain.Count-map.Buildings.Sum(b=>1+b.Members.Count);
                    float empty=1-layout.Meadows.Placements.Count/(float)eligible;
                    Check(empty>.32f && empty<.48f,"observed empty density is consistent with configured probability: "+name+"="+empty);
                    Check(layout.Meadows.Placements.Select(p=>p.Template.Id).Distinct().Count()==16,"all sixteen meadow variants appear: "+name);
                    Check(layout.Meadows.Placements.Any(p=>p.AtlasSpriteKey==document.AtlasSpriteKey),"source faction is represented in its own territory: "+name);
                    foreach(var placement in layout.Meadows.Placements)
                    {
                        Check(map.BaseTerrain(placement.Cell)==CrownTerrain.Plain && !map.Buildings.Any(b=>b.Anchor.Equals(placement.Cell) || b.Members.Contains(placement.Cell)),"decoration stays outside occupied/road/water/forest cells: "+placement.Cell);
                        foreach(var offset in new[]{new CrownCell(1,0),new CrownCell(0,1)})
                            if(byCell.TryGetValue(new CrownCell(placement.Cell.X+offset.X,placement.Cell.Y+offset.Y),out var neighbour))
                                Check(placement.Template.Id!=neighbour.Template.Id,"neighbouring meadow templates do not repeat");
                    }
                    string cells=string.Join(";",layout.Meadows.Placements.Select(p=>p.Cell.X+","+p.Cell.Y));
                    if(emptySnapshot==null)emptySnapshot=cells;else Check(emptySnapshot==cells,"empty pattern stays stable across faction changes: "+name);
                    string snapshot=Snapshot(layout.Meadows.Placements);int bakes=layout.Meadows.BakeCount;
                    layout.Bind(material);Check(layout.Meadows.BakeCount==bakes && snapshot==Snapshot(layout.Meadows.Placements),"unchanged data reuses deterministic meadow cache: "+name);
                    using(var repeated=CrownTerrainAdapter.Build(map,catalog))
                    {CrownTerritoryRules.Refresh(state);repeated.Factions.Update(state);repeated.Bind(material);Check(snapshot==Snapshot(repeated.Meadows.Placements),"rebuilding does not redraw the random layout: "+name);}
                    layout.Bind(material);Check(state.RandomState==random,"meadow selection does not consume battle RNG: "+name);
                    Check(PaintedPixels(layout.Meadows.Surface)>100,"transparent meadow layer contains visible decoration: "+name);
                    Ground("meadow-"+name,72);
                    if(f==1 || f==3)
                    {
                        Ground("meadow-"+name+"-6x",288);
                        var p=layout.Meadows.Placements.First(p=>p.AtlasSpriteKey==document.AtlasSpriteKey);
                        Ground("meadow-"+name+"-closeup-6x",288,new Vector2(p.Cell.X,map.Height-1-p.Cell.Y));
                    }
                    layout.PrepareSurface(material);int groundBakes=layout.BakeCount;layout.PrepareSurface(material);
                    Check(layout.BakeCount==groundBakes,"ground cache is reused with meadow overlay: "+name);
                    var topology=layout.Topology.GetPixels32();Check(topology.All(p=>p.a==0 || p.a==8 || p.a==16),"no legacy random grass or pebble tags remain: "+name);
                }
                Check(!material.HasProperty("_DetailTex") && !material.HasProperty("_ShoreTex"),"legacy scatter texture inputs are removed");
                Check(!ShaderUtil.ShaderHasError(material.shader),"terrain shader compiles with authored meadow overlay");
            }
            catch(Exception error){records.Add("FAIL "+error);throw;}
            finally{UnityEngine.Object.DestroyImmediate(material);File.WriteAllLines(output+"verification.txt",records);}
            return string.Join("\n",records.Where(r=>!r.Contains("outside occupied")&&!r.Contains("neighbouring meadow")));
        }
        private static CrownBattleState State(CrownMapDefinition map,int faction)
        {
            var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,Armies=new[]{new CrownArmyState{Info={Faction=(CrownFaction)Math.Max(0,faction)}}}};
            foreach(var b in map.Buildings)state.Buildings.Add(new CrownBuildingState{Id=b.Id,Owner=faction<0?-1:0,Prosperity=3});
            return state;
        }
        private static void ValidatePlacements(CrownTerrainLayout layout,CrownMapDefinition map)
        {
            var byCell=layout.Forests.Placements.ToDictionary(p=>p.Cell);
            foreach(var p in layout.Forests.Placements)
            {
                if(map.BaseTerrain(p.Cell)!=CrownTerrain.Forest)throw new InvalidOperationException("Grove outside forest");
                Rect content=p.Template.ContentBounds;var drawn=p.DrawRect;
                float top=drawn.y+content.yMin*drawn.height-p.Cell.Y,bottom=drawn.y+content.yMax*drawn.height-p.Cell.Y;
                if(top<-.18001f || bottom>.99001f)throw new InvalidOperationException("Forest silhouette crossed its footline or top allowance");
                var edges=layout.Forests.BoundaryAt(p.Cell);
                if((edges&CrownForestBoundary.Left)!=0 && drawn.x+content.xMin*drawn.width<p.Cell.X-.08001f ||
                    (edges&CrownForestBoundary.Right)!=0 && drawn.x+content.xMax*drawn.width>p.Cell.X+1.08001f)
                    throw new InvalidOperationException("Forest silhouette crossed its exposed side allowance");
                if(!p.Template.AllowBoundary && layout.Forests.BoundaryAt(p.Cell)!=CrownForestBoundary.None)throw new InvalidOperationException("Interior template at forest boundary");
                foreach(var offset in new[]{new CrownCell(1,0),new CrownCell(0,1)})
                    if(byCell.TryGetValue(new CrownCell(p.Cell.X+offset.X,p.Cell.Y+offset.Y),out var other) && other.Template.Id==p.Template.Id)
                        throw new InvalidOperationException("Shared-edge template repetition");
                foreach(var requirement in p.Template.RequiredCells)
                {
                    var cell=new CrownCell(p.Cell.X+requirement.Offset.x,p.Cell.Y+requirement.Offset.y);
                    if(!map.InBounds(cell) || map.BaseTerrain(cell)!=requirement.Type)throw new InvalidOperationException("Template condition violated");
                }
            }
        }
        private static string Snapshot(IReadOnlyList<CrownForestTemplatePlacement> placements)
            =>string.Join(";",placements.Select(p=>p.Cell.X+","+p.Cell.Y+":"+p.AtlasSpriteKey+":"+p.Template.Id));
        private static int PaintedPixels(RenderTexture source,bool requireOutline=false)
        {
            var old=RenderTexture.active;var texture=new Texture2D(source.width,source.height,TextureFormat.RGBA32,false);
            try
            {
                RenderTexture.active=source;texture.ReadPixels(new Rect(0,0,source.width,source.height),0,0);texture.Apply();var pixels=texture.GetPixels32();
                if(requireOutline && !pixels.Any(p=>p.a>50 && p.r<4 && p.g<4 && p.b<4))throw new InvalidOperationException("Black forest contour missing");
                return pixels.Count(p=>p.a>20);
            }
            finally{RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(texture);}
        }
        private static void Capture(RenderTexture source,string name)
        {
            var old=RenderTexture.active;var texture=new Texture2D(source.width,source.height,TextureFormat.RGBA32,false);
            try{RenderTexture.active=source;texture.ReadPixels(new Rect(0,0,source.width,source.height),0,0);texture.Apply();File.WriteAllBytes(Output+name+".png",texture.EncodeToPNG());}
            finally{RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(texture);}
        }
    }
}
