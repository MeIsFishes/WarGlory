using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace HighLevelWar.Editor
{
    public static class CrownPlayerColorAssets
    {
        public static string Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Crown/Art/UI/Crown_UnitDye.shader");
            if(shader==null || ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("染色着色器未通过编译");
            const string path="Assets/Resources/Crown/Art/UI/Crown_UnitDye.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null){material=new Material(shader);AssetDatabase.CreateAsset(material,path);}
            else {material.shader=shader;EditorUtility.SetDirty(material);}
            var scene=UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Scenes/Main.unity");
            bool opened=!scene.isLoaded;
            if(opened)scene=EditorSceneManager.OpenScene("Assets/Scenes/Main.unity",OpenSceneMode.Additive);
            try
            {
                HighLevelWarGameEngine engine=null;
                foreach(var root in scene.GetRootGameObjects()){engine=root.GetComponentInChildren<HighLevelWarGameEngine>(true);if(engine!=null)break;}
                if(engine==null)throw new InvalidOperationException("主场景缺少 GameEngine");
                engine.UnitColorMaterial=material;EditorUtility.SetDirty(engine);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            finally{if(opened)EditorSceneManager.CloseScene(scene,true);}
            AssetDatabase.SaveAssets();return "Player color material built and serialized on Main engine.";
        }
    }
}
