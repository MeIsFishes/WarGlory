#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BbxCommon.Editor
{
    public static class FrameAnimationExport
    {
        public static void Export(FrameAnimationAsset asset, string path)
        {
            if (asset == null || string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Animation asset and export path are required");
            asset.Validate();
            var document = new FrameAnimationDocument { Id = asset.Id, Sequence = asset.Sequence.Copy() };
            document.Validate();
            string directory = Path.GetDirectoryName(Path.GetFullPath(path));
            Directory.CreateDirectory(directory);
            File.WriteAllText(path, JsonUtility.ToJson(document, true), new System.Text.UTF8Encoding(false));
        }

        [MenuItem("Assets/BbxCommon/Export Frame Animation JSON", true)]
        private static bool CanExport() => Selection.activeObject is FrameAnimationAsset;

        [MenuItem("Assets/BbxCommon/Export Frame Animation JSON")]
        private static void ExportSelected()
        {
            var asset = Selection.activeObject as FrameAnimationAsset;
            if (asset == null) return;
            string path = EditorUtility.SaveFilePanel("导出动画 JSON", "", asset.ResourceKey + ".json", "json");
            if (!string.IsNullOrEmpty(path)) Export(asset, path);
        }
    }
}
#endif
