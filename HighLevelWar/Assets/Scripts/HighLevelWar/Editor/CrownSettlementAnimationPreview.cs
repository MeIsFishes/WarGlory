#if UNITY_EDITOR
using System;
using BbxCommon;
using BbxCommon.Editor;
using BbxCommon.Ui;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    /// <summary>Uses the real village view and material in PreviewRenderUtility's isolated scene.</summary>
    public sealed class CrownSettlementAnimationPreview : IFrameAnimationPreviewExtension
    {
        private CrownVerificationDataScope data;
        private FrameAnimationResourceScope resources;
        private PreviewRenderUtility preview;
        private RenderTexture targetTexture;
        private GameObject root;
        private CrownVillageController village;
        private CrownAnimationData current;
        private Sprite source, target;

        public bool CanPreview(FrameAnimationAsset asset) => asset is CrownAnimationData crown && crown.SettlementBody != null;

        public bool Draw(Rect area, FrameAnimationAsset asset, FrameAnimationRuntime runtime, float seconds)
        {
            if(Event.current.type!=EventType.Repaint)return true;
            var crown = (CrownAnimationData)asset;
            if (current != crown) Initialize(crown);
            var track = crown.SettlementBody;
            if (!string.IsNullOrEmpty(track.UpgradeAnimationId))
            {
                var upgrade = CrownAnimationRules.Presentation(track.UpgradeAnimationId);
                if (!resources.Request(upgrade))
                { EditorGUI.HelpBox(area, "Preparing settlement construction tracks...", MessageType.Info); return true; }
            }
            village.WholeTransition(source, target, crown, seconds);
            Canvas.ForceUpdateCanvases();
            // This track is one complete subject surface. Blit its real material;
            // drawing a Canvas mesh inside OnGUI inherits the editor GUI projection.
            var graphic=village.DrawRoot.GetComponent<UnityEngine.UI.Image>();
            var previous=RenderTexture.active;bool srgb=GL.sRGBWrite;
            try
            {
                RenderTexture.active=targetTexture;GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                GL.Clear(true,true,Color.clear);
                Graphics.Blit(graphic.mainTexture,targetTexture,graphic.materialForRendering);
            }
            finally{RenderTexture.active=previous;GL.sRGBWrite=srgb;}
            GUI.DrawTexture(area,targetTexture,ScaleMode.ScaleToFit,true);
            return true;
        }

        private void Initialize(CrownAnimationData asset)
        {
            Dispose();
            try
            {
                data = new CrownVerificationDataScope(); resources = new FrameAnimationResourceScope();
                preview = new PreviewRenderUtility();
                root = new GameObject("Crown settlement animation preview", typeof(RectTransform), typeof(Canvas));
                root.hideFlags = HideFlags.HideAndDontSave;
                preview.AddSingleGO(root);
                var rect = (RectTransform)root.transform; rect.sizeDelta = new Vector2(512, 512);
                var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.worldCamera = preview.camera;
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownVillage.prefab");
                if(prefab==null)throw new InvalidOperationException("Missing CrownVillage preview prefab");
                village=(CrownVillageController)UiApi.OpenUiController(prefab.GetComponent<CrownVillageView>(),
                    UiApi.GetUiControllerTypeId<CrownVillageController>(),root.transform);
                var track = asset.SettlementBody;
                var from = DataApi.GetData<CrownSettlementModelCsvData>(track.FromModelId);
                var to = DataApi.GetData<CrownSettlementModelCsvData>(track.ToModelId);
                var catalog = DataApi.GetData<CrownMapCatalogData>();
                var model = DataApi.GetData<CrownSettlementTemplateCsvData>(from.TemplateId).Model(catalog);
                rect.sizeDelta=Vector2.one*Mathf.Max(model.ModelSize.x,model.ModelSize.y)*64;
                source = ResourceApi.LoadSprite(from.ModelSpriteKey); target = ResourceApi.LoadSprite(to.ModelSpriteKey);
                village.Bind(model, source, Vector2.zero, rect);
                village.WholeModel(source);
                village.ShowOwnership(null, CrownPlayerColors.Neutral, false);
                targetTexture=RenderTexture.GetTemporary(512,Mathf.Max(1,Mathf.RoundToInt(512*model.ModelSize.y/model.ModelSize.x)),24,RenderTextureFormat.ARGB32);
                current = asset;
            }
            catch { Dispose(); throw; }
        }
        public void Dispose()
        {
            village?.Close(); village = null;
            if(targetTexture!=null)RenderTexture.ReleaseTemporary(targetTexture);targetTexture=null;
            resources?.Dispose(); resources = null;
            preview?.Cleanup(); preview = null; root = null;
            source = target = null; current = null;
            data?.Dispose(); data = null;
        }
    }
}
#endif
