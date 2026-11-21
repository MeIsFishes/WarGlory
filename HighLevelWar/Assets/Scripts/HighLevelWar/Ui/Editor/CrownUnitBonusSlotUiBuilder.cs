using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static class CrownUnitBonusSlotUiBuilder
    {
        public static void Build()
        {
            CrownUiEditor.EnsureFolders();var root=CrownUiEditor.Rect("CrownUnitBonusSlot",null,0,0,84,104);
            var view=root.gameObject.AddComponent<CrownUnitBonusSlotView>();
            var hit=CrownUiEditor.Image("HitArea",root,0,0,84,104,Color.clear);hit.raycastTarget=true;
            hit.rectTransform.anchorMin=Vector2.zero;hit.rectTransform.anchorMax=Vector2.one;
            hit.rectTransform.offsetMin=hit.rectTransform.offsetMax=Vector2.zero;
            view.Background=CrownUiEditor.Image("Frame",root,0,18,64,64,Color.white,true);view.Background.pixelsPerUnitMultiplier=5.5f;
            view.Focus=root.gameObject.AddComponent<Button>();view.Focus.targetGraphic=view.Background;
            view.Hover=root.gameObject.AddComponent<UiEventListener>();view.Hover.ForwardScrollDrag=true;
            view.Icon=CrownUiEditor.Image("Icon",view.Background.transform,0,0,52,52,Color.white);view.Icon.preserveAspect=true;
            view.Empty=CrownUnitBonusUiParts.Text("Empty",view.Background.transform,"+",0,0,60,60,38,false,true);view.Empty.color=new Color(.69f,.66f,.58f);
            view.Level=CrownUnitBonusUiParts.Text("Level",root,"",0,-26,84,24,16,true,true);
            CrownUiEditor.Save(view,"CrownUnitBonusSlot",true);
        }
    }
}
