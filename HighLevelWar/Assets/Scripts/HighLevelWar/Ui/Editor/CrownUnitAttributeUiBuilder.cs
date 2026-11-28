using BbxCommon.Ui;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    public static class CrownUnitAttributeUiBuilder
    {
        public static void Build()
        {
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var temporary=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(temporary);
                var root=CrownUiEditor.Rect("CrownUnitAttribute",null,0,0,220,36);
                var view=root.gameObject.AddComponent<CrownUnitAttributeView>();
                view.Icon=CrownSpriteEditor.StatusImage("Icon",root,-94,0,30,30,Color.white);
                view.Icon.texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_AttributeIcons.png");
                view.Icon.Renderer.gameObject.layer=CrownBattleSpriteViewport.HudIconLayer;
                view.Icon.Renderer.forceRenderingOff=true;
                view.Label=CrownUiEditor.Text("Label",root,"",-39,0,62,32,22);
                view.Label.color=CrownUiColors.Ink;view.Label.enableWordWrapping=false;
                view.Label.enableAutoSizing=true;view.Label.fontSizeMin=14;view.Label.fontSizeMax=22;
                view.Value=CrownUiEditor.Text("Value",root,"",51,0,110,36,25);
                view.Value.color=CrownUiColors.Ink;
                view.Value.enableWordWrapping=false;view.Value.enableAutoSizing=true;view.Value.fontSizeMin=15;view.Value.fontSizeMax=25;
                view.Label.font=view.Value.font=CrownUiEditor.SerifFont();
                view.Value.richText=true;
                view.AttackCountFont=CrownUiEditor.Font();
                var hit=CrownUiEditor.Image("Hover",root,-59,0,102,32,Color.clear);hit.raycastTarget=true;
                view.Hover=hit.gameObject.AddComponent<UiEventListener>();
                CrownUiEditor.Save(view,"CrownUnitAttribute",true);
            }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(temporary,true);
            }
        }
    }
}
