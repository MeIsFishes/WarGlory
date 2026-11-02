using BbxCommon.Ui;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static class CrownEditorUnitRowUiBuilder
    {
        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Edit Mode only");
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
                const float sx=1920f/855,sy=1080f/483;
                var root=CrownUiEditor.Rect("CrownEditorUnitRow",null,0,0,CrownEditorUnitRowController.Width,CrownEditorUnitRowController.Height);
                var view=root.gameObject.AddComponent<CrownEditorUnitRowView>();
                var face=CrownUiEditor.Image("Face",root,0,0,root.rect.width,root.rect.height,new Color(.025f,.075f,.125f));face.raycastTarget=true;
                view.Button=face.gameObject.AddComponent<Button>();view.Button.targetGraphic=face;
                Outline(face.rectTransform,new Color(.24f,.35f,.4f),sx*.6f);
                view.Selection=CrownUiEditor.Image("Selection",root,0,0,root.rect.width,root.rect.height,Color.clear);
                Outline(view.Selection.rectTransform,new Color(1,.82f,.32f),sx);view.Selection.gameObject.SetActive(false);
                view.Portrait=CrownUiEditor.Image("Portrait",root,0,10*sy,52*sx,38*sy,Color.white);view.Portrait.preserveAspect=true;
                view.Name=CrownUiEditor.Text("Name",root,"",0,-14*sy,86*sx,14*sy,21);view.Name.alignment=TMPro.TextAlignmentOptions.Center;
                view.Details=CrownUiEditor.Text("Details",root,"",0,-26*sy,86*sx,10*sy,16);view.Details.alignment=TMPro.TextAlignmentOptions.Center;view.Details.color=new Color(.74f,.83f,.86f);
                view.Events=face.gameObject.AddComponent<UiEventListener>();view.Events.ForwardScrollDrag=true;
                CrownUiEditor.Save(view,"CrownEditorUnitRow",true);
            }
            finally{UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true);}
        }
        private static void Outline(RectTransform root,Color color,float width)
        {
            for(int i=0;i<4;i++)
            {
                var line=CrownUiEditor.Image("Border"+i,root,0,0,0,0,color).rectTransform;bool horizontal=i<2;float edge=i%2;
                line.anchorMin=horizontal?new Vector2(0,edge):new Vector2(edge,0);line.anchorMax=horizontal?new Vector2(1,edge):new Vector2(edge,1);
                line.pivot=horizontal?new Vector2(.5f,edge):new Vector2(edge,.5f);line.sizeDelta=horizontal?new Vector2(0,width):new Vector2(width,0);line.anchoredPosition=Vector2.zero;
            }
        }
    }
}
