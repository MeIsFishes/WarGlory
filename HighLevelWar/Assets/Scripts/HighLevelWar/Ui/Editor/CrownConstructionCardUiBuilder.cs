using BbxCommon.Ui;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace HighLevelWar
{
    public static class CrownConstructionCardUiBuilder
    {
        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Edit Mode only");
            var original=SceneManager.GetActiveScene();var temp=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(temp);
                var root=CrownUiEditor.Rect("CrownConstructionCard",null,0,0,340,64);var v=root.gameObject.AddComponent<CrownConstructionCardView>();
                v.Surface=root.gameObject.AddComponent<UnityEngine.UI.Image>();v.Action=root.gameObject.AddComponent<UnityEngine.UI.Button>();v.Action.targetGraphic=v.Surface;
                CrownEditorSkin.StyleMenuRow(v.Action);v.Hover=root.gameObject.AddComponent<UiEventListener>();v.Hover.ForwardScrollDrag=true;
                v.Model=CrownUiEditor.Image("Model",root,-140,0,42,42,Color.white);v.Model.preserveAspect=true;
                v.Title=CrownUiEditor.Text("Title",root,"",27,9,258,28,20);v.Title.text="";v.Title.fontStyle=FontStyles.Bold;v.Title.color=CrownUiEditor.Ink;v.Title.richText=false;v.Title.alignment=TextAlignmentOptions.MidlineLeft;
                v.Status=CrownUiEditor.Text("Status",root,"",27,-16,258,20,14);v.Status.text="";v.Status.color=new Color(.4f,.39f,.32f);v.Status.richText=false;v.Status.alignment=TextAlignmentOptions.MidlineLeft;
                var line=CrownUiEditor.Image("Divider",root,0,-31,324,1,new Color(.45f,.36f,.21f,.22f));line.raycastTarget=false;
                CrownUiEditor.Save(v,"CrownConstructionCard",true);
            }
            finally{SceneManager.SetActiveScene(original);EditorSceneManager.CloseScene(temp,true);}
        }
    }
}
