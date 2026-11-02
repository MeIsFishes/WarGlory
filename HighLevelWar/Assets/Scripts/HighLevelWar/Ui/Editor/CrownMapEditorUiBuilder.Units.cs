using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static partial class CrownMapEditorUiBuilder
    {
        private static void BuildUnits(CrownMapEditorView v,RectTransform body)
        {
            var panel=RefRect("UnitPanel",body,0,27,210,329);v.UnitPanel=panel.gameObject;panel.SetAsFirstSibling();
            var factionKeys=new[]{"CROWN_EDITOR_UnitFaction0","CROWN_EDITOR_UnitFaction1","CROWN_EDITOR_UnitFaction2"};
            v.UnitFactionButtons=new Button[3];v.UnitFactionFrames=new Image[3];
            for(int i=0;i<3;i++)
            {
                var button=RefButton("UnitFaction"+i,panel,factionKeys[i],9+i*66,3,60,21);v.UnitFactionButtons[i]=button;
                var frame=RefImage("Selected",button.transform,0,0,60,21,Color.clear);Border(frame.rectTransform,Gold,RefX(.7f));frame.gameObject.SetActive(i==0);v.UnitFactionFrames[i]=frame;
            }
            v.UnitSearch=Input("UnitSearch",panel,RefX(105),-RefY(42),RefX(192),RefY(24));
            var searchRect=(RectTransform)v.UnitSearch.transform;searchRect.anchorMin=searchRect.anchorMax=new Vector2(0,1);searchRect.pivot=new Vector2(.5f,.5f);searchRect.anchoredPosition=new Vector2(RefX(105),-RefY(42));
            v.UnitSearch.textComponent.fontSize=RefY(10);v.UnitSearch.textComponent.enableAutoSizing=true;
            var hint=CrownUiEditor.Text("Placeholder",v.UnitSearch.textViewport,"CROWN_EDITOR_UnitSearchHint",0,0,RefX(170),RefY(17),20);hint.color=new Color(.42f,.43f,.4f);
            hint.rectTransform.anchorMin=Vector2.zero;hint.rectTransform.anchorMax=Vector2.one;hint.rectTransform.offsetMin=hint.rectTransform.offsetMax=Vector2.zero;v.UnitSearch.placeholder=hint;
            v.UnitOwnerPrevious=RefButton("OwnerPrevious",panel,"‹",9,61,23,21,14);
            v.UnitOwner=RefText("Owner",panel,"",35,61,140,21,10,CrownUiEditor.Paper);
            v.UnitOwner.raycastTarget=true;v.UnitOwnerHover=v.UnitOwner.gameObject.AddComponent<UiEventListener>();
            v.UnitOwnerNext=RefButton("OwnerNext",panel,"›",178,61,23,21,14);
            RefDivider("UnitsDivider",panel,9,88,192);
            var root=RefRect("UnitScroll",panel,9,95,192,206);root.gameObject.AddComponent<RectMask2D>();
            var hit=root.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
            var content=RefRect("UnitContent",root,0,0,192,206);
            v.UnitScroll=root.gameObject.AddComponent<ScrollRect>();v.UnitScroll.viewport=root;v.UnitScroll.content=content;
            v.UnitScroll.horizontal=false;v.UnitScroll.movementType=ScrollRect.MovementType.Clamped;v.UnitScroll.scrollSensitivity=RefY(28);
            v.UnitRows=content.gameObject.AddComponent<UiList>();v.UnitRows.ArragementType=UiList.EArrangement.Manual;
            v.UnitEmpty=RefText("UnitEmpty",panel,"CROWN_EDITOR_UnitNoResults",12,139,186,40,11,CrownUiEditor.Paper);v.UnitEmpty.enableWordWrapping=true;v.UnitEmpty.gameObject.SetActive(false);
            v.UnitCount=RefText("UnitCount",panel,"",12,277,186,18,9,CrownUiEditor.Paper);
            // Count follows the scroll rather than overlapping the last visible row.
            ((RectTransform)v.UnitScroll.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,RefY(177));
            v.UnitSelect=RefButton("UnitSelect",panel,"CROWN_EDITOR_Select",9,299,91,22,10);
            v.UnitCancel=RefButton("UnitCancel",panel,"CROWN_EDITOR_UnitCancel",110,299,91,22,10);
            panel.gameObject.SetActive(false);
        }
        private static void BuildUnitProperties(CrownMapEditorView v,RectTransform parent)
        {
            var panel=CrownUiEditor.Rect("UnitProperties",parent,0,-12,350,700);v.UnitProperties=panel.gameObject;
            v.UnitPortrait=CrownUiEditor.Image("UnitPortrait",panel,0,265,220,132,Color.white);v.UnitPortrait.preserveAspect=true;
            v.UnitName=CrownUiEditor.Text("UnitName",panel,"",0,174,310,42,26);v.UnitName.color=Print;v.UnitName.alignment=TextAlignmentOptions.Center;
            v.UnitCoordinates=CrownUiEditor.Text("UnitCoordinates",panel,"",0,133,310,30,19);v.UnitCoordinates.color=Print;v.UnitCoordinates.alignment=TextAlignmentOptions.Center;
            v.UnitReplacement=CrownUiEditor.Text("UnitReplacement",panel,"",0,80,310,70,17);v.UnitReplacement.color=Print;v.UnitReplacement.richText=false;
            v.SelectedUnitOwnerPrevious=Button("OwnerPrevious","‹",panel,-135,10,40);
            v.SelectedUnitOwnerNext=Button("OwnerNext","›",panel,135,10,40);
            v.SelectedUnitOwner=CrownUiEditor.Text("SelectedUnitOwner",panel,"",0,10,214,44,22);v.SelectedUnitOwner.color=Print;v.SelectedUnitOwner.alignment=TextAlignmentOptions.Center;
            v.SelectedUnitOwner.raycastTarget=true;v.SelectedUnitOwnerHover=v.SelectedUnitOwner.gameObject.AddComponent<UiEventListener>();
            CrownUiEditor.Text("HpCaption",panel,"CROWN_EDITOR_UnitHp",-80,-46,144,30,20).color=Print;
            CrownUiEditor.Text("ShieldCaption",panel,"CROWN_EDITOR_UnitShield",80,-46,144,30,20).color=Print;
            v.UnitHp=Input("UnitHp",panel,-80,-87,144,44);v.UnitShield=Input("UnitShield",panel,80,-87,144,44);
            v.UnitHp.contentType=v.UnitShield.contentType=TMP_InputField.ContentType.IntegerNumber;
            v.UnitStatsHelp=CrownUiEditor.Text("UnitStatsHelp",panel,"",0,-151,310,66,17);v.UnitStatsHelp.color=Print;
            v.ApplyUnit=Button("ApplyUnit","CROWN_EDITOR_ApplyUnit",panel,0,-218,310);
            v.MoveUnit=Button("MoveUnit","CROWN_EDITOR_MoveUnit",panel,-80,-278,144);v.DeleteUnit=Button("DeleteUnit","CROWN_EDITOR_DeleteUnit",panel,80,-278,144);
            panel.gameObject.SetActive(false);
        }
    }
}
