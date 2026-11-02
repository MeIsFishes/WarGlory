using System;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownHeroRosterCardController : CrownUiControllerBase<CrownHeroRosterCardView>
    {
        private string m_UnitId;
        private Action<string> m_Select,m_Hover;
        protected override void OnCrownInit()
        {
            m_View.Select.onClick.AddListener(()=>m_Select?.Invoke(m_UnitId));
            m_View.Hover.AddCallback(EUiEvent.Hover,_=>m_Hover?.Invoke(m_UnitId));
        }
        public void Bind(CrownBattleState state,int player,CrownHeroCsvData hero,int index,bool recruitmentList,Action<string> select,Action<string> hover)
        {
            if(player!=CrownObserver.Player(state) || !CrownObserver.IsLocal(state,player))return;
            m_UnitId=hero.UnitId;m_Select=select;m_Hover=hover;
            var owned=state.Units.Find(unit=>unit.Owner==player && unit.UnitId==hero.UnitId && unit.Hp>0);
            bool recruited=owned!=null;
            m_View.Name.gameObject.SetActive(!recruitmentList);
            m_View.Title.gameObject.SetActive(!recruitmentList);
            m_View.Status.gameObject.SetActive(!recruitmentList);
            var size=new Vector2(recruitmentList?CrownHeroRosterCardView.PortraitSize:392,88);
            ((RectTransform)transform).sizeDelta=size;
            ((RectTransform)m_View.Select.transform).sizeDelta=size;
            m_View.Select.transition=recruitmentList?UnityEngine.UI.Selectable.Transition.None:UnityEngine.UI.Selectable.Transition.ColorTint;
            m_View.Select.targetGraphic.color=recruitmentList?Color.clear:Color.white;
            m_View.Portrait.rectTransform.anchoredPosition=new Vector2(recruitmentList?0:-148,0);
            ((RectTransform)m_View.RecruitedCheck.transform).anchoredPosition=new Vector2(recruitmentList?25:-123,-24);
            m_View.Name.text=hero.Name;
            m_View.Title.text=recruited && !recruitmentList?LocApi.GetLocText("CROWN_HERO_ROSTER_LEVEL",owned.HeroLevel):hero.Title;
            m_View.RecruitedCheck.SetActive(recruited && recruitmentList);
            var home=CrownTechnologyRules.Headquarters(state,player);
            var problems=CrownEconomyRules.RecruitProblems(state,home,CrownAttributeRules.ForPlayer(state,player,hero.UnitId));
            bool readOnly=!CrownObserver.CanControl(state) || state.Phase!=CrownPhase.Ready;
            m_View.Select.interactable=!recruited && !readOnly && problems.Count==0;
            m_View.Status.text=recruited?LocApi.GetLocText("CROWN_HERO_RECRUITED"):
                readOnly?LocApi.GetLocText("CROWN_HERO_READ_ONLY"):problems.Count==0?
                LocApi.GetLocText("CROWN_HERO_RECRUIT_CONFIRM",CrownHeroRules.RecruitmentGold,CrownEconomyRules.SupplyText(CrownHeroRules.Supply)):problems[0];
            m_View.Status.color=recruited?new Color(.65f,1,.69f):problems.Count==0?new Color(1,.83f,.43f):new Color(.78f,.78f,.78f);
            m_View.Portrait.sprite=ResourceApi.LoadSprite(hero.PortraitKey);
            m_View.Portrait.color=Color.white;
            var content=(RectTransform)transform.parent;
            float x=recruitmentList?content.rect.xMin+8+CrownHeroRosterCardView.PortraitSize*.5f+index%CrownHeroRosterCardView.PortraitColumns*CrownHeroRosterCardView.PortraitStride:0;
            int row=recruitmentList?index/CrownHeroRosterCardView.PortraitColumns:index;
            m_View.transform.position=content.TransformPoint(new Vector3(x,content.rect.yMax-44-row*96,0));
        }
        protected override void OnUiClose(){m_UnitId=null;m_Select=m_Hover=null;m_View.Portrait.sprite=null;m_View.RecruitedCheck.SetActive(false);}
    }
}
