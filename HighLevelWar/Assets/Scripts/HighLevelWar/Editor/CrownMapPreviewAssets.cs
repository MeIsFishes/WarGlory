using System;
using System.IO;
using BbxCommon;
using UnityEditor;
using UnityEngine;
namespace HighLevelWar.Editor
{
    // Explicit diagnostic capture only; runtime previews never read a saved map image.
    public static class CrownMapPreviewAssets
    {
        public static CrownMapPreview Create()
        {
            var view=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownLoading.prefab").GetComponent<CrownLoadingView>();
            return new CrownMapPreview(view.PreviewMaterials);
        }
        public static string Capture(string mapId,string outputPath)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            ResourceApi.Initialize();
            using(var scope=new CrownVerificationDataScope())
            {
                var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>("Assets/Resources/Crown/Data/CrownMapCatalogData.asset");
                var presentation=AssetDatabase.LoadAssetAtPath<CrownPresentationData>("Assets/Resources/Crown/Data/CrownPresentationData.asset");
                using(var preview=Create())
                {
                    var sprite=preview.Render(catalog.Find(mapId),catalog,presentation);
                    File.WriteAllBytes(outputPath,sprite.texture.EncodeToPNG());
                }
                return "Captured runtime preview: "+outputPath;
            }
        }
    }
}
