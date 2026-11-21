using BbxCommon.Ui;
using TMPro;
using UnityEditor;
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
            view.Divider=divider;
            view.Select=view.Background.gameObject.AddComponent<Button>();view.Select.targetGraphic=view.Background;
            var colors=view.Select.colors;colors.disabledColor=Color.white;view.Select.colors=colors;
            var hover=view.Background.gameObject.AddComponent<UiEventListener>();hover.ForwardScrollDrag=true;
            view.Selection=view.Background.gameObject.AddComponent<Outline>();view.Selection.effectColor=new Color(1,.75f,.25f);view.Selection.effectDistance=new Vector2(2,-2);view.Selection.enabled=false;
            view.Portrait=CrownUiEditor.Image("Portrait",root,-286,0,78,78,Color.white);view.Portrait.preserveAspect=true;
            view.Name=CrownUnitBonusUiParts.Text("Name",root,"",-155,17,180,42,28,true);
            view.Reason=CrownUnitBonusUiParts.Text("Reason",root,"",-155,-21,180,32,16,true);
            view.Reason.fontSizeMin=12;
            view.SlotScroll=CrownUnitBonusUiParts.Scroll("Slots",root,88,0,252,104,true,out view.Slots);
            view.Recruit=CrownUiEditor.Button("Recruit",root,"CROWN_BONUS_UI_Recruit",272,0,112);
            view.Recruit.navigation=new Navigation { mode=Navigation.Mode.None };
            view.Recruit.interactable=false;
            AddPrices(view,root);
            CrownUiEditor.Save(view,"CrownUnitBonusRow",true);
        }

        private static void AddPrices(CrownUnitBonusRowView view,RectTransform root)
        {
            const string art="Assets/Resources/Crown/Art/UI/";
            var atlas=AssetDatabase.LoadAssetAtPath<Texture2D>(art+"Crown_ResourceIcons.png");
            var tribute=AssetDatabase.LoadAssetAtPath<Texture2D>(art+"Crown_TributeIcon.png");
            view.PriceRow=CrownUiEditor.Rect("Price",root,-126,-17,238,28);
            var layout=view.PriceRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment=TextAnchor.MiddleLeft;
            layout.childControlWidth=layout.childControlHeight=false;
            layout.childForceExpandWidth=layout.childForceExpandHeight=false;
            view.Prices=new TextMeshProUGUI[3];
            for(int i=0;i<view.Prices.Length;i++)
            {
                var resource=CrownUiEditor.Rect(i==0?"Food":i==1?"Gold":"Tribute",view.PriceRow,0,0,78,28);
                var icon=CrownUiEditor.Rect("Icon",resource,-26,0,26,26).gameObject.AddComponent<RawImage>();
                icon.texture=i==2?tribute:atlas;
                icon.uvRect=i==2?new Rect(0,0,1,1):new Rect(i/3f,0,1/3f,1);
                icon.raycastTarget=false;
                view.Prices[i]=CrownUiEditor.Text("Amount",resource,"",13,0,50,28,22);
                view.Prices[i].color=new Color(.31f,.26f,.19f);
                view.Prices[i].enableWordWrapping=false;
            }
        }
    }
}
