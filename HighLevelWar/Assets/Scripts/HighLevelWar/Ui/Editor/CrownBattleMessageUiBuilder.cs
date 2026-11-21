using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HighLevelWar
{
    public static class CrownBattleMessageUiBuilder
    {
        public static void Build()
        {
            var original=SceneManager.GetActiveScene();
            var temporary=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            RectTransform root=null;
            try
            {
                SceneManager.SetActiveScene(temporary);
                root=CrownUiEditor.Rect("CrownBattleMessage",null,0,0,416,48);
                var view=root.gameObject.AddComponent<CrownBattleMessageView>();
                var frame=CrownUiEditor.Image("Frame",root,0,0,0,0,new Color32(56,116,171,255));
                Stretch(frame.rectTransform,0,0);
                var background=CrownUiEditor.Image("Background",frame.transform,0,0,0,0,new Color32(26,77,135,255));
                Stretch(background.rectTransform,1,1);
                view.Message=CrownUiEditor.Text("Message",root,"",0,0,388,28,20);
                view.Message.color=Color.white;
                view.Message.alignment=TextAlignmentOptions.MidlineLeft;
                view.Message.enableWordWrapping=true;
                view.Message.richText=false;
                view.Message.raycastTarget=false;
                Stretch(view.Message.rectTransform,14,10);
                CrownUiEditor.Save(view,"CrownBattleMessage",true);
            }
            finally
            {
                if(root!=null)Object.DestroyImmediate(root.gameObject);
                SceneManager.SetActiveScene(original);
                EditorSceneManager.CloseScene(temporary,true);
            }
        }

        private static void Stretch(RectTransform rect,float horizontal,float vertical)
        {
            rect.anchorMin=Vector2.zero;
            rect.anchorMax=Vector2.one;
            rect.offsetMin=new Vector2(horizontal,vertical);
            rect.offsetMax=new Vector2(-horizontal,-vertical);
        }
    }
}
