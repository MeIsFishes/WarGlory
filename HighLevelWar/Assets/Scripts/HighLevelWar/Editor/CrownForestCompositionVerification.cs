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
