using System;
using BbxCommon;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownUnitBonusRowController : CrownUiControllerBase<CrownUnitBonusRowView>
    {
        private string m_Id;
        private Action<string> m_Selected;
        public int Tier {get;private set;}
        protected override void OnCrownInit()=>m_View.Select.onClick.AddListener(()=>m_Selected?.Invoke(m_Id));
        public void Bind(CrownBattleComponent battle,int player,CrownUnitCsvData unit,CrownBuildingState source,string selected,Action<string> choose,string constructionStageId=null)
        {
            m_Id=unit.Id;Tier=unit.Tier;m_Selected=choose;bool assignment=source!=null;
            var state=battle.State;bool locked=unit.Tier>CrownEconomyRules.HeadquartersTier(state,player);
            string problem=assignment?CrownUnitBonusRules.CandidateProblem(state,source,unit.Id,constructionStageId):locked?BbxCommon.LocApi.GetLocText("CROWN_BONUS_Locked",unit.Tier):null;
            var root=(RectTransform)m_View.transform;root.sizeDelta=new Vector2(assignment?384:660,assignment?84:104);
            m_View.Background.rectTransform.sizeDelta=root.sizeDelta;
            m_View.Background.sprite=assignment?ResourceApi.LoadSprite("Crown_UI_Panel"):null;
            m_View.Background.color=assignment?(selected==unit.Id?new Color(.22f,.34f,.48f):new Color(.10f,.18f,.28f)):new Color(.5f,.4f,.2f,.04f);
            m_View.Selection.enabled=assignment && selected==unit.Id;
            m_View.Portrait.sprite=ResourceApi.LoadSprite(unit.PortraitKey);CrownPlayerColors.Apply(m_View.Portrait,CrownPlayerColors.ForPlayer(state,player));
            m_View.Portrait.rectTransform.sizeDelta=assignment?new Vector2(72,78):new Vector2(84,88);
            m_View.Portrait.color=problem==null?Color.white:new Color(.56f,.56f,.56f);
            m_View.Portrait.rectTransform.anchoredPosition=new Vector2(assignment?-150:-286,0);
            m_View.Name.rectTransform.anchoredPosition=new Vector2(assignment?38:-155,problem==null?0:20);
            m_View.Name.rectTransform.sizeDelta=new Vector2(assignment?248:180,40);
            m_View.Name.text=unit.DisplayName;m_View.Name.color=assignment?CrownUiColors.Text:CrownUiColors.Ink;
            m_View.Reason.text=problem??string.Empty;
            m_View.Reason.rectTransform.anchoredPosition=new Vector2(assignment?38:-155,-23);
            m_View.Reason.rectTransform.sizeDelta=new Vector2(assignment?248:180,38);
            m_View.Reason.color=assignment?new Color(.94f,.69f,.44f):new Color(.44f,.30f,.19f);
            m_View.SlotScroll.gameObject.SetActive(!assignment);m_View.Count.gameObject.SetActive(!assignment);
            // Overview rows never alter selection or recruitment, even via keyboard submit.
            m_View.Select.interactable=assignment;
            if(!assignment)
            {
                CrownUnitBonusSlotController.Populate(m_View.Slots,m_View.SlotScroll,battle,player,unit.Id);
                m_View.Count.text=CrownUnitBonusRules.Used(state,player,unit.Id)+"/"+CrownUnitBonusRules.Capacity(state,player,unit.Id);
            }
        }
        public void SetPosition(Vector2 position)=>CrownUnitBonusUiText.Position(this,m_View,position);
        protected override void OnUiClose(){m_Selected=null;m_Id=null;Tier=0;m_View.Slots.ClearItems();}
    }
}
