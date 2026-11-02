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
            CrownUnitBonusUiParts.Frame(panel);
            view.Paper=CrownUnitBonusUiParts.Paper(panel.transform,0,-38,966,764).rectTransform;
            view.Title=CrownUnitBonusUiParts.Text("Title",panel.transform,"",0,389,936,66,37,false,true);view.Title.fontStyle=TMPro.FontStyles.Bold;
            view.Scroll=CrownUnitBonusUiParts.Scroll("Roster",panel.transform,0,-38,948,764,false,out view.Groups);
            CrownUiEditor.Save(view,"CrownUnitOverview");
        }
    }
}
