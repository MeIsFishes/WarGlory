using BbxCommon.Ui;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    public static partial class CrownBoardUiBuilder
    {
        private static void AddHeroProgression(CrownBoardView v,RectTransform root)
        {
            var panel=CrownUiEditor.Image("HeroUpgradePanel",root,0,0,936,188,Color.white,true);
            panel.raycastTarget=true;panel.pixelsPerUnitMultiplier=12;
            v.HeroUpgradePanel=panel.rectTransform;
            v.HeroUpgradePanel.anchorMin=v.HeroUpgradePanel.anchorMax=Vector2.zero;
            var sidebar=CrownUiEditor.Image("HeroUpgradeSidebar",panel.transform,0,0,36,160,Color.white);
            sidebar.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_SideTab.png");
            if(sidebar.sprite==null)throw new System.InvalidOperationException("Missing upgrade sidebar sprite.");
            sidebar.raycastTarget=true;v.HeroUpgradeSidebar=sidebar.rectTransform;
            v.HeroUpgradeSidebar.anchorMin=v.HeroUpgradeSidebar.anchorMax=new Vector2(0,.5f);
            v.HeroUpgradeSidebar.pivot=new Vector2(1,.5f);
            var title=CrownUiEditor.Text("Title",sidebar.transform,"CROWN_HERO_UPGRADE_TITLE",-1,0,28,130,20);
            title.alignment=TextAlignmentOptions.Center;title.enableWordWrapping=false;title.lineSpacing=-10;
            v.HeroUpgradePoints=CrownUiEditor.Text("Points",panel.transform,"",0,70,880,26,19);
            v.HeroUpgradePoints.color=new Color(.95f,.82f,.48f);
            v.HeroUpgradePoints.alignment=TextAlignmentOptions.MidlineRight;
            var viewport=CrownUiEditor.Rect("Viewport",panel.transform,0,0,880,124);
            viewport.gameObject.AddComponent<RectMask2D>();
            var input=viewport.gameObject.AddComponent<Image>();input.color=Color.clear;input.raycastTarget=true;
            var content=CrownUiEditor.Rect("HeroUpgrades",viewport,0,0,8*CrownHeroUpgradeChoiceView.Width+7*CrownHeroUpgradeChoiceView.Spacing,124);
            content.anchorMin=content.anchorMax=new Vector2(0,.5f);content.pivot=new Vector2(0,.5f);
            v.HeroUpgrades=content.gameObject.AddComponent<UiList>();v.HeroUpgrades.ArragementType=UiList.EArrangement.Manual;
            v.HeroUpgradeScroll=panel.gameObject.AddComponent<ScrollRect>();
            v.HeroUpgradeScroll.viewport=viewport;v.HeroUpgradeScroll.content=content;
            v.HeroUpgradeScroll.horizontal=true;v.HeroUpgradeScroll.vertical=false;
            v.HeroUpgradeScroll.movementType=ScrollRect.MovementType.Clamped;
            v.HeroUpgradeScroll.scrollSensitivity=-10;
            var scrollTrack=CrownUiEditor.Image("UpgradeScrollbar",panel.transform,0,-76,880,22,Color.white);scrollTrack.raycastTarget=true;
            scrollTrack.rectTransform.anchorMin=new Vector2(0,.5f);scrollTrack.rectTransform.anchorMax=new Vector2(1,.5f);
            scrollTrack.rectTransform.sizeDelta=new Vector2(-40,22);
            var sliding=CrownUiEditor.Rect("SlidingArea",scrollTrack.transform,0,0,840,18);
            var handle=CrownUiEditor.Image("Handle",sliding,0,0,0,0,Color.white);handle.raycastTarget=true;
            handle.rectTransform.anchorMin=Vector2.zero;handle.rectTransform.anchorMax=Vector2.one;
            handle.rectTransform.offsetMin=handle.rectTransform.offsetMax=Vector2.zero;
            var scrollbar=scrollTrack.gameObject.AddComponent<Scrollbar>();scrollbar.handleRect=handle.rectTransform;
            scrollbar.targetGraphic=handle;scrollbar.direction=Scrollbar.Direction.LeftToRight;
            v.HeroUpgradeScroll.horizontalScrollbar=scrollbar;
            v.HeroUpgradeScroll.horizontalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
            AddHeroExperience(v);
            v.HeroFeedback=CrownUiEditor.Text("HeroFeedback",root,"",350,444,640,52,22);
            v.HeroFeedback.rectTransform.anchorMin=v.HeroFeedback.rectTransform.anchorMax=Vector2.zero;
            v.HeroFeedback.alignment=TextAlignmentOptions.MidlineLeft;v.HeroFeedback.color=new Color(.95f,.82f,.48f);
            v.HeroFeedback.font=CrownUiEditor.SerifFont();v.HeroFeedback.fontSharedMaterial=CrownUiEditor.FeedbackTextMaterial();
            v.HeroFeedback.UpdateMeshPadding();v.HeroFeedback.raycastTarget=false;
            v.HeroFeedback.gameObject.SetActive(false);
            v.HeroUpgradePanel.gameObject.SetActive(false);
        }
    }
}
