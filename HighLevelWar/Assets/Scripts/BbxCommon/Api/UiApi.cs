using System;
using System.Collections.Generic;
using System.Reflection;
using Unity.Entities;
using UnityEditor;
using UnityEngine;
#if UNITY_EDITOR
using TMPro;
#endif

namespace BbxCommon.Ui
{
    public static class UiApi
    {
        /// <summary>Use the same pointer source as Unity UI, including a module's
        /// public input override. Without an active UI module, use legacy input.</summary>
        public static Vector2 PointerScreenPosition
        {
            get
            {
                var system = UnityEngine.EventSystems.EventSystem.current;
                var module = system == null ? null : system.currentInputModule;
                return module != null && module.input != null
                    ? module.input.mousePosition : (Vector2)Input.mousePosition;
            }
        }

        /// <summary>Constrain the desktop cursor to the persistent HUD canvas content area.</summary>
        public static void SetCursorConfinement(bool enabled)
        {
            if (HudRoot != null && HudRoot.TryGetComponent<UiCanvasViewport>(out var viewport))
                viewport.SetCursorConfinement(enabled);
        }

        public static bool IsCursorConfinementActive => HudRoot != null &&
            HudRoot.TryGetComponent<UiCanvasViewport>(out var viewport) && viewport.IsCursorConfinementActive;

        /// <summary>Direction towards the edge of the actual confined game display, including HUD areas.</summary>
        public static Vector2 CursorEdgeDirection => HudRoot != null &&
            HudRoot.TryGetComponent<UiCanvasViewport>(out var viewport) ? viewport.CursorEdgeDirection : Vector2.zero;

        #region UiController
        public static T GetUiController<T>() where T : UiControllerBase
        {
            return UiControllerManager.GetUiController<T>();
        }

        /// <summary>
        /// Get type id of <see cref="UiControllerBase{TView}"/> through reflection. Recommends to cache the result.
        /// </summary>
        /// <param name="uiView"> A <see cref="UiViewBase"/> hangs on an exist UI proto <see cref="GameObject"/> or a prefab. </param>
        public static int GetUiControllerTypeId(UiViewBase uiView)
        {
            var type = typeof(ClassTypeId<,>).MakeGenericType(typeof(UiControllerBase), uiView.GetControllerType());
            var method = type.GetMethod("GetId", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            return (int)method.Invoke(null, null);
        }

        public static int GetUiControllerTypeId(UiControllerBase uiController)
        {
            return uiController.GetControllerTypeId();
        }

        public static int GetUiControllerTypeId<T>() where T : UiControllerBase
        {
            return ClassTypeId<UiControllerBase, T>.Id;
        }

        /// <summary>
        /// Open a <see cref="UiControllerBase"/> by getting out from the pool or creating a new one.
        /// The returned <see cref="UiControllerBase"/> is with base class type and set as invisible. If you need it to
        /// show on the screen, call <see cref="UiControllerBase.Show"/>.
        /// The <see cref="UiControllerBase"/> be opened in this way must be pre-load first.
        /// </summary>
        public static T OpenUiController<T>(Transform parent, bool show = true) where T : UiControllerBase
        {
            var preLoadUiData = DataApi.GetData<PreLoadUiData>();
            var uiView = preLoadUiData.GetUiPrefabBy<T>();
            int controllerTypeId = ClassTypeId<UiControllerBase, T>.Id;
            return (T)OpenUiController(uiView, controllerTypeId, parent, show);
        }

        /// <summary>
        /// <para>
        /// Recommended to be used for UI tools or library items only. In most cases, open UI with interfaces offered in
        /// <see cref="GameEngineBase{TEngine}"/> and <see cref="GameStage"/> instead.
        /// </para><para>
        /// Open a <see cref="UiControllerBase"/> by getting out from the pool or creating a new one.
        /// The returned <see cref="UiControllerBase"/> is with base class type and set as invisible. If you need it to
        /// show on the screen, call <see cref="UiControllerBase.Show"/>.
        /// </para>
        /// </summary>
        /// <param name="sourceView"> A <see cref="UiViewBase"/> hangs on an exist UI proto <see cref="GameObject"/> or a prefab. </param>
        /// <param name="uiControllerTypeId"> For getting which type of <see cref="UiControllerBase{TView}"/> will be opened. Getting value
        /// via <see cref="GetUiControllerTypeId(UiViewBase)"/> or <see cref="GetUiControllerTypeId{T}"/>, and it is recommended to cache it. </param>
        public static UiControllerBase OpenUiController(UiViewBase sourceView, int uiControllerTypeId, Transform parent, bool show = true)
        {
            // try getting controller from pool
            var uiController = UiControllerManager.GetPooledUiController(uiControllerTypeId);
            if (uiController != null)
            {
                uiController.Open();
            }
            else
            {
                // or create one from the GameObject
                var uiGameObject = UnityEngine.Object.Instantiate(sourceView.gameObject);
#if UNITY_EDITOR
                PrepareRuntimeDynamicFontAssets(uiGameObject);
#endif
                uiGameObject.SetActive(false);
                uiController = CreateUiControllerWithGameObject(uiGameObject);
            }
            var transform = uiController.gameObject.AddMissingComponent<RectTransform>();
            transform.SetParent(parent);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;

            // The controller wrapper must expose the parent's layout area to a stretched
            // view. A default 100x100 wrapper otherwise clips fullscreen covers on every
            // resolution. Fixed-anchor item views retain their existing wrapper layout.
            var sourceRect = sourceView.transform as RectTransform;
            if (sourceRect != null && sourceRect.anchorMin != sourceRect.anchorMax)
            {
                transform.anchorMin = Vector2.zero;
                transform.anchorMax = Vector2.one;
                transform.sizeDelta = Vector2.zero;
                transform.anchoredPosition = Vector2.zero;
            }

            if (show)
                uiController.Show();
            else
                uiController.Hide();
            
            return uiController;
        }

#if UNITY_EDITOR
        private static readonly Dictionary<TMP_FontAsset, TMP_FontAsset> m_RuntimeDynamicFontAssets = new();
        private static readonly Dictionary<(Material, TMP_FontAsset), Material> m_RuntimeFontPresets = new();

        static UiApi()
        {
            AssemblyReloadEvents.beforeAssemblyReload += ClearRuntimeFontPresets;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode)
                    ClearRuntimeFontPresets();
            };
        }

        private static void ClearRuntimeFontPresets()
        {
            foreach (var material in m_RuntimeFontPresets.Values)
                if (material != null)
                    UnityEngine.Object.DestroyImmediate(material);
            m_RuntimeFontPresets.Clear();
        }

        /// <summary>
        /// Persistent dynamic TMP font assets add new atlas textures as sub-assets in the Editor. TMP 3.0.6 then
        /// reimports the font asset, invalidating atlas Texture2D references held by live UI. Keep Play Mode glyph
        /// generation on shared, non-persistent font assets so expanding a multi-atlas font cannot reimport it.
        /// </summary>
        private static void PrepareRuntimeDynamicFontAssets(GameObject uiGameObject)
        {
            if (!EditorApplication.isPlaying || uiGameObject == null)
                return;

            var texts = uiGameObject.GetComponentsInChildren<TMP_Text>(true);
            for (var i = 0; i < texts.Length; i++)
                PrepareRuntimeDynamicFont(texts[i]);
        }

        private static void PrepareRuntimeDynamicFont(TMP_Text text)
        {
            var source = text.font;
            var preset = text.fontSharedMaterial;
            var runtimeFont = GetOrCreateRuntimeDynamicFontAsset(source);
            if (runtimeFont == source)
                return;

            // Setting font resets the shared material. Preserve custom styles, but never retain
            // the persistent atlas: glyph positions now belong to the runtime font's atlas.
            text.font = runtimeFont;
            if (preset != null && preset != source.material)
            {
                var key = (preset, runtimeFont);
                if (!m_RuntimeFontPresets.TryGetValue(key, out var material) || material == null)
                {
                    material = new Material(preset)
                    {
                        name = preset.name + " (Runtime)",
                        hideFlags = HideFlags.DontSave
                    };
                    material.SetTexture("_MainTex", runtimeFont.atlasTexture);
                    material.SetFloat("_TextureWidth", runtimeFont.atlasWidth);
                    material.SetFloat("_TextureHeight", runtimeFont.atlasHeight);
                    m_RuntimeFontPresets[key] = material;
                }
                text.fontSharedMaterial = material;
            }
            text.UpdateMeshPadding();
        }

        private static TMP_FontAsset GetOrCreateRuntimeDynamicFontAsset(TMP_FontAsset source)
        {
            if (source == null || source.atlasPopulationMode != AtlasPopulationMode.Dynamic ||
                !EditorUtility.IsPersistent(source) || source.sourceFontFile == null)
                return source;

            if (m_RuntimeDynamicFontAssets.TryGetValue(source, out var cached) && cached != null &&
                cached.atlasTexture != null)
                return cached;

            var runtimeFont = TMP_FontAsset.CreateFontAsset(
                source.sourceFontFile,
                source.faceInfo.pointSize,
                source.atlasPadding,
                source.atlasRenderMode,
                source.atlasWidth,
                source.atlasHeight,
                AtlasPopulationMode.Dynamic,
                source.isMultiAtlasTexturesEnabled);
            if (runtimeFont == null)
                return source;

            runtimeFont.name = source.name + " (Runtime)";
            runtimeFont.hideFlags = HideFlags.DontSave;
            runtimeFont.creationSettings = source.creationSettings;
            runtimeFont.faceInfo = source.faceInfo;
            runtimeFont.normalStyle = source.normalStyle;
            runtimeFont.normalSpacingOffset = source.normalSpacingOffset;
            runtimeFont.boldStyle = source.boldStyle;
            runtimeFont.boldSpacing = source.boldSpacing;
            runtimeFont.italicStyle = source.italicStyle;
            runtimeFont.tabSize = source.tabSize;

            if (source.material != null && runtimeFont.material != null)
            {
                runtimeFont.material.CopyPropertiesFromMaterial(source.material);
                runtimeFont.material.SetTexture("_MainTex", runtimeFont.atlasTexture);
                runtimeFont.material.SetFloat("_TextureWidth", runtimeFont.atlasWidth);
                runtimeFont.material.SetFloat("_TextureHeight", runtimeFont.atlasHeight);
                runtimeFont.material.name = source.material.name + " (Runtime)";
                runtimeFont.material.hideFlags = HideFlags.DontSave;
            }

            m_RuntimeDynamicFontAssets[source] = runtimeFont;

            var sourceFallbacks = source.fallbackFontAssetTable;
            if (sourceFallbacks != null && sourceFallbacks.Count > 0)
            {
                var runtimeFallbacks = new List<TMP_FontAsset>(sourceFallbacks.Count);
                for (var i = 0; i < sourceFallbacks.Count; i++)
                    runtimeFallbacks.Add(GetOrCreateRuntimeDynamicFontAsset(sourceFallbacks[i]));
                runtimeFont.fallbackFontAssetTable = runtimeFallbacks;
            }

            return runtimeFont;
        }
#endif

        /// <summary>
        /// Create a <see cref="UiControllerBase"/> from the proto <see cref="GameObject"/> or prefab.
        /// </summary>
        private static UiControllerBase CreateUiControllerWithGameObject(GameObject uiGameObject)
        {
            var uiView = uiGameObject.GetComponent<UiViewBase>();
            if (uiView == null)
            {
                DebugApi.LogError("If you want to create a UI item through prefab, there must be a UiViewBase on the GameObject.");
                return null;
            }
            var controllerGo = new GameObject(uiGameObject.name.TryRemoveEnd("(Clone)") + "Controller");
            uiGameObject.transform.SetParent(controllerGo.transform);
            // attach view and controller to each other
            var uiController = (UiControllerBase)controllerGo.AddComponent(uiView.GetControllerType());
            uiView.UiController = uiController;
            uiController.SetView(uiView);
            // run life cycle
            uiController.Init();
            uiController.Open();
            return uiController;
        }
        #endregion

        #region UiModel
        public static void AddUiModel<T>() where T : UiModelBase, new()
        {
            UiModelManager.AddUiModel<T>();
        }

        public static T GetUiModel<T>() where T : UiModelBase, new()
        {
            //return UiModelManager.GetUiModel<T>();
            T model = UiModelManager.GetUiModel<T>();
            if (model == null)
            {
                UiModelManager.AddUiModel<T>();
                model = UiModelManager.GetUiModel<T>();
            }
            return model;
        }

        public static void RemoveUiModel<T>() where T : UiModelBase
        {
            UiModelManager.RemoveUiModel<T>();
        }
        #endregion

        #region UiTop
        public static void SetUiTop(GameObject uiGameObject)
        {
            UiControllerManager.SetUiTop(uiGameObject);
        }

        public static void SetUiTop(UiControllerBase uiController)
        {
            UiControllerManager.SetUiTop(uiController);
        }

        public static void SetTopUiBack(GameObject uiGameObject)
        {
            UiControllerManager.SetTopUiBack(uiGameObject);
        }

        public static void SetTopUiBack(UiControllerBase uiController)
        {
            UiControllerManager.SetTopUiBack(uiController);
        }
        #endregion

        #region HudController
        internal static GameObject HudRoot;
        internal static RectTransform HudRootTransform
        {
            get
            {
                if (m_HudRootTransform == null)
                    m_HudRootTransform = UiCanvasViewport.GetContentRoot(HudRoot);
                return m_HudRootTransform;
            }
        }

        private static RectTransform m_HudRootTransform;

        /// <summary>
        /// <para>
        /// Recommended to be used for UI tools or library items only. In most cases, you can easily bind a <see cref="HudControllerBase{TView}"/>
        /// with an <see cref="Entity"/> via <see cref="UiApi.BindHud{T}(Entity)"/>.
        /// </para><para>
        /// Open a <see cref="HudControllerBase{TView}"/> by getting out from the pool or creating a new one.
        /// The returned <see cref="HudControllerBase{TView}"/> is with base class type and set as invisible. If you need it to
        /// show on the screen, call <see cref="UiControllerBase.Show"/>.
        /// </para>
        /// </summary>
        public static T OpenHudController<T>() where T : UiControllerBase, IHudController
        {
            var hudController = OpenUiController<T>(HudRootTransform);
            var transform = hudController.gameObject.AddMissingComponent<RectTransform>();
            transform.SetParent(HudRootTransform);
            transform.anchorMin = Vector3.zero;     // function WorldToViewPort return the position relative to bottom left
            transform.anchorMax = Vector3.zero;
            transform.anchoredPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;
            return hudController;
        }

        public static T BindHud<T>(this Entity entity, bool show = true) where T : UiControllerBase, IHudController
        {
            var hudController = OpenHudController<T>();
            hudController.Bind(entity);
            if (show)
                hudController.Show();

            HudRawComponent hudComp;
            if (entity.HasRawComponent<HudRawComponent>())
                hudComp = entity.GetRawComponent<HudRawComponent>();
            else
                hudComp = entity.AddRawComponent<HudRawComponent>();
            hudComp.AddHudController(hudController);

            return hudController;
        }

        public static T GetHud<T>(this Entity entity) where T : UiControllerBase, IHudController
        {
            var hudComp = entity.GetRawComponent<HudRawComponent>();
            if (hudComp != null)
                return hudComp.GetHudController<T>();
            return null;
        }

        public static void UnbindHud<T>(this Entity entity) where T : UiControllerBase, IHudController
        {
            var hudComp = entity.GetRawComponent<HudRawComponent>();
            if (hudComp != null)
            {
                var hudController = hudComp.GetHudController<T>();
                hudController.Close();
                hudComp.RemoveHudController<T>();
            }
        }

        public static void ClearHud(this Entity entity)
        {
            var hudComp = entity.GetRawComponent<HudRawComponent>();
            if (hudComp != null)
            {
                foreach (var hud in hudComp.HudControllers)
                {
                    hud?.Close();
                }
                hudComp.ClearHudControllers();
            }
        }
        #endregion

        #region internal
        internal static void SetUiGameEngineScene(UiGameEngineScene scene)
        {
            UiControllerManager.SetUiGameEngineScene(scene);
        }

        internal static UiGameEngineScene GetUiGameEngineScene()
        {
            return UiControllerManager.GetUiGameEngineScene();
        }

        internal static void CollectUiController<T>(T uiController) where T : UiControllerBase
        {
            UiControllerManager.CollectUiController(uiController);
        }

        internal static T GetPooledUiController<T>() where T : UiControllerBase
        {
            return UiControllerManager.GetPooledUiController<T>();
        }

        internal static void ExportPreLoadUiController(UiViewBase uiView)
        {
#if UNITY_EDITOR
            var preLoadUiData = ResourceApi.EditorOperation.LoadOrCreateAssetInResources<PreLoadUiData>(BbxVar.ExportPreLoadUiPathInResources);
            preLoadUiData.SetUi(uiView);
            ResourceApi.EditorOperation.SetDirtyAndSave(preLoadUiData);
#endif
        }

#if UNITY_EDITOR
        /// <summary>
        /// Supported strongly typed editor operations for repeatable UI builders.
        /// </summary>
        public static class EditorOperation
        {
            /// <summary>Provide generated prefab mappings to isolated edit-mode tests, restoring the prior data on disposal.</summary>
            public static IDisposable BeginPreloadedViewValidationScope()=>new PreloadedViewValidationScope();
            private sealed class PreloadedViewValidationScope : IDisposable
            {
                private readonly PreLoadUiData previous;
                private PreLoadUiData copy;
                public PreloadedViewValidationScope()
                {
                    if(Application.isPlaying)throw new InvalidOperationException("Edit Mode required");
                    previous=DataApi.GetData<PreLoadUiData>();
                    if(previous!=null)return;
                    var source=Resources.Load<PreLoadUiData>(BbxVar.ExportPreLoadUiPathInResources);
                    if(source==null)throw new InvalidOperationException("PreLoadUiData asset is missing.");
                    copy=UnityEngine.Object.Instantiate(source);copy.hideFlags=HideFlags.HideAndDontSave;DataApi.SetData(copy);
                }
                public void Dispose()
                {
                    if(copy==null)return;
                    if(ReferenceEquals(DataApi.GetData<PreLoadUiData>(),copy))
                    {if(previous==null)DataApi.ReleaseData<PreLoadUiData>(false);else DataApi.SetData(previous);}
                    UnityEngine.Object.DestroyImmediate(copy);copy=null;
                }
            }
            /// <summary>
            /// Runs UI pre-initialization on a temporary scene or prefab-building instance.
            /// Persistent prefab assets are rejected because pre-initialization may remove helper components.
            /// </summary>
            public static void PreInitializeView(UiViewBase uiView)
            {
                if (uiView == null)
                    throw new ArgumentNullException(nameof(uiView));
                if (EditorUtility.IsPersistent(uiView))
                    throw new InvalidOperationException("UI pre-initialization requires a non-persistent builder instance.");
                uiView.EditorPreInitialize();
            }

            /// <summary>
            /// Exports the controller mapping from a saved prefab asset in a Resources folder.
            /// </summary>
            public static void ExportPreloadedView(UiViewBase uiView)
            {
                if (uiView == null)
                    throw new ArgumentNullException(nameof(uiView));
                var prefabPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(uiView.gameObject);
                if (!EditorUtility.IsPersistent(uiView) || string.IsNullOrEmpty(prefabPath))
                {
                    throw new InvalidOperationException(
                        "Preloaded UI export requires the root view loaded from a saved prefab asset.");
                }
                ExportPreLoadUiController(uiView);
            }

            /// <summary>
            /// Removes a generated preload mapping whose UI controller and prefab were retired.
            /// </summary>
            public static bool RemovePreloadedView(string controllerTypeName)
            {
                if (string.IsNullOrEmpty(controllerTypeName))
                    throw new ArgumentException("Controller type name cannot be empty.", nameof(controllerTypeName));
                var preLoadUiData = ResourceApi.EditorOperation.LoadOrCreateAssetInResources<PreLoadUiData>(
                    BbxVar.ExportPreLoadUiPathInResources);
                var removed = preLoadUiData.RemoveUi(controllerTypeName);
                if (removed)
                    ResourceApi.EditorOperation.SetDirtyAndSave(preLoadUiData);
                return removed;
            }
        }

        /// <summary>
        /// Returns a detached snapshot of the generated preload mappings for editor validation.
        /// Callers cannot mutate the serialized preload dictionary through this API.
        /// </summary>
        public static IReadOnlyDictionary<string, string> CapturePreloadedUiPrefabPathsForValidation()
        {
            var data = Resources.Load<PreLoadUiData>(BbxVar.ExportPreLoadUiPathInResources);
            if (data == null)
                throw new InvalidOperationException("PreLoadUiData asset is missing.");
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var pair in data.UiDatas)
                result.Add(pair.Key, pair.Value.UiViewPrefabPath ?? string.Empty);
            return result;
        }
#endif
        #endregion
    }
}
