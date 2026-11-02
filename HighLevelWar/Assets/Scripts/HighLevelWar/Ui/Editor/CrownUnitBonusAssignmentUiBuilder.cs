using UnityEngine;
namespace HighLevelWar
{
    public static class CrownUnitBonusAssignmentUiBuilder
    {
        public static void Build()
        {
            var view=CrownUiEditor.Sheet<CrownUnitBonusAssignmentView>("CrownUnitBonusAssignment","",out var panel,1390,940);view.Panel=panel;
            CrownUnitBonusUiParts.Frame(panel.GetComponent<UnityEngine.UI.Image>());
            view.Title=panel.Find("Title").GetComponent<TMPro.TextMeshProUGUI>();
            view.Title.rectTransform.anchoredPosition=new Vector2(0,402);view.Title.alignment=TMPro.TextAlignmentOptions.Center;view.Title.fontSize=46;view.Title.fontStyle=TMPro.FontStyles.Bold;
            view.Progress=CrownUnitBonusUiParts.Text("Progress",panel,"",0,352,1100,30,20,false,true);
            var source=CrownUiEditor.Image("SourceBar",panel,0,280,940,96,Color.white,true);
            view.Icon=CrownUiEditor.Image("SourceIcon",source.transform,-390,0,76,76,Color.white);view.Icon.preserveAspect=true;
            view.Effect=CrownUnitBonusUiParts.Text("Effect",source.transform,"",-20,22,560,44,32);
            view.Source=CrownUnitBonusUiParts.Text("Source",source.transform,"",-20,-22,560,38,24);
            CrownUnitBonusUiParts.Text("SingleSource",source.transform,"CROWN_BONUS_UI_SingleSource",340,0,220,76,22,false,true);
            CrownUnitBonusUiParts.Text("Instruction",panel,"CROWN_BONUS_UI_Instruction",0,202,1200,48,27,false,true);
            view.RosterScroll=CrownUnitBonusUiParts.Scroll("Roster",panel,-452,-146,424,624,false,out view.Rows);
            view.TierLabels=new TMPro.TextMeshProUGUI[3];
            for(int i=0;i<3;i++)
            {
                var label=CrownUnitBonusUiParts.Text("Tier"+i,view.Rows.transform,"",0,0,400,42,26);
                label.rectTransform.anchorMin=label.rectTransform.anchorMax=new Vector2(.5f,1);label.color=new Color(1,.78f,.35f);view.TierLabels[i]=label;
            }
            var paper=CrownUnitBonusUiParts.Paper(panel,220,-146,894,646);
            view.UnitName=CrownUnitBonusUiParts.Text("UnitName",paper.transform,"",-220,248,400,66,38,true);view.UnitName.fontStyle=TMPro.FontStyles.Bold;
            view.Portrait=CrownUiEditor.Image("Portrait",paper.transform,-302,24,320,440,Color.white);view.Portrait.preserveAspect=true;
            CrownUiEditor.Image("DetailDivider",paper.transform,80,214,630,2,new Color(.65f,.43f,.12f,.45f));
            CrownUnitBonusUiParts.Text("BeforeLabel",paper.transform,"CROWN_BONUS_UI_Before",-30,184,240,38,23,true,true);
            CrownUnitBonusUiParts.Text("AfterLabel",paper.transform,"CROWN_BONUS_UI_After",268,184,240,38,23,true,true);
            view.BeforeCount=CrownUnitBonusUiParts.Text("BeforeCount",paper.transform,"",-30,148,240,40,26,true,true);
            view.AfterCount=CrownUnitBonusUiParts.Text("AfterCount",paper.transform,"",268,148,240,40,26,true,true);
            view.BeforeScroll=CrownUnitBonusUiParts.Scroll("BeforeSlots",paper.transform,-30,78,244,112,true,out view.Before);
            view.AfterScroll=CrownUnitBonusUiParts.Scroll("AfterSlots",paper.transform,268,78,244,112,true,out view.After);
            CrownUnitBonusUiParts.Text("Arrow",paper.transform,"→",118,88,52,70,44,true,true);
            var effects=CrownUiEditor.Image("EffectCard",paper.transform,100,-70,580,112,new Color(.50f,.34f,.12f,.09f));
            var effectBorder=effects.gameObject.AddComponent<UnityEngine.UI.Outline>();effectBorder.effectColor=new Color(.60f,.42f,.16f,.40f);effectBorder.effectDistance=new Vector2(1,-1);
            view.Preview=CrownUnitBonusUiParts.Text("Preview",effects.transform,"",0,22,550,62,28,true,true);view.Preview.fontStyle=TMPro.FontStyles.Bold;
            CrownUnitBonusUiParts.Text("Persistent",effects.transform,"CROWN_BONUS_UI_Persistent",0,-30,550,38,20,true,true);
            var sourceCard=CrownUiEditor.Image("SourceCard",paper.transform,100,-190,600,104,new Color(.50f,.34f,.12f,.06f));
            var sourceBorder=sourceCard.gameObject.AddComponent<UnityEngine.UI.Outline>();sourceBorder.effectColor=new Color(.60f,.42f,.16f,.45f);sourceBorder.effectDistance=new Vector2(1,-1);
            view.SourcePreviewIcon=CrownUiEditor.Image("SourcePreviewIcon",sourceCard.transform,-246,0,82,82,Color.white);view.SourcePreviewIcon.preserveAspect=true;
            view.SourcePreviewTitle=CrownUnitBonusUiParts.Text("SourcePreviewTitle",sourceCard.transform,"",48,24,460,46,25,true);view.SourcePreviewTitle.fontStyle=TMPro.FontStyles.Bold;
            view.Reason=CrownUnitBonusUiParts.Text("Reason",sourceCard.transform,"",48,-26,460,48,21,true);
            view.Confirm=CrownUiEditor.Button("Confirm",paper.transform,"CROWN_BONUS_UI_Confirm",294,-280,242);
            ((RectTransform)view.Confirm.transform).sizeDelta=new Vector2(242,60);
            var buttonHit=(UnityEngine.UI.Image)view.Confirm.targetGraphic;buttonHit.sprite=null;buttonHit.color=Color.clear;
            var buttonArt=CrownUiEditor.Image("ButtonFrame",view.Confirm.transform,0,0,286,104,Color.white,true);
            buttonArt.sprite=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_PrimaryButton.png");
            buttonArt.transform.SetAsFirstSibling();view.Confirm.targetGraphic=buttonArt;
            var confirmLabel=view.Confirm.GetComponentInChildren<TMPro.TextMeshProUGUI>();confirmLabel.fontSize=30;confirmLabel.fontStyle=TMPro.FontStyles.Bold;
            // The fixed footer remains separate from both information cards.
            CrownUiEditor.Save(view,"CrownUnitBonusAssignment",buttonPixelsPerUnit:8);
        }
    }
}
