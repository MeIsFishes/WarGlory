using System;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    /// <summary>Installs selectable terrain art without replacing authored choices or rule geometry.</summary>
    public static class CrownTerrainAssets
    {
        /// <summary>Shared sampling policy; pixel budgets, sprite metadata and compression stay with the source pipeline.</summary>
        public static bool ConfigureTerrainSampling(TextureImporter importer)
        {
            if(importer==null || !importer.assetPath.StartsWith("Assets/Resources/Crown/Art/Terrain/",StringComparison.Ordinal) ||
                !importer.assetPath.EndsWith(".png",StringComparison.OrdinalIgnoreCase))return false;
            bool changed=!importer.mipmapEnabled || importer.mipmapFilter!=TextureImporterMipFilter.KaiserFilter ||
                importer.filterMode!=FilterMode.Trilinear || importer.mipMapBias!=0 || importer.isReadable ||
                importer.wrapMode!=TextureWrapMode.Clamp || importer.npotScale!=TextureImporterNPOTScale.None ||
                !importer.sRGBTexture || !importer.alphaIsTransparency;
            importer.mipmapEnabled=true;importer.mipmapFilter=TextureImporterMipFilter.KaiserFilter;
            importer.filterMode=FilterMode.Trilinear;importer.mipMapBias=0;importer.isReadable=false;
            importer.wrapMode=TextureWrapMode.Clamp;importer.npotScale=TextureImporterNPOTScale.None;
            importer.sRGBTexture=true;importer.alphaIsTransparency=true;
            return changed;
        }
        public static void ConfigureFactionSampling(TextureImporter importer)
        {
            if(!importer.assetPath.StartsWith("Assets/Resources/Crown/Art/Terrain/Factions/",StringComparison.Ordinal))return;
            ConfigureTerrainSampling(importer);
        }
        public static string InstallVerticalBridge()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>("Assets/Resources/Crown/Data/CrownMapCatalogData.asset");
            Undo.RecordObject(catalog,"Add vertical bridge artwork");
            Add(catalog,"bridge-vertical","桥梁 · 纵向",CrownTerrain.Bridge,"Crown_Terrain_Bridge",1);
            catalog.Validate(false);EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
            return "Vertical bridge reuses authored masonry; existing maps unchanged";
        }
        public static void ConfigureRockSampling(TextureImporter importer)
        {
            if(!importer.assetPath.EndsWith("/Crown_Terrain_RockAtlas.png",StringComparison.Ordinal))return;
            ConfigureTerrainSampling(importer);
        }
        public static void ConfigureRockMaterial(Material material)
        {
            if(material==null || !material.HasProperty("_RockTex"))throw new InvalidOperationException("Missing terrain rock shader property");
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/Terrain/Crown_Terrain_RockAtlas.png");
            if(texture==null)throw new InvalidOperationException("Missing rock atlas");
            material.SetTexture("_RockTex",texture);EditorUtility.SetDirty(material);
        }
        public static string InstallRockArtwork()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            const string path="Assets/Resources/Crown/Art/Terrain/Crown_Terrain_RockAtlas.png";
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer==null || !importer.DoesSourceTextureHaveAlpha())throw new InvalidOperationException("Rock atlas requires native alpha");
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            ConfigureRockSampling(importer);importer.SaveAndReimport();
            ConfigureRockMaterial(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_TerrainSurface.mat"));
            AssetDatabase.SaveAssets();ResourcesDictionaryBuilder.BuildResourcesDictionary();
            return "Installed two mountain and two hill variants; authored selections unchanged";
        }
        public static void ConfigureForestSampling(TextureImporter importer)
        {
            if(!importer.assetPath.EndsWith("/Crown_Terrain_ForestAtlas.png",StringComparison.Ordinal))return;
            ConfigureTerrainSampling(importer);
        }
        public static void ConfigureShoreMaterial(Material material)
        {
            if(material==null || !material.HasProperty("_ShoreTex"))
                throw new InvalidOperationException("Import Crown/TerrainSurface with _ShoreTex before binding shore stones");
            const string path="Assets/Resources/Crown/Art/Terrain/Crown_Terrain_ShoreStones.png";
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(texture==null)throw new InvalidOperationException("Missing shore stones: "+path);
            material.SetTexture("_ShoreTex",texture);EditorUtility.SetDirty(material);
        }
        public static void ConfigureShoreSampling(TextureImporter importer)
        {
            if(!importer.assetPath.EndsWith("/Crown_Terrain_ShoreStones.png",StringComparison.Ordinal))return;
            ConfigureTerrainSampling(importer);
        }
        public static void ConfigureRoadMaterial(Material material)
        {
            foreach(var suffix in new[]{"Dirt","Gravel","Cobble"})
            {
                var path="Assets/Resources/Crown/Art/Terrain/Crown_Terrain_Road"+(suffix=="Dirt"?"":"_"+suffix)+".png";
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if(texture==null)throw new InvalidOperationException("Missing road material: "+path);
                material.SetTexture("_Road"+suffix+"Tex",texture);
            }
            EditorUtility.SetDirty(material);
        }
        public static bool ConfigureRoadSampling(TextureImporter importer)
        {
            string path=importer.assetPath;
            if(!path.EndsWith("/Crown_Terrain_Road.png",StringComparison.Ordinal) &&
                !path.EndsWith("/Crown_Terrain_Road_Gravel.png",StringComparison.Ordinal) &&
                !path.EndsWith("/Crown_Terrain_Road_Cobble.png",StringComparison.Ordinal))return false;
            bool changed=ConfigureTerrainSampling(importer);
            changed|=importer.textureType!=TextureImporterType.Sprite || importer.spriteImportMode!=SpriteImportMode.Single;
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            return changed;
        }
        public static string UpdateRoadSampling()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            foreach(var suffix in new[]{"","_Gravel","_Cobble"})
            {
                var path="Assets/Resources/Crown/Art/Terrain/Crown_Terrain_Road"+suffix+".png";
                var importer=AssetImporter.GetAtPath(path) as TextureImporter;
                if(importer==null)throw new InvalidOperationException("Missing road texture: "+path);
                if(ConfigureRoadSampling(importer))importer.SaveAndReimport();
            }
            return "Three road surfaces use the shared terrain mipmap policy; measured pixel budgets retained";
        }
        public static string ConnectCentralVillageRoads()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>("Assets/Resources/Crown/Data/CrownMapCatalogData.asset");
            var map=catalog.Find("twin-crossings");
            var cells=new[]{new CrownCell(7,8),new CrownCell(8,8),new CrownCell(15,9),new CrownCell(16,9)};
            foreach(var cell in cells)
                if(!map.Buildings.Exists(b=>b.Contains(cell)))throw new InvalidOperationException("Expected central village member: "+cell);
            Undo.RecordObject(catalog,"Connect central village roads");
            foreach(var cell in cells)catalog.PaintTerrain(map,cell,CrownTerrain.Road);
            for(int y=8;y<=9;y++)foreach(int x in new[]{9,10,13,14})
                if(map.BaseTerrain(new CrownCell(x,y))==CrownTerrain.Road)
                    catalog.PaintTerrain(map,new CrownCell(x,y),CrownTerrain.Road);
            catalog.Validate(false);EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
            return "Central approaches use gravel; four existing village members connect wide bridge approaches to narrow internal roads. Building membership unchanged.";
        }
        public static string Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>("Assets/Resources/Crown/Data/CrownMapCatalogData.asset");
            bool authorDefaults=catalog.TerrainArt.Count==0;
            Undo.RecordObject(catalog,"Install Crown terrain library");
            foreach(CrownTerrain terrain in Enum.GetValues(typeof(CrownTerrain)))
                Add(catalog,terrain.ToString().ToLowerInvariant()+"-base",CrownUiText.Terrain(terrain)+" · 基础",terrain,"Crown_Terrain_"+terrain);
            Add(catalog,"plain-quiet","草地 · 疏朗",CrownTerrain.Plain,"Crown_Terrain_Plain_Quiet");
            Add(catalog,"water-calm","水面 · 平缓",CrownTerrain.Water,"Crown_Terrain_Water_Calm");
            Add(catalog,"road-vertical","道路 · 纵向",CrownTerrain.Road,"Crown_Terrain_Road",1);
            Add(catalog,"bridge-vertical","桥梁 · 纵向",CrownTerrain.Bridge,"Crown_Terrain_Bridge",1);
            Add(catalog,"road-gravel","道路 · 沙石（自动衔接）",CrownTerrain.Road,"Crown_Terrain_Road_Gravel");
            Add(catalog,"road-cobble","道路 · 铺石（自动衔接）",CrownTerrain.Road,"Crown_Terrain_Road_Cobble");
            foreach(var art in catalog.TerrainArt)
                if(art.Id=="road-gravel" || art.Id=="road-cobble")art.RoadSurface=true;
            Add(catalog,"courtyard-plain","村庄庭院 · 平原规则",CrownTerrain.Plain,"Crown_Terrain_Village_Courtyard");
            Add(catalog,"courtyard-road","村庄庭院 · 道路规则",CrownTerrain.Road,"Crown_Terrain_Village_Courtyard");
            Add(catalog,"village-garden","村庄菜圃",CrownTerrain.Plain,"Crown_Terrain_Village_Garden");
            Add(catalog,"village-garden-road","村庄菜圃 · 道路规则",CrownTerrain.Road,"Crown_Terrain_Village_Garden");
            foreach(var art in catalog.TerrainArt)
                if(art.Id=="courtyard-plain" || art.Id=="courtyard-road" || art.Id=="village-garden" || art.Id=="village-garden-road")art.BuildingOnly=true;
            int migrated=0; // Terrain placements now contain only rule types.
            var imported=new System.Collections.Generic.HashSet<string>();
            foreach(var art in catalog.TerrainArt)
            {
                string path="Assets/Resources/Crown/Art/Terrain/"+art.SpriteKey+".png";
                if(!imported.Add(path))continue;
                var importer=AssetImporter.GetAtPath(path) as TextureImporter;
                if(importer==null)throw new InvalidOperationException("缺少素材 "+path);
                if(ConfigureTerrainSampling(importer))importer.SaveAndReimport();
            }
            int painted=0;
            foreach(var map in authorDefaults?catalog.Maps:new System.Collections.Generic.List<CrownMapDefinition>())
                for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
                {
                    var cell=new CrownCell(x,y);if(catalog.ArtAt(map,cell)!=null)continue;
                    var terrain=map.BaseTerrain(cell);var building=map.Buildings.Find(b=>b.Contains(cell));string art=null;
                    if(building!=null)art=terrain==CrownTerrain.Road?"courtyard-road":!building.Anchor.Equals(cell) && (x+y)%3==0?"village-garden":"courtyard-plain";
                    else if(terrain==CrownTerrain.Plain && (x*7+y*11)%3==0)art="plain-quiet";
                    else if(terrain==CrownTerrain.Water && (x+y)%2==0)art="water-calm";
                    if(art==null)continue;
                    catalog.PaintTerrain(map,cell,terrain);painted++;
                }
            ConfigureRoadMaterial(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_TerrainSurface.mat"));
            ConfigureShoreMaterial(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_TerrainSurface.mat"));
            ConfigureRockMaterial(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_TerrainSurface.mat"));
            catalog.Validate(false);EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
            return "Terrain library="+catalog.TerrainArt.Count+"; migrated decorations="+migrated+"; authored new choices="+painted;
        }
        private static void Add(CrownMapCatalogData catalog,string id,string name,CrownTerrain terrain,string key,int turns=0)
        {
            if(catalog.TerrainArt.Exists(a=>a.Id==id))return;
            catalog.TerrainArt.Add(new CrownTerrainArt{Id=id,Name=name,Terrain=terrain,SpriteKey=key,QuarterTurns=turns});
        }
    }
}
