using System.Collections.Generic;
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
        private readonly List<ECrownUnitBonusKind> m_Bonuses=new();
        protected override void InitListeners()
        {
            m_Changed=ModelWrapper.CreateVariableDirtyListener<int>(EControllerLifeCycle.Show,_=>Refresh());
            m_Invalid=ModelWrapper.CreateVariableInvalidListener(EControllerLifeCycle.Show,Hide);
        }
        public void Open(CrownBattleComponent battle,RectTransform trigger)
        {
            if(IsShown()){Dropdown.Open();return;}
            m_Battle=battle;m_Trigger=trigger;m_Player=CrownObserver.PanelPlayer(battle.State);Show();
        }
        protected override void OnDropdownShow()
        {
            transform.SetAsLastSibling();
            m_Battle.UiBlockers++;m_Battle.NonPausingUiBlockers++;
            m_Changed.RebindTarget(m_Battle.Changed);m_Invalid.RebindTarget(m_Battle.Changed);
            Refresh();m_View.Scroll.verticalNormalizedPosition=1;Layout();
        }
        private void Refresh()
        {
            var state=m_Battle?.State;
            if(state==null || CrownObserver.PanelPlayer(state)!=m_Player || !CrownObserver.IsLocal(state,m_Player)){Hide();return;}
            float scroll=m_View.Scroll.verticalNormalizedPosition;
            var faction=state.Armies[m_Player].Info.Faction;
            CrownUiText.FillRoster(faction,m_Roster);CrownUiText.SortRoster(m_Roster,faction);
            m_View.Groups.ModifyCount<CrownUnitBonusGroupController>(3);
            float bonusHeight=RefreshBonuses(state);
            float height=bonusHeight;for(int tier=1;tier<=3;tier++)height+=CrownUnitBonusGroupController.Height(m_Roster,tier);
            m_View.Scroll.content.sizeDelta=new Vector2(940,height);
            // UiList's wrappers use the content's final top edge for placement.
            float top=bonusHeight;for(int tier=1;tier<=3;tier++)top+=m_View.Groups.GetItem<CrownUnitBonusGroupController>(tier-1).Bind(m_Battle,m_Player,tier,m_Roster,top);
            m_View.Scroll.verticalNormalizedPosition=scroll;
        }
        private float RefreshBonuses(CrownBattleState state)
        {
            m_Bonuses.Clear();
            foreach(var site in state.Buildings)
            {
                if(site.Owner!=m_Player || site.CompletedConstruction.Count==0)continue;
                var definition=CrownBoardRules.Map(state).Buildings.Find(item=>item.Id==site.Id);
                var kind=definition?.SettlementMenu?.BonusKind??ECrownUnitBonusKind.None;
                if(kind!=ECrownUnitBonusKind.None)m_Bonuses.Add(kind);
            }
            m_Bonuses.Sort();
            var list=m_View.BonusIcons;
            var rect=(RectTransform)list.transform;
            var slot=list.ConstantSlotSize;
            int columns=Mathf.Max(1,Mathf.FloorToInt(rect.rect.width/slot.x));
            float height=Mathf.CeilToInt((float)m_Bonuses.Count/columns)*slot.y;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);
            m_View.BonusBar.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height+8);
            m_View.BonusBar.gameObject.SetActive(m_Bonuses.Count>0);
            list.ModifyCount<CrownGlobalBonusIconController>(m_Bonuses.Count);
            for(int i=0;i<m_Bonuses.Count;i++)
                list.GetItem<CrownGlobalBonusIconController>(i).Bind(m_Bonuses[i]);
            return m_Bonuses.Count>0?height+12:0;
        }
        internal void Preview(string unitId,CrownUnitBonusRowController row)
        {
            if(!IsShown() || Dropdown.IsClosing || unitId==null)return;
            UiApi.GetUiController<CrownHeroPreviewController>().Open(m_Battle,m_View.Panel,unitId,m_Player,(RectTransform)row.transform,row);
        }
        private void Layout()
        {
            var board=UiApi.GetUiController<CrownBoardController>();
            var parent=(RectTransform)m_View.SlideClip.parent;
            float scale=Mathf.Clamp((parent.rect.width-48)/(m_View.Panel.rect.width+CrownHeroPreviewController.Width),.1f,1);
            LayoutDropdown(Dropdown,m_View.Panel,board?.ResourceBar,m_View.SlideClip,scale:scale,
                above:board?.UnitInfoVisibleTop,bottomInset:board?.PanelFrameInset(m_View.Panel)??0,maxHeight:872);
        }
        protected override void OnCrownUpdate(float deltaTime)
        {
            if(m_Battle?.State==null || m_Battle.UiBlockers>m_Battle.NonPausingUiBlockers || CrownObserver.PanelPlayer(m_Battle.State)!=m_Player){Hide();return;}
            Layout();
            var canvas=transform.GetComponentInParent<Canvas>();var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            var preview=UiApi.GetUiController<CrownHeroPreviewController>();
            var point=UiApi.PointerScreenPosition;
            bool inside=RectTransformUtility.RectangleContainsScreenPoint(m_View.Panel,point,camera) ||
                m_Trigger!=null && RectTransformUtility.RectangleContainsScreenPoint(m_Trigger,point,camera) ||
                preview.ContainsPointerFor(m_View.Panel,camera);
            if(CrownPreferences.Pressed(CrownHotkey.Cancel))
            {
                if(preview.CancelFor(m_View.Panel))return;
                Dismiss();
            }
            if(!inside && !Dropdown.OpenedThisFrame && Input.GetMouseButtonDown(0))Dismiss();
            if(Dropdown.Update(deltaTime))Hide();
            else Layout();
        }
        protected override void OnDropdownHide()
        {
            UiApi.GetUiController<CrownHeroPreviewController>()?.CloseFor(m_View.Panel);
            m_Changed.RebindTarget(null);
            m_Invalid.RebindTarget(null);
            CrownDropdownController.Restore(m_View.Panel);m_View.Groups.ClearItems();m_View.BonusIcons.ClearItems();m_Roster.Clear();m_Bonuses.Clear();
            if(m_Battle!=null){m_Battle.UiBlockers=Mathf.Max(0,m_Battle.UiBlockers-1);m_Battle.NonPausingUiBlockers=Mathf.Max(0,m_Battle.NonPausingUiBlockers-1);}
            m_Battle=null;m_Trigger=null;
        }
    }
}
