using System.Collections.Generic;
using System.Text;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownUnitOverviewController : CrownDropdownControllerBase<CrownUnitOverviewView>
    {
        private CrownBattleComponent m_Battle;
        private ListenableItemListener m_Changed,m_Invalid;
        private RectTransform m_Trigger;
        private int m_Player;
        private readonly List<CrownUnitCsvData> m_Roster=new();
        protected override void InitListeners()
        {
            m_Changed=ModelWrapper.CreateVariableDirtyListener<int>(EControllerLifeCycle.Show,_=>Refresh());
            m_Invalid=ModelWrapper.CreateVariableInvalidListener(EControllerLifeCycle.Show,Hide);
        }
        public void Open(CrownBattleComponent battle,RectTransform trigger)
        {
            if(IsShown()){if(Dropdown.IsClosing)Dropdown.Open();else Dismiss();return;}
            m_Battle=battle;m_Trigger=trigger;m_Player=CrownObserver.Player(battle.State);Show();
        }
        protected override void OnDropdownShow()
        {
            transform.SetAsLastSibling();
            m_Battle.UiBlockers++;m_Battle.NonPausingUiBlockers++;
            m_Changed.RebindTarget(m_Battle.Changed);m_Invalid.RebindTarget(m_Battle.Changed);
            Refresh();m_View.Scroll.verticalNormalizedPosition=1;Layout();
            Debug.Log("[CrownFlow] bonus-ui overview opened player="+m_Player);
        }
        private void Refresh()
        {
            var state=m_Battle?.State;
            if(state==null || CrownObserver.Player(state)!=m_Player || !CrownObserver.IsLocal(state,m_Player)){Hide();return;}
            float scroll=m_View.Scroll.verticalNormalizedPosition;
            var faction=state.Armies[m_Player].Info.Faction;
            m_View.Title.text=BbxCommon.LocApi.GetLocText("CROWN_BONUS_UI_Overview",CrownFactionCsvData.Get(faction).DisplayName);
            CrownUnitBonusRules.FillRoster(faction,m_Roster);CrownUiText.SortRoster(m_Roster,faction);
            m_View.Groups.ModifyCount<CrownUnitBonusGroupController>(3);
            float height=0;for(int tier=1;tier<=3;tier++)height+=CrownUnitBonusGroupController.Height(m_Roster,tier);
            m_View.Scroll.content.sizeDelta=new Vector2(940,height);
            // UiList's wrappers use the content's final top edge for placement.
            float top=0;for(int tier=1;tier<=3;tier++)top+=m_View.Groups.GetItem<CrownUnitBonusGroupController>(tier-1).Bind(m_Battle,m_Player,tier,m_Roster,top);
            m_View.Scroll.verticalNormalizedPosition=scroll;
            var log=SimplePool<StringBuilder>.Alloc();
            try
            {
                foreach(var unit in m_Roster)log.Append(unit.Id).Append(":T").Append(unit.Tier).Append(':').Append(CrownUnitBonusRules.Used(state,m_Player,unit.Id)).Append('/').Append(CrownUnitBonusRules.Capacity(state,m_Player,unit.Id)).Append(unit.Tier>CrownEconomyRules.HeadquartersTier(state,m_Player)?":locked;":";");
                Debug.Log("[CrownFlow] bonus-ui overview roster player="+m_Player+" faction="+faction+" height="+height+" units="+log);
            }
            finally{log.CollectToPool();}
        }
        private void Layout()
        {
            var canvas=transform.GetComponentInParent<Canvas>();var root=UiCanvasViewport.GetContentRoot(canvas.gameObject);
            var parent=(RectTransform)m_View.Panel.parent;
            float top=root.rect.yMax-UiApi.GetUiController<CrownBoardController>().ResourceBarHeight-8;
            float height=Mathf.Min(872,root.rect.height-UiApi.GetUiController<CrownBoardController>().ResourceBarHeight-32);
            var point=parent.InverseTransformPoint(root.TransformPoint(new Vector3(root.rect.xMin+520,top-height*.5f,0)));
            m_View.Panel.sizeDelta=new Vector2(1000,height);Dropdown.Apply(m_View.Panel,point);
            m_View.Paper.sizeDelta=new Vector2(966,height-108);
            m_View.Scroll.viewport.sizeDelta=new Vector2(948,height-108);m_View.Scroll.viewport.anchoredPosition=new Vector2(0,-38);
            m_View.Title.rectTransform.anchoredPosition=new Vector2(0,height*.5f-47);
        }
        protected override void OnCrownUpdate(float deltaTime)
        {
            if(m_Battle?.State==null || m_Battle.UiBlockers>m_Battle.NonPausingUiBlockers || CrownObserver.Player(m_Battle.State)!=m_Player){Hide();return;}
            Layout();
            var canvas=transform.GetComponentInParent<Canvas>();var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            var tooltip=UiApi.GetUiController<CrownUnitBonusTooltipController>();
            bool inside=RectTransformUtility.RectangleContainsScreenPoint(m_View.Panel,Input.mousePosition,camera) ||
                m_Trigger!=null && RectTransformUtility.RectangleContainsScreenPoint(m_Trigger,Input.mousePosition,camera) || (tooltip?.ContainsPointer()??false);
            if(Dropdown.Update(deltaTime,inside,false,CrownPreferences.Pressed(CrownHotkey.Cancel),Input.GetMouseButtonDown(0)))Hide();
            else Layout();
        }
        protected override void OnDropdownHide()
        {
            CrownDropdownController.Restore(m_View.Panel);UiApi.GetUiController<CrownUnitBonusTooltipController>()?.Hide();m_View.Groups.ClearItems();m_Roster.Clear();
            if(m_Battle!=null){m_Battle.UiBlockers=Mathf.Max(0,m_Battle.UiBlockers-1);m_Battle.NonPausingUiBlockers=Mathf.Max(0,m_Battle.NonPausingUiBlockers-1);}
            m_Battle=null;m_Trigger=null;Debug.Log("[CrownFlow] bonus-ui overview closed");
        }
    }
}
