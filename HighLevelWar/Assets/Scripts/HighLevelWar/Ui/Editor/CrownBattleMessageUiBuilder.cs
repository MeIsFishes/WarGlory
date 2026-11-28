using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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
                root=CrownUiEditor.Rect("CrownBattleMessage",null,0,0,CrownBattleMessageView.CardWidth,CrownBattleMessageView.SingleLineHeight);
                var view=root.gameObject.AddComponent<CrownBattleMessageView>();
                view.Fade=root.gameObject.AddComponent<CanvasGroup>();
                view.Fade.interactable=false;
                view.Fade.blocksRaycasts=false;
                var frame=CrownUiEditor.Image("Frame",root,0,0,0,0,new Color(.66f,.55f,.33f));
                Stretch(frame.rectTransform,0,0);
                frame.raycastTarget=false;
                view.Background=CrownUiEditor.Rect("Background",frame.transform,0,0,0,0).gameObject.AddComponent<RawImage>();
                view.Background.texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_UI_Panel.png");
                if(view.Background.texture==null)throw new System.InvalidOperationException("Missing battle message background texture.");
                view.Background.uvRect=new Rect(.13f,.46f,.74f,.08f);
                view.Background.color=new Color(.84f,.84f,.84f);
                view.Background.raycastTarget=false;
                Stretch(view.Background.rectTransform,1,1);
                view.Message=CrownUiEditor.Text("Message",root,"",0,0,388,28,20);
                view.Message.color=Color.white;
                view.Message.alignment=TextAlignmentOptions.MidlineLeft;
                view.Message.enableAutoSizing=false;
                view.Message.enableWordWrapping=true;
                view.Message.richText=false;
                view.Message.raycastTarget=false;
                Stretch(view.Message.rectTransform,14,CrownBattleMessageView.SingleLinePadding);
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
