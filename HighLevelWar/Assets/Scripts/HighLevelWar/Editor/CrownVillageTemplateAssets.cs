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
                var importer=(TextureImporter)AssetImporter.GetAtPath(CrownAnimationResolutionAssets.RuntimePath(template.SpriteKey));
                ConfigureVillageSampling(importer);importer.SaveAndReimport();if(importer.mipmapEnabled)count++;
            }
            return "Village sources="+seen.Count+"; native-alpha mipmaps="+count;
        }
    }
}
