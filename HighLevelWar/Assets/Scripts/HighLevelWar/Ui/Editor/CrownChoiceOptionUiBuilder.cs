using UnityEngine;
using UnityEngine.UI;
using TMPro;
namespace HighLevelWar
{
    public static class CrownChoiceOptionUiBuilder
    {
        public static void Build()
        {
            var root=CrownUiEditor.Rect("CrownChoiceOption",null,0,0,320,52);var v=root.gameObject.AddComponent<CrownChoiceOptionView>();
            v.Button=CrownUiEditor.Button("Option",root,"",0,0,320);var buttonRect=(RectTransform)v.Button.transform;buttonRect.anchorMin=Vector2.zero;buttonRect.anchorMax=Vector2.one;buttonRect.offsetMin=buttonRect.offsetMax=Vector2.zero;
            v.Label=v.Button.GetComponentInChildren<TextMeshProUGUI>();v.Label.text="CROWN_TEXT_0881";v.Label.fontSize=22;v.Label.alignment=TextAlignmentOptions.MidlineLeft;
            v.Label.name="Name";
            var background=(Image)v.Button.targetGraphic;background.sprite=null;background.type=Image.Type.Simple;
            background.color=CrownUiColors.ChoiceBackground;
            var separator=CrownUiEditor.Image("Separator",root,0,-26,296,1,new Color(.63f,.57f,.40f,.25f));
            separator.rectTransform.anchorMin=new Vector2(0,0);separator.rectTransform.anchorMax=new Vector2(1,0);
            separator.rectTransform.offsetMin=new Vector2(8,0);separator.rectTransform.offsetMax=new Vector2(-8,1);
            v.Label.rectTransform.anchorMin=Vector2.zero;v.Label.rectTransform.anchorMax=Vector2.one;v.Label.rectTransform.offsetMin=new Vector2(52,6);v.Label.rectTransform.offsetMax=new Vector2(-34,-6);
            v.Icon=CrownUiEditor.Image("Icon",root,-136,0,24,32,Color.white);v.Icon.preserveAspect=true;v.Icon.rectTransform.anchorMin=v.Icon.rectTransform.anchorMax=new Vector2(0,.5f);v.Icon.rectTransform.anchoredPosition=new Vector2(24,0);
            root.gameObject.AddComponent<RectMask2D>();
            v.Reason=CrownUiEditor.Text("Reason",root,"",0,-15,240,20,16);v.Reason.alignment=TextAlignmentOptions.MidlineLeft;
            v.Reason.rectTransform.anchorMin=new Vector2(0,.5f);v.Reason.rectTransform.anchorMax=new Vector2(1,.5f);v.Reason.rectTransform.offsetMin=new Vector2(152,-12);v.Reason.rectTransform.offsetMax=new Vector2(-34,12);
            v.Selected=CrownUiEditor.Image("Selected",root,140,0,20,20,new Color(.86f,.69f,.33f));v.Selected.sprite=UnityEditor.AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");v.Selected.preserveAspect=true;v.Selected.rectTransform.anchorMin=v.Selected.rectTransform.anchorMax=new Vector2(1,.5f);v.Selected.rectTransform.anchoredPosition=new Vector2(-20,0);
            var highlight=CrownUiEditor.Image("Highlight",root,0,0,320,52,Color.white);
            highlight.rectTransform.anchorMin=Vector2.zero;highlight.rectTransform.anchorMax=Vector2.one;highlight.rectTransform.offsetMin=highlight.rectTransform.offsetMax=Vector2.zero;
            v.Button.targetGraphic=highlight;
            var colors=v.Button.colors;colors.normalColor=colors.disabledColor=Color.clear;colors.highlightedColor=colors.selectedColor=CrownUiColors.ChoiceHighlight;
            colors.pressedColor=new Color(1,1,1,.28f);colors.fadeDuration=0;v.Button.colors=colors;v.Button.transition=Selectable.Transition.ColorTint;
            var navigation=v.Button.navigation;navigation.mode=Navigation.Mode.None;v.Button.navigation=navigation;
            CrownUiEditor.Save(v,"CrownChoiceOption",true);
        }
    }
}
