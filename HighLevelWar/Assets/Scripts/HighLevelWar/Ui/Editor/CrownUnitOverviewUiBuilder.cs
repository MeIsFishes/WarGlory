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
            var panel=CrownUiEditor.Image("Panel",root,-440,-24,1000,872,Color.white,true);panel.raycastTarget=true;view.Panel=panel.rectTransform;
            panel.pixelsPerUnitMultiplier=12;
            var paper=CrownUiEditor.Image("Paper",panel.transform,0,0,988,860,Color.white,true);
            paper.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");
            paper.pixelsPerUnitMultiplier=12;
            view.Paper=paper.rectTransform;
            view.Paper.anchorMin=Vector2.zero;view.Paper.anchorMax=Vector2.one;
            view.Paper.offsetMin=Vector2.one*6;view.Paper.offsetMax=-Vector2.one*6;
            view.Title=CrownUiEditor.Text("Title",panel.transform,"CROWN_BONUS_UI_Overview",0,389,940,66,37);
            view.Title.color=CrownUiColors.Ink;view.Title.fontStyle=FontStyles.Bold;
            view.Scroll=CrownUnitBonusUiParts.Scroll("Roster",panel.transform,0,-38,948,764,false,out view.Groups);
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
