using UnityEngine;
namespace HighLevelWar
{
    public static class CrownUnitBonusTooltipUiBuilder
    {
        public static void Build()
        {
            CrownUiEditor.EnsureFolders();var root=CrownUiEditor.Rect("CrownUnitBonusTooltip",null,0,0,1920,1080);
            var view=root.gameObject.AddComponent<CrownUnitBonusTooltipView>();view.DefaultShow=false;
            var panel=CrownUiEditor.Image("Panel",root,0,0,520,320,Color.white,true);view.Panel=panel.rectTransform;
            CrownUnitBonusUiParts.Frame(panel);
            panel.raycastTarget=false;
            // All tooltip graphics ignore raycasts; focus stays on the source slot.
            view.Icon=CrownUiEditor.Image("Icon",panel.transform,-150,80,112,112,Color.white);view.Icon.preserveAspect=true;
            view.Title=CrownUnitBonusUiParts.Text("Title",panel.transform,"",72,109,280,58,29);view.Title.fontStyle=TMPro.FontStyles.Bold;
            view.Effect=CrownUnitBonusUiParts.Text("Effect",panel.transform,"",72,42,280,66,25);
            view.Source=CrownUnitBonusUiParts.Text("Source",panel.transform,"",0,-26,420,52,23);
            var divider=CrownUiEditor.Image("SourceDivider",view.Source.transform,0,12,420,2,new Color(1,.78f,.35f,.7f)).rectTransform;
            divider.anchorMin=divider.anchorMax=new Vector2(.5f,1);
            view.Target=CrownUnitBonusUiParts.Text("Target",panel.transform,"",0,-82,420,40,22);
            view.Note=CrownUnitBonusUiParts.Text("Note",panel.transform,"",0,-124,420,56,18);
            CrownUiEditor.Save(view,"CrownUnitBonusTooltip");
        }
    }
}
