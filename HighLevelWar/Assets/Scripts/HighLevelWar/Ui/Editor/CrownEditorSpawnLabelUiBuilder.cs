using UnityEditor;
using UnityEngine;
namespace HighLevelWar
{
    public static class CrownEditorSpawnLabelUiBuilder
    {
        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Edit Mode only");
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var temporary=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(temporary);
                var root=CrownUiEditor.Rect("CrownEditorSpawnLabel",null,0,0,104,32);var v=root.gameObject.AddComponent<CrownEditorSpawnLabelView>();
                v.Flag=CrownUiEditor.Image("Flag",root,0,0,104,32,new Color(.25f,.30f,.40f),true);
                v.Label=CrownUiEditor.Text("Player",root,"",0,0,98,28,18);
                CrownUiEditor.Save(v,"CrownEditorSpawnLabel",true);
            }
            finally{UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);UnityEditor.SceneManagement.EditorSceneManager.CloseScene(temporary,true);}
        }
    }
}
