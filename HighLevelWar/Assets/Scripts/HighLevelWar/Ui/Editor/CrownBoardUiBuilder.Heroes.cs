using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static partial class CrownBoardUiBuilder
    {
        private static void AddHeroRecruitment(CrownBoardView view,RectTransform root)
        {
            view.Hero=CrownUiEditor.Button("Hero",view.ResourcePanel,"",0,0,64);((RectTransform)view.Hero.transform).sizeDelta=new Vector2(64,56);
            view.HeroHover=view.Hero.gameObject.AddComponent<UiEventListener>();
            DrawHeroToolbarIcon(view.Hero.transform);
            view.HeroMenu=CrownUiEditor.Image("HeroMenu",root,0,0,464,392,Color.white,true).rectTransform;view.HeroMenu.GetComponent<Image>().raycastTarget=true;
            view.HeroMenu.GetComponent<Image>().pixelsPerUnitMultiplier=12;
            var paper=CrownUiEditor.Image("Paper",view.HeroMenu,0,0,452,380,Color.white,true);
            paper.sprite=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");paper.pixelsPerUnitMultiplier=12;paper.raycastTarget=false;
            paper.rectTransform.anchorMin=Vector2.zero;paper.rectTransform.anchorMax=Vector2.one;paper.rectTransform.offsetMin=Vector2.one*6;paper.rectTransform.offsetMax=-Vector2.one*6;
            AddHeroSection(view.HeroMenu,"Recruited","CROWN_HERO_MENU_TITLE",-52,-164,168,out view.HeroRoster,out view.HeroRosterScroll);
            view.HeroRosterScroll.enabled=false;
            view.HeroDivider=CrownUiEditor.Image("Divider",view.HeroMenu,0,-260,392,1,new Color(.60f,.46f,.24f)).rectTransform;PinHeroTop(view.HeroDivider);
            AddHeroSection(view.HeroMenu,"Recruit",null,0,-320,CrownHeroRosterCardView.PortraitSize,out view.HeroRecruitRoster,out view.HeroRecruitScroll);
            view.HeroMenu.gameObject.SetActive(false);
            view.VillageHeroRecruit=CrownUiEditor.Button("HeroRecruit",view.VillageActions,"CROWN_HERO_RECRUIT",0,-198,340);
            var button=(RectTransform)view.VillageHeroRecruit.transform;button.anchorMin=button.anchorMax=new Vector2(.5f,1);button.sizeDelta=new Vector2(340,64);CrownEditorSkin.StyleMenuRow(view.VillageHeroRecruit);
            var label=view.VillageHeroRecruit.GetComponentInChildren<TMPro.TextMeshProUGUI>();label.color=CrownUiEditor.Ink;label.fontSize=20;label.alignment=TMPro.TextAlignmentOptions.MidlineLeft;
            label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;label.rectTransform.offsetMin=new Vector2(18,6);label.rectTransform.offsetMax=new Vector2(-12,-6);
            view.VillageHeroRecruit.gameObject.SetActive(false);
        }
        private static void AddHeroSection(RectTransform menu,string name,string title,float titleY,float centerY,float height,out UiList list,out ScrollRect scroll)
        {
            if(!string.IsNullOrEmpty(title)){var text=CrownUiEditor.Text(name+"Title",menu,title,0,titleY,392,36,25);text.color=CrownUiColors.Ink;PinHeroTop(text.rectTransform);}
            var viewport=CrownUiEditor.Rect(name+"Viewport",menu,0,centerY,392,height);viewport.gameObject.AddComponent<RectMask2D>();
            PinHeroTop(viewport);
            var target=viewport.gameObject.AddComponent<Image>();target.color=Color.clear;target.raycastTarget=true;
            var content=CrownUiEditor.Rect(name+"Roster",viewport,0,0,392,height);content.anchorMin=content.anchorMax=content.pivot=new Vector2(.5f,1);content.anchoredPosition=Vector2.zero;
            list=content.gameObject.AddComponent<UiList>();list.ArragementType=UiList.EArrangement.Manual;
            scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.content=content;scroll.viewport=viewport;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=48;
        }
        private static void PinHeroTop(RectTransform rect)
        {
            var position=rect.anchoredPosition;rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);rect.anchoredPosition=position;
        }
        private static void DrawHeroToolbarIcon(Transform parent)
        {
            var icon=CrownUiEditor.Image("HeroIcon",parent,0,1,40,44,new Color(.96f,.77f,.4f));
            icon.rectTransform.localScale=Vector3.one*.78f;
            icon.gameObject.AddComponent<UiHelmetIcon>();
        }
    }
}
