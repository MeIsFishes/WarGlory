using BbxCommon.Ui;
using TMPro;
using UnityEngine;

namespace HighLevelWar
{
    public static class CrownUnitStatusUiBuilder
    {
        public static void Build()
        {
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
                const float size=CrownUnitStatusView.Size;
                var root=CrownUiEditor.Rect("CrownUnitStatus",null,0,0,CrownUnitStatusView.Stride,34);
                var view=root.gameObject.AddComponent<CrownUnitStatusView>();
                view.Highlight=CrownUiEditor.Image("HoverOutline",root,0,0,size+4,size+4,new Color32(255,245,174,255));
                view.Highlight.raycastTarget=false;view.Highlight.enabled=false;
                view.Frame=CrownUiEditor.Image("Frame",root,0,0,size,size,Color.white);
                view.Frame.raycastTarget=true;
                view.Hover=view.Frame.gameObject.AddComponent<UiEventListener>();
                view.Hover.ForwardScrollDrag=true;
                view.Icon=CrownUiEditor.Image("Icon",root,0,0,size-4,size-4,Color.white);
                view.Icon.raycastTarget=false;
                var badge=view.Badge=CrownUiEditor.Image("Stacks",root,9,-10,18,13,CrownUiColors.ChoiceBackground);
                badge.raycastTarget=false;
                view.Count=CrownUiEditor.Text("Count",badge.transform,"",0,0,18,14,11);
                view.Count.font=CrownUiEditor.Font();
                view.Count.fontSizeMin=8;
                view.Count.enableWordWrapping=false;
                view.Count.alignment=TextAlignmentOptions.Center;
                view.Count.color=new Color32(255,222,140,255);
                CrownUiEditor.Save(view,"CrownUnitStatus",true);
            }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
