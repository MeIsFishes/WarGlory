using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static class CrownLogUiBuilder
    {
        public static void Build()
        {
            var v=CrownUiEditor.Sheet<CrownLogView>("CrownLog","CROWN_TEXT_0866",out var panel,1280,840);
            v.Page=CrownUiEditor.Text("Page",panel,"",0,292,1160,48,22);
            var paper=CrownUiEditor.Image("Paper",panel,0,-25,1200,570,Color.white,true);
            paper.sprite=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");paper.pixelsPerUnitMultiplier=12;
            var viewport=CrownUiEditor.Rect("Viewport",panel,0,-25,1140,522);viewport.gameObject.AddComponent<RectMask2D>();
            var target=viewport.gameObject.AddComponent<Image>();target.color=Color.clear;target.raycastTarget=true;
            var content=CrownUiEditor.Rect("Content",viewport,0,0,1140,522);
            content.anchorMin=content.anchorMax=content.pivot=new Vector2(.5f,1);content.anchoredPosition=Vector2.zero;
            v.Entries=CrownUiEditor.Text("Entries",content,"",0,0,1100,522,22);v.Entries.color=CrownUiEditor.Ink;
            v.Entries.alignment=TMPro.TextAlignmentOptions.TopLeft;v.Entries.richText=false;
            var rect=v.Entries.rectTransform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,1);rect.anchoredPosition=Vector2.zero;
            v.Scroll=viewport.gameObject.AddComponent<ScrollRect>();v.Scroll.viewport=viewport;v.Scroll.content=content;v.Scroll.horizontal=false;v.Scroll.movementType=ScrollRect.MovementType.Clamped;
            var track=CrownUiEditor.Image("Scrollbar",viewport,566,0,8,506,new Color(.32f,.24f,.14f,.18f));track.raycastTarget=true;
            var handle=CrownUiEditor.Image("Handle",track.transform,0,0,8,32,new Color(.47f,.35f,.19f,.7f));handle.raycastTarget=true;
            var bar=track.gameObject.AddComponent<Scrollbar>();bar.handleRect=handle.rectTransform;bar.targetGraphic=handle;bar.direction=Scrollbar.Direction.BottomToTop;
            v.Scroll.verticalScrollbar=bar;v.Scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
            v.Newer=CrownUiEditor.Button("Newer",panel,"CROWN_TEXT_0890",-420,-366,250);
            v.Older=CrownUiEditor.Button("Older",panel,"CROWN_TEXT_0891",420,-366,250);
            v.Back=CrownUiEditor.Button("Back",panel,"CROWN_TEXT_0892",0,-366,320);
            CrownUiEditor.ConfirmationActions(v.Back,v.Newer);
            ((RectTransform)v.Older.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,64);
            var olderLabel=v.Older.GetComponentInChildren<TMPro.TextMeshProUGUI>();olderLabel.fontSize=28;olderLabel.fontStyle=TMPro.FontStyles.Bold;
            olderLabel.rectTransform.sizeDelta=new Vector2(218,56);
            CrownUiEditor.Save(v,"CrownLog");
        }
    }
}
