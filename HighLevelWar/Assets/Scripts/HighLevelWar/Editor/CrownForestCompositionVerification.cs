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
                var neutral=JsonUtility.FromJson<CrownForestTemplateDocument>(ResourceApi.LoadTextAsset("CrownForestTemplates_Neutral").text);
                neutral.Validate();
                var documents=new Dictionary<string,CrownForestTemplateDocument>{{neutral.AtlasSpriteKey,neutral}};
                foreach(CrownFaction faction in Enum.GetValues(typeof(CrownFaction)))
                {
                    var doc=CrownFactionCsvData.Get(faction).TerrainDocument;doc.Validate(faction);
                    documents.Add(doc.ForestTemplates.AtlasSpriteKey,doc.ForestTemplates);
                    Check(ResourceApi.LoadSprite(doc.ForestTemplates.AtlasSpriteKey)!=null,"atlas loads through ResourceApi: "+faction);
                    Check(!doc.Textures.Any(t=>t.Type==CrownTerrain.Forest),"no individual-tree terrain override: "+faction);
                }
                Check(documents.Values.All(d=>d.HasIndividualModels && d.Templates.Length>=8),"at least eight fixed placement templates for each palette");
                foreach(var document in documents.Values)
                {
                    Check(document.Models.Any(m=>!m.NoShadow),"ordinary trees remain available: "+document.AtlasSpriteKey);
                    if(document.AtlasSpriteKey.EndsWith("_Goblin",StringComparison.Ordinal))
                        Check(document.Models.Count(m=>m.Id.EndsWith("-shrub",StringComparison.Ordinal))==2,"goblin shrubs retained");
                    Check(document.Templates.SelectMany(t=>t.Plants).Select(p=>p.Model).Distinct().Count()==document.Models.Length,
                        "every model appears in a fixed template: "+document.AtlasSpriteKey);
                }
                var map=new CrownMapDefinition{Id="forest-template-proof",Width=14,Height=12};
                for(int y=2;y<10;y++)for(int x=1;x<13;x++)
                    if(x!=6 || y!=5)map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,y),Terrain=CrownTerrain.Forest});
                map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(6,5),Terrain=CrownTerrain.Road});
                // Thin strip, map edge and isolated cell supplement the connected block and its internal hole.
                for(int x=0;x<5;x++)map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,0),Terrain=CrownTerrain.Forest});
                map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(0,11),Terrain=CrownTerrain.Forest});
                map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(13,0),Terrain=CrownTerrain.Forest});
                map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(13,11),Terrain=CrownTerrain.Forest});
                for(int y=1;y<12;y+=4)for(int x=1;x<14;x+=4)
                    map.Buildings.Add(new CrownBuildingDefinition{Id="proof-"+x+"-"+y,TemplateId="village-spawn-4",Anchor=new CrownCell(x,y),Owner=0,Headquarters=true});
                int forestCount=map.Terrain.Count(t=>t.Terrain==CrownTerrain.Forest);
                foreach(int faction in new[]{-1}.Concat(Enum.GetValues(typeof(CrownFaction)).Cast<CrownFaction>().Select(f=>(int)f)))
                {
                    var state=State(map,faction);string snapshot;
                    using(var layout=CrownTerrainAdapter.Build(map,catalog))
                    {
                        CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);
                        Check(layout.Forests.Placements.Count==forestCount,"exactly one grove per forest cell: "+faction);
                        ValidatePlacements(layout,map);
                        Check(true,"shared-edge uniqueness, boundary and terrain requirements: "+faction);
                        ValidateModelDrawings(layout.Forests,documents,map);
                        if(faction==(int)CrownFaction.DesertNomads)
                        {
                            var palette=CrownFactionCsvData.Get((CrownFaction)faction).TerrainDocument.ForestTemplates;
                            var water=palette.Models.Where(m=>m.Id.StartsWith("oasis",StringComparison.Ordinal)).ToArray();
                            Check(water.Length>1 && water.All(m=>m.NoShadow),"multiple shadow-free oasis models");
                            var pools=layout.Forests.Drawings.Where(p=>p.AtlasSpriteKey==palette.AtlasSpriteKey &&
                                water.Any(m=>(Rect)m.SourceUv==p.SourceUv)).ToArray();
                            Check(pools.Length>0 && pools.Length<forestCount,"weighted oasis selection leaves ordinary groves");
                            foreach(var pool in pools)
                            {
                                for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)
                                {
                                    var cell=new CrownCell(pool.Cell.X+dx,pool.Cell.Y+dy);
                                    if(!map.InBounds(cell) || map.BaseTerrain(cell)!=CrownTerrain.Forest)
                                        throw new InvalidOperationException("Oasis on an exposed forest edge");
                                }
                            }
                            Check(true,"oases are surrounded by forest on all eight sides");
                        }
                        Check(true,"fixed model size, roots, depth and all four map edges: "+faction);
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
                Check(CrownSpriteOrder.BuildingBase+127*129<CrownSpriteOrder.Forest && CrownSpriteOrder.Forest<1 && 16511<CrownSpriteOrder.Ghost,
                    "building, forest, unit and ghost sorting ranges do not overlap on the maximum map");
                Check(Enumerable.Range(0,128).All(y=>
                {
                    int row=CrownSpriteOrder.ForestCell(0,y,128);
                    return row<CrownSpriteOrder.UnitCell(0,y,128) && (y==0 || row>CrownSpriteOrder.UnitCell(127,y-1,128));
                }),"every forest row keeps its position relative to units at maximum map size");
                var invalid=JsonUtility.FromJson<CrownForestTemplateDocument>(JsonUtility.ToJson(authored));
                invalid.Templates[0].DrawOffset=new Vector2(-.5f,0);bool rejected=false;
                try{invalid.Validate();}catch(ArgumentException){rejected=true;}
                Check(rejected,"excessive tile overhang rejected");
                invalid=JsonUtility.FromJson<CrownForestTemplateDocument>(JsonUtility.ToJson(authored));invalid.Templates[1].Id=invalid.Templates[0].Id;rejected=false;
                try{invalid.Validate();}catch(ArgumentException){rejected=true;}
                Check(rejected,"duplicate template IDs rejected");
                invalid=JsonUtility.FromJson<CrownForestTemplateDocument>(JsonUtility.ToJson(authored));
                invalid.Templates[0].Plants[0].Root=new Vector2(-.01f,.9f);rejected=false;
                try{invalid.Validate();}catch(ArgumentException){rejected=true;}
                Check(rejected,"invalid plant root rejected");
                foreach(var actual in catalog.Maps)
                using(var layout=CrownTerrainAdapter.Build(actual,catalog))
                {
                    layout.Bind(material);ValidatePlacements(layout,actual);
                    ValidateModelDrawings(layout.Forests,documents,actual);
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
                var neutral=JsonUtility.FromJson<CrownForestTemplateDocument>(ResourceApi.LoadTextAsset("CrownMeadowTemplates_Neutral").text);
                var rotations=new Dictionary<CrownCell,float>();
                for(int f=-1;f<Enum.GetValues(typeof(CrownFaction)).Length;f++)
                {
                    string name=f<0?"Neutral":((CrownFaction)f).ToString();
                    var document=f<0?neutral:CrownFactionCsvData.Get((CrownFaction)f).TerrainDocument.MeadowTemplates;
                    Check(document!=null && document.Templates.Length==16,"sixteen authored meadow templates: "+name);
                    document.Validate();Check(ResourceApi.LoadSprite(document.AtlasSpriteKey)!=null,"dedicated meadow atlas loads: "+name);
                    float minimumAccentWeight=document.Templates.Where(t=>!t.Id.StartsWith("meadow-earth-",StringComparison.Ordinal)).Min(t=>t.Weight);
                    Check(document.Templates.Count(t=>t.Id.StartsWith("meadow-earth-",StringComparison.Ordinal) && t.Weight<minimumAccentWeight)==4,
                        "four earthen breaks stay rarer than any accent: "+name);
                    var state=State(map,f);uint random=state.RandomState;
                    using var layout=CrownTerrainAdapter.Build(map,catalog);
                    CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);
                    var byCell=layout.Meadows.Placements.ToDictionary(p=>p.Cell);
                    int eligible=0;float expectedEmpty=0;
                    for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
                    {
                        var cell=new CrownCell(x,y);
                        if(map.BaseTerrain(cell)!=CrownTerrain.Plain || map.Buildings.Exists(b=>b.Contains(cell)))continue;
                        int faction=layout.Factions.FactionAt(cell);eligible++;
                        var meadow=faction<0?neutral:CrownFactionCsvData.Get((CrownFaction)faction).TerrainDocument.MeadowTemplates;
                        expectedEmpty+=(meadow??neutral).EmptyProbability;
                    }
                    float empty=1-layout.Meadows.Placements.Count/(float)eligible;
                    Check(Mathf.Abs(empty-expectedEmpty/eligible)<.14f,"observed empty density follows the configured territory mix: "+name+"="+empty);
                    Check(layout.Meadows.Placements.Any(p=>p.AtlasSpriteKey==document.AtlasSpriteKey),"source faction is represented in its own territory: "+name);
                    Check(layout.Meadows.Placements.Any(p=>p.RotationDegrees<-5) && layout.Meadows.Placements.Any(p=>p.RotationDegrees>5) &&
                        layout.Meadows.Placements.All(p=>Mathf.Abs(p.RotationDegrees)<=18),"meadow templates tilt narrowly in both directions: "+name);
                    Check(layout.Meadows.Placements.All(p=>!rotations.TryGetValue(p.Cell,out float angle) || p.RotationDegrees==angle),
                        "the same meadow cell keeps its angle across ownership changes: "+name);
                    foreach(var placement in layout.Meadows.Placements)
                    {
                        rotations.TryAdd(placement.Cell,placement.RotationDegrees);
                        Check(map.BaseTerrain(placement.Cell)==CrownTerrain.Plain && !map.Buildings.Any(b=>b.Anchor.Equals(placement.Cell) || b.Members.Contains(placement.Cell)),"decoration stays outside occupied/road/water/forest cells: "+placement.Cell);
                        foreach(var offset in new[]{new CrownCell(1,0),new CrownCell(0,1)})
                            if(byCell.TryGetValue(new CrownCell(placement.Cell.X+offset.X,placement.Cell.Y+offset.Y),out var neighbour))
                                Check(placement.Template.Id!=neighbour.Template.Id,"neighbouring meadow templates do not repeat");
                    }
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
                if(p.RotationDegrees!=0)throw new InvalidOperationException("Grove layout must retain authored orientation");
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
            =>string.Join(";",placements.Select(p=>p.Cell.X+","+p.Cell.Y+":"+p.AtlasSpriteKey+":"+p.Template.Id+":"+p.RotationDegrees.ToString("R")));
        private static void ValidateModelDrawings(CrownForestLayout layout,Dictionary<string,CrownForestTemplateDocument> documents,CrownMapDefinition map)
        {
            var mapSize=new Vector2(map.Width,map.Height);
            var groups=layout.Drawings.ToLookup(p=>p.Cell);
            foreach(var selection in layout.Placements)
            {
                var document=documents[selection.AtlasSpriteKey];
                var drawings=groups[selection.Cell].ToArray();
                if(drawings.Length!=selection.Template.Plants.Length)throw new InvalidOperationException("Plant number disagrees with the authored template");
                foreach(var plant in selection.Template.Plants)
                {
                    var model=document.Models[plant.Model];
                    Vector2 foot=new Vector2(selection.Cell.X,selection.Cell.Y)+plant.Root;
                    Vector2 rootOffset=Vector2.Scale(model.Root,model.Size);
                    Vector2 authoredPosition=foot-rootOffset;
                    Vector2 expectedPosition=Vector2.Max(Vector2.zero,Vector2.Min(authoredPosition,mapSize-model.Size));
                    if(!drawings.Any(d=>d.NoShadow==model.NoShadow && d.DrawRect.size==model.Size && d.SourceUv==(Rect)model.SourceUv &&
                        (d.DrawRect.position-expectedPosition).sqrMagnitude<1e-9f &&
                        (d.Foot-expectedPosition-rootOffset).sqrMagnitude<1e-9f))
                        throw new InvalidOperationException("Plant changed size or moved farther than the map edge required");
                }
            }
            foreach(var drawing in layout.Drawings)
            {
                Rect bounds=drawing.DrawRect;
                if(bounds.xMin<0 || bounds.yMin<0 || bounds.xMax>map.Width+1e-5f || bounds.yMax>map.Height+1e-5f)
                    throw new InvalidOperationException("Plant draw rectangle crossed the map boundary");
            }
            for(int i=1;i<layout.Drawings.Count;i++)
            {
                var a=layout.Drawings[i-1];var b=layout.Drawings[i];
                if(a.Cell.Y>b.Cell.Y || a.Cell.Y==b.Cell.Y && (a.Foot.y>b.Foot.y || a.Foot.y==b.Foot.y && a.Foot.x<b.Foot.x))
                    throw new InvalidOperationException("Forest paintings must draw upper first and right first for a shared depth");
            }
        }
        private static int PaintedPixels(RenderTexture source,bool requireOutline=false)
        {
            var old=RenderTexture.active;var texture=new Texture2D(source.width,source.height,TextureFormat.RGBA32,false);
            try
            {
                RenderTexture.active=source;texture.ReadPixels(new Rect(0,0,source.width,source.height),0,0);texture.Apply();var pixels=texture.GetPixels32();
                // Painted linework has antialiased charcoal edges. Count visible dark ink rather than an exact black pixel.
                if(requireOutline && pixels.Count(p=>p.a>=160 && p.r<=48 && p.g<=48 && p.b<=48)<100)
                    throw new InvalidOperationException("Dark forest contour missing");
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
