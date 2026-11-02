using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static class CrownUnitBonusRowUiBuilder
    {
        public static void Build()
        {
            CrownUiEditor.EnsureFolders();var root=CrownUiEditor.Rect("CrownUnitBonusRow",null,0,0,660,104);
            var view=root.gameObject.AddComponent<CrownUnitBonusRowView>();
            view.Background=CrownUiEditor.Image("Row",root,0,0,660,104,Color.white,true);view.Background.raycastTarget=true;
            view.Background.pixelsPerUnitMultiplier=12;
            var divider=CrownUiEditor.Image("Divider",root,0,0,0,1,new Color(.52f,.43f,.28f,.24f)).rectTransform;
            divider.anchorMin=new Vector2(0,0);divider.anchorMax=new Vector2(1,0);divider.anchoredPosition=new Vector2(0,1);
            view.Select=view.Background.gameObject.AddComponent<Button>();view.Select.targetGraphic=view.Background;
            var colors=view.Select.colors;colors.disabledColor=Color.white;view.Select.colors=colors;
            var hover=view.Background.gameObject.AddComponent<UiEventListener>();hover.ForwardScrollDrag=true;
            view.Selection=view.Background.gameObject.AddComponent<Outline>();view.Selection.effectColor=new Color(1,.75f,.25f);view.Selection.effectDistance=new Vector2(2,-2);view.Selection.enabled=false;
            view.Portrait=CrownUiEditor.Image("Portrait",root,-286,0,78,78,Color.white);view.Portrait.preserveAspect=true;
            view.Name=CrownUnitBonusUiParts.Text("Name",root,"",-155,17,180,42,28,true);
            view.Reason=CrownUnitBonusUiParts.Text("Reason",root,"",-155,-21,180,32,16,true);
            view.Reason.fontSizeMin=12;
            view.SlotScroll=CrownUnitBonusUiParts.Scroll("Slots",root,98,0,264,104,true,out view.Slots);
            view.Count=CrownUnitBonusUiParts.Text("Count",root,"",286,0,82,50,25,true,true);
            CrownUiEditor.Save(view,"CrownUnitBonusRow",true);
        }
    }
}
