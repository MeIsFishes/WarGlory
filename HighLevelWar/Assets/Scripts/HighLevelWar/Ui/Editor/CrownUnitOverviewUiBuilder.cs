using BbxCommon.Ui;
using TMPro;
using UnityEditor;
using UnityEngine;
namespace HighLevelWar
{
    public static class CrownUnitOverviewUiBuilder
    {
        public static void Build()
        {
            CrownUiEditor.EnsureFolders();var root=CrownUiEditor.Rect("CrownUnitOverview",null,0,0,1920,1080);
            var view=root.gameObject.AddComponent<CrownUnitOverviewView>();view.DefaultShow=false;
            view.SlideClip=CrownUiEditor.DropClip(root,"OverviewClip",1000,872);
            var panel=CrownUiEditor.Image("Panel",view.SlideClip,-440,-24,1000,872,Color.white,true);panel.raycastTarget=true;view.Panel=panel.rectTransform;
            panel.pixelsPerUnitMultiplier=12;
            var paper=CrownUiEditor.Image("Paper",panel.transform,0,0,988,860,Color.white,true);
            paper.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");
            paper.pixelsPerUnitMultiplier=12;
            view.Paper=paper.rectTransform;
            view.Paper.anchorMin=Vector2.zero;view.Paper.anchorMax=Vector2.one;
            view.Paper.offsetMin=Vector2.one*6;view.Paper.offsetMax=-Vector2.one*6;
            view.Title=CrownUiEditor.Text("Title",panel.transform,"CROWN_BONUS_UI_Overview",0,389,940,66,37);
            view.Title.color=CrownUiColors.Ink;view.Title.fontStyle=FontStyles.Bold;
            view.Scroll=CrownUnitBonusUiParts.Scroll("Roster",panel.transform,0,-38,948,764,out view.Groups);
            var bar=CrownUiEditor.Image("GlobalBonuses",view.Scroll.content,0,0,916,72,new Color(.48f,.36f,.18f,.09f));
            view.BonusBar=bar.rectTransform;
            view.BonusBar.anchorMin=view.BonusBar.anchorMax=view.BonusBar.pivot=new Vector2(.5f,1);
            view.BonusBar.anchoredPosition=Vector2.zero;
            var label=CrownUnitBonusUiParts.Text("Label",view.BonusBar,"CROWN_ROSTER_GLOBAL_BONUSES",-345,-36,182,50,26,true);
            label.rectTransform.anchorMin=label.rectTransform.anchorMax=new Vector2(.5f,1);
            label.fontStyle=FontStyles.Bold;
            var icons=CrownUiEditor.Rect("Icons",view.BonusBar,90,0,704,64);
            icons.anchorMin=icons.anchorMax=icons.pivot=new Vector2(.5f,1);
            icons.anchoredPosition=new Vector2(90,-4);
            view.BonusIcons=icons.gameObject.AddComponent<UiList>();
            view.BonusIcons.ArragementType=UiList.EArrangement.ConstantSlot;
            view.BonusIcons.ConstantSlotDirection=UiList.EDirection.Horizontal;
            view.BonusIcons.ConstantSlotSize=new Vector2(64,64);
            ConfigurePanelAnchors(view);
            CrownUiEditor.Save(view,"CrownUnitOverview");
        }

        public static void ConfigurePanelAnchors(CrownUnitOverviewView view)
        {
            var title=view.Title.rectTransform;
            title.anchorMin=title.anchorMax=new Vector2(.5f,1);
            title.anchoredPosition=new Vector2(0,-47);
            var viewport=view.Scroll.viewport;
            viewport.anchorMin=new Vector2(.5f,0);
            viewport.anchorMax=new Vector2(.5f,1);
            viewport.sizeDelta=new Vector2(948,-108);
            viewport.anchoredPosition=new Vector2(0,-38);
        }
    }
}
