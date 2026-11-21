using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    public static class CrownCombatLineUiBuilder
    {
        public static void Build()
        {
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var temporary=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            UnityEngine.SceneManagement.SceneManager.SetActiveScene(temporary);
            var root=CrownUiEditor.Rect("CrownCombatLine",null,0,0,279,22);
            try
            {
                var view=root.gameObject.AddComponent<CrownCombatLineView>();
                view.Text=CrownUiEditor.Text("Text",root,"",0,0,279,22,16);
                view.Text.color=new Color(.31f,.24f,.15f);view.Text.alignment=TextAlignmentOptions.TopLeft;
                view.Text.enableAutoSizing=false;view.Text.enableWordWrapping=true;view.Text.lineSpacing=0;
                view.Text.rectTransform.anchorMin=Vector2.zero;view.Text.rectTransform.anchorMax=Vector2.one;
                view.Text.rectTransform.offsetMin=view.Text.rectTransform.offsetMax=Vector2.zero;
                CrownUiEditor.Save(view,"CrownCombatLine",true);
            }
            finally
            {
                if(root!=null)UnityEngine.Object.DestroyImmediate(root.gameObject);
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(temporary,true);
            }
        }
    }
}
