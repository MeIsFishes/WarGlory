using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HighLevelWar
{
    public static class CrownHeroUpgradeChoiceUiBuilder
    {
        public static void Build()
        {
            var original=SceneManager.GetActiveScene();
            var temporary=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(temporary);
                CrownUiEditor.EnsureFolders();
                var root=CrownUiEditor.Rect("CrownHeroUpgradeChoice",null,0,0,CrownHeroUpgradeChoiceView.Width,CrownHeroUpgradeChoiceView.Height);
                var view=root.gameObject.AddComponent<CrownHeroUpgradeChoiceView>();
                root.anchorMin=root.anchorMax=new Vector2(.5f,.5f);
                // Keep the whole purchase button inside the 60px icon with a 2px inset.
                var hit=CrownUiEditor.Image("Select",root,18,26,20,20,new Color(1f,.82f,.18f));hit.raycastTarget=true;
                hit.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_Icon_Plus.png");
                if(hit.sprite==null)throw new InvalidOperationException("Missing upgrade plus icon");
                hit.preserveAspect=true;
                view.Select=hit.gameObject.AddComponent<Button>();view.Select.targetGraphic=hit;view.Select.transition=Selectable.Transition.None;
                view.SelectHover=hit.gameObject.AddComponent<BbxCommon.Ui.UiEventListener>();
                hit.gameObject.SetActive(false);
                CrownUiEditor.Image("Frame",root,0,8,64,64,new Color(.58f,.43f,.22f)).raycastTarget=false;
                view.Icon=CrownUiEditor.Rect("Icon",root,0,8,CrownHeroUpgradeChoiceView.IconSize,CrownHeroUpgradeChoiceView.IconSize).gameObject.AddComponent<RawImage>();view.Icon.raycastTarget=true;
                view.Hover=view.Icon.gameObject.AddComponent<BbxCommon.Ui.UiEventListener>();
                view.LockMask=CrownUiEditor.Image("LockMask",root,0,8,64,64,new Color(.18f,.18f,.18f,.72f));
                view.LockMask.raycastTarget=false;view.LockMask.gameObject.SetActive(false);
                view.Lock=CrownUiEditor.Rect("Lock",root,0,8,25,30).gameObject.AddComponent<RawImage>();
                view.Lock.texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_Icon_Lock.png");
                if(view.Lock.texture==null)throw new InvalidOperationException("Missing shared lock icon");
                view.Lock.raycastTarget=false;view.Lock.gameObject.SetActive(false);
                view.Grayscale=AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/UI/CrownTechnologyGrayscale.mat");
                if(view.Grayscale==null)throw new InvalidOperationException("Missing shared UI grayscale material");
                view.Select.transform.SetAsLastSibling();
                view.Name=CrownUiEditor.Text("Name",root,"",0,-31,100,20,16);
                view.Name.alignment=TMPro.TextAlignmentOptions.Center;view.Name.raycastTarget=false;
                view.Name.enableAutoSizing=true;view.Name.fontSizeMin=10;view.Name.fontSizeMax=16;
                CrownUiEditor.Save(view,"CrownHeroUpgradeChoice",true);
            }
            finally{SceneManager.SetActiveScene(original);EditorSceneManager.CloseScene(temporary,true);}
        }
    }
}
