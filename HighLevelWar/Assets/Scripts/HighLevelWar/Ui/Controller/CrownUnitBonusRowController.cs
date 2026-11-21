using System;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownUnitBonusRowController : CrownUiControllerBase<CrownUnitBonusRowView>
    {
        private string m_Id;
        private Action<string> m_Selected;
        public int Tier {get;private set;}
        protected override void OnCrownInit()
        {
            m_View.Select.onClick.AddListener(()=>m_Selected?.Invoke(m_Id));
            m_View.Recruit.onClick.AddListener(()=>UiApi.GetUiController<CrownBoardController>()?.BeginRecruitPlacement(m_Id));
        }
        public void Bind(CrownBattleComponent battle,int player,CrownUnitCsvData unit,CrownBuildingState source,string selected,Action<string> choose,string constructionStageId=null,bool showDivider=true)
        {
            m_Id=unit.Id;Tier=unit.Tier;m_Selected=choose;bool assignment=source!=null;
            var state=battle.State;bool locked=unit.Tier>CrownEconomyRules.HeadquartersTier(state,player);
            string problem=assignment?CrownUnitBonusRules.CandidateProblem(state,source,unit.Id,constructionStageId):locked?BbxCommon.LocApi.GetLocText("CROWN_BONUS_Locked",unit.Tier):null;
            var root=(RectTransform)m_View.transform;root.sizeDelta=new Vector2(assignment?384:660,assignment?84:104);
            m_View.Background.rectTransform.sizeDelta=root.sizeDelta;
            m_View.Background.sprite=assignment?ResourceApi.LoadSprite("Crown_UI_Panel"):null;
            m_View.Background.color=assignment?(selected==unit.Id?new Color(.22f,.34f,.48f):new Color(.10f,.18f,.28f)):new Color(.5f,.4f,.2f,.04f);
            m_View.Selection.enabled=assignment && selected==unit.Id;
            m_View.Portrait.sprite=ResourceApi.LoadSprite(assignment?unit.PortraitKey:CrownUnitPortrait.AvatarKey(unit.Id));
            if(assignment)CrownPlayerColors.Apply(m_View.Portrait,CrownPlayerColors.ForPlayer(state,player));
            else m_View.Portrait.material=null;
            m_View.Portrait.rectTransform.sizeDelta=assignment?new Vector2(72,78):new Vector2(84,88);
            m_View.Portrait.color=problem==null?Color.white:new Color(.56f,.56f,.56f);
            m_View.Portrait.rectTransform.anchoredPosition=new Vector2(assignment?-150:-286,0);
            m_View.Name.rectTransform.anchoredPosition=assignment
                ?new Vector2(38,problem==null?0:20)
                :new Vector2(-126,locked?28:17);
            m_View.Name.rectTransform.sizeDelta=assignment?new Vector2(248,40):new Vector2(238,36);
            m_View.Name.text=unit.DisplayName;m_View.Name.color=assignment?CrownUiColors.Text:CrownUiColors.Ink;
            m_View.Reason.text=problem??string.Empty;
            m_View.Reason.rectTransform.anchoredPosition=assignment?new Vector2(38,-23):new Vector2(-126,-37);
            m_View.Reason.rectTransform.sizeDelta=assignment?new Vector2(248,38):new Vector2(238,20);
            m_View.Reason.color=assignment?new Color(.94f,.69f,.44f):new Color(.44f,.30f,.19f);
            m_View.Divider.gameObject.SetActive(assignment || showDivider);
            m_View.SlotScroll.gameObject.SetActive(!assignment);
            m_View.PriceRow.gameObject.SetActive(!assignment);
            m_View.Recruit.gameObject.SetActive(!assignment);
            m_View.Recruit.interactable=!assignment && !locked && player==state.CurrentPlayer &&
                state.Phase==CrownPhase.Ready && state.Winner==-2 && CrownObserver.CanControl(state);
            m_View.Select.interactable=assignment;
            if(!assignment)
            {
                var stats=CrownAttributeRules.ForPlayer(state,player,unit.Id);
                m_View.PriceRow.anchoredPosition=new Vector2(-126,locked?-7:-17);
                SetPrice(0,stats.Food);
                SetPrice(1,stats.Gold);
                SetPrice(2,CrownFactionCsvData.Get(state.Armies[player].Info.Faction).UsesTribute?unit.Tribute:0);
                CrownUnitBonusSlotController.Populate(m_View.Slots,m_View.SlotScroll,battle,player,unit.Id,overview:true);
            }
        }
        private void SetPrice(int index,int amount)
        {
            var price=m_View.Prices[index];
            price.transform.parent.gameObject.SetActive(amount>0);
            if(amount>0)price.text=amount.ToString();
        }
        public void SetPosition(Vector2 position)=>CrownUnitBonusUiText.Position(this,m_View,position);
        protected override void OnUiClose(){m_Selected=null;m_Id=null;Tier=0;m_View.Slots.ClearItems();}
    }
}
