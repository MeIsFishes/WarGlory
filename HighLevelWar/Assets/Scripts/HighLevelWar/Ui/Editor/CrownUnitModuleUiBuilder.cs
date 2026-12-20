using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace HighLevelWar
{
    public static class CrownUnitModuleUiBuilder
    {
        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Edit Mode required");
            var previous=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var root=CrownUiEditor.Rect("CrownUnitModule",null,0,0,48,48);
                var view=root.gameObject.AddComponent<CrownUnitModuleView>();
                view.Body=CrownSpriteEditor.Image("Body",root,0,0,46,46,Color.white);
                view.Flash=CrownSpriteEditor.Image("Flash",root,0,0,46,46,Color.white);
                view.Occlusion=CrownSpriteEditor.Image("Occlusion",root,0,0,46,46,Color.white);
                view.Body.preserveAspect=view.Flash.preserveAspect=view.Occlusion.preserveAspect=true;
                view.Flash.material=AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_HitFlash.mat");
                view.Flash.Renderer.sortingOrder=4;
                view.Body.enabled=view.Flash.enabled=view.Occlusion.enabled=false;
                CrownUiEditor.Save(view,"CrownUnitModule",true);
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
