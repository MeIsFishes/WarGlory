using System;
using System.IO;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    /// <summary>Explicit installation of the forest map's authored economic upgrades.</summary>
    public static class CrownForestUpgradeAssets
    {
        public static string Install()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            foreach(string key in new[]{"ForestRectangle_Empty","ForestRectangle_Market","ForestFarm_Empty","ForestFarm_Post"})
            {
                string path="Assets/Resources/Crown/Art/Buildings/SettlementWhole/Crown_SettlementWhole_"+key+".png";
                if(!File.Exists(path))throw new InvalidOperationException("Missing reviewed artwork: "+path);
                AssetDatabase.ImportAsset(path);
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                importer.spritePixelsPerUnit=100;importer.spriteBorder=Vector4.zero;
                importer.alphaIsTransparency=true;importer.npotScale=TextureImporterNPOTScale.None;
                importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.wrapMode=TextureWrapMode.Clamp;importer.mipmapEnabled=true;importer.filterMode=FilterMode.Trilinear;
                importer.mipmapFilter=TextureImporterMipFilter.KaiserFilter;importer.mipMapBias=-.5f;
                var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);
                settings.spriteAlignment=(int)SpriteAlignment.Center;settings.spritePivot=Vector2.one*.5f;
                settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);importer.SaveAndReimport();
            }
            ResourcesDictionaryBuilder.BuildResourcesDictionary();ResourceApi.EditorOperation.RefreshResourcesIndex();
            ResourceApi.Initialize();
            using var scope=new CrownVerificationDataScope();
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>("Assets/Resources/Crown/Data/CrownMapCatalogData.asset");
            var map=CrownMapEditingRules.Clone(catalog.Find("forest-ridges"));
            CrownAdditionalMaps.ConfigureForestUpgrades(map);
            foreach(var building in map.Buildings)CrownSettlementMenuRules.ValidateMenu(building,catalog);
            catalog.ValidateMap(map);
            var target=catalog.Find(map.Id);
            Undo.RecordObject(catalog,"Forest village economic upgrades");
            // Only the four targeted instance menus and gameplay-template references are committed.
            foreach(string id in new[]{"V3","V4","V5","V6"})
            {
                var source=map.Buildings.Find(b=>b.Id==id);var building=target.Buildings.Find(b=>b.Id==id);
                building.SettlementTemplateId=source.SettlementTemplateId;
                building.SettlementMenu=source.SettlementMenu;
            }
            EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssetIfDirty(catalog);
            return "Forest map menus saved; authored animation assets preserved";
        }
    }
}
