using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static partial class CrownMapEditorUiBuilder
    {
        private static void BuildCatalog(CrownMapEditorView v,RectTransform tools)
        {
            var panel=RefRect("CatalogPanel",tools,0,27,168,329);v.CatalogPanel=panel.gameObject;
            panel.SetAsFirstSibling();
            v.CatalogFilter=RefButton("FilterAll",panel,"CROWN_EDITOR_CatalogFilter0",9,5,72,19);
            v.CatalogSpawnFilter=RefButton("SpawnEligible",panel,"CROWN_EDITOR_CatalogFilter1",87,5,73,19);
            v.PlacementVariant=RefButton("PlacementVariant",panel,"CROWN_EDITOR_Variant",11,303,146,22);
            var root=RefRect("Settlements",panel,11,34,146,264);
            var scroll=root.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;
            scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=RefY(24);
            var viewport=RefRect("Viewport",root,0,0,146,264);viewport.gameObject.AddComponent<RectMask2D>();
            var hit=viewport.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
            var content=RefRect("Content",viewport,0,0,146,292);
            content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);
            content.sizeDelta=new Vector2(0,RefY(292));
            scroll.viewport=viewport;scroll.content=content;v.CatalogScroll=scroll;
            v.CatalogRows=content.gameObject.AddComponent<UiList>();v.CatalogRows.ArragementType=UiList.EArrangement.Manual;
            panel.gameObject.SetActive(false);
        }
        private static void BuildSettlementProperties(CrownMapEditorView v,RectTransform parent)
        {
            var p=CrownUiEditor.Rect("SettlementProperties",parent,0,-12,350,700);v.SettlementProperties=p.gameObject;
            v.SettlementModel=CrownUiEditor.Image("SelectedModel",p,0,268,220,120,Color.white);v.SettlementModel.preserveAspect=true;
            v.SettlementVariant=Button("Variant","CROWN_EDITOR_Variant",p,0,190,310);
            ((RectTransform)v.SettlementVariant.transform).sizeDelta=new Vector2(310,28);
            v.SettlementVariant.GetComponentInChildren<TextMeshProUGUI>().fontSize=18;
            v.SettlementDetails=CrownUiEditor.Text("Details",p,"",0,147,326,40,19);v.SettlementDetails.color=Print;
            v.SettlementName=Input("SettlementName",p,0,100,310,44);
            CrownUiEditor.Text("Food",p,"CROWN_EDITOR_Food",-80,54,140,30,20).color=Print;
            CrownUiEditor.Text("Gold",p,"CROWN_EDITOR_Gold",80,54,140,30,20).color=Print;
            v.SettlementFood=Input("SettlementFood",p,-80,18,144,44);v.SettlementGold=Input("SettlementGold",p,80,18,144,44);
            v.SettlementFood.contentType=v.SettlementGold.contentType=TMP_InputField.ContentType.IntegerNumber;
            v.ApplySettlement=Button("ApplySettlement","CROWN_EDITOR_ApplySettlement",p,0,-38,310);
            var check=CrownUiEditor.Image("SpawnToggle",p,-136,-99,26,26,new Color(.34f,.29f,.21f));check.raycastTarget=true;
            v.SpawnToggle=check.gameObject.AddComponent<Toggle>();v.SpawnToggle.targetGraphic=check;
            v.SpawnToggleHover=check.gameObject.AddComponent<UiEventListener>();
            var tick=CrownUiEditor.Image("Check",check.transform,0,0,18,18,new Color(.85f,.64f,.20f));v.SpawnToggle.graphic=tick;
            CrownUiEditor.Text("SpawnCaption",p,"CROWN_EDITOR_SpawnCaption",20,-99,270,36,21).color=Print;
            v.SpawnDetails=CrownUiEditor.Text("SpawnDetails",p,"",0,-147,316,62,17);v.SpawnDetails.color=Print;
            v.SpawnPrevious=Button("PreviousPlayer","CROWN_EDITOR_PreviousPlayer",p,-80,-202,144);v.SpawnNext=Button("NextPlayer","CROWN_EDITOR_NextPlayer",p,80,-202,144);
            v.MoveSettlement=Button("MoveSettlement","CROWN_EDITOR_MoveSettlement",p,-80,-259,144);v.DeleteSettlement=Button("DeleteSettlement","CROWN_EDITOR_DeleteSettlement",p,80,-259,144);
            v.EditBuildings=Button("EditBuildings","CROWN_EDITOR_EditBuildings",p,0,-316,310);
            v.EditBuildingsHover=v.EditBuildings.gameObject.AddComponent<UiEventListener>();
            p.gameObject.SetActive(false);
        }
    }
}
