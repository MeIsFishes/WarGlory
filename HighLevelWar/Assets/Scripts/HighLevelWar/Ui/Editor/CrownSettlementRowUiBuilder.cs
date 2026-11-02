using BbxCommon.Ui;
using UnityEditor;
using UnityEngine;
namespace HighLevelWar
{
    public static class CrownSettlementRowUiBuilder
    {
        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Edit Mode only");
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var temporary=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(temporary);
                const float sx=1920f/855f,sy=1080f/483f;
                var root=CrownUiEditor.Rect("CrownSettlementRow",null,0,0,CrownSettlementRowController.ReferenceWidth,CrownSettlementRowController.ReferenceHeight);
                var v=root.gameObject.AddComponent<CrownSettlementRowView>();
                var frame=CrownUiEditor.Image("Choose",root,0,0,root.rect.width,root.rect.height,Color.white);
                frame.color=new Color(.025f,.075f,.125f);frame.raycastTarget=true;
                AddBorder(frame.rectTransform,new Color(.24f,.35f,.4f),sx*.6f);
                v.Button=frame.gameObject.AddComponent<UnityEngine.UI.Button>();v.Button.targetGraphic=frame;
                v.Events=v.Button.gameObject.AddComponent<UiEventListener>();v.Events.ForwardScrollDrag=true;
                v.Selection=CrownUiEditor.Image("Selection",root,0,0,root.rect.width,root.rect.height,Color.clear);
                AddBorder(v.Selection.rectTransform,new Color(1,.82f,.32f),sx);
                v.Selection.gameObject.SetActive(false);
                v.Model=CrownUiEditor.Image("Model",root,-31*sx,-sy,76*sx,54*sy,Color.white);v.Model.preserveAspect=true;
                v.Name=CrownUiEditor.Text("Name",root,"",41*sx,21*sy,62*sx,14*sy,22);v.Name.alignment=TMPro.TextAlignmentOptions.Center;
                v.Capacity=CrownUiEditor.Text("Capacity",root,"",35*sx,-25*sy,68*sx,14*sy,18);v.Capacity.alignment=TMPro.TextAlignmentOptions.Center;
                v.Problem=CrownUiEditor.Text("Problem",root,"",0,-25*sy,140*sx,14*sy,16);v.Problem.color=new Color(1,.65f,.48f);
                var footprint=CrownUiEditor.Rect("Footprint",root,35*sx,-4*sy,34*sx,28*sy);v.Footprint=footprint.gameObject.AddComponent<UiList>();v.Footprint.ArragementType=UiList.EArrangement.Manual;
                CrownUiEditor.Save(v,"CrownSettlementRow",true);
            }
            finally{UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);UnityEditor.SceneManagement.EditorSceneManager.CloseScene(temporary,true);}
        }
        private static void AddBorder(RectTransform root,Color color,float thickness)
        {
            for(int i=0;i<4;i++)
            {
                var line=CrownUiEditor.Image("Border"+i,root,0,0,0,0,color).rectTransform;
                bool horizontal=i<2;float edge=i%2;
                line.anchorMin=horizontal?new Vector2(0,edge):new Vector2(edge,0);
                line.anchorMax=horizontal?new Vector2(1,edge):new Vector2(edge,1);
                line.pivot=horizontal?new Vector2(.5f,edge):new Vector2(edge,.5f);
                line.sizeDelta=horizontal?new Vector2(0,thickness):new Vector2(thickness,0);
                line.anchoredPosition=Vector2.zero;
            }
        }
    }
}
