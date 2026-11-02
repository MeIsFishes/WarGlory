using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static class CrownSettlementStageRowUiBuilder
    {
        public static void Build()
        {
            if(UnityEditor.EditorApplication.isPlaying)throw new System.InvalidOperationException("Edit Mode only");
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var temp=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try{UnityEngine.SceneManagement.SceneManager.SetActiveScene(temp);BuildContents();}
            finally{UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);UnityEditor.SceneManagement.EditorSceneManager.CloseScene(temp,true);}
        }
        private static void BuildContents()
        {
            var root=CrownUiEditor.Rect("CrownSettlementStageRow",null,0,0,342,92);
            var v=root.gameObject.AddComponent<CrownSettlementStageRowView>();
            v.Selection=CrownUiEditor.Image("Selection",root,0,0,342,92,Color.white);
            v.Selection.raycastTarget=true;v.Select=v.Selection.gameObject.AddComponent<Button>();v.Select.targetGraphic=v.Selection;
            v.Name=CrownUiEditor.Text("Name",root,"",22,20,270,32,24);v.Name.richText=false;
            v.Details=CrownUiEditor.Text("Details",root,"",22,-20,270,42,18);v.Details.richText=false;
            var box=CrownUiEditor.Image("Enabled",root,-145,0,26,26,new Color(.92f,.88f,.77f));box.raycastTarget=true;
            v.Enabled=box.gameObject.AddComponent<Toggle>();v.Enabled.targetGraphic=box;
            var check=CrownUiEditor.Text("Check",box.transform,"✓",0,0,24,24,22);check.color=new Color(.2f,.3f,.14f);v.Enabled.graphic=check;
            CrownUiEditor.Save(v,"CrownSettlementStageRow",true);
        }
    }
}
