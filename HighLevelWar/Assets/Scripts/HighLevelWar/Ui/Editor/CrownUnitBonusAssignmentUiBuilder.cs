using BbxCommon.Ui;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static class CrownUnitBonusAssignmentUiBuilder
    {
        public static void Build()
        {
            var view=CrownUiEditor.Sheet<CrownUnitBonusAssignmentView>("CrownUnitBonusAssignment","",out var panel,1460,900);view.Panel=panel;
            view.Title=panel.Find("Title").GetComponent<TextMeshProUGUI>();
            view.Title.rectTransform.anchoredPosition=new Vector2(0,390);view.Title.rectTransform.sizeDelta=new Vector2(1300,54);
            view.Title.alignment=TextAlignmentOptions.Center;view.Title.fontSize=38;view.Title.fontStyle=FontStyles.Bold;
            view.Title.enableAutoSizing=true;view.Title.fontSizeMin=26;view.Title.fontSizeMax=38;
            view.Progress=CrownUnitBonusUiParts.Text("Progress",panel,"",0,340,1250,32,22,false,true);
            var source=CrownUiEditor.Image("SourceBar",panel,0,262,1320,144,Color.white,true);
            view.Icon=CrownUiEditor.Image("SourceIcon",source.transform,-590,0,68,68,Color.white);view.Icon.preserveAspect=true;
            view.Effect=CrownUnitBonusUiParts.Text("Effect",source.transform,"",-144,22,760,40,30);
            view.Source=CrownUnitBonusUiParts.Text("Source",source.transform,"",-144,-24,760,36,22);
            CrownUnitBonusUiParts.Text("SingleSource",source.transform,"CROWN_BONUS_UI_SingleSource",480,0,290,70,22,false,true);
            CrownUnitBonusUiParts.Text("Instruction",panel,"CROWN_BONUS_UI_PlanInstruction",0,180,1300,38,23,false,true);
            var roster=CrownUiEditor.Image("RosterFrame",panel,-465,-96,448,500,Color.white,true);
            view.RosterScroll=CrownUnitBonusUiParts.Scroll("Roster",roster.transform,0,0,400,448,false,out view.Rows);
            view.RosterScroll.content.anchoredPosition=Vector2.zero;
            view.TierLabels=new TextMeshProUGUI[3];
            for(int i=0;i<3;i++)
            {
                var label=CrownUnitBonusUiParts.Text("Tier"+i,view.Rows.transform,"",-8,0,376,40,24);
                label.rectTransform.anchorMin=label.rectTransform.anchorMax=new Vector2(.5f,1);
                label.color=new Color(1,.78f,.35f);view.TierLabels[i]=label;
            }
            var paper=CrownUiEditor.Image("DetailPaper",panel,230,-96,880,528,Color.white,true);
            paper.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");paper.pixelsPerUnitMultiplier=4;
            view.UnitName=CrownUnitBonusUiParts.Text("UnitName",paper.transform,"",0,184,776,48,32,true,true);view.UnitName.fontStyle=FontStyles.Bold;
            var portraitFrame=CrownUiEditor.Image("PortraitFrame",paper.transform,-280,-16,256,344,Color.white,true);
            view.Portrait=CrownUiEditor.Image("Portrait",portraitFrame.transform,0,0,224,306,Color.white);view.Portrait.preserveAspect=true;
            CrownUiEditor.Image("DetailDivider",paper.transform,130,144,536,1,new Color(.47f,.35f,.19f,.45f));
            CrownUnitBonusUiParts.Text("BeforeLabel",paper.transform,"CROWN_BONUS_UI_Before",0,116,220,28,22,true,true);
            CrownUnitBonusUiParts.Text("AfterLabel",paper.transform,"CROWN_BONUS_UI_After",264,116,220,28,22,true,true);
            view.BeforeCount=CrownUnitBonusUiParts.Text("BeforeCount",paper.transform,"",0,80,220,32,26,true,true);
            view.AfterCount=CrownUnitBonusUiParts.Text("AfterCount",paper.transform,"",264,80,220,32,26,true,true);
            view.BeforeScroll=CrownUnitBonusUiParts.Scroll("BeforeSlots",paper.transform,0,-2,220,124,true,out view.Before);
            view.AfterScroll=CrownUnitBonusUiParts.Scroll("AfterSlots",paper.transform,264,-2,220,124,true,out view.After);
            foreach(var scroll in new[]{view.BeforeScroll,view.AfterScroll})
                ((RectTransform)scroll.horizontalScrollbar.transform).anchoredPosition=new Vector2(0,-50);
            CrownUnitBonusUiParts.Text("Arrow",paper.transform,"→",132,24,40,52,32,true,true);
            view.Preview=CrownUnitBonusUiParts.Text("Preview",paper.transform,"",132,-102,528,48,26,true,true);view.Preview.fontStyle=FontStyles.Bold;
            CrownUnitBonusUiParts.Text("Persistent",paper.transform,"CROWN_BONUS_UI_Persistent",132,-146,528,38,20,true,true);
            view.SourcePreviewIcon=CrownUiEditor.Image("SourcePreviewIcon",paper.transform,-104,-192,44,44,Color.white);view.SourcePreviewIcon.preserveAspect=true;
            view.SourcePreviewTitle=CrownUnitBonusUiParts.Text("SourcePreviewTitle",paper.transform,"",152,-192,444,42,21,true);
            view.Reason=CrownUnitBonusUiParts.Text("Reason",panel,"",-270,-386,720,60,22);
            view.Cancel=CrownUiEditor.Button("Cancel",panel,"CROWN_TEXT_0874",324,-386,224);
            view.Confirm=CrownUiEditor.Button("Confirm",panel,"CROWN_BONUS_UI_BuildConfirm",568,-386,224);
            view.ConfirmLabel=view.Confirm.GetComponentInChildren<TextMeshProUGUI>();
            CrownUiEditor.ConfirmationActions(view.Confirm,view.Cancel);
            CrownUiEditor.Save(view,"CrownUnitBonusAssignment");
        }
    }
}
