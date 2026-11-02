using System;
using UnityEditor;
using UnityEngine;
namespace HighLevelWar.Editor
{
    public static class CrownBattlePolishAssets
    {
        public static void ApplyLayout(CrownMapCatalogData catalog,CrownMapDefinition map)
        {
            if(map.BattleLayoutRevision>=1)return;
            foreach(var b in map.Buildings)
            {
                if(!b.Headquarters && !b.SpawnPoint)continue;
                int dx=b.Anchor.X<map.Width/2?-1:1;
                CrownBuildingEditing.Translate(catalog,map,b,new CrownCell(b.Anchor.X+dx,b.Anchor.Y));
            }
            AddCentralRocks(map);
            map.BattleLayoutRevision=1;
        }
        public static void AddCentralRocks(CrownMapDefinition map)
        {
            if(map.Id!="forest-ridges")return;
            foreach(var cell in new[]{new CrownCell(10,7),new CrownCell(13,10),new CrownCell(12,6),new CrownCell(11,11),new CrownCell(9,9),new CrownCell(14,8)})
            {
                if(map.Buildings.Exists(b=>b.Contains(cell)) || map.Units.Exists(u=>u.Cell.Equals(cell)))throw new InvalidOperationException("Rock overlaps placement: "+cell);
                map.Terrain.RemoveAll(t=>t.Cell.Equals(cell));
                map.Terrain.Add(new CrownTerrainPlacement{Cell=cell,Terrain=CrownTerrain.Hill});
            }
        }
        public static string Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>("Assets/Resources/Crown/Data/CrownMapCatalogData.asset");
            var draft=UnityEngine.Object.Instantiate(catalog);
            try
            {
                foreach(var map in draft.Maps)ApplyLayout(draft,map);
                CrownMapAuthoringValidation.Validate(draft);
                Undo.RecordObject(catalog,"Battle map layout");EditorUtility.CopySerialized(draft,catalog);EditorUtility.SetDirty(catalog);
            }
            finally{UnityEngine.Object.DestroyImmediate(draft);}
            Texture2D Import(string name)
            {
                string path="Assets/Resources/Crown/Art/Effects/Crown_Upgrade_"+name+".png";
                AssetDatabase.ImportAsset(path);
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
                importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;importer.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            Import("Mallet6");Import("Smoke6");Import("Fireworks8");AssetDatabase.SaveAssets();
            return "Map layout validated; shared animation atlas sprites imported";
        }
    }
}
