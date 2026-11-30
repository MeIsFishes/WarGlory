using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    // Editor-only layout primitives; each prefab still has one independent Build entry.
    public static class CrownUnitBonusUiParts
    {
        public static TextMeshProUGUI Text(string name,Transform parent,string value,float x,float y,float w,float h,int size,bool ink=false,bool centered=false)
        {
            var text=CrownUiEditor.Text(name,parent,value,x,y,w,h,size);
            text.color=ink?CrownUiColors.Ink:CrownUiColors.Text;
            if(centered)text.alignment=TextAlignmentOptions.Center;
            text.enableAutoSizing=true;text.fontSizeMax=size;text.fontSizeMin=Mathf.Min(size,16);
            return text;
        }
        public static ScrollRect Scroll(string name,Transform parent,float x,float y,float w,float h,out UiList list)
        {
            var viewport=CrownUiEditor.Rect(name,parent,x,y,w,h);viewport.gameObject.AddComponent<RectMask2D>();
            var target=viewport.gameObject.AddComponent<Image>();target.color=Color.clear;target.raycastTarget=true;
            var content=CrownUiEditor.Rect("Content",viewport,0,0,w,h);
            content.anchorMin=content.anchorMax=content.pivot=new Vector2(.5f,1);
            content.anchoredPosition=Vector2.zero;
            list=content.gameObject.AddComponent<UiList>();list.ArragementType=UiList.EArrangement.Manual;
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.content=content;scroll.viewport=viewport;
            scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=48;
            var track=CrownUiEditor.Image("ScrollTrack",viewport,w*.5f-5,0,7,h-20,new Color(.6f,.5f,.3f,.15f));
            track.raycastTarget=true;
            var handle=CrownUiEditor.Image("Handle",track.transform,0,0,7,48,new Color(.66f,.54f,.31f,.8f));handle.raycastTarget=true;
            var bar=track.gameObject.AddComponent<Scrollbar>();bar.handleRect=handle.rectTransform;bar.targetGraphic=handle;bar.direction=Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar=bar;scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
            return scroll;
        }
    }
}
