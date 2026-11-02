using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Sirenix.OdinInspector;

namespace BbxCommon
{
    public abstract class BbxScriptableObject : ScriptableObject
    {
        #region Static
#if UNITY_EDITOR
        public static int RemoveAssetPaths(IEnumerable<string> paths)
        {
            var registry=AssetDatabase.LoadAssetAtPath<ScriptableObjectAssets>("Assets/Resources/"+BbxVar.ExportScriptableObjectPathInResource+".asset");
            if(registry==null)return 0;
            int removed=0;
            foreach(var path in paths)
                foreach(var group in registry.Assets)
                    if(group.Value.Contains(path)){group.Value.Remove(path);removed++;}
            if(removed>0)ResourceApi.EditorOperation.SetDirtyAndSave(registry);
            return removed;
        }
        public static void ExportAssetPath(BbxScriptableObject asset, string path)
        {
            var soAssets = ResourceApi.EditorOperation.LoadOrCreateAssetInResources<ScriptableObjectAssets>(BbxVar.ExportScriptableObjectPathInResource);
            string groupName = "GameEngineDefault";
            if (asset.LoadingType == ELoadingType.GroupedByName)
                groupName = asset.GroupName;
            // Re-saving an already registered asset must not rewrite/reimport the registry.
            bool registered = soAssets.Assets.ContainsKey(groupName) && soAssets.Assets[groupName].Contains(path);
            if (registered)
            {
                foreach (var pair in soAssets.Assets)
                    if (pair.Key != groupName && pair.Value.Contains(path))
                    {
                        registered = false;
                        break;
                    }
                if (registered) return;
            }
            soAssets.SetAsset(groupName, path);
            ResourceApi.EditorOperation.SetDirtyAndSave(soAssets);
        }
#endif
        #endregion

        public enum ELoadingType
        {
            [Tooltip("Load the ScriptableObject when game launches.")]
            AutoLoading,
            [Tooltip("Will not be loaded until you request to load the specific group.")]
            GroupedByName,
        }

        [FoldoutGroup("Loading Settings")]
        public ELoadingType LoadingType;
        [FoldoutGroup("Loading Settings"), ShowIf("@LoadingType == ELoadingType.GroupedByName")]
        public string GroupName;

        public void Load()
        {
            OnLoad();
        }

        public void Unload()
        {
            OnUnload();
        }

        protected abstract void OnLoad();
        protected virtual void OnUnload() { }
    }
}
