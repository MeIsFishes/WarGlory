using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    // Shared Editor primitives; each owning prefab retains its own Build entry.
    public static class CrownChoiceUiEditor
    {
        public static UiChoiceButton Choice(string name,Transform parent,float x,float y,float width)
        {
            var button=CrownUiEditor.Button(name,parent,"",x,y,width);
            ((RectTransform)button.transform).sizeDelta=new Vector2(width,48);
            var choice=button.gameObject.AddComponent<UiChoiceButton>();choice.Button=button;
            choice.Label=button.GetComponentInChildren<TextMeshProUGUI>();choice.Label.fontSize=22;choice.Label.alignment=TextAlignmentOptions.MidlineLeft;
            choice.Label.rectTransform.anchorMin=Vector2.zero;choice.Label.rectTransform.anchorMax=Vector2.one;
            choice.Label.rectTransform.offsetMin=new Vector2(54,6);choice.Label.rectTransform.offsetMax=new Vector2(-32,-6);
            choice.Icon=CrownUiEditor.Image("Icon",button.transform,-width*.5f+28,0,24,30,Color.clear);choice.Icon.preserveAspect=true;
            var arrow=CrownUiEditor.Text("Arrow",button.transform,"▼",width*.5f-20,0,18,30,18);
            arrow.alignment=TextAlignmentOptions.Center;arrow.color=new Color(.86f,.69f,.33f);
            choice.Arrow=arrow;
            return choice;
        }
        public static ScrollRect Scroll(string name,Transform parent,float x,float y,float width,float height,out RectTransform content)
        {
            var root=CrownUiEditor.Rect(name,parent,x,y,width,height);
            var scroll=root.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=32;
            var viewport=CrownUiEditor.Rect("Viewport",root,0,0,width,height);viewport.gameObject.AddComponent<RectMask2D>();
            viewport.anchorMin=Vector2.zero;viewport.anchorMax=Vector2.one;viewport.offsetMin=viewport.offsetMax=Vector2.zero;
            var hit=viewport.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
            content=CrownUiEditor.Rect("Content",viewport,0,0,width,height);content.anchorMin=new Vector2(0,1);content.anchorMax=new Vector2(1,1);content.pivot=new Vector2(.5f,1);content.sizeDelta=new Vector2(0,height);
            scroll.viewport=viewport;scroll.content=content;return scroll;
        }
    }
}
