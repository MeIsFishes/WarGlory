using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownVillageTemplateAssets
    {
        public static void ConfigureVillageSampling(TextureImporter importer)
        {
            if(!importer.assetPath.StartsWith("Assets/Resources/Crown/Art/Buildings/Crown_Village_",StringComparison.Ordinal))return;
            // RGB color-key backgrounds must not be averaged into opaque roof edges.
            bool alpha=importer.DoesSourceTextureHaveAlpha();
            importer.mipmapEnabled=alpha;
            importer.filterMode=alpha?FilterMode.Trilinear:FilterMode.Bilinear;
            importer.mipmapFilter=TextureImporterMipFilter.KaiserFilter;
            importer.mipMapBias=alpha?-.5f:0;
        }
        public static string UpdateVillageSampling()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>("Assets/Resources/Crown/Data/CrownMapCatalogData.asset");
            var seen=new HashSet<string>();int count=0;
            foreach(var template in catalog.BuildingTemplates)
            {
                if(!seen.Add(template.SpriteKey))continue;
                var importer=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/Crown/Art/Buildings/"+template.SpriteKey+".png");
                ConfigureVillageSampling(importer);importer.SaveAndReimport();if(importer.mipmapEnabled)count++;
            }
            return "Village sources="+seen.Count+"; native-alpha mipmaps="+count;
        }
        public static string UpdateVillageRoadGround()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>("Assets/Resources/Crown/Data/CrownMapCatalogData.asset");
            Undo.RecordObject(catalog,"Configure village road ground");
            foreach(var template in catalog.BuildingTemplates)ConfigureRoadGround(template);
            catalog.Validate(false);EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
            return "Configured model-bound road ground regions";
        }
        private static void ConfigureRoadGround(CrownBuildingTemplate template)
        {
            switch(template.SpriteKey)
            {
                case "Crown_Village_CrossFarm5":
                    template.RoadGroundRegions=new List<Rect>{
                    new Rect(.485f,.025f,.085f,.315f),new Rect(.445f,.34f,.045f,.14f),
                    new Rect(.605f,.36f,.04f,.13f),new Rect(.46f,.50f,.16f,.085f)};break;
                case "Crown_Village_CornerNW":
                    template.RoadGroundRegions=new List<Rect>{
                    new Rect(.46f,.19f,.052f,.26f),new Rect(.14f,.15f,.30f,.06f),
                    new Rect(.61f,.45f,.30f,.045f),new Rect(.40f,.46f,.09f,.035f)};break;
                case "Crown_Village_CornerSE":
                    template.RoadGroundRegions=new List<Rect>{
                    new Rect(.56f,.08f,.17f,.37f),new Rect(.47f,.39f,.20f,.06f),
                    new Rect(.64f,.06f,.15f,.14f)};break;
                case "Crown_Village_CornerNE":
                    template.RoadGroundRegions=new List<Rect>{
                    new Rect(.29f,.355f,.21f,.038f),new Rect(.57f,.16f,.055f,.14f),
                    new Rect(.69f,.085f,.13f,.06f)};break;
                case "Crown_Village_Square2":
                    template.RoadGroundRegions=new List<Rect>{
                    new Rect(.405f,.05f,.20f,.315f),new Rect(.345f,.235f,.30f,.13f)};break;
                case "Crown_Village_CrossMarket5":
                    template.RoadGroundRegions=new List<Rect>{
                    new Rect(.46f,.035f,.085f,.26f),new Rect(.475f,.445f,.05f,.145f),
                    new Rect(.40f,.55f,.22f,.04f),new Rect(.32f,.325f,.16f,.035f),
                    new Rect(.55f,.325f,.13f,.035f)};break;
                // These assets expose the map through their open ground.
                // Their gardens and workshop equipment must not become road material.
                case "Crown_Village_L3":
                case "Crown_Village_Cross5":
                case "Crown_Village_Rectangle6":
                case "Crown_Village_FarmSquare2":
                    template.RoadGroundRegions=new List<Rect>();break;
            }
        }
        public static string UpdateVillageArt()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("请在Edit Mode更新村庄素材");
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>("Assets/Resources/Crown/Data/CrownMapCatalogData.asset");
            var draft=UnityEngine.Object.Instantiate(catalog);draft.name=catalog.name;
            try
            {
                if(draft.Template("village-cross-farm-5")==null)
                {
                    var farm=JsonUtility.FromJson<CrownBuildingTemplate>(JsonUtility.ToJson(draft.Template("village-cross-5")));
                    farm.Id="village-cross-farm-5";farm.SpriteKey="Crown_Village_CrossFarm5";draft.BuildingTemplates.Add(farm);
                }
                foreach(var variant in new[]{new[]{"village-cross-market-5","village-cross-5","Crown_Village_CrossMarket5"},new[]{"village-square-farm-2","village-square-2","Crown_Village_FarmSquare2"}})
                    if(draft.Template(variant[0])==null)
                    {
                        var model=JsonUtility.FromJson<CrownBuildingTemplate>(JsonUtility.ToJson(draft.Template(variant[1])));
                        model.Id=variant[0];model.SpriteKey=variant[2];draft.BuildingTemplates.Add(model);
                    }
                foreach(var template in draft.BuildingTemplates)
                {
                    switch(template.SpriteKey)
                    {
                        case "Crown_Village_Square2":
                            template.UseMapGround=true;template.UseChromaMatte=false;
                            SetNativeArtwork(template,"钟楼庭院 · 2×2",580,new Vector2(337,337),new Rect(.10f,.385f,.79f,.48f),new Rect(.735f,.68f,.135f,.31f),new Rect(.165f,.215f,.16f,.16f));break;
                        case "Crown_Village_CornerNW":
                            template.UseMapGround=true;
                            template.UseChromaMatte=false;
                            ConfigureNorthWestManor(template);break;
                        case "Crown_Village_CornerSE":
                            template.UseMapGround=true;
                            template.UseChromaMatte=false;
                            SetNativeArtwork(template,"谷仓农庄 · 东南",535,new Vector2(852.5f,992.5f),new Rect(.51f,.46f,.49f,.49f),new Rect(.04f,.15f,.46f,.38f),new Rect(.84f,.23f,.14f,.16f));
                            template.OwnershipTintRegions=new List<Rect>{new(.52f,.59f,.48f,.35f),new(.51f,.51f,.19f,.20f),new(.04f,.22f,.47f,.28f),new(.84f,.30f,.14f,.11f)};break;
                        case "Crown_Village_CornerNE":
                            template.UseMapGround=true;
                            template.UseChromaMatte=false;
                            // Native 975x1614 painted inn with side wall and local courtyard.
                            // Keep the 452px ground-cell registration; the sign and soft soil
                            // transition are not footprint boundaries. Source coordinates are top-left.
                            SetNativeArtwork(template,"旅店马厩 · 东北",452,new Vector2(736,822),new Rect(.03f,.39f,.73f,.555f),new Rect(.65f,.35f,.35f,.44f),new Rect(.60f,.14f,.24f,.20f),new Rect(.89f,.16f,.10f,.22f));
                            template.OwnershipTintRegions=new List<Rect>{new(.035f,.64f,.80f,.28f),new(.60f,.47f,.40f,.25f),new(.28f,.52f,.32f,.06f),new(.58f,.21f,.42f,.18f)};break;
                        case "Crown_Village_L3":
                            template.UseMapGround=true;template.UseChromaMatte=true;
                            // Three-cell L: the upper-right ground quadrant stays open.
                            // Source pixels and map cells share one scale on both axes.
                            SetNativeArtwork(template,"工匠作坊 · L形",512,new Vector2(256,624),new Rect(.02f,.51f,.47f,.355f),new Rect(.02f,.19f,.48f,.32f),new Rect(.50f,.24f,.48f,.26f),new Rect(.52f,.15f,.18f,.15f));break;
                        case "Crown_Village_Cross5":
                            template.UseMapGround=true;
                            template.UseChromaMatte=false;
                            ConfigureCrossManor(template);break;
                        case "Crown_Village_CrossFarm5":
                            template.UseMapGround=true;
                            template.UseChromaMatte=false;
                            SetNativeArtwork(template,"风车农田 · 十字",390,new Vector2(630,685),new Rect(.37f,.58f,.34f,.41f),new Rect(.075f,.335f,.375f,.31f),new Rect(.505f,.375f,.10f,.115f));break;
                        case "Crown_Village_Rectangle6":
                            template.UseMapGround=true;
                            template.UseChromaMatte=false;
                            SetNativeArtwork(template,"洋房谷仓 · 3×2",1130f/3,new Vector2(625,template.Id=="village-rectangle-north-6"?2780f/3:550),new Rect(.475f,.455f,.46f,.43f),new Rect(.06f,.45f,.40f,.355f),new Rect(.07f,.20f,.29f,.27f),new Rect(.64f,.31f,.13f,.17f));break;
                        case "Crown_Village_CrossMarket5":
                            template.UseMapGround=true;
                            template.UseChromaMatte=false;
                            SetNativeArtwork(template,"商贸集市 · 十字",380,new Vector2(627,684),new Rect(.355f,.59f,.30f,.39f),new Rect(.06f,.365f,.25f,.305f),new Rect(.67f,.365f,.30f,.31f),new Rect(.345f,.365f,.31f,.18f));break;
                        case "Crown_Village_FarmSquare2":
                            template.UseMapGround=true;template.UseChromaMatte=true;
                            // Portrait source: 512 pixels per square cell, front fence at y=1320.
                            // Calibrate both axes uniformly; the courtyard carries the extra depth.
                            SetNativeArtwork(template,"谷仓菜园 · 2×2",512,new Vector2(256,552),new Rect(.05f,.52f,.535f,.43f),new Rect(.585f,.49f,.38f,.385f),new Rect(.11f,.34f,.215f,.17f));break;
                        default:throw new InvalidOperationException("村庄尚未配齐新版素材: "+template.Id);
                    }
                    ConfigureOwnershipTint(template);
                    ConfigureRoadGround(template);
                }
                foreach(var map in draft.Maps)foreach(var building in map.Buildings)
                {
                    // Explicit authored farm variant, paired to preserve map balance.
                    if(map.Id=="forest-ridges" && building.TemplateId=="village-cross-5")
                        CrownBuildingEditing.ApplyTemplate(draft,map,building,"village-cross-farm-5");
                    if(map.Id=="open-plains" && building.TemplateId=="village-cross-5")
                        CrownBuildingEditing.ApplyTemplate(draft,map,building,"village-cross-market-5");
                    foreach(var decoration in building.Decorations)
                    {
                        var cell=decoration.Cell;
                        bool edge=!building.Contains(new CrownCell(cell.X-1,cell.Y)) || !building.Contains(new CrownCell(cell.X+1,cell.Y)) ||
                            !building.Contains(new CrownCell(cell.X,cell.Y-1)) || !building.Contains(new CrownCell(cell.X,cell.Y+1));
                        if(edge && decoration.ArtId=="village-garden")decoration.ArtId=map.BaseTerrain(cell)==CrownTerrain.Road?"courtyard-road":"courtyard-plain";
                    }
                }
                draft.Validate(false);
                var imported=new HashSet<string>();foreach(var template in draft.BuildingTemplates)if(imported.Add(template.SpriteKey))ImportVillage(template.SpriteKey);
                Undo.RecordObject(catalog,"Update diverse frontal village art");EditorUtility.CopySerialized(draft,catalog);EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
                return "已更新 "+draft.BuildingTemplates.Count+" 个完整村庄模板、"+imported.Count+" 张素材，实际占地保持绑定";
            }
            finally{UnityEngine.Object.DestroyImmediate(draft);}
        }
        private static void ConfigureCrossManor(CrownBuildingTemplate template)
        {
            // Portrait art extends upward; a single pixel scale keeps ground cells square.
            // Anchor follows the side buildings' front walls, not the hanging decorations.
            SetNativeArtwork(template,"庄园集落 · 十字",362,new Vector2(566.5f,967),
                new Rect(.32f,.48f,.45f,.44f),new Rect(.025f,.18f,.42f,.27f),
                new Rect(.64f,.18f,.34f,.31f),new Rect(.48f,.245f,.115f,.13f));
        }
        public static string UpdateCrossManor()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            ImportVillage("Crown_Village_Cross5");
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>("Assets/Resources/Crown/Data/CrownMapCatalogData.asset");
            var draft=UnityEngine.Object.Instantiate(catalog);draft.name=catalog.name;
            try
            {
                var template=draft.Template("village-cross-5");
                ConfigureCrossManor(template);ConfigureOwnershipTint(template);
                draft.Validate(false);Undo.RecordObject(catalog,"Update cross manor art calibration");
                EditorUtility.CopySerialized(draft,catalog);EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
                return "Updated cross manor; five-cell footprint and map placements preserved";
            }
            finally{UnityEngine.Object.DestroyImmediate(draft);}
        }
        private static void ConfigureNorthWestManor(CrownBuildingTemplate template)
        {
            // Taller painted hall; the ground registration and three member cells stay fixed.
            SetNativeArtwork(template,"庄园院落 · 西北",499,new Vector2(309.5f,551.5f),
                new Rect(.12f,.51f,.87f,.445f),new Rect(.04f,.21f,.42f,.31f));
            template.OwnershipTintRegions=new List<Rect>{
                new Rect(.14f,.69f,.405f,.265f),new Rect(.46f,.59f,.51f,.19f),new Rect(.06f,.30f,.36f,.21f)};
        }
        public static string UpdateNorthWestManor()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            ImportVillage("Crown_Village_CornerNW");
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>("Assets/Resources/Crown/Data/CrownMapCatalogData.asset");
            var draft=UnityEngine.Object.Instantiate(catalog);draft.name=catalog.name;
            try
            {
                ConfigureNorthWestManor(draft.Template("village-corner-nw"));
                draft.Validate(false);
                Undo.RecordObject(catalog,"Update painted manor roof regions");
                EditorUtility.CopySerialized(draft,catalog);EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
                return "Updated northwest manor; maps and ground registration preserved";
            }
            finally{UnityEngine.Object.DestroyImmediate(draft);}
        }
        // Roof selections are artwork metadata. Shared rectangle artwork uses the same
        // regions for both placement anchors; neutral stone/thatch details stay authored.
        public static void ConfigureOwnershipTint(CrownBuildingTemplate template)
        {
            template.OwnershipTintStraw=template.SpriteKey=="Crown_Village_CrossFarm5";
            switch(template.SpriteKey)
            {
                // Main roof and belfry share the upper region; the well keeps its own
                // narrow region so courtyard timber does not become team-colored.
                case "Crown_Village_Square2": template.OwnershipTintRegions=new List<Rect>{new Rect(.15f,.59f,.72f,.41f),new Rect(.18f,.46f,.28f,.15f),new Rect(.09f,.51f,.15f,.12f),new Rect(.74f,.55f,.14f,.20f)}; break;
                case "Crown_Village_L3": template.OwnershipTintRegions=new List<Rect>{new Rect(.045f,.651f,.405f,.178f),new Rect(.025f,.318f,.46f,.19f),new Rect(.535f,.352f,.39f,.15f)}; break;
                case "Crown_Village_Cross5": template.OwnershipTintRegions=new List<Rect>{
                    new Rect(.28f,.68f,.50f,.25f),new Rect(.43f,.52f,.15f,.065f),
                    new Rect(.70f,.48f,.18f,.09f),new Rect(.45f,.24f,.21f,.08f),
                    new Rect(0,.54f,.30f,.14f),new Rect(.28f,.665f,.35f,.035f)}; break;
                case "Crown_Village_CrossFarm5": template.OwnershipTintRegions=new List<Rect>{new Rect(.085f,.435f,.315f,.21f)}; break;
                case "Crown_Village_Rectangle6": template.OwnershipTintRegions=new List<Rect>{new Rect(.475f,.505f,.455f,.38f),new Rect(.06f,.545f,.39f,.26f),new Rect(.07f,.275f,.285f,.19f),new Rect(.64f,.40f,.115f,.085f)}; break;
                case "Crown_Village_CrossMarket5": template.OwnershipTintRegions=new List<Rect>{new Rect(.37f,.832f,.238f,.14f)}; break;
                case "Crown_Village_FarmSquare2": template.OwnershipTintRegions=new List<Rect>{new Rect(.065f,.665f,.52f,.29f),new Rect(.05f,.57f,.125f,.14f),new Rect(.582f,.658f,.38f,.175f),new Rect(.74f,.57f,.085f,.04f)}; break;
            }
        }
        private static void Set(CrownBuildingTemplate template,string name,Vector2 size,Vector2 offset,params Rect[] occluders)
        {template.Name=name;template.ModelSize=size;template.ModelOffset=offset;template.Occluders=new List<Rect>(occluders);}
        // Artwork-authoring calibration, not an independent map placement setting.
        // Anchor is the placement cell center in source pixels, top-left origin.
        public static void SetNativeArtwork(CrownBuildingTemplate template,string name,float pixelsPerCell,Vector2 anchor,params Rect[] occluders)
        {
            if(template==null || !float.IsFinite(pixelsPerCell) || pixelsPerCell<=0 || !float.IsFinite(anchor.x) || !float.IsFinite(anchor.y))
                throw new ArgumentException("村庄原生像素标定无效");
            string path="Assets/Resources/Crown/Art/Buildings/"+template.SpriteKey+".png";
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if(sprite==null)throw new InvalidOperationException("缺少村庄Sprite: "+path);
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer==null || importer.spriteImportMode!=SpriteImportMode.Single)
                throw new InvalidOperationException("村庄标定要求完整单张Sprite: "+path);
            int width,height;importer.GetSourceTextureWidthAndHeight(out width,out height);
            if(Mathf.Abs(sprite.rect.width-width)>.5f || Mathf.Abs(sprite.rect.height-height)>.5f)
                throw new InvalidOperationException("请按原始分辨率导入后标定村庄: "+path);
            var size=sprite.rect.size;
            Set(template,name,size/pixelsPerCell,(size*.5f-anchor)/pixelsPerCell,occluders);
            template.Validate();
        }
        // One library entry owns both its complete artwork and its fixed grid footprint.
        // Map authors never combine a model and a separately selected shape.
        public static string BuildCompactVillages()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("请在Edit Mode安装完整村庄素材");
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>("Assets/Resources/Crown/Data/CrownMapCatalogData.asset");
            if(catalog==null)throw new InvalidOperationException("缺少地图配置");
            var draft=UnityEngine.Object.Instantiate(catalog);
            draft.name=catalog.name;
            try
            {
                var authored=new[]{
                    Village("corner-nw","转角村庄 · 西北","CornerNW",new[]{new CrownCell(0,0),new(1,0),new(0,1)},new[]{new Rect(.10f,.55f,.78f,.38f)}),
                    Village("corner-se","转角村庄 · 东南","CornerSE",new[]{new CrownCell(0,0),new(-1,0),new(0,-1)},new[]{new Rect(.50f,.53f,.40f,.40f),new Rect(.07f,.23f,.44f,.34f)}),
                    Village("corner-ne","转角村庄 · 东北","CornerNE",new[]{new CrownCell(0,0),new(-1,0),new(0,1)},new[]{new Rect(.08f,.58f,.80f,.34f),new Rect(.54f,.24f,.21f,.25f)}),
                    Village("cross-5","庭院村庄 · 十字","Cross5",new[]{new CrownCell(0,0),new(-1,0),new(1,0),new(0,-1),new(0,1)},new[]{new Rect(.37f,.66f,.25f,.20f),new Rect(.10f,.40f,.23f,.26f),new Rect(.63f,.40f,.22f,.26f),new Rect(.38f,.18f,.25f,.27f)}),
                    Village("rectangle-north-6","矩形村庄 · 南侧锚点","Rectangle6",new[]{new CrownCell(0,0),new(-1,0),new(1,0),new(-1,-1),new(0,-1),new(1,-1)},new[]{new Rect(.16f,.51f,.67f,.41f),new Rect(.65f,.24f,.19f,.39f)}),
                    Village("rectangle-south-6","矩形村庄 · 北侧锚点","Rectangle6",new[]{new CrownCell(0,0),new(-1,0),new(1,0),new(-1,1),new(0,1),new(1,1)},new[]{new Rect(.16f,.51f,.67f,.41f),new Rect(.65f,.24f,.19f,.39f)})};
                foreach(var entry in authored)
                {
                    var existing=draft.Template(entry.Id);
                    if(existing==null)draft.BuildingTemplates.Add(entry);
                    else if(JsonUtility.ToJson(existing)!=JsonUtility.ToJson(entry))
                        throw new InvalidOperationException("已有村庄素材已被修改，请核对后更新: "+entry.Id);
                }
                int changed=0;
                foreach(var map in draft.Maps)foreach(var building in map.Buildings)
                {
                    if(!string.IsNullOrEmpty(building.TemplateId))continue;
                    var shape=RelativeCells(building);
                    CrownBuildingTemplate match=null;
                    foreach(var entry in authored)if(shape.SetEquals(entry.Footprint)){match=entry;break;}
                    // Retire the rejected five-wide, seven-cell wings. Both become compact
                    // 3x2 villages, keeping their capture centers and rotational map balance.
                    if(match==null && shape.SetEquals(new[]{new CrownCell(0,0),new(-2,0),new(-1,0),new(1,0),new(2,0),new(0,-1),new(1,-1)}))
                        match=draft.Template("village-rectangle-north-6");
                    if(match==null && shape.SetEquals(new[]{new CrownCell(0,0),new(-2,0),new(-1,0),new(1,0),new(2,0),new(0,1),new(-1,1)}))
                        match=draft.Template("village-rectangle-south-6");
                    if(match==null)throw new InvalidOperationException("缺少对应完整村庄模型，请补画: "+map.Id+" / "+building.Id);
                    if(map.Id=="forest-ridges" && shape.Count==7 && match.Id.StartsWith("village-rectangle-",StringComparison.Ordinal))
                        foreach(var offset in match.Footprint)
                        {
                            var cell=new CrownCell(building.Anchor.X+offset.X,building.Anchor.Y+offset.Y);
                            // The revised paired villages need two matching clearings.
                            if((cell.Equals(new CrownCell(2,12)) || cell.Equals(new CrownCell(21,5))) && map.BaseTerrain(cell)==CrownTerrain.Forest)
                                draft.PaintTerrain(map,cell,CrownTerrain.Plain);
                        }
                    CrownBuildingEditing.ApplyTemplate(draft,map,building,match.Id);
                    changed++;
                }
                draft.Validate(false);
                foreach(var entry in authored)ImportVillage(entry.SpriteKey);
                // Commit only after every map and every required artwork has passed.
                Undo.RecordObject(catalog,"Replace compact whole villages");
                EditorUtility.CopySerialized(draft,catalog);EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
                return "完整村庄素材="+authored.Length+"；已迁移建筑="+changed+"；异形长条已替换为3×2矩形";
            }
            finally{UnityEngine.Object.DestroyImmediate(draft);}
        }
        private static HashSet<CrownCell> RelativeCells(CrownBuildingDefinition building)
        {
            var cells=new HashSet<CrownCell>{new(0,0)};
            foreach(var cell in building.Members)cells.Add(new CrownCell(cell.X-building.Anchor.X,cell.Y-building.Anchor.Y));
            return cells;
        }
        private static CrownBuildingTemplate Village(string id,string name,string image,CrownCell[] footprint,Rect[] occluders)
        {
            int left=0,right=0,top=0,bottom=0;
            foreach(var cell in footprint){left=Math.Min(left,cell.X);right=Math.Max(right,cell.X);top=Math.Min(top,cell.Y);bottom=Math.Max(bottom,cell.Y);}
            var entry=new CrownBuildingTemplate{Id="village-"+id,Name=name,SpriteKey="Crown_Village_"+image,
                Footprint=new List<CrownCell>(footprint),ModelSize=new Vector2(right-left+1,bottom-top+1),
                ModelOffset=new Vector2((left+right)*.5f,(top+bottom)*.5f),Occluders=new List<Rect>(occluders)};
            if(image=="Rectangle6")
            {
                // This artwork's raised roofs extend above its 3x2 ground footprint.
                // These are fixed artwork bounds, never additional occupied/input cells.
                entry.ModelSize=new Vector2(3.85f,3.2f);entry.ModelOffset+=new Vector2(0,-.1f);
            }
            entry.Validate();return entry;
        }
        private static void ImportVillage(string key)
        {
            string path="Assets/Resources/Crown/Art/Buildings/"+key+".png";
            AssetDatabase.ImportAsset(path);
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer==null)throw new InvalidOperationException("缺少完整村庄模型: "+path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.maxTextureSize=2048;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;
            ConfigureVillageSampling(importer);
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);
            settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);importer.SaveAndReimport();
            if(AssetDatabase.LoadAssetAtPath<Sprite>(path)==null)throw new InvalidOperationException("村庄模型未导入为Sprite: "+path);
        }
        public static string Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("请在Edit Mode安装村庄模板");
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>("Assets/Resources/Crown/Data/CrownMapCatalogData.asset");
            var templates=new[]{
                new CrownBuildingTemplate{Id="village-square-2",Name="方形村庄 · 2×2",SpriteKey="Crown_Village_Square2",Footprint=new List<CrownCell>{new(0,0),new(1,0),new(0,1),new(1,1)}},
                new CrownBuildingTemplate{Id="village-l-3",Name="L形村庄 · 3格",SpriteKey="Crown_Village_L3",Footprint=new List<CrownCell>{new(0,0),new(0,1),new(1,1)}}};
            foreach(var template in templates)
            {
                template.Validate();
                string path="Assets/Resources/Crown/Art/Buildings/"+template.SpriteKey+".png";
                var importer=AssetImporter.GetAtPath(path) as TextureImporter;
                if(importer==null)throw new InvalidOperationException("缺少村庄模型: "+path);
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                importer.maxTextureSize=1024;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;
                ConfigureVillageSampling(importer);
                var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);
                settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);importer.SaveAndReimport();
            }
            Undo.RecordObject(catalog,"Install Crown village templates");
            int added=0;
            foreach(var template in templates)if(catalog.Template(template.Id)==null){catalog.BuildingTemplates.Add(template);added++;}
            catalog.Validate(false);EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
            return "Village templates="+catalog.BuildingTemplates.Count+"; added="+added+"; authored maps preserved";
        }
    }
}

