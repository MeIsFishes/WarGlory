using System.Collections.Generic;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownUnitBonusAssignmentController : CrownUiControllerBase<CrownUnitBonusAssignmentView>
    {
        private UiLayerLease layerLease;
        private CrownBattleComponent m_Battle;
        private ListenableItemListener m_Changed,m_Invalid;
        private readonly List<CrownUnitCsvData> m_Roster=new();
        private string m_Source,m_Unit;
        private int m_Total,m_Completed,m_SubmittedRevision=-1;
        protected override void InitListeners()
        {
            m_Changed=ModelWrapper.CreateVariableDirtyListener<int>(EControllerLifeCycle.Show,_=>Refresh());
            m_Invalid=ModelWrapper.CreateVariableInvalidListener(EControllerLifeCycle.Show,Hide);
        }
        protected override void OnCrownInit()=>m_View.Confirm.onClick.AddListener(Confirm);
        public void Open(CrownBattleComponent battle)
        {
            if(IsShown())return;
            m_Battle=battle;Show();
        }
        protected override void OnCrownShow()
        {
            layerLease?.Dispose();layerLease=UiLayerLease.Acquire(transform,priority:100);m_Source=m_Unit=null;m_Completed=0;m_SubmittedRevision=-1;
            m_Total=CrownUnitBonusRules.PendingCount(m_Battle.State,m_Battle.State.CurrentPlayer);
            m_Battle.UiBlockers++;m_Changed.RebindTarget(m_Battle.Changed);m_Invalid.RebindTarget(m_Battle.Changed);
            Refresh();m_View.RosterScroll.verticalNormalizedPosition=1;
        }
        private bool OwnsTurn()
        {
            var state=m_Battle?.State;
            return state!=null && state.Winner==-2 && CrownObserver.CanControl(state);
        }
        private void Refresh()
        {
            if(!OwnsTurn()){Hide();return;}
            var state=m_Battle.State;var source=CrownUnitBonusRules.Pending(state,state.CurrentPlayer);
            if(source==null){Hide();return;}
            if(source.Id!=m_Source)
            {
                if(m_Source!=null)m_Completed++;
                m_Source=source.Id;m_Unit=null;m_SubmittedRevision=-1;
                Debug.Log("[CrownFlow] bonus-ui mandatory source="+m_Source+" player="+state.CurrentPlayer+" pending="+CrownUnitBonusRules.PendingCount(state,state.CurrentPlayer));
            }
            // A rejected/invalidated command may leave this source pending at the same revision.
            // Queue ownership, the source identity and the authoritative candidate check still guard repeats.
            if(m_Battle.Commands.Count==0)m_SubmittedRevision=-1;
            m_Total=Mathf.Max(m_Total,m_Completed+CrownUnitBonusRules.PendingCount(state,state.CurrentPlayer));
            var stage=CrownUnitBonusRules.CurrentStage(state,source);
            var kind=CrownUnitBonusRules.Kind(CrownSettlementConstructionRules.Definition(state,source));
            m_View.Title.text=BbxCommon.LocApi.GetLocText("CROWN_BONUS_UI_Built",stage.DisplayName);
            m_View.Progress.text=BbxCommon.LocApi.GetLocText("CROWN_BONUS_UI_Progress",m_Completed+1,m_Total);
            m_View.Source.text=BbxCommon.LocApi.GetLocText("CROWN_BONUS_UI_Source",CrownUnitBonusUiText.Source(state,source));
            m_View.Effect.text=CrownUnitBonusUiText.Effects(stage);m_View.Icon.sprite=ResourceApi.LoadSprite(CrownUnitBonusRules.Icon(kind));
            m_View.SourcePreviewIcon.sprite=m_View.Icon.sprite;
            m_View.SourcePreviewTitle.text=BbxCommon.LocApi.GetLocText("CROWN_BONUS_UI_FromBuilding",stage.DisplayName);
            CrownUnitBonusRules.FillRoster(state.Armies[state.CurrentPlayer].Info.Faction,m_Roster);
            CrownUiText.SortRoster(m_Roster,state.Armies[state.CurrentPlayer].Info.Faction);
            m_View.Rows.ModifyCount<CrownUnitBonusRowController>(m_Roster.Count);
            var content=(RectTransform)m_View.Rows.transform;float top=4;int index=0;
            for(int tier=1;tier<=3;tier++)
            {
                var label=m_View.TierLabels[tier-1];label.text=CrownUiText.BaseName(state.Armies[state.CurrentPlayer].Info.Faction,tier);
                label.rectTransform.anchoredPosition=new Vector2(0,-top-22);top+=48;
                foreach(var unit in m_Roster)
                    if(unit.Tier==tier)
                    {
                        var row=m_View.Rows.GetItem<CrownUnitBonusRowController>(index++);
                        row.Bind(m_Battle,state.CurrentPlayer,unit,source,m_Unit,Select);top+=84;
                    }
            }
            content.sizeDelta=new Vector2(424,top+12);top=4;index=0;
            for(int tier=1;tier<=3;tier++)
            {
                top+=48;
                foreach(var unit in m_Roster)if(unit.Tier==tier){m_View.Rows.GetItem<CrownUnitBonusRowController>(index++).SetPosition(new Vector2(0,-top-42));top+=84;}
            }
            var selected=m_Unit==null?null:DataApi.GetData<CrownUnitCsvData>(m_Unit);
            m_View.Portrait.enabled=selected!=null;
            m_View.UnitName.text=selected?.DisplayName??BbxCommon.LocApi.GetLocText("CROWN_BONUS_UI_Choose");
            m_View.Before.gameObject.SetActive(selected!=null);m_View.After.gameObject.SetActive(selected!=null);
            m_View.BeforeCount.text=m_View.AfterCount.text=string.Empty;
            m_View.Preview.text=selected==null?BbxCommon.LocApi.GetLocText("CROWN_BONUS_UI_Choose"):BbxCommon.LocApi.GetLocText("CROWN_BONUS_UI_Applies",CrownUnitBonusUiText.Effects(stage));
            string problem=selected==null?BbxCommon.LocApi.GetLocText("CROWN_BONUS_UI_Choose"):CrownUnitBonusRules.CandidateProblem(state,source,m_Unit);
            if(selected!=null)
            {
                m_View.Portrait.sprite=ResourceApi.LoadSprite(selected.PortraitKey);CrownPlayerColors.Apply(m_View.Portrait,CrownPlayerColors.ForPlayer(state,state.CurrentPlayer));
                int used=CrownUnitBonusRules.Used(state,state.CurrentPlayer,m_Unit),capacity=CrownUnitBonusRules.Capacity(state,state.CurrentPlayer,m_Unit);
                m_View.BeforeCount.text=used+"/"+capacity;m_View.AfterCount.text=(used+1)+"/"+capacity;
                CrownUnitBonusSlotController.Populate(m_View.Before,m_View.BeforeScroll,m_Battle,state.CurrentPlayer,m_Unit);
                CrownUnitBonusSlotController.Populate(m_View.After,m_View.AfterScroll,m_Battle,state.CurrentPlayer,m_Unit,problem==null?source:null);
            }
            m_View.Reason.text=problem??BbxCommon.LocApi.GetLocText("CROWN_BONUS_UI_Ready");
            m_View.Reason.color=problem==null?new Color(.16f,.35f,.10f):new Color(.48f,.23f,.10f);
            m_View.Confirm.interactable=problem==null && m_Battle.Commands.Count==0 && m_SubmittedRevision!=state.Revision && state.Phase==CrownPhase.Ready;
        }
        private void Select(string id)
        {
            if(m_Battle.Commands.Count>0)return;
            m_Unit=id;Refresh();
            var state=m_Battle.State;var source=CrownBoardRules.Building(state,m_Source);
            Debug.Log("[CrownFlow] bonus-ui candidate source="+m_Source+" unit="+id+" reason="+(CrownUnitBonusRules.CandidateProblem(state,source,id)??"legal")+" slots="+CrownUnitBonusRules.Used(state,state.CurrentPlayer,id)+"/"+CrownUnitBonusRules.Capacity(state,state.CurrentPlayer,id));
        }
        private void Confirm()
        {
            if(!OwnsTurn())return;
            var state=m_Battle.State;var source=CrownUnitBonusRules.Pending(state,state.CurrentPlayer);
            if(source?.Id!=m_Source || m_Unit==null || state.Phase!=CrownPhase.Ready || m_Battle.Commands.Count>0 || m_SubmittedRevision==state.Revision ||
                CrownUnitBonusRules.CandidateProblem(state,source,m_Unit)!=null)return;
            m_SubmittedRevision=state.Revision;
            m_Battle.Commands.Enqueue(new CrownAction{Kind=CrownActionKind.AssignUnitBonus,Player=state.CurrentPlayer,Revision=state.Revision,Building=m_Source,RecruitId=m_Unit});
            m_View.Confirm.interactable=false;
            Debug.Log("[CrownFlow] bonus-ui confirm source="+m_Source+" unit="+m_Unit+" revision="+state.Revision);
        }
        protected override void OnCrownUpdate(float deltaTime)
        {
            if(!OwnsTurn()){Hide();return;}
            var state=m_Battle.State;
            if(CrownUnitBonusRules.Pending(state,state.CurrentPlayer)?.Id!=m_Source)Refresh();

        }
        protected override void OnCrownDestroy(){layerLease?.Dispose();layerLease=null;}
        protected override void OnUiHide()
        {
            layerLease?.Dispose();layerLease=null;
            UiApi.GetUiController<CrownUnitBonusTooltipController>()?.Hide();
            m_View.Rows.ClearItems();m_View.Before.ClearItems();m_View.After.ClearItems();m_Roster.Clear();
            if(m_Battle!=null)m_Battle.UiBlockers=Mathf.Max(0,m_Battle.UiBlockers-1);
            m_Battle=null;m_Source=m_Unit=null;
            Debug.Log("[CrownFlow] bonus-ui mandatory closed");
        }
    }
}
