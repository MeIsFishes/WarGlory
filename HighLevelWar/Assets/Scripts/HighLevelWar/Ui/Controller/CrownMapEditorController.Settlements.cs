using System;
using System.Collections.Generic;
using BbxCommon;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
namespace HighLevelWar
{
    public sealed partial class CrownMapEditorController
    {
        private readonly List<CrownSettlementTemplateCsvData> m_Templates=new();
        private Material m_PlacementMaterial,m_SelectedMaterial;
        private CrownMapPreview m_PlacementArchitecture,m_SelectedArchitecture;
        private string m_PlacementModelId,m_SelectedModelId;
        private bool m_PlacementWhole,m_SelectedWhole;
        private CrownBuildingDefinition SelectedBuilding=>m_Session?.Draft?.Buildings.Find(b=>b.Id==m_Session.SelectedBuildingId);
        private void InitializeSettlements()
        {
            m_View.SettlementVariant.onClick.AddListener(()=>CycleSettlementVariant(true));
            m_View.PlacementVariant.onClick.AddListener(()=>CycleSettlementVariant(false));
            m_View.TerrainTab.onClick.AddListener(()=>SetEditorTab(0));
            m_View.SettlementTab.onClick.AddListener(()=>SetEditorTab(1));
            m_View.SpawnToggleHover.AddCallback(EUiEvent.Hover,_=>
            {
                if(SelectedBuilding==null || SpawnSettingProblem()==null)return;
                UiApi.GetUiController<CrownAttributeTooltipController>()?.Open((RectTransform)m_View.SpawnToggle.transform,BbxCommon.LocApi.GetLocText("CROWN_EDITOR_SpawnCaption"),SpawnSettingProblem);
            });
            m_View.SpawnToggleHover.AddCallback(EUiEvent.PointerExit,_=>UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseFor((RectTransform)m_View.SpawnToggle.transform));
            m_View.CatalogFilter.onClick.AddListener(()=>{m_Session.CatalogFilter=(m_Session.CatalogFilter+1)%6;RefreshSettlements();});
            m_View.CatalogSpawnFilter.onClick.AddListener(()=>{m_Session.CatalogFilter=1;RefreshSettlements();});
            m_View.EditBuildingsHover.AddCallback(EUiEvent.Hover,_=>
            {
                if(m_View.EditBuildings.interactable || SelectedBuilding==null)return;
                UiApi.GetUiController<CrownAttributeTooltipController>()?.Open((RectTransform)m_View.EditBuildings.transform,
                    BbxCommon.LocApi.GetLocText("CROWN_EDITOR_EditBuildings"),BuildingEditProblem);
            });
            m_View.EditBuildingsHover.AddCallback(EUiEvent.PointerExit,_=>CloseBuildingEditTooltip());
            m_View.ApplySettlement.onClick.AddListener(()=>SettlementOperation(()=>
            {
                if(!int.TryParse(m_View.SettlementFood.text,out int food) || !int.TryParse(m_View.SettlementGold.text,out int gold))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_InvalidIncome"));
                CrownMapEditingRules.UpdateSettlement(m_Session,m_Session.SelectedBuildingId,m_View.SettlementName.text,food,gold);
            },"attributes"));
            m_View.MoveSettlement.onClick.AddListener(()=>
            {
                EndStroke();CancelPlacement(false);m_Session.HasSelectedUnit=false;m_Session.MovingBuildingId=m_Session.SelectedBuildingId;m_Session.Tool=ECrownMapEditorTool.Settlement;
                Notice(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_MoveHint"));
            });
            m_View.DeleteSettlement.onClick.AddListener(()=>
            {
                var b=SelectedBuilding;if(b==null)return;string id=b.Id;
                UiApi.GetUiController<CrownConfirmationController>().AskConfirmation(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_DeleteConfirm",b.Name,ReorderMessage(b)),()=>
                {SettlementOperation(()=>CrownMapEditingRules.DeleteSettlement(m_Session,id),"delete");CancelPlacement();});
            });
            m_View.SpawnToggle.onValueChanged.AddListener(enabled=>
            {
                var b=SelectedBuilding;if(b==null)return;string id=b.Id;
                if(!enabled && b.SpawnPoint)
                {
                    m_View.SpawnToggle.SetIsOnWithoutNotify(true);
                    UiApi.GetUiController<CrownConfirmationController>().AskConfirmation(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_RemoveSpawn",b.Name,ReorderMessage(b)),()=>SettlementOperation(()=>CrownMapEditingRules.SetSpawn(m_Session,m_Catalog,id,false),"remove-spawn"));
                }
                else SettlementOperation(()=>CrownMapEditingRules.SetSpawn(m_Session,m_Catalog,id,enabled),"set-spawn");
            });
            m_View.SpawnPrevious.onClick.AddListener(()=>ReorderSelected(-1));
            m_View.SpawnNext.onClick.AddListener(()=>ReorderSelected(1));
            m_View.EditBuildings.onClick.AddListener(()=>
            {
                if(!m_Ready || SelectedBuilding==null || BuildingEditProblem()!=null)return;
                EndStroke();CancelPlacement(false);
                UiApi.GetUiController<CrownSettlementMenuController>().EditSettlement(m_Session,m_Session.SelectedBuildingId);
            });
            m_View.MapEvents.AddCallback(EUiEvent.PointerMove,data=>UpdatePlacementAt(data.position));
        }
        private void SettlementOperation(Action operation,string action)
        {
            if(!m_Ready)return;EndStroke();
            try {operation();m_Session.Notice=null;Debug.Log("[CrownEditor] settlement "+action+" revision="+m_Session.MapRevision);}
            catch(Exception error){m_Session.Notice=error.Message;}
            Refresh();
        }
        private string ReorderMessage(CrownBuildingDefinition removed)
        {
            if(!removed.SpawnPoint)return BbxCommon.LocApi.GetLocText("CROWN_EDITOR_NoSpawnChange");
            var lines=new List<string>();
            foreach(var b in m_Session.Draft.Buildings)
                if(b.SpawnPoint && b.Owner>removed.Owner)lines.Add(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_PlayerRemap",b.Owner+1,b.Owner));
            return lines.Count==0?BbxCommon.LocApi.GetLocText("CROWN_EDITOR_CapacityAfter",m_Session.Draft.MaxPlayers-1):string.Join("；",lines)+"。"+BbxCommon.LocApi.GetLocText("CROWN_EDITOR_CapacityAfter",m_Session.Draft.MaxPlayers-1);
        }
        private void ReorderSelected(int delta)
        {
            var b=SelectedBuilding;if(b==null)return;
            SettlementOperation(()=>CrownMapEditingRules.ReorderSpawn(m_Session,b.Id,b.Owner+delta),"reorder-spawn");
        }
        private void LoadSettlementCatalog()
        {
            m_Templates.Clear();foreach(var row in DataApi.GetEnumerator<CrownSettlementTemplateCsvData>())if(row.Placeable)m_Templates.Add(row);
            m_Templates.Sort((a,b)=>string.CompareOrdinal(a.Id,b.Id));
        }
        private void SetEditorTab(int tab)
        {
            if(!m_Ready)return;
            EndStroke();CancelPlacement(false);
            UiApi.GetUiController<CrownAttributeTooltipController>()?.Hide();
            m_View.CatalogPanel.SetActive(tab==1);m_View.TerrainPanel.SetActive(tab==0);m_View.UnitPanel.SetActive(tab==2);
            LayoutToolsPanel(tab==1,true);m_Session.Tool=ECrownMapEditorTool.Select;
            m_Session.HasSelectedUnit=false;m_Session.SelectedBuildingId=null;
            Refresh();
        }
        private void SelectSettlementTemplate(string id)
        {
            EndStroke();var row=DataApi.GetData<CrownSettlementTemplateCsvData>(id);if(row==null)return;
            string problem=row.Problem(m_Catalog);if(problem!=null){Notice(problem);return;}
            CancelPlacement(false);m_Session.HasSelectedUnit=false;
            m_Session.SelectedTemplateId=id;m_Session.MovingBuildingId=null;m_Session.SelectedBuildingId=null;
            m_Session.SelectedModelId=row.ModelId;
            m_Session.Tool=ECrownMapEditorTool.Settlement;
            Notice(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_PlacementHint"));
        }
        private void DropSettlementTemplate(string id,Vector2 screen)
        {
            if(!CanEditMap || !TryCell(screen,out _))return;
            SelectSettlementTemplate(id);UpdatePlacementAt(screen);
        }
        private void CycleSettlementVariant(bool selected)
        {
            var building=selected?SelectedBuilding:null;
            var row=DataApi.GetData<CrownSettlementTemplateCsvData>(selected?building?.SettlementTemplateId:m_Session.SelectedTemplateId);
            if(row==null || row.VariantModelIds.Length==0)return;
            string current=selected?building.TemplateId:m_Session.SelectedModelId;
            int nextIndex=current==row.ModelId?1:0;
            int variantIndex=Array.IndexOf(row.VariantModelIds,current);
            if(variantIndex>=0)nextIndex=(variantIndex+2)%(row.VariantModelIds.Length+1);
            string next=nextIndex==0?row.ModelId:row.VariantModelIds[nextIndex-1];
            if(selected)SettlementOperation(()=>CrownMapEditingRules.SetSettlementVariant(m_Session,m_Catalog,building.Id,next),"variant");
            else {m_Session.SelectedModelId=next;RefreshSettlements();}
        }
        private bool Matches(CrownSettlementTemplateCsvData row)
        {
            switch(m_Session.CatalogFilter)
            {
                case 1:return CrownMapEditingRules.IsSpawnShape(row.Model(m_Catalog));
                case 2:return row.BuildLimit>0;
                case 3:return row.ShapeTag=="Corner";
                case 4:return row.ShapeTag=="Cross";
                case 5:return row.ShapeTag=="Rectangle";
                default:return true;
            }
        }
        private void RefreshSettlements()
        {
            if(!m_Ready)return;
            if(!string.IsNullOrEmpty(m_Session.MovingBuildingId) && m_Session.Draft.Buildings.Find(b=>b.Id==m_Session.MovingBuildingId)==null)CancelPlacement(false);
            m_View.ToolHeading.text=BbxCommon.LocApi.GetLocText(m_View.UnitPanel.activeSelf?"CROWN_EDITOR_UnitCatalog":m_View.CatalogPanel.activeSelf?"CROWN_EDITOR_SettlementCatalog":"CROWN_EDITOR_Tools");
            m_View.TabSelectionFrames[0].gameObject.SetActive(m_View.TerrainPanel.activeSelf);
            m_View.TabSelectionFrames[1].gameObject.SetActive(m_View.CatalogPanel.activeSelf);
            m_View.TabSelectionFrames[2].gameObject.SetActive(m_View.UnitPanel.activeSelf);
            if(m_View.CatalogPanel.activeSelf)
            {
                var rows=m_Templates.FindAll(Matches);m_View.CatalogRows.ModifyCount<CrownSettlementRowController>(rows.Count);
                float fit = Mathf.Min(1, m_View.CatalogScroll.content.rect.width / CrownSettlementRowController.ReferenceWidth);
                m_View.CatalogScroll.content.sizeDelta=new Vector2(0,Math.Max(1,rows.Count*CrownSettlementRowController.ReferenceStep*fit));
                m_View.CatalogFilter.GetComponentInChildren<TextMeshProUGUI>().text=BbxCommon.LocApi.GetLocText(CatalogFilterKeys[m_Session.CatalogFilter]);
                for(int i=0;i<rows.Count;i++)m_View.CatalogRows.GetItem<CrownSettlementRowController>(i).Bind(rows[i],rows[i].Model(m_Catalog),m_View.Materials,i,rows[i].Id==m_Session.SelectedTemplateId,rows[i].Problem(m_Catalog),SelectSettlementTemplate,DropSettlementTemplate,m_Session.Draft.Id);
                m_View.CurrentTerrain.text=BbxCommon.LocApi.GetLocText("CROWN_EDITOR_SettlementToolHint");
                var placement=DataApi.GetData<CrownSettlementTemplateCsvData>(m_Session.SelectedTemplateId);
                m_View.PlacementVariant.interactable=placement?.VariantModelIds.Length>0;
                m_View.PlacementVariant.GetComponentInChildren<TextMeshProUGUI>().text=BbxCommon.LocApi.GetLocText("CROWN_EDITOR_VariantValue",LocApi.GetLocText(m_Catalog.Template(m_Session.SelectedModelId)?.Name??"CROWN_EDITOR_VariantDefault"));
            }
            var b=SelectedBuilding;m_View.MapProperties.SetActive(b==null && SelectedUnit==null);m_View.SettlementProperties.SetActive(b!=null);
            if(b==null)CloseBuildingEditTooltip();
            m_View.PropertyHeading.text=BbxCommon.LocApi.GetLocText(b==null?"CROWN_EDITOR_Properties":"CROWN_EDITOR_SettlementProperties");
            if(b!=null)
            {
                var row=string.IsNullOrEmpty(b.SettlementTemplateId)?null:DataApi.GetData<CrownSettlementTemplateCsvData>(b.SettlementTemplateId);
                var model=m_Catalog.Template(b.TemplateId);
                m_View.SettlementVariant.interactable=row?.VariantModelIds.Length>0;
                m_View.SettlementVariant.GetComponentInChildren<TextMeshProUGUI>().text=BbxCommon.LocApi.GetLocText("CROWN_EDITOR_VariantValue",LocApi.GetLocText(model.Name));
                BindModel(m_View.SettlementModel,model,row,ref m_SelectedMaterial,ref m_SelectedModelId,ref m_SelectedWhole,ref m_SelectedArchitecture);
                SetInput(m_View.SettlementName,LocApi.GetLocText(b.Name));SetInput(m_View.SettlementFood,b.Food.ToString());SetInput(m_View.SettlementGold,b.Gold.ToString());
                m_View.SettlementDetails.text=BbxCommon.LocApi.GetLocText("CROWN_EDITOR_TemplateCapacity",b.Members.Count+1,row?.BuildLimit??0);
                m_View.SpawnToggle.SetIsOnWithoutNotify(b.SpawnPoint);m_View.SpawnToggle.interactable=SpawnSettingProblem()==null;
                m_View.SpawnDetails.text=BbxCommon.LocApi.GetLocText(b.SpawnPoint?"CROWN_EDITOR_SpawnActive":"CROWN_EDITOR_SpawnInactive",b.Owner+1,m_Session.Draft.MaxPlayers);
                m_View.SpawnPrevious.interactable=b.SpawnPoint && b.Owner>0;m_View.SpawnNext.interactable=b.SpawnPoint && b.Owner<m_Session.Draft.MaxPlayers-1;
                m_View.EditBuildings.interactable=BuildingEditProblem()==null;
                if(m_View.EditBuildings.interactable)CloseBuildingEditTooltip();
            }
            LayoutSpawnLabels();
            if(!HasPlacement())ShowSelectedFootprint();
        }
        private void BindModel(UnityEngine.UI.Image image,CrownBuildingTemplate model,CrownSettlementTemplateCsvData template,ref Material material,ref string modelId,ref bool whole,ref CrownMapPreview architecture)
        {
            if(model==null){image.sprite=null;image.enabled=false;return;}
            if(CrownSettlementLayoutCsvData.Find(m_Session.Draft.Id,model.Id)!=null)
            {
                image.material=null;
                image.sprite=(architecture??=new CrownMapPreview(m_View.Materials)).RenderBuilding(m_Session.Draft.Id,model,
                    model.Headquarters?model.Faction:CrownFaction.Empire,CrownPlayerColors.Neutral,false,null,model.Tier);
                image.enabled=true;return;
            }
            if(modelId!=model.Id || material==null || whole!=(template!=null && template.BuildLimit>0))
            {
                ReleaseSettlementMaterial(material);whole=template!=null && template.BuildLimit>0;
                material=CrownVillageDrawRules.PreviewMaterial(model,m_View.Materials,whole);modelId=model.Id;
                image.material=material;
            }
            image.sprite=ResourceApi.LoadSprite(CrownSettlementModels.BaseSpriteKey(template,model));image.enabled=image.sprite!=null;
        }
        private void LayoutSpawnLabels()
        {
            if(!m_Ready)return;var spawns=m_Session.Draft.Buildings.FindAll(b=>b.SpawnPoint || b.Headquarters);
            m_View.SpawnLabels.ModifyCount<CrownEditorSpawnLabelController>(spawns.Count);
            for(int i=0;i<spawns.Count;i++)m_View.SpawnLabels.GetItem<CrownEditorSpawnLabelController>(i).Bind(CellPosition(spawns[i].Anchor)+new Vector2(0,26),spawns[i].Owner);
        }
        private Vector2 CellPosition(CrownCell cell)
        {
            var size=m_View.CanvasMap.sizeDelta;var map=m_Session.Draft;
            return new Vector2((cell.X+.5f)/map.Width*size.x-size.x/2,size.y/2-(cell.Y+.5f)/map.Height*size.y);
        }
        private Vector2 CellSize()=>new(m_View.CanvasMap.sizeDelta.x/m_Session.Draft.Width,m_View.CanvasMap.sizeDelta.y/m_Session.Draft.Height);
        private bool HasPlacement()=>HasUnitPlacement || !string.IsNullOrEmpty(m_Session.MovingBuildingId) ||
            ((m_Session.Tool==ECrownMapEditorTool.Settlement) && !string.IsNullOrEmpty(m_Session.SelectedTemplateId));
        private CrownBuildingTemplate PlacementModel()
        {
            if(!string.IsNullOrEmpty(m_Session.MovingBuildingId))return m_Catalog.Template(m_Session.Draft.Buildings.Find(b=>b.Id==m_Session.MovingBuildingId)?.TemplateId);
            return m_Catalog.Template(m_Session.SelectedModelId??DataApi.GetData<CrownSettlementTemplateCsvData>(m_Session.SelectedTemplateId)?.ModelId);
        }
        private void UpdateSettlementPointer(bool typing)
        {
            if(!typing && Input.GetKeyDown(KeyCode.Escape))CancelPlacement();
            if(HasPlacement())UpdatePlacementAt(Input.mousePosition);
        }
        private void UpdatePlacementAt(Vector2 screen)
        {
            if(HasUnitPlacement){UpdateUnitPlacementAt(screen);return;}
            m_View.UnitGhost.gameObject.SetActive(false);
            if(!CanEditMap || !HasPlacement())return;
            if(!TryCell(screen,out var cell)){m_View.PlacementModel.gameObject.SetActive(false);m_View.PlacementMarks.ModifyCount<CrownMapEditorMarkController>(0);return;}
            
            var model=PlacementModel();if(model==null)return;
            var moving=m_Session.Draft.Buildings.Find(b=>b.Id==m_Session.MovingBuildingId);
            var template=DataApi.GetData<CrownSettlementTemplateCsvData>(moving?.SettlementTemplateId??m_Session.SelectedTemplateId);
            BindModel(m_View.PlacementModel,model,template,ref m_PlacementMaterial,ref m_PlacementModelId,ref m_PlacementWhole,ref m_PlacementArchitecture);
            m_View.PlacementModel.gameObject.SetActive(true);m_View.PlacementModel.color=new Color(1,1,1,.70f);
            var size=CellSize();bool modular=CrownSettlementLayoutCsvData.Find(m_Session.Draft.Id,model.Id)!=null;
            m_View.PlacementModel.rectTransform.sizeDelta=Vector2.Scale(modular?m_PlacementArchitecture.BuildingBounds.size:model.ModelSize,size);
            m_View.PlacementModel.rectTransform.anchoredPosition=CellPosition(cell)+Vector2.Scale(modular?m_PlacementArchitecture.BuildingBounds.center:new Vector2(model.ModelOffset.x,-model.ModelOffset.y),size);
            m_View.PlacementMarks.ModifyCount<CrownMapEditorMarkController>(model.Footprint.Count);
            for(int i=0;i<model.Footprint.Count;i++)
            {
                var offset=model.Footprint[i];var target=new CrownCell(cell.X+offset.X,cell.Y+offset.Y);bool valid=true;
                try{CrownBuildingPlacementRules.CheckCell(m_Session.Draft,moving,target);}catch(ArgumentException){valid=false;}
                Mark(m_View.PlacementMarks,i,CellPosition(target),size,valid?new Color(.45f,.95f,.40f):new Color(1,.2f,.12f),true);
            }
        }
        private bool HandleSettlementClick(CrownCell cell)
        {
            if(HasPlacement())
            {
                m_Session.SelectedCell=cell;m_Session.HasSelectedCell=true;
                bool moving=!string.IsNullOrEmpty(m_Session.MovingBuildingId);
                SettlementOperation(()=>
                {
                    if(moving)CrownMapEditingRules.MoveSettlement(m_Session,m_Catalog,m_Session.MovingBuildingId,cell);
                    else m_Session.SelectedBuildingId=CrownMapEditingRules.PlaceSettlement(m_Session,m_Catalog,m_Session.SelectedTemplateId,cell,false,m_Session.SelectedModelId);
                },moving?"move":"place");
                if(moving)CancelPlacement();
                else Refresh();
                return true;
            }
            if(m_Session.Tool!=ECrownMapEditorTool.Select)return false;
            m_Session.SelectedBuildingId=m_Session.Draft.Buildings.Find(b=>b.Contains(cell))?.Id;
            m_Session.SelectedCell=cell;m_Session.HasSelectedCell=true;Refresh();return true;
        }
        private void CancelPlacement(bool refresh=true)
        {
            if(m_Session==null)return;
            CancelUnitPlacement();
            m_Session.Notice=null;
            m_Session.MovingBuildingId=m_Session.SelectedTemplateId=null;
            m_Session.SelectedModelId=null;
            if(m_Session.Tool==ECrownMapEditorTool.Settlement)m_Session.Tool=ECrownMapEditorTool.Select;
            m_View.PlacementModel.gameObject.SetActive(false);
            if(refresh)Refresh();
        }
        private void ShowSelectedFootprint()
        {
            m_View.PlacementModel.gameObject.SetActive(false);
            if(HasUnitPlacement)return;
            m_View.UnitGhost.gameObject.SetActive(false);
            var unit=SelectedUnit;
            if(unit!=null){var data=DataApi.GetData<CrownUnitCsvData>(unit.UnitId);if(data!=null){DrawUnitMarks(unit.Cell,data,new Color(1,.78f,.25f));return;}}
            var b=SelectedBuilding;m_View.PlacementMarks.ModifyCount<CrownMapEditorMarkController>(b==null?0:b.Members.Count+1);
            if(b==null)return;var tint=new Color(1,.78f,.25f);
            Mark(m_View.PlacementMarks,0,CellPosition(b.Anchor),CellSize(),tint,true);
            for(int i=0;i<b.Members.Count;i++)Mark(m_View.PlacementMarks,i+1,CellPosition(b.Members[i]),CellSize(),tint,true);
        }
        private void ReleaseSettlementRendering()
        {
            m_PlacementArchitecture?.Dispose();m_SelectedArchitecture?.Dispose();m_PlacementArchitecture=m_SelectedArchitecture=null;
            CloseBuildingEditTooltip();
            m_Templates.Clear();
            ReleaseSettlementMaterial(m_PlacementMaterial);ReleaseSettlementMaterial(m_SelectedMaterial);
            m_PlacementMaterial=m_SelectedMaterial=null;m_PlacementModelId=m_SelectedModelId=null;
            m_View.PlacementModel.material=m_View.SettlementModel.material=null;m_View.PlacementModel.sprite=m_View.SettlementModel.sprite=null;
        }
        private string SpawnSettingProblem()
        {
            var b=SelectedBuilding;if(b==null)return null;
            if(!CrownMapEditingRules.IsSpawnShape(m_Catalog.Template(b.TemplateId)) || b.Members.Count!=3 ||
                !b.Contains(new CrownCell(b.Anchor.X+1,b.Anchor.Y)) || !b.Contains(new CrownCell(b.Anchor.X,b.Anchor.Y+1)) ||
                !b.Contains(new CrownCell(b.Anchor.X+1,b.Anchor.Y+1)))return BbxCommon.LocApi.GetLocText("CROWN_EDITOR_SpawnShapeRequired");
            if(!b.SpawnPoint && m_Session.Draft.MaxPlayers>=8)return BbxCommon.LocApi.GetLocText("CROWN_EDITOR_SpawnLimit");
            return null;
        }
        private string BuildingEditProblem()
        {
            var building=SelectedBuilding;
            if(building==null)return BbxCommon.LocApi.GetLocText("CROWN_EDITOR_EditBuildingsNoSelection");
            var row=string.IsNullOrEmpty(building.SettlementTemplateId)?null:DataApi.GetData<CrownSettlementTemplateCsvData>(building.SettlementTemplateId);
            if(row==null)return BbxCommon.LocApi.GetLocText("CROWN_EDITOR_EditBuildingsNoTemplate");
            if(row.BuildLimit<=0)return BbxCommon.LocApi.GetLocText("CROWN_EDITOR_EditBuildingsNoConstruction");
            return row.Problem(m_Catalog);
        }
        private void CloseBuildingEditTooltip()
            =>UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseFor((RectTransform)m_View.EditBuildings.transform);
        private static void ReleaseSettlementMaterial(Material material)
        {
            if(material==null)return;
            if(Application.isPlaying)Destroy(material);else DestroyImmediate(material);
        }
    }
}
