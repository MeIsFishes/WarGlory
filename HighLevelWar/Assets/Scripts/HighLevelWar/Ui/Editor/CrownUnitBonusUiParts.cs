using BbxCommon.Ui;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    // Editor-only layout primitives; each prefab still has one independent Build entry.
    public static class CrownUnitBonusUiParts
    {
        public static Image Paper(Transform parent,float x,float y,float w,float h)
        {
            var image=CrownUiEditor.Image("Parchment",parent,x,y,w,h,Color.clear);
            image.raycastTarget=true;
            var paper=CrownUiEditor.Image("PaperFrame",image.transform,0,0,w+128,h+128,Color.white,true);
            paper.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");
            paper.pixelsPerUnitMultiplier=1.8f;Expand(paper.rectTransform,128);return image;
        }
        public static void Frame(Image panel)
        {
            // Keep the logical content/raycast bounds; compensate the artwork's transparent border.
            panel.sprite=null;panel.color=Color.clear;panel.raycastTarget=true;
            var frame=CrownUiEditor.Image("DecorativeFrame",panel.transform,0,0,1,1,Color.white,true);
            frame.pixelsPerUnitMultiplier=1;Expand(frame.rectTransform,112);frame.transform.SetAsFirstSibling();
        }
        private static void Expand(RectTransform rect,float padding)
        {rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.sizeDelta=Vector2.one*padding;rect.anchoredPosition=Vector2.zero;}
        public static TextMeshProUGUI Text(string name,Transform parent,string value,float x,float y,float w,float h,int size,bool ink=false,bool centered=false)
        {
            var text=CrownUiEditor.Text(name,parent,value,x,y,w,h,size);
            text.color=ink?CrownUiColors.Ink:CrownUiColors.Text;
            if(centered)text.alignment=TextAlignmentOptions.Center;
            text.enableAutoSizing=true;text.fontSizeMax=size;text.fontSizeMin=Mathf.Min(size,16);
            return text;
        }
        public static ScrollRect Scroll(string name,Transform parent,float x,float y,float w,float h,bool horizontal,out UiList list)
        {
            var viewport=CrownUiEditor.Rect(name,parent,x,y,w,h);viewport.gameObject.AddComponent<RectMask2D>();
            var target=viewport.gameObject.AddComponent<Image>();target.color=Color.clear;target.raycastTarget=true;
            var content=CrownUiEditor.Rect("Content",viewport,0,0,w,h);
            content.anchorMin=content.anchorMax=content.pivot=horizontal?new Vector2(0,.5f):new Vector2(.5f,1);
            content.anchoredPosition=Vector2.zero;
            list=content.gameObject.AddComponent<UiList>();list.ArragementType=UiList.EArrangement.Manual;
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.content=content;scroll.viewport=viewport;
            scroll.horizontal=horizontal;scroll.vertical=!horizontal;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=48;
            var track=CrownUiEditor.Image("ScrollTrack",viewport,horizontal?0:w*.5f-5,horizontal?-h*.5f+4:0,horizontal?w-16:7,horizontal?6:h-20,new Color(.6f,.5f,.3f,.15f));
            track.raycastTarget=true;
            var handle=CrownUiEditor.Image("Handle",track.transform,0,0,horizontal?48:7,horizontal?6:48,new Color(.66f,.54f,.31f,.8f));handle.raycastTarget=true;
            var bar=track.gameObject.AddComponent<Scrollbar>();bar.handleRect=handle.rectTransform;bar.targetGraphic=handle;bar.direction=horizontal?Scrollbar.Direction.LeftToRight:Scrollbar.Direction.BottomToTop;
            if(horizontal){scroll.horizontalScrollbar=bar;scroll.horizontalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;}
            else{scroll.verticalScrollbar=bar;scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;}
            return scroll;
        }
    }
}
