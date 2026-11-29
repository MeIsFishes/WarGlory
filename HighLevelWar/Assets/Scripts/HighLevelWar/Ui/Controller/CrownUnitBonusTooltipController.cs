using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownUnitBonusTooltipController : CrownUiControllerBase<CrownUnitBonusTooltipView>
    {
        private UiLayerLease layerLease;
        private CrownBattleComponent m_Battle;
        private RectTransform m_Anchor;
        private string m_Source,m_Unit;
        private int m_Player;
        private ListenableItemListener m_Changed,m_Invalid;
        protected override void InitListeners()
        {
            m_Changed=ModelWrapper.CreateVariableDirtyListener<int>(EControllerLifeCycle.Show,_=>Refresh());
            m_Invalid=ModelWrapper.CreateVariableInvalidListener(EControllerLifeCycle.Show,Hide);
        }
        public void Open(RectTransform anchor,CrownBattleComponent battle,string source,string unit,int player)
        {
            if(IsShown() && m_Anchor==anchor && m_Source==source && m_Unit==unit && m_Player==player)return;
            if(IsShown())Hide();
            m_Anchor=anchor;m_Battle=battle;m_Source=source;m_Unit=unit;m_Player=player;Show();
        }
        public void CloseFor(RectTransform anchor){if(m_Anchor==anchor)Hide();}
        internal RectTransform VisiblePanelFor(RectTransform owner)=>
            IsShown() && owner!=null && m_Anchor!=null && m_Anchor.gameObject.activeInHierarchy && m_Anchor.IsChildOf(owner)?m_View.Panel:null;
        protected override void OnCrownShow()
        {
            layerLease?.Dispose();layerLease=UiLayerLease.Acquire(transform,priority:110);m_Changed.RebindTarget(m_Battle?.Changed);m_Invalid.RebindTarget(m_Battle?.Changed);Refresh();
        }
        private void Refresh()
        {
            var state=m_Battle?.State;var source=state==null?null:CrownBoardRules.Building(state,m_Source);
            var stage=CrownUnitBonusRules.CurrentStage(state,source);
            if(source==null || stage==null || source.Owner!=m_Player || !CrownObserver.IsLocal(state,m_Player) || !string.IsNullOrEmpty(source.AssignedBonusUnitId) && source.AssignedBonusUnitId!=m_Unit){Hide();return;}
            var kind=CrownUnitBonusRules.Kind(CrownSettlementConstructionRules.Definition(state,source));
            m_View.Icon.sprite=ResourceApi.LoadSprite(CrownUnitBonusRules.Icon(kind));
            m_View.Title.text=CrownUnitBonusRules.Name(kind)+" "+BbxCommon.LocApi.GetLocText("CROWN_BONUS_UI_Level",stage.Level);
            m_View.Effect.text=CrownUnitBonusUiText.Effects(stage);
            m_View.Source.text=BbxCommon.LocApi.GetLocText("CROWN_BONUS_UI_Source",CrownUnitBonusUiText.Source(state,source));
            m_View.Target.text=BbxCommon.LocApi.GetLocText("CROWN_BONUS_UI_Target",DataApi.GetData<CrownUnitCsvData>(m_Unit)?.DisplayName??string.Empty);
            m_View.Note.text=BbxCommon.LocApi.GetLocText(kind==ECrownUnitBonusKind.Health?"CROWN_BONUS_UI_HealthNote":"CROWN_BONUS_UI_Persistent");
            float sourceHeight=Mathf.Max(52,m_View.Source.GetPreferredValues(m_View.Source.text,420,0).y+8);
            m_View.Source.rectTransform.sizeDelta=new Vector2(420,sourceHeight);
            float height=348+sourceHeight;m_View.Panel.sizeDelta=new Vector2(520,height);
            m_View.Title.rectTransform.anchoredPosition=new Vector2(72,height*.5f-76);
            m_View.Icon.rectTransform.anchoredPosition=new Vector2(-150,height*.5f-110);
            m_View.Effect.rectTransform.anchoredPosition=new Vector2(72,height*.5f-132);
            m_View.Source.rectTransform.anchoredPosition=new Vector2(0,height*.5f-194-sourceHeight*.5f);
            m_View.Target.rectTransform.anchoredPosition=new Vector2(0,height*.5f-194-sourceHeight-30);
            m_View.Note.rectTransform.anchoredPosition=new Vector2(0,-height*.5f+64);
            Position();
            Debug.Log("[CrownFlow] bonus-ui tooltip source="+m_Source+" level="+stage.Level+" effect="+m_View.Effect.text+" unit="+m_Unit);
        }
        private void Position()
        {
            if(m_Anchor==null)return;
            var canvas=transform.GetComponentInParent<Canvas>();var viewport=UiCanvasViewport.GetContentRoot(canvas.gameObject);
            var parent=(RectTransform)m_View.Panel.parent;
            var lower=parent.InverseTransformPoint(viewport.TransformPoint(viewport.rect.min));
            var upper=parent.InverseTransformPoint(viewport.TransformPoint(viewport.rect.max));
            var board=UiApi.GetUiController<CrownBoardController>();
            var anchor=board?.BattleTooltipAnchor(m_Anchor,parent);
            float w=m_View.Panel.rect.width,h=m_View.Panel.rect.height;
            if(anchor.HasValue)
            {
                const float gap=CrownBoardController.BattleMessageDropdownGap;
                float scale=Mathf.Min(1f,Mathf.Min((upper.x-anchor.Value.x-gap)/w,
                    (anchor.Value.y-lower.y-CrownBoardController.BattleMessageBottomSpace)/h));
                m_View.Panel.localScale=Vector3.one*scale;
                m_View.Panel.anchoredPosition=anchor.Value+(new Vector2(w,-h)*.5f-board.PanelTopLeftInset(m_View.Panel))*scale;
                return;
            }
            m_View.Panel.localScale=Vector3.one;
            var point=parent.InverseTransformPoint(m_Anchor.TransformPoint(new Vector3(m_Anchor.rect.xMax,m_Anchor.rect.center.y,0)));
            float x=point.x+12+w*.5f;
            if(x+w*.5f>upper.x-16)x=point.x-m_Anchor.rect.width-12-w*.5f;
            // Keep right-side end-turn controls and the top resource bar clear.
            float right=upper.x-196;
            m_View.Panel.anchoredPosition=new Vector2(Mathf.Clamp(x,lower.x+w*.5f+16,right-w*.5f),
                Mathf.Clamp(point.y,lower.y+h*.5f+20,upper.y-(board?.ResourceBarHeight??0)-h*.5f-12));
        }
        public bool ContainsPointer()
        {
            if(!IsShown())return false;
            var canvas=transform.GetComponentInParent<Canvas>();
            return RectTransformUtility.RectangleContainsScreenPoint(m_View.Panel,Input.mousePosition,canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera);
        }
        protected override void OnCrownUpdate(float deltaTime)
        {if(m_Anchor==null || !m_Anchor.gameObject.activeInHierarchy){Hide();return;}Position();}
        protected override void OnCrownDestroy(){layerLease?.Dispose();layerLease=null;}
        protected override void OnUiHide(){layerLease?.Dispose();layerLease=null;m_Anchor=null;m_Battle=null;m_Source=m_Unit=null;}
    }
}
