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
            AddHeroSection(view.HeroMenu,"Recruited","CROWN_HERO_RECRUITED",-52,-164,168,"CROWN_HERO_NONE_RECRUITED",out view.HeroRoster,out view.HeroRosterScroll,out view.HeroEmpty);
            view.HeroDivider=CrownUiEditor.Image("Divider",view.HeroMenu,0,-260,392,1,new Color(.82f,.64f,.3f)).rectTransform;PinHeroTop(view.HeroDivider);
            AddHeroSection(view.HeroMenu,"Recruit",null,0,-320,CrownHeroRosterCardView.PortraitSize,null,out view.HeroRecruitRoster,out view.HeroRecruitScroll,out _);
            view.HeroMenu.gameObject.SetActive(false);
            view.VillageHeroRecruit=CrownUiEditor.Button("HeroRecruit",view.VillageActions,"CROWN_HERO_RECRUIT",0,-198,340);
            var button=(RectTransform)view.VillageHeroRecruit.transform;button.anchorMin=button.anchorMax=new Vector2(.5f,1);button.sizeDelta=new Vector2(340,64);CrownEditorSkin.StyleMenuRow(view.VillageHeroRecruit);
            var label=view.VillageHeroRecruit.GetComponentInChildren<TMPro.TextMeshProUGUI>();label.color=CrownUiEditor.Ink;label.fontSize=20;label.alignment=TMPro.TextAlignmentOptions.MidlineLeft;
            label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;label.rectTransform.offsetMin=new Vector2(18,6);label.rectTransform.offsetMax=new Vector2(-12,-6);
            view.VillageHeroRecruit.gameObject.SetActive(false);
        }
        private static void AddHeroSection(RectTransform menu,string name,string title,float titleY,float centerY,float height,string emptyKey,out UiList list,out ScrollRect scroll,out TMPro.TextMeshProUGUI empty)
        {
            if(!string.IsNullOrEmpty(title))PinHeroTop(CrownUiEditor.Text(name+"Title",menu,title,0,titleY,392,36,25).rectTransform);
            var viewport=CrownUiEditor.Rect(name+"Viewport",menu,0,centerY,392,height);viewport.gameObject.AddComponent<RectMask2D>();
            PinHeroTop(viewport);
            var target=viewport.gameObject.AddComponent<Image>();target.color=Color.clear;target.raycastTarget=true;
            var content=CrownUiEditor.Rect(name+"Roster",viewport,0,0,392,height);content.anchorMin=content.anchorMax=content.pivot=new Vector2(.5f,1);content.anchoredPosition=Vector2.zero;
            list=content.gameObject.AddComponent<UiList>();list.ArragementType=UiList.EArrangement.Manual;
            scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.content=content;scroll.viewport=viewport;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=48;
            empty=string.IsNullOrEmpty(emptyKey)?null:CrownUiEditor.Text(name+"Empty",menu,emptyKey,0,centerY,368,96,20);
            if(empty!=null){empty.alignment=TMPro.TextAlignmentOptions.Center;PinHeroTop(empty.rectTransform);}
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
