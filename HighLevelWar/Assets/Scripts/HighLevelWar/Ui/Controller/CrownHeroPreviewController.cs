using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;

namespace HighLevelWar
{
    // Both dropdowns share the existing battle preview slot. Only its owner can dismiss it.
    public sealed class CrownHeroPreviewController : CrownRecruitDetailController<CrownHeroPreviewView>
    {
        public const float Width=840;
        private CrownBattleComponent m_Battle;
        private ListenableItemListener m_Changed;
        private RectTransform m_Menu,m_Source;
        private CrownDetailFade fade;
        private string m_UnitId;
        private int m_Player;
        private CrownUnitBonusRowController m_Row;

        protected override void InitListeners()=>
            m_Changed=ModelWrapper.CreateVariableDirtyListener<int>(EControllerLifeCycle.Show,_=>Refresh());

        internal void Open(CrownBattleComponent battle,RectTransform menu,string unitId,int player,RectTransform source,CrownUnitBonusRowController row=null)
        {
            if(battle?.State==null || player!=CrownObserver.PanelPlayer(battle.State) ||
                !CrownObserver.IsLocal(battle.State,player) || menu==null || !menu.gameObject.activeInHierarchy)return;
            if(IsShown() && (m_Battle!=battle || m_Player!=player || m_Menu!=menu))Hide();
            if(IsShown())
            {
                if(m_UnitId==unitId && m_Row==row && m_Source==source)return;
                CloseDetailHover();
                m_Row?.SetPreviewed(false);
            }
            m_Battle=battle;
            m_Menu=menu;m_Source=source;
            m_UnitId=unitId;
            m_Player=player;
            m_Row=row;
            if(IsShown())BindTarget();else Show();
        }

        protected override void OnCrownShow()
        {
            m_Changed.RebindTarget(m_Battle.Changed);
            transform.SetAsLastSibling();
            BindTarget();
        }

        private void BindTarget()
        {
            fade.Begin(m_View.Fade);
            m_Row?.SetPreviewed(true);
            m_View.DetailScroll.StopMovement();
            Refresh();
            m_View.DetailScroll.verticalNormalizedPosition=1;
        }

        private void Refresh()
        {
            var state=m_Battle?.State;
            if(state==null || CrownObserver.PanelPlayer(state)!=m_Player || !CrownObserver.IsLocal(state,m_Player))
            {Hide();return;}
            var stats=CrownAttributeRules.ForPlayer(state,m_Player,m_UnitId);
            if(stats==null){Hide();return;}
            var hero=CrownHeroRules.Definition(m_UnitId);
            // An ordinary roster row has no chosen settlement yet. Match its base prices.
            var home=hero==null?null:CrownTechnologyRules.Headquarters(state,m_Player);
            BindDetails(state,m_Player,home,stats,hero);
            string status=string.Empty;
            if(hero!=null)
            {
                status=!CrownObserver.CanOrderFromPanel(state) || state.Phase!=CrownPhase.Ready
                    ?LocApi.GetLocText("CROWN_HERO_READ_ONLY")
                    :string.Join(" · ",CrownEconomyRules.RecruitProblems(state,home,stats,choosePlacement:true));
            }
            else
            {
                int tier=DataApi.GetData<CrownUnitCsvData>(m_UnitId).Tier;
                if(tier>CrownEconomyRules.HeadquartersTier(state,m_Player))status=LocApi.GetLocText("CROWN_BONUS_Locked",tier);
            }
            m_View.Status.text=status;
            m_View.Status.gameObject.SetActive(status.Length>0);
            float extra=status.Length==0?0:Mathf.Ceil(m_View.Status.GetPreferredValues(status,780,0).y)+8;
            m_View.Status.rectTransform.sizeDelta=new Vector2(780,extra);
            m_View.Status.rectTransform.anchoredPosition=new Vector2(0,78+extra*.5f);
            m_View.DetailScroll.viewport.offsetMin=new Vector2(-410,78+extra);
            Position();
        }

        internal RectTransform VisiblePanelFor(RectTransform menu)=>IsShown() && menu!=null && menu==m_Menu?m_View.Panel:null;
        internal RectTransform ActiveTooltip=>IsShown()?UiApi.GetUiController<CrownAttributeTooltipController>()?.VisiblePanelFor(m_View.Panel):null;

        internal void CloseFor(RectTransform menu)
        {
            if(VisiblePanelFor(menu)!=null)Hide();
        }

        internal bool CancelFor(RectTransform menu)
        {
            if(VisiblePanelFor(menu)==null)return false;
            if(ActiveTooltip!=null)CloseDetailHover();
            else Hide();
            return true;
        }

        internal bool ContainsPointerFor(RectTransform menu,Camera camera)
        {
            if(VisiblePanelFor(menu)==null)return false;
            if(UiApi.GetUiController<CrownAttributeTooltipController>()?.ContainsPointerFor(m_View.Panel)==true)return true;
            var panel=m_View.Panel;
            // Include the narrow gap from the list to the paper, without blocking the map.
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(panel,UiApi.PointerScreenPosition,camera,out var point))return false;
            var bounds=panel.rect;
            bounds.xMin=panel.InverseTransformPoint(menu.TransformPoint(menu.rect.max)).x;
            return bounds.Contains(point);
        }

        private void Position()
        {
            var panel=m_View.Panel;
            var parent=(RectTransform)panel.parent;
            var bounds=parent.rect;
            const float gap=CrownBoardController.BattleMessageDropdownGap;
            var board=UiApi.GetUiController<CrownBoardController>();
            Vector2 start=board?.BattleTooltipAnchor(m_Menu,parent) ??
                (Vector2)parent.InverseTransformPoint(m_Menu.TransformPoint(m_Menu.rect.max))+Vector2.right*gap;
            float scale=Mathf.Min(m_Menu.lossyScale.x/parent.lossyScale.x,Mathf.Max(.01f,(bounds.xMax-start.x-gap)/Width));
            var inset=board?.PanelTopLeftInset(panel)??Vector2.zero;
            start-=inset*scale;
            float room=(start.y-bounds.yMin-CrownBoardController.BattleMessageBottomSpace)/scale;
            // Keep portrait and type sizes stable. Long entries consume scroll space.
            float preferred=m_View.DetailContent.rect.height-m_View.DetailScroll.viewport.sizeDelta.y+12;
            float height=Mathf.Min(preferred,Mathf.Clamp(room,240,872));
            if(!Mathf.Approximately(panel.rect.height,height))panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);
            panel.localScale=Vector3.one*scale;
            panel.anchoredPosition=start-bounds.center+new Vector2(Width,-height)*(.5f*scale);
        }

        protected override void OnCrownUpdate(float deltaTime)
        {
            if(m_Menu==null || !m_Menu.gameObject.activeInHierarchy || m_Battle?.State==null ||
                CrownObserver.PanelPlayer(m_Battle.State)!=m_Player || m_Battle.UiBlockers>m_Battle.NonPausingUiBlockers)
            {Hide();return;}
            if(m_Source==null || !m_Source.gameObject.activeInHierarchy){Hide();return;}
            Position();
            var canvas=m_View.GetComponentInParent<Canvas>();
            var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            bool inside=CrownDetailFade.Focused(m_Source) || ContainsPointerFor(m_Menu,camera) ||
                (RectTransformUtility.RectangleContainsScreenPoint(m_Source,UiApi.PointerScreenPosition,camera) &&
                 RectTransformUtility.RectangleContainsScreenPoint(m_Menu,UiApi.PointerScreenPosition,camera));
            if(fade.Finished(m_View.Fade,inside,deltaTime))Hide();
        }

        protected override void OnUiHide()
        {
            m_Changed.RebindTarget(null);
            ClearDetails();
            m_Row?.SetPreviewed(false);
            m_Row=null;
            m_Battle=null;
            m_Menu=null;m_Source=null;
            m_UnitId=null;
        }
    }
}
