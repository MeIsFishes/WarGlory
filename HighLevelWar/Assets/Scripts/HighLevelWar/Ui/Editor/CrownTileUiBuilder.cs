using UnityEngine;
namespace HighLevelWar
{
    public static class CrownTileUiBuilder
    {
        public static void Build()
        {
            if(UnityEditor.EditorApplication.isPlaying)throw new System.InvalidOperationException("Edit Mode only");
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var temporary=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(temporary);BuildContents();
            }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(temporary,true);
            }
        }
        private static void BuildContents()
        {
            CrownUiEditor.EnsureFolders();var root=CrownUiEditor.Rect("CrownTile",null,0,0,48,48);
            var view=root.gameObject.AddComponent<CrownTileView>();
            view.Terrain=CrownSpriteEditor.Image("Terrain",root,0,0,48,48,Color.white);
            view.Terrain.Renderer.sortingOrder=CrownSpriteOrder.Ground;CrownUiEditor.Save(view,"CrownTile",true);
        }
    }
}
