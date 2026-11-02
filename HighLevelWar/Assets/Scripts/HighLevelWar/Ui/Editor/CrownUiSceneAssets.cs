using System;
using BbxCommon.Ui;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static class CrownUiSceneAssets
    {
        public static void BuildCanvasViewport()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Edit Mode only");
            string path = CrownUiEditor.Folder + "CrownCanvas.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                var layout = root.GetComponent<UiCanvasViewport>() ?? root.AddComponent<UiCanvasViewport>();
                var content = layout.ContentRoot;
                if (content == null) content = CrownUiEditor.Rect("Viewport16x9", root.transform, 0, 0, 1920, 1080);
                var fitter = content.GetComponent<AspectRatioFitter>() ?? content.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectRatio = 16f / 9f;
                fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                if (content.GetComponent<RectMask2D>() == null) content.gameObject.AddComponent<RectMask2D>();
                layout.ContentRoot = content;
                if (layout.BorderImages == null || layout.BorderImages.Length != 4) layout.BorderImages = new RawImage[4];
                for (int i = 0; i < 4; i++)
                {
                    var image = layout.BorderImages[i];
                    if (image == null) image = CrownUiEditor.Rect("BorderPattern" + i, root.transform, 0, 0, 0, 0).gameObject.AddComponent<RawImage>();
                    image.texture = null; image.color = Color.black; image.raycastTarget = false;
                    image.transform.SetAsFirstSibling(); layout.BorderImages[i] = image;
                }
                layout.TextureRepeatSize = 627f;
                layout.RefreshBorders();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            var original = SceneManager.GetActiveScene();
            foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes/UI" }))
            {
                var scenePath = AssetDatabase.GUIDToAssetPath(guid);
                var scene = SceneManager.GetSceneByPath(scenePath);
                bool alreadyLoaded = scene.IsValid() && scene.isLoaded;
                if (alreadyLoaded && scene.isDirty) throw new InvalidOperationException("UI scene has unsaved changes: " + scenePath);
                if (!alreadyLoaded) scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
                try
                {
                    SceneManager.SetActiveScene(scene);
                    foreach (var sceneRoot in scene.GetRootGameObjects())
                    {
                        if (!sceneRoot.TryGetComponent<UiSceneExporter>(out var exporter)) continue;
                        var viewport = sceneRoot.GetComponent<UiCanvasViewport>();
                        if (viewport == null || viewport.ContentRoot == null) continue;
                        sceneRoot.GetComponent<CanvasScaler>().screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                        foreach (var group in exporter.UiGroups) group.transform.SetParent(viewport.ContentRoot, false);
                        EditorSceneManager.SaveScene(scene, scenePath);
                        exporter.ExportUiScene();
                    }
                }
                finally
                {
                    SceneManager.SetActiveScene(original);
                    if (!alreadyLoaded) EditorSceneManager.CloseScene(scene, true);
                }
            }
        }
        public static string BuildMapEditorScene()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Edit Mode only");
            var original = SceneManager.GetActiveScene();
            if (original.isDirty) throw new InvalidOperationException("Save current scene before exporting UI");
            const string path = "Assets/Scenes/UI/CrownMapEditorUI.unity";
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null
                ? EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive)
                : EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                UiSceneExporter exporter = null;
                foreach (var root in scene.GetRootGameObjects())
                    if (root.TryGetComponent<UiSceneExporter>(out var found)) exporter = found;
                if (exporter == null)
                {
                    var canvas = AssetDatabase.LoadAssetAtPath<GameObject>(CrownUiEditor.Folder + "CrownCanvas.prefab");
                    var root = (GameObject)PrefabUtility.InstantiatePrefab(canvas, scene);
                    exporter = root.AddComponent<UiSceneExporter>();
                    exporter.ExportPath = "Assets/Resources/Crown/UI";
                    exporter.FullUiGroupType = typeof(CrownUiGroup).FullName; exporter.GenerateUiGroups();
                    foreach (var group in exporter.UiGroups)
                    { var rect = (RectTransform)group.transform; rect.localScale = Vector3.one; rect.sizeDelta = new Vector2(1920, 1080); }
                }
                AddPage(exporter, "CrownMapEditor", 0);
                AddPage(exporter, "CrownSettlementMenu", 1);
                AddPage(exporter, "CrownSettlementEffects", 1);
                AddPage(exporter, "CrownConfirmation", 2);
                AddPage(exporter, "CrownAttributeTooltip", 2);
                EditorSceneManager.SaveScene(scene, path); exporter.ExportUiScene();
            }
            finally { SceneManager.SetActiveScene(original); EditorSceneManager.CloseScene(scene, true); }
            return "Map editor UI scene exported";
        }
        public static string BuildMenuScene()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            var original=SceneManager.GetActiveScene();if(original.isDirty)throw new InvalidOperationException("存在未保存场景修改");
            string path="Assets/Scenes/UI/CrownMenuUI.unity";
            var scene=AssetDatabase.LoadAssetAtPath<SceneAsset>(path)==null?EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive):EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                UiSceneExporter exporter=null;foreach(var root in scene.GetRootGameObjects())if(root.GetComponent<UiSceneExporter>()!=null)exporter=root.GetComponent<UiSceneExporter>();
                if(exporter==null)
                {
                    var root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CrownUiEditor.Folder+"CrownCanvas.prefab"),scene);
                    exporter=root.AddComponent<UiSceneExporter>();exporter.ExportPath="Assets/Resources/Crown/UI";exporter.FullUiGroupType=typeof(CrownUiGroup).FullName;exporter.GenerateUiGroups();
                    foreach(var group in exporter.UiGroups){var rect=(RectTransform)group.transform;rect.localScale=Vector3.one;rect.sizeDelta=new Vector2(1920,1080);}
                }
                AddPage(exporter,"CrownMenu",1);AddPage(exporter,"CrownSetup",1);
                AddPage(exporter,"CrownSettings",2);
                AddPage(exporter,"CrownConfirmation",2);
                EditorSceneManager.SaveScene(scene,path);exporter.ExportUiScene();
            }
            finally{SceneManager.SetActiveScene(original);EditorSceneManager.CloseScene(scene,true);}
            return "Menu UI scene exported";
        }
        public static string BuildBoardScene()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            var original=SceneManager.GetActiveScene();if(original.isDirty)throw new InvalidOperationException("请保留并保存现有场景修改");
            var engines=UnityEngine.Object.FindObjectsOfType<HighLevelWarGameEngine>(true);
            if(engines.Length!=1)throw new InvalidOperationException("主场景必须恰有一个GameEngine，当前："+engines.Length);
            CrownUiEditor.EnsureFolders();string canvasPath=CrownUiEditor.Folder+"CrownCanvas.prefab";
            var canvas=AssetDatabase.LoadAssetAtPath<GameObject>(canvasPath);
            if(canvas==null)
            {
                var root=CrownUiEditor.Rect("CrownCanvas",null,0,0,1920,1080).gameObject;
                root.AddComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
                var scaler=root.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;scaler.matchWidthOrHeight=.5f;
                root.AddComponent<GraphicRaycaster>();canvas=PrefabUtility.SaveAsPrefabAsset(root,canvasPath);UnityEngine.Object.DestroyImmediate(root);
            }
            string path="Assets/Scenes/UI/CrownBattleUI.unity";
            var canvasContents=PrefabUtility.LoadPrefabContents(canvasPath);
            try{canvasContents.GetComponent<CanvasScaler>().screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;PrefabUtility.SaveAsPrefabAsset(canvasContents,canvasPath);}
            finally{PrefabUtility.UnloadPrefabContents(canvasContents);}
            var scene=AssetDatabase.LoadAssetAtPath<SceneAsset>(path)==null?EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive):EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                UiSceneExporter exporter=null;
                foreach(var root in scene.GetRootGameObjects()){var found=root.GetComponent<UiSceneExporter>();if(found!=null)exporter=found;}
                if(exporter==null)
                {
                    var root=(GameObject)PrefabUtility.InstantiatePrefab(canvas,scene);exporter=root.AddComponent<UiSceneExporter>();
                    exporter.ExportPath="Assets/Resources/Crown/UI";exporter.FullUiGroupType=typeof(CrownUiGroup).FullName;exporter.GenerateUiGroups();
                    foreach(var group in exporter.UiGroups){var rect=(RectTransform)group.transform;rect.localScale=Vector3.one;rect.sizeDelta=new Vector2(1920,1080);}
                    var view=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CrownUiEditor.Folder+"CrownBoard.prefab"),exporter.UiGroups[0].transform);
                    view.transform.localPosition=Vector3.zero;view.transform.localScale=Vector3.one;
                }
                AddPage(exporter,"CrownProduction",1);
                AddPage(exporter,"CrownUpgrade",1);
                AddPage(exporter,"CrownBuilding",1);
                AddPage(exporter,"CrownAttributeTooltip",2);
                AddPage(exporter,"CrownTechnology",1);
                AddPage(exporter,"CrownTechnologyTooltip",2);
                AddPage(exporter,"CrownPause",1);
                AddPage(exporter,"CrownTurnBanner",2);
                AddPage(exporter,"CrownLog",1);
                AddPage(exporter,"CrownSettings",2);
                AddPage(exporter,"CrownResult",1);
                
                AddPage(exporter,"CrownConfirmation",2);
                EditorSceneManager.SaveScene(scene,path);exporter.ExportUiScene();
            }
            finally{SceneManager.SetActiveScene(original);EditorSceneManager.CloseScene(scene,true);}
            var engine=engines[0];
            engine.UiCanvasProto=canvas;EditorUtility.SetDirty(engine);
            if(UnityEngine.Object.FindObjectOfType<EventSystem>()==null)new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
            EditorSceneManager.MarkSceneDirty(original);EditorSceneManager.SaveScene(original);AssetDatabase.SaveAssets();
            return "UI scene exported; canvas and input assigned to Main.";
        }
        public static string BuildTurnBannerScene()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            const string path="Assets/Scenes/UI/CrownBattleUI.unity";
            var original=SceneManager.GetActiveScene();
            var scene=SceneManager.GetSceneByPath(path);bool loaded=scene.IsValid() && scene.isLoaded;
            if(loaded && scene.isDirty)throw new InvalidOperationException("Battle UI has unsaved changes");
            if(!loaded)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                UiSceneExporter exporter=null;
                foreach(var root in scene.GetRootGameObjects())if(root.TryGetComponent<UiSceneExporter>(out var found))
                {if(exporter!=null)throw new InvalidOperationException("Multiple UI exporters");exporter=found;}
                if(exporter==null)throw new InvalidOperationException("Battle UI exporter is missing");
                AddPage(exporter,"CrownTurnBanner",(int)CrownUiGroup.Modal);
                EditorSceneManager.SaveScene(scene,path);exporter.ExportUiScene();
            }
            finally {SceneManager.SetActiveScene(original);if(!loaded)EditorSceneManager.CloseScene(scene,true);}
            return "Battle turn banner exported";
        }
        public static string BuildUnitBonusScene()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            const string path="Assets/Scenes/UI/CrownBattleUI.unity";
            var original=SceneManager.GetActiveScene();
            var scene=SceneManager.GetSceneByPath(path);bool loaded=scene.IsValid() && scene.isLoaded;
            if(original.isDirty || loaded && scene.isDirty)throw new InvalidOperationException("Unsaved scene changes");
            if(!loaded)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);UiSceneExporter exporter=null;
                foreach(var root in scene.GetRootGameObjects())if(root.TryGetComponent<UiSceneExporter>(out var found))
                {if(exporter!=null)throw new InvalidOperationException("Multiple UI exporters");exporter=found;}
                if(exporter==null)throw new InvalidOperationException("Battle UI exporter missing");
                AddPage(exporter,"CrownUnitOverview",(int)CrownUiGroup.Pages);
                AddPage(exporter,"CrownUnitBonusAssignment",(int)CrownUiGroup.Modal);
                AddPage(exporter,"CrownUnitBonusTooltip",(int)CrownUiGroup.Modal);
                EditorSceneManager.SaveScene(scene,path);exporter.ExportUiScene();
            }
            finally{SceneManager.SetActiveScene(original);if(!loaded)EditorSceneManager.CloseScene(scene,true);}
            return "Unit bonus pages exported from battle UI scene";
        }
        private static void AddPage(UiSceneExporter exporter,string name,int group)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(CrownUiEditor.Folder+name+".prefab");if(prefab==null)throw new InvalidOperationException("Missing prefab "+name);
            foreach(var view in exporter.UiGroups[group].GetComponentsInChildren<UiViewBase>(true))
                if(PrefabUtility.GetCorrespondingObjectFromSource(view.gameObject)==prefab)return;
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,exporter.UiGroups[group].transform);instance.transform.localPosition=Vector3.zero;instance.transform.localScale=Vector3.one;
        }
    }
}
