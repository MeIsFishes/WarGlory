#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

namespace BbxCommon.Editor
{
    public class FileModificationCallback : AssetModificationProcessor
    {
        public static string[] OnWillSaveAssets(string[] paths)
        {
            foreach (var path in paths)
            {
                var asset = AssetDatabase.LoadMainAssetAtPath(path);
                if (asset is BbxScriptableObject so)
                {
                    if (asset is GameStageEntryAsset && GameStageEntryLauncher.IsEntryAssetPath(path))
                        continue;
                    BbxScriptableObject.ExportAssetPath(so, path);
                }
            }
            return paths;
        }

        public static AssetMoveResult OnWillMoveAssets(string sourcePath, string destinationPath)
        {
            var asset = AssetDatabase.LoadMainAssetAtPath(sourcePath);
            if (asset is BbxScriptableObject so)
            {
                if (asset is GameStageEntryAsset && GameStageEntryLauncher.IsEntryAssetPath(destinationPath))
                    return AssetMoveResult.DidNotMove;
                BbxScriptableObject.ExportAssetPath(so, destinationPath);
            }
            return AssetMoveResult.DidMove;
        }
    }

    // Remove registrations only after Unity has actually deleted the assets.
    internal sealed class ScriptableObjectDeletionCallback : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] importedAssets,string[] deletedAssets,string[] movedAssets,string[] movedFromAssetPaths)
        {
            if(deletedAssets.Length>0)BbxScriptableObject.RemoveAssetPaths(deletedAssets);
        }
    }
}
#endif
