using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownUnitBonusRowController : CrownUiControllerBase<CrownUnitBonusRowView>
    {
        private string m_Id;
        protected override void OnCrownInit()
        {
            m_View.Focus.Changed=active=>{if(active)Preview();};
            m_View.Hover.AddCallback(EUiEvent.PointerEnter,_=>Preview());
            m_View.Hover.AddCallback(EUiEvent.PointerClick,e=>
            {
                if(!e.dragging && e.button==UnityEngine.EventSystems.PointerEventData.InputButton.Left)
                    Preview();
            });
            m_View.Recruit.onClick.AddListener(()=>UiApi.GetUiController<CrownBoardController>()?.BeginRecruitPlacement(m_Id));
        }
        private void Preview()
        {
            if(m_Id!=null)UiApi.GetUiController<CrownUnitOverviewController>()?.Preview(m_Id,this,(RectTransform)m_View.Hover.transform);
        }
        internal void SetPreviewed(bool selected)
        {
            m_View.Background.color=selected?new Color(.89f,.68f,.31f,.44f):new Color(.5f,.4f,.2f,.04f);
        }
        public void Bind(CrownBattleComponent battle,int player,CrownUnitCsvData unit,bool showDivider)
        {
            if(m_Id!=unit.Id)
            {
                m_View.Hover.CancelHover();
                SetPreviewed(false);
                m_Id=unit.Id;
            }
            var state=battle.State;
            bool locked=unit.Tier>CrownEconomyRules.HeadquartersTier(state,player);
            m_View.Background.sprite=null;
            m_View.Portrait.sprite=ResourceApi.LoadSprite(CrownUnitPortrait.AvatarKey(unit.Id));
            m_View.Portrait.color=locked?new Color(.56f,.56f,.56f):Color.white;
            m_View.Name.text=unit.DisplayName;
            m_View.Name.color=CrownUiColors.Ink;
            m_View.Reason.text=locked?LocApi.GetLocText("CROWN_BONUS_Locked",unit.Tier):string.Empty;
            m_View.Reason.color=new Color(.44f,.30f,.19f);
            m_View.Divider.gameObject.SetActive(showDivider);
            m_View.Recruit.interactable=!locked && player==state.CurrentPlayer &&
                state.Phase==CrownPhase.Ready && state.Winner==-2 && CrownObserver.CanControl(state);
            var stats=CrownAttributeRules.ForPlayer(state,player,unit.Id);
            SetPrice(0,stats.Food);
            SetPrice(1,stats.Gold);
            SetPrice(2,CrownFactionCsvData.Get(state.Armies[player].Info.Faction).UsesTribute?unit.Tribute:0);
        }
        private void SetPrice(int index,int amount)
        {
            var price=m_View.Prices[index];
            price.transform.parent.gameObject.SetActive(amount>0);
            if(amount>0)price.text=amount.ToString();
        }
        public void SetPosition(Vector2 position)=>CrownUnitBonusUiText.Position(this,m_View,position);
        protected override void OnUiClose()
        {
            m_View.Hover.CancelHover();
            m_Id=null;
        }
    }
}
