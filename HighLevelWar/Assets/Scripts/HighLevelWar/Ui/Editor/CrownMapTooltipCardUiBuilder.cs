using System;
using BbxCommon.Ui;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar
{
    public static class CrownMapTooltipCardUiBuilder
    {
        private const string Source = "Assets/Resources/Crown/UI/CrownAttributeTooltip.prefab";
        private const string Output = "Assets/Resources/Crown/UI/CrownMapTooltipCard.prefab";

        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Edit Mode only");
            var root = PrefabUtility.LoadPrefabContents(Source);
            try
            {
                root.name = "CrownMapTooltipCard";
                var view = root.GetComponent<CrownAttributeTooltipView>();
                if (view.MapCards != null) UnityEngine.Object.DestroyImmediate(view.MapCards.gameObject);
                view.MapCards = null;
                view.IsMapCard = true;
                view.DefaultShow = false;
                view.InputGroup.blocksRaycasts = false;
                view.InputGroup.interactable = false;
                view.Title.enableWordWrapping = false;
                view.Title.overflowMode = TextOverflowModes.Ellipsis;

                var topLeft = new Vector2(0, 1);
                var rect = (RectTransform)root.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.pivot = topLeft;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                view.Panel.anchorMin = view.Panel.anchorMax = view.Panel.pivot = topLeft;
                view.Panel.anchoredPosition = Vector2.zero;
                view.Panel.gameObject.SetActive(true);

                UiApi.EditorOperation.PreInitializeView(view);
                if (PrefabUtility.SaveAsPrefabAsset(root, Output) == null)
                    throw new InvalidOperationException("Failed to save the map tooltip card.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            var prefab = AssetDatabase.LoadAssetAtPath<CrownAttributeTooltipView>(Output);
            UiApi.EditorOperation.ExportPreloadedView(prefab);
        }
    }
}
