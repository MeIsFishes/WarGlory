using UnityEngine;
namespace HighLevelWar
{
    public static class CrownAreaEffectUiBuilder
    {
        public static void Build()
        {
            if(UnityEditor.EditorApplication.isPlaying)throw new System.InvalidOperationException("Edit Mode required");
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);CrownUiEditor.EnsureFolders();
                var root=CrownUiEditor.Rect("CrownAreaEffect",null,0,0,48,48);var view=root.gameObject.AddComponent<CrownAreaEffectView>();
                view.Sprite=CrownSpriteEditor.Image("OrbOrDrop",root,0,20,54,54,Color.white);view.Sprite.preserveAspect=true;
                view.Sprite.Renderer.sortingOrder=CrownSpriteOrder.Effects;CrownUiEditor.Save(view,"CrownAreaEffect",true);
            }
            finally{UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true);}
        }
    }
}
