using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public static class CrownHeroUpgradeCardUiBuilder
    {
        public static void Build()
        {
            CrownUiEditor.EnsureFolders();var root=CrownUiEditor.Rect("CrownHeroUpgradeCard",null,0,0,108,140);
            var view=root.gameObject.AddComponent<CrownHeroUpgradeCardView>();
            var frame=CrownUiEditor.Image("Frame",root,0,20,80,80,Color.white);
            frame.sprite=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_PrimaryButton.png");frame.type=UnityEngine.UI.Image.Type.Sliced;frame.pixelsPerUnitMultiplier=12;frame.raycastTarget=false;
            view.Icon=CrownUiEditor.Image("Icon",frame.transform,0,0,70,70,Color.white);view.Icon.preserveAspect=true;view.Icon.raycastTarget=true;
            view.Name=CrownUiEditor.Text("Name",root,"",0,-43,104,42,18);view.Name.enableAutoSizing=true;view.Name.fontSizeMin=13;view.Name.fontSizeMax=18;
            view.Name.alignment=TMPro.TextAlignmentOptions.Center;view.Name.raycastTarget=false;
            view.Hover=view.Icon.gameObject.AddComponent<UiEventListener>();
            CrownUiEditor.Save(view,"CrownHeroUpgradeCard",true);
        }
    }
}
