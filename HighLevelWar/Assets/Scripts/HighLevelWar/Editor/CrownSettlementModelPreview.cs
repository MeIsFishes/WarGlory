using System;
using BbxCommon.Ui;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    /// <summary>Isolated pooled production village view; all appearance and animation sampling stays in its controller.</summary>
    internal sealed class CrownSettlementModelPreview : IDisposable
    {
        private PreviewRenderUtility preview;
        private GameObject root;
        private CrownVillageController village;
        private CrownSettlementPartController effects;
        private RenderTexture target;
        private CrownSettlementModelsWindow.ModelEntry current;
        private CrownSettlementModelsWindow.BuildEntry framingBuild;
        private Bounds framingBounds;
        private bool hasFraming;

        public RenderTexture Render(CrownSettlementModelsWindow.ModelEntry entry, CrownSettlementModelsWindow.BuildEntry build, float seconds)
        {
            if (preview == null) Initialize();
            if (current != entry)
            {
                if (entry.Sprite == null) throw new InvalidOperationException("缺少据点模型：" + entry.Appearance.ModelSpriteKey);
                village.Bind(entry.Model, entry.Sprite, Vector2.zero, (RectTransform)root.transform);
                village.WholeAppearance(entry.Layout, entry.Model, entry.Appearance, Vector2.zero);
                village.ShowOwnership(null, CrownPlayerColors.Presets[2], true);
                current = entry;
                hasFraming = false;
            }
            if (!hasFraming || framingBuild != build)
            {
                framingBounds = ApplyPose(entry, null, 0);
                if (build?.Transition != null)
                {
                    framingBounds.Encapsulate(ApplyPose(entry, build, 1f));
                    framingBounds.Encapsulate(ApplyPose(entry, build, build.Duration));
                }
                else if (build != null)
                {
                    // Use one envelope for the whole authored sequence, never refit to the current frame.
                    for (int i = 0; i < build.Clip.Frames.Length; i++)
                        framingBounds.Encapsulate(ApplyPose(entry, build, build.Clip.PlaybackSequence.TimeAt(i)));
                    framingBounds.Encapsulate(ApplyPose(entry, build, build.Clip.Duration));
                }
                framingBuild = build;
                hasFraming = true;
            }
            ApplyPose(entry, build, seconds);
            var center = framingBounds.center;
            preview.camera.transform.position = center + Vector3.back * (10 + framingBounds.extents.z);
            preview.camera.orthographicSize = Mathf.Max(.01f, Mathf.Max(framingBounds.extents.x / preview.camera.aspect, framingBounds.extents.y) * 1.16f);
            UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();
            preview.camera.Render();
            return target;
        }

        private Bounds ApplyPose(CrownSettlementModelsWindow.ModelEntry entry, CrownSettlementModelsWindow.BuildEntry build, float seconds)
        {
            bool beforeSwap = build?.Transition != null && seconds < CrownSettlementPresentation.ModelSwapSeconds;
            var appearance = beforeSwap ? build.SourceAppearance : build?.Appearance ?? entry.Appearance;
            village.WholeAppearance(entry.Layout, entry.Model, appearance, Vector2.zero);
            effects.Conceal();
            if (build == null || seconds >= build.Duration) village.WholeModel(build?.Target ?? entry.Sprite);
            else if (build.Transition == null) village.WholeFrame(build.Clip, seconds);
            else
            {
                village.WholeModel(beforeSwap ? build.Source : build.Target);
                var effectAppearance = build.Transition.Kind == ECrownSettlementTransitionKind.Build ? build.Appearance : build.SourceAppearance;
                effects.TransitionEffects(seconds, Vector2.zero, entry.Model, entry.Layout.Document, effectAppearance, build.Transition,
                    key => BbxCommon.ResourceApi.TryGetPreparedAnimationSprite(key,out var sprite) ? sprite : null);
            }
            Canvas.ForceUpdateCanvases();
            // Edit Mode does not reliably dispatch RectTransform geometry callbacks before a camera render.
            var graphic = village.DrawRoot.GetComponent<CrownSpriteVisual>();
            graphic.Refresh();
            var bounds = graphic.Renderer.bounds;
            if (effects.IsDrawn)
            {
                var view = effects.GetComponentInChildren<CrownSettlementPartView>(true);
                view.Smoke.Refresh();
                view.Mallet.Refresh();
                if (view.Smoke.enabled) bounds.Encapsulate(view.Smoke.Renderer.bounds);
                if (view.Mallet.enabled) bounds.Encapsulate(view.Mallet.Renderer.bounds);
            }
            return bounds;
        }

        private void Initialize()
        {
            try
            {
                using var preload = UiApi.EditorOperation.BeginPreloadedViewValidationScope();
                preview = new PreviewRenderUtility();
                root = new GameObject("Crown settlement model preview", typeof(RectTransform), typeof(Canvas)) { hideFlags = HideFlags.HideAndDontSave };
                preview.AddSingleGO(root);
                var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.worldCamera = preview.camera;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownVillage.prefab");
                village = (CrownVillageController)UiApi.OpenUiController(prefab.GetComponent<CrownVillageView>(), UiApi.GetUiControllerTypeId<CrownVillageController>(), root.transform);
                var partPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownSettlementPart.prefab");
                effects = (CrownSettlementPartController)UiApi.OpenUiController(partPrefab.GetComponent<CrownSettlementPartView>(), UiApi.GetUiControllerTypeId<CrownSettlementPartController>(), root.transform);
                effects.Bind((RectTransform)root.transform, Vector2.zero);
                effects.SetDrawOrder(CrownSpriteOrder.Effects-1);
                foreach (var child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 30;
                target = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32) { hideFlags = HideFlags.HideAndDontSave };
                target.Create();
                var camera = preview.camera;
                camera.orthographic = true; camera.aspect = 1; camera.clearFlags = CameraClearFlags.SolidColor;
                camera.nearClipPlane = .1f; camera.farClipPlane = 100;
                camera.backgroundColor = Color.clear; camera.cullingMask = 1 << 30; camera.allowHDR = false; camera.targetTexture = target;
            }
            catch { Dispose(); throw; }
        }

        public void Dispose()
        {
            if (effects != null) { effects.Close(); effects.Destroy(); effects = null; }
            if (village != null) { village.Close(); village.Destroy(); village = null; }
            if (preview != null) preview.camera.targetTexture = null;
            preview?.Cleanup(); preview = null; root = null; current = null; framingBuild = null; hasFraming = false;
            if (target != null) { target.Release(); UnityEngine.Object.DestroyImmediate(target); target = null; }
        }
    }
}
