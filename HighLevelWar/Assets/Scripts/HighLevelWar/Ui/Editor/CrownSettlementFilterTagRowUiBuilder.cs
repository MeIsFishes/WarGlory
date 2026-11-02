using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static class CrownSettlementFilterTagRowUiBuilder
    {
        public static void Build()
        {
            if(UnityEditor.EditorApplication.isPlaying)throw new System.InvalidOperationException("Edit Mode only");
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var temp=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(temp);
                var root=CrownUiEditor.Rect("CrownSettlementFilterTagRow",null,0,0,370,44);var v=root.gameObject.AddComponent<CrownSettlementFilterTagRowView>();
                v.Selection=CrownUiEditor.Image("Selection",root,0,0,370,44,Color.clear);v.Selection.raycastTarget=true;
                v.Check=v.Selection.gameObject.AddComponent<Toggle>();v.Check.targetGraphic=v.Selection;
                var box=CrownUiEditor.Image("CheckBox",root,-163,0,26,26,new Color(.95f,.90f,.78f));
                var border=box.gameObject.AddComponent<Outline>();border.effectColor=new Color(.30f,.28f,.21f);border.effectDistance=new Vector2(1,-1);
                var tick=CrownUiEditor.Text("CheckMark",box.transform,"✓",0,0,26,30,26);tick.alignment=TMPro.TextAlignmentOptions.Center;
                tick.color=new Color(.20f,.18f,.10f);v.Check.graphic=tick;
                v.Label=CrownUiEditor.Text("Label",root,"",17,0,310,40,22);v.Label.richText=false;v.Label.color=new Color(.17f,.14f,.10f);
                CrownUiEditor.Save(v,"CrownSettlementFilterTagRow",true);
            }
            finally{UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);UnityEditor.SceneManagement.EditorSceneManager.CloseScene(temp,true);}
        }
    }
}
