using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static class CrownHeroRosterCardUiBuilder
    {
        public static void Build()
        {
            CrownUiEditor.EnsureFolders();var root=CrownUiEditor.Rect("CrownHeroRosterCard",null,0,0,392,88);
            var view=root.gameObject.AddComponent<CrownHeroRosterCardView>();
            view.Select=CrownUiEditor.Button("Select",root,"",0,0,392);((RectTransform)view.Select.transform).sizeDelta=new Vector2(392,88);
            var surface=view.Select.GetComponent<Image>();surface.sprite=null;surface.color=new Color(.64f,.47f,.16f,.1f);
            var border=CrownUiEditor.Rect("Border",view.Select.transform,0,0,392,88);border.anchorMin=Vector2.zero;border.anchorMax=Vector2.one;border.offsetMin=border.offsetMax=Vector2.zero;view.Border=border.gameObject;
            for(int side=0;side<4;side++)
            {
                var edge=CrownUiEditor.Image("Edge"+side,border,0,0,1,1,new Color(.61f,.48f,.26f,.7f)).rectTransform;
                if(side<2){edge.anchorMin=new Vector2(0,side);edge.anchorMax=new Vector2(1,side);edge.sizeDelta=new Vector2(0,1);}
                else{edge.anchorMin=new Vector2(side-2,0);edge.anchorMax=new Vector2(side-2,1);edge.sizeDelta=new Vector2(1,0);}
            }
            view.Portrait=CrownUiEditor.Image("Portrait",root,-148,0,76,76,Color.white);view.Portrait.preserveAspect=true;
            var overlay=CrownUiEditor.Rect("DeathOverlay",view.Portrait.transform,0,0,68,68);
            overlay.anchorMin=Vector2.zero;overlay.anchorMax=Vector2.one;overlay.offsetMin=overlay.offsetMax=Vector2.zero;
            view.DeathOverlay=overlay.gameObject.AddComponent<RawImage>();view.DeathOverlay.raycastTarget=false;
            view.DeathOverlay.texture=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_UI_HeroDeathOverlay.png");
            overlay.gameObject.SetActive(false);
            var check=CrownUiEditor.Image("RecruitedCheck",root,-123,-24,26,26,new Color(.08f,.23f,.17f));view.RecruitedCheck=check.gameObject;
            var shortStroke=CrownUiEditor.Image("ShortStroke",check.transform,-5,-1,5,12,new Color(.65f,1,.69f));shortStroke.rectTransform.localRotation=Quaternion.Euler(0,0,40);
            var longStroke=CrownUiEditor.Image("LongStroke",check.transform,3,2,5,20,new Color(.65f,1,.69f));longStroke.rectTransform.localRotation=Quaternion.Euler(0,0,-40);
            view.Name=CrownUiEditor.Text("Name",root,"",-7,0,170,32,26);
            view.Title=CrownUiEditor.Text("Title",root,"",134,18,100,32,22);
            view.Status=CrownUiEditor.Text("Status",root,"",139,-16,110,28,17);
            foreach(var text in new[]{view.Name,view.Title,view.Status}){text.enableAutoSizing=true;text.fontSizeMin=12;text.fontSizeMax=text.fontSize;text.enableWordWrapping=false;text.overflowMode=TMPro.TextOverflowModes.Ellipsis;text.raycastTarget=false;}
            view.RecruitmentPrompt=CrownUiEditor.Rect("RecruitmentPrompt",root,0,0,392,80).gameObject;
            view.RecruitmentCondition=CrownUiEditor.Text("Condition",view.RecruitmentPrompt.transform,"",0,14,372,26,19);
            view.RecruitmentCondition.alignment=TMPro.TextAlignmentOptions.Center;
            view.RecruitmentCost=CrownUiEditor.Rect("Cost",view.RecruitmentPrompt.transform,0,0,372,26);
            var layout=view.RecruitmentCost.gameObject.AddComponent<HorizontalLayoutGroup>();layout.childAlignment=TextAnchor.MiddleCenter;layout.spacing=4;
            layout.childControlWidth=layout.childControlHeight=true;layout.childForceExpandWidth=layout.childForceExpandHeight=false;
            view.RecruitmentCostPrefix=CrownUiEditor.Text("Prefix",view.RecruitmentCost,"",0,0,100,26,19);
            view.RecruitmentCostPrefix.alignment=TMPro.TextAlignmentOptions.Center;
            view.RecruitmentCostPrefix.enableWordWrapping=false;
            view.RecruitmentCostSuffix=CrownUiEditor.Text("Suffix",view.RecruitmentCost,"CROWN_HERO_SLOT_RECRUIT",0,0,180,26,19);
            view.RecruitmentCostSuffix.alignment=TMPro.TextAlignmentOptions.Center;view.RecruitmentCostSuffix.enableWordWrapping=false;
            var gold=CrownUiEditor.Rect("Gold",view.RecruitmentCost,0,0,24,24).gameObject.AddComponent<RawImage>();
            gold.texture=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_ResourceIcons.png");gold.uvRect=new Rect(1f/3,0,1f/3,1);gold.raycastTarget=false;
            var goldSize=gold.gameObject.AddComponent<LayoutElement>();goldSize.preferredWidth=goldSize.preferredHeight=24;goldSize.flexibleWidth=goldSize.flexibleHeight=0;
            gold.transform.SetSiblingIndex(1);
            view.RevivalCost=CrownUiEditor.Rect("RevivalCost",root,139,-16,110,32);
            var priceLayout=view.RevivalCost.gameObject.AddComponent<HorizontalLayoutGroup>();
            priceLayout.childAlignment=TextAnchor.MiddleLeft;priceLayout.spacing=3;
            priceLayout.childControlWidth=priceLayout.childControlHeight=true;priceLayout.childForceExpandWidth=priceLayout.childForceExpandHeight=false;
            view.RevivalPrice=CrownUiEditor.Text("Price",view.RevivalCost,"",0,0,80,26,17);
            view.RevivalPrice.color=new Color32(80,55,22,255);view.RevivalPrice.enableAutoSizing=false;view.RevivalPrice.enableWordWrapping=false;
            var revivalGold=Object.Instantiate(gold,view.RevivalCost,false);revivalGold.name="Gold";
            var coinSize=revivalGold.GetComponent<LayoutElement>();coinSize.preferredWidth=coinSize.preferredHeight=21;
            view.RevivalCost.gameObject.SetActive(false);
            view.SlotLock=CrownUiEditor.Rect("SlotLock",root,0,0,30,36).gameObject.AddComponent<RawImage>();
            view.SlotLock.texture=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_Icon_Lock.png");view.SlotLock.raycastTarget=false;
            foreach(var text in new[]{view.Name,view.Title,view.Status,view.RecruitmentCondition,view.RecruitmentCostPrefix,view.RecruitmentCostSuffix})text.color=CrownUiColors.Ink;
            view.RecruitmentPrompt.SetActive(false);view.SlotLock.gameObject.SetActive(false);
            view.Hover=root.gameObject.AddComponent<UiEventListener>();view.Focus=view.Select.gameObject.AddComponent<UiPreviewFocus>();
            CrownUiEditor.Save(view,"CrownHeroRosterCard",true);
        }
    }
}
