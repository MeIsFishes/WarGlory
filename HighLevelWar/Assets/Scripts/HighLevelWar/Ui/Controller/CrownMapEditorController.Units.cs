using System;
using System.Collections.Generic;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed partial class CrownMapEditorController
    {
        private readonly List<CrownUnitCsvData> m_Units=new(),m_FilteredUnits=new();
        private readonly Dictionary<string,string> m_UnitProblems=new();
        private CrownUnitPlacement m_PropertyUnit;
        private int m_UnitPropertyRevision=-1,m_UnitEditOwner=-1;
        private Material m_UnitGhostMaterial;
        private CrownUnitPlacement SelectedUnit=>m_Session?.HasSelectedUnit==true?
            CrownMapUnitEditingRules.At(m_Session.Draft,m_Session.SelectedUnitCell):null;
        private bool HasUnitPlacement=>m_Session!=null && (m_Session.MovingUnit ||
            (m_Session.Tool==ECrownMapEditorTool.Unit && !string.IsNullOrEmpty(m_Session.SelectedUnitId)));
        private void InitializeUnits()
        {
            m_View.UnitTab.onClick.AddListener(()=>SetEditorTab(2));
            for(int i=0;i<m_View.UnitFactionButtons.Length;i++)
            {int filter=i-1;m_View.UnitFactionButtons[i].onClick.AddListener(()=>{UiApi.GetUiController<CrownAttributeTooltipController>()?.Hide();m_Session.UnitFactionFilter=filter;RefreshUnits();m_View.UnitScroll.verticalNormalizedPosition=1;});}
            m_View.UnitSearch.onValueChanged.AddListener(value=>
            {if(m_Session==null)return;UiApi.GetUiController<CrownAttributeTooltipController>()?.Hide();m_Session.UnitSearch=value;RefreshUnits();m_View.UnitScroll.verticalNormalizedPosition=1;});
            m_View.UnitOwnerPrevious.onClick.AddListener(()=>ChangeUnitOwner(-1));
            m_View.UnitOwnerNext.onClick.AddListener(()=>ChangeUnitOwner(1));
            foreach(var hover in new[]{m_View.UnitOwnerHover,m_View.SelectedUnitOwnerHover})
            {
                var anchor=(RectTransform)hover.transform;
                hover.AddCallback(EUiEvent.Hover,_=>UiApi.GetUiController<CrownAttributeTooltipController>()?.Open(anchor,BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitOwnerTitle"),()=>BbxCommon.LocApi.GetLocText(m_Session.Draft.MaxPlayers==0?"CROWN_EDITOR_UnitOwnerNoSpawns":"CROWN_EDITOR_UnitOwnerHint")));
                hover.AddCallback(EUiEvent.PointerExit,_=>UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseFor(anchor));
            }
            m_View.UnitSelect.onClick.AddListener(()=>{CancelPlacement(false);m_Session.Tool=ECrownMapEditorTool.Select;Refresh();});
            m_View.UnitCancel.onClick.AddListener(()=>CancelPlacement());
            m_View.SelectedUnitOwnerPrevious.onClick.AddListener(()=>ChangePropertyOwner(-1));
            m_View.SelectedUnitOwnerNext.onClick.AddListener(()=>ChangePropertyOwner(1));
            m_View.ApplyUnit.onClick.AddListener(()=>
            {
                if(SelectedUnit==null)return;
                if(!int.TryParse(m_View.UnitHp.text,out int hp) || !int.TryParse(m_View.UnitShield.text,out int shield))
                {Notice(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitStatsInput"));return;}
                var anchor=m_Session.SelectedUnitCell;
                UnitOperation(()=>CrownMapUnitEditingRules.Update(m_Session,anchor,m_UnitEditOwner,hp,shield));
            });
            m_View.MoveUnit.onClick.AddListener(()=>
            {
                var unit=SelectedUnit;if(unit==null)return;
                EndStroke();CancelPlacement(false);m_Session.MovingUnit=true;m_Session.UnitOwner=unit.Owner;
                m_Session.Tool=ECrownMapEditorTool.Unit;Notice(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitMoveHint"));
            });
            m_View.DeleteUnit.onClick.AddListener(DeleteSelectedUnit);
        }
        private void LoadUnitCatalog()
        {
            m_Units.Clear();m_UnitProblems.Clear();
            var presentation=DataApi.GetData<CrownPresentationData>();
            foreach(var data in DataApi.GetEnumerator<CrownUnitCsvData>())
            {
                m_Units.Add(data);
                if(ResourceApi.LoadSprite(data.PortraitKey)==null || presentation?.Find(data.Id)==null)
                    m_UnitProblems[data.Id]=BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitArtMissing",data.DisplayName);
            }
            m_Units.Sort((a,b)=>{int tier=a.Tier.CompareTo(b.Tier);return tier!=0?tier:string.CompareOrdinal(a.Id,b.Id);});
        }
        private void RefreshUnits()
        {
            if(!m_Ready)return;
            if(m_Session.UnitOwner>=m_Session.Draft.MaxPlayers)m_Session.UnitOwner=-1;
            m_View.UnitOwnerPrevious.interactable=m_View.UnitOwnerNext.interactable=m_Session.Draft.MaxPlayers>0;
            m_View.SelectedUnitOwnerPrevious.interactable=m_View.SelectedUnitOwnerNext.interactable=m_Session.Draft.MaxPlayers>0;
            var selected=SelectedUnit;
            if(selected==null || !selected.Cell.Equals(m_Session.SelectedUnitCell))
            {
                bool lostSelection=m_Session.HasSelectedUnit;
                m_Session.HasSelectedUnit=false;selected=null;
                if(m_Session.MovingUnit)CancelUnitPlacement();
                if(lostSelection)
                {
                    m_View.MapProperties.SetActive(SelectedBuilding==null);
                    ShowSelectedFootprint();
                }
            }
            if(m_View.UnitPanel.activeSelf)
            {
                for(int i=0;i<m_View.UnitFactionFrames.Length;i++)m_View.UnitFactionFrames[i].gameObject.SetActive(i-1==m_Session.UnitFactionFilter);
                m_FilteredUnits.Clear();string query=m_Session.UnitSearch?.Trim();
                foreach(var data in m_Units)
                {
                    if(m_Session.UnitFactionFilter>=0 && !data.SupportsFaction((CrownFaction)m_Session.UnitFactionFilter))continue;
                    if(!string.IsNullOrEmpty(query) && data.DisplayName.IndexOf(query,StringComparison.CurrentCultureIgnoreCase)<0 && data.Id.IndexOf(query,StringComparison.OrdinalIgnoreCase)<0)continue;
                    m_FilteredUnits.Add(data);
                }
                SetInput(m_View.UnitSearch,m_Session.UnitSearch??"");
                m_View.UnitRows.ModifyCount<CrownEditorUnitRowController>(m_FilteredUnits.Count);
                m_View.UnitScroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                    Mathf.Max(m_View.UnitScroll.viewport.rect.height,(m_FilteredUnits.Count+1)/2*CrownEditorUnitRowController.StepY));
                for(int i=0;i<m_FilteredUnits.Count;i++)
                {var data=m_FilteredUnits[i];m_View.UnitRows.GetItem<CrownEditorUnitRowController>(i).Bind(data,i,m_Session.SelectedUnitId==data.Id,!m_UnitProblems.ContainsKey(data.Id),SelectUnitTemplate,ShowUnitInfo);}
                m_View.UnitEmpty.gameObject.SetActive(m_FilteredUnits.Count==0);
                m_View.UnitOwner.text=BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitOwnerLabel",OwnerName(m_Session.UnitOwner));
                m_View.UnitCount.text=BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitCount",CrownMapUnitEditingRules.Count(m_Session.Draft),m_FilteredUnits.Count);
                m_View.UnitCancel.interactable=HasUnitPlacement;
                m_View.CurrentTerrain.text=BbxCommon.LocApi.GetLocText(HasUnitPlacement?m_Session.MovingUnit?"CROWN_EDITOR_UnitMoveHint":"CROWN_EDITOR_UnitPlaceHint":"CROWN_EDITOR_UnitSelectHint");
            }
            m_View.UnitProperties.SetActive(selected!=null);
            if(selected==null){m_PropertyUnit=null;m_UnitPropertyRevision=-1;return;}
            m_View.MapProperties.SetActive(false);m_View.SettlementProperties.SetActive(false);m_View.PropertyHeading.text=BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitProperties");
            var d=DataApi.GetData<CrownUnitCsvData>(selected.UnitId);if(d==null)return;
            m_View.UnitPortrait.sprite=ResourceApi.LoadSprite(d.PortraitKey);
            m_View.UnitName.text=d.DisplayName;
            var pos=CrownMapEditingRules.DisplayCell(m_Session.Draft,selected.Cell);
            m_View.UnitCoordinates.text=BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitPosition",pos.X,pos.Y);
            if(!ReferenceEquals(m_PropertyUnit,selected) || m_UnitPropertyRevision!=m_Session.MapRevision)
            {
                m_PropertyUnit=selected;m_UnitPropertyRevision=m_Session.MapRevision;m_UnitEditOwner=selected.Owner;
                m_View.UnitHp.SetTextWithoutNotify(selected.Hp.ToString());m_View.UnitShield.SetTextWithoutNotify(selected.Shield.ToString());
            }
            m_View.SelectedUnitOwner.text=BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitOwnerLabel",OwnerName(m_UnitEditOwner));
            m_View.UnitStatsHelp.text=BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitStatsHelp",d.Hp,d.Shield);
            m_View.UnitReplacement.text=BbxCommon.LocApi.GetLocText(m_UnitEditOwner<0?"CROWN_EDITOR_UnitNeutralHint":"CROWN_EDITOR_UnitFactionHint");
        }
        private string OwnerName(int owner)=>BbxCommon.LocApi.GetLocText(owner<0?"CROWN_EDITOR_UnitNeutral":"CROWN_EDITOR_UnitPlayer",owner+1);
        private int NextOwner(int owner,int delta)
        {int count=m_Session.Draft.MaxPlayers+1;return ((owner+1+delta)%count+count)%count-1;}
        private void ChangeUnitOwner(int delta)
        {m_Session.UnitOwner=NextOwner(m_Session.UnitOwner,delta);Refresh();}
        private void ChangePropertyOwner(int delta)
        {if(SelectedUnit==null)return;m_UnitEditOwner=NextOwner(m_UnitEditOwner,delta);RefreshUnits();}
        private void SelectUnitTemplate(string id)
        {
            if(!m_Ready || m_UnitProblems.ContainsKey(id))return;
            EndStroke();CancelPlacement(false);m_Session.SelectedUnitId=id;m_Session.HasSelectedUnit=false;
            m_Session.SelectedBuildingId=null;m_Session.Tool=ECrownMapEditorTool.Unit;Notice(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitPlaceHint"));
        }
        private void ShowUnitInfo(string id,RectTransform anchor)
        {
            var data=DataApi.GetData<CrownUnitCsvData>(id);if(data==null)return;
            UiApi.GetUiController<CrownAttributeTooltipController>()?.Open(anchor,data.DisplayName,()=>
                m_UnitProblems.TryGetValue(id,out var problem)?problem:BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitInfo",data.Tier,data.Hp,data.Shield)+"\n"+data.Description);
        }
        private void UnitOperation(Action operation)
        {
            if(!m_Ready)return;EndStroke();
            try{operation();m_Session.Notice=BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitApplied");}
            catch(Exception error){m_Session.Notice=error.Message;}
            Refresh();
        }
        private void DeleteSelectedUnit()
        {
            var unit=SelectedUnit;if(unit==null || !CanEditMap)return;var cell=unit.Cell;
            var data=DataApi.GetData<CrownUnitCsvData>(unit.UnitId);
            UiApi.GetUiController<CrownConfirmationController>().AskConfirmation(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitDeleteConfirm",data?.DisplayName??unit.UnitId),()=>
            {
                UnitOperation(()=>CrownMapUnitEditingRules.Delete(m_Session,cell));
                m_Session.HasSelectedUnit=m_Session.MovingUnit=false;CancelPlacement();
            });
        }
        private bool HandleUnitClick(CrownCell cell)
        {
            if(HasUnitPlacement)
            {
                try
                {
                    if(m_Session.MovingUnit)
                    {
                        CrownMapUnitEditingRules.Move(m_Session,m_Session.SelectedUnitCell,cell);
                        m_Session.SelectedUnitCell=cell;m_Session.HasSelectedUnit=true;CancelUnitPlacement();
                    }
                    else CrownMapUnitEditingRules.Place(m_Session,m_Session.SelectedUnitId,m_Session.UnitOwner,cell);
                    m_Session.Notice=BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitApplied");
                }
                catch(Exception error){m_Session.Notice=error.Message;}
                Refresh();return true;
            }
            // The settlement tab must still select a fully garrisoned settlement.
            if(m_Session.Tool!=ECrownMapEditorTool.Select || m_View.CatalogPanel.activeSelf)return false;
            var unit=CrownMapUnitEditingRules.At(m_Session.Draft,cell);
            if(unit==null)
            {m_Session.HasSelectedUnit=false;return false;}
            m_Session.SelectedUnitCell=unit.Cell;m_Session.HasSelectedUnit=true;
            m_Session.SelectedBuildingId=null;m_Session.SelectedCell=cell;m_Session.HasSelectedCell=true;
            m_View.PropertiesPanel.SetActive(true);Refresh();return true;
        }
        private void UpdateUnitPlacementAt(Vector2 screen)
        {
            if(!CanEditMap || !HasUnitPlacement)return;
            if(!TryCell(screen,out var cell)){m_View.UnitGhost.gameObject.SetActive(false);m_View.PlacementMarks.ModifyCount<CrownMapEditorMarkController>(0);return;}
            var moving=m_Session.MovingUnit?SelectedUnit:null;
            var id=moving?.UnitId??m_Session.SelectedUnitId;var data=DataApi.GetData<CrownUnitCsvData>(id);if(data==null)return;
            int owner=moving?.Owner??m_Session.UnitOwner;
            string problem=CrownMapUnitEditingRules.PlacementProblem(m_Session.Draft,id,owner,cell,moving);
            var size=CellSize();var layout=DataApi.GetData<CrownPresentationData>().Find(id);
            bool registered=layout.PreviewRasterPadding>0;
            string key=registered?layout.PreviewSpriteKey:data.PortraitKey;
            m_UnitGhostMaterial??=new Material(m_View.Materials.Unit);
            CrownPlayerColors.ConfigureSource(m_UnitGhostMaterial,key);
            m_UnitGhostMaterial.SetColor("_TeamColor",CrownPlayerColors.Color(owner<0?CrownPlayerColors.Neutral:CrownPlayerColors.Presets[owner]));
            m_View.UnitGhost.material=m_UnitGhostMaterial;m_View.UnitGhost.sprite=ResourceApi.LoadSprite(key);
            m_View.UnitGhost.color=problem==null?new Color(1,1,1,.72f):new Color(1,.48f,.4f,.65f);m_View.UnitGhost.gameObject.SetActive(true);
            float artScale=layout.MapSize/48*(registered?layout.PreviewScale*layout.PreviewRasterExtent:1);
            m_View.UnitGhost.rectTransform.sizeDelta=size*artScale;
            var center=registered?layout.RegisteredCenter(layout.PreviewOffset,false):layout.MapOffset;
            m_View.UnitGhost.rectTransform.anchoredPosition=CellPosition(cell)+Vector2.Scale(center/48+new Vector2((data.FootprintWidth-1)*.5f,(data.FootprintHeight-1)*.5f),size);
            DrawUnitMarks(cell,data,problem==null?new Color(.45f,.95f,.4f):new Color(1,.25f,.16f));
            m_View.Status.text=(m_Session.Notice??BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitPlaceHint"))+" · "+(problem??OwnerName(owner));
        }
        private void DrawUnitMarks(CrownCell cell,ICrownUnitStats data,Color tint)
        {
            var footprint=new CrownUnitFootprint(cell,data);
            m_View.PlacementMarks.ModifyCount<CrownMapEditorMarkController>(footprint.Width*footprint.Height);
            for(int i=0;i<footprint.Width*footprint.Height;i++)Mark(m_View.PlacementMarks,i,CellPosition(footprint.CellAt(i)),CellSize(),tint,true);
        }
        private void CancelUnitPlacement()
        {
            if(m_Session==null)return;
            m_Session.SelectedUnitId=null;m_Session.MovingUnit=false;m_Session.Notice=null;
            if(m_Session.Tool==ECrownMapEditorTool.Unit)m_Session.Tool=ECrownMapEditorTool.Select;
            m_View.UnitGhost.gameObject.SetActive(false);
        }
        private void ReleaseUnitEditing()
        {
            m_View.UnitRows.ClearItems();m_Units.Clear();m_FilteredUnits.Clear();m_UnitProblems.Clear();m_PropertyUnit=null;m_UnitPropertyRevision=-1;
            m_View.UnitGhost.sprite=null;m_View.UnitGhost.material=null;m_View.UnitGhost.gameObject.SetActive(false);m_View.UnitPortrait.sprite=null;
            if(m_UnitGhostMaterial!=null){if(Application.isPlaying)Destroy(m_UnitGhostMaterial);else DestroyImmediate(m_UnitGhostMaterial);m_UnitGhostMaterial=null;}
        }
    }
}
