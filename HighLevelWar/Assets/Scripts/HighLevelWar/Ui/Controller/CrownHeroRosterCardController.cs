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
            m_View.Hover.AddCallback(EUiEvent.Hover,_=>{if(m_UnitId!=null)m_Hover?.Invoke(m_UnitId);});
        }
        public void BindSlot(CrownBattleState state,int player,string unitId,int index,Action<string> hover)
        {
            m_UnitId=unitId;m_Select=null;m_Hover=hover;Configure(false);
            var hero=CrownHeroRules.Definition(unitId);
            bool occupied=hero!=null,locked=!occupied && index>0 && CrownHeroRules.OccupiedSlots(state,player)==0;
            m_View.Name.gameObject.SetActive(occupied);m_View.Title.gameObject.SetActive(occupied);m_View.Status.gameObject.SetActive(occupied);
            m_View.Portrait.gameObject.SetActive(occupied);m_View.RecruitmentPrompt.SetActive(!occupied&&!locked);m_View.SlotLock.gameObject.SetActive(locked);
            m_View.Select.interactable=false;
            if(occupied)
            {
                var owned=state.Units.Find(unit=>unit.Owner==player && unit.UnitId==unitId && unit.Hp>0);
                m_View.Name.text=hero.Name;
                m_View.Title.text=LocApi.GetLocText("CROWN_HERO_ROSTER_LEVEL",owned?.HeroLevel??DataApi.GetData<CrownHeroProgressionData>().InitialLevel);
                m_View.Status.text=LocApi.GetLocText(owned==null?"CROWN_HERO_RECRUIT_PENDING":"CROWN_HERO_RECRUITED");
                m_View.Status.color=new Color(.19f,.32f,.17f);m_View.Portrait.sprite=ResourceApi.LoadSprite(hero.PortraitKey);
            }
            else
            {
                m_View.Portrait.sprite=null;
                bool showCondition=index>0;
                m_View.RecruitmentCondition.gameObject.SetActive(showCondition);
                if(showCondition)
                {
                    bool ready=CrownEconomyRules.HeadquartersTier(state,player)>=index+1;
                    var faction=state.Armies[player].Info.Faction;
                    m_View.RecruitmentCondition.text=(ready?"✓ ":"× ")+LocApi.GetLocText("CROWN_HERO_SLOT_REQUIRES",CrownHeadquartersCsvData.Get(faction,index+1).DisplayName);
                    m_View.RecruitmentCondition.color=ready?new Color(.19f,.36f,.17f):new Color(.63f,.18f,.14f);
                }
                m_View.RecruitmentCost.anchoredPosition=new Vector2(0,showCondition?-14:0);
                m_View.RecruitmentCostPrefix.text=LocApi.GetLocText("CROWN_HERO_SLOT_COST",index==0?CrownHeroRules.RecruitmentGold:CrownHeroRules.SecondRecruitmentGold);
                m_View.RecruitmentCostSuffix.text=LocApi.GetLocText("CROWN_HERO_SLOT_RECRUIT");
            }
            var content=(RectTransform)transform.parent;
            transform.position=content.TransformPoint(new Vector3(0,content.rect.yMax-40-index*88,0));
        }
        public void BindPortrait(CrownBattleState state,int player,CrownHeroCsvData hero,int index,Action<string> select,Action<string> hover)
        {
            if(player!=CrownObserver.Player(state) || !CrownObserver.IsLocal(state,player))return;
            m_UnitId=hero.UnitId;m_Select=select;m_Hover=hover;Configure(true);
            bool recruited=CrownHeroRules.OwnedOrPending(state,player,hero.UnitId);
            m_View.RecruitedCheck.SetActive(recruited);m_View.Portrait.gameObject.SetActive(true);
            m_View.RecruitmentPrompt.SetActive(false);m_View.SlotLock.gameObject.SetActive(false);
            var home=CrownTechnologyRules.Headquarters(state,player);
            var stats=CrownAttributeRules.ForPlayer(state,player,hero.UnitId);
            bool readOnly=!CrownObserver.CanControl(state) || state.Phase!=CrownPhase.Ready;
            m_View.Select.interactable=!recruited && !readOnly && CrownEconomyRules.RecruitProblems(state,home,stats,choosePlacement:true).Count==0;
            m_View.Portrait.sprite=ResourceApi.LoadSprite(hero.PortraitKey);
            var content=(RectTransform)transform.parent;
            float x=content.rect.xMin+8+CrownHeroRosterCardView.PortraitSize*.5f+index%CrownHeroRosterCardView.PortraitColumns*CrownHeroRosterCardView.PortraitStride;
            transform.position=content.TransformPoint(new Vector3(x,content.rect.yMax-44-index/CrownHeroRosterCardView.PortraitColumns*96,0));
        }
        private void Configure(bool portraitOnly)
        {
            var size=portraitOnly?new Vector2(88,88):new Vector2(392,80);
            ((RectTransform)transform).sizeDelta=((RectTransform)m_View.Select.transform).sizeDelta=size;
            m_View.Select.transition=UnityEngine.UI.Selectable.Transition.None;
            m_View.Select.targetGraphic.color=portraitOnly?Color.clear:new Color(.64f,.47f,.16f,.1f);
            m_View.Border.SetActive(!portraitOnly);
            m_View.Name.gameObject.SetActive(!portraitOnly);m_View.Title.gameObject.SetActive(!portraitOnly);m_View.Status.gameObject.SetActive(!portraitOnly);
            m_View.Name.fontSize=24;m_View.Title.fontSize=20;m_View.Status.fontSize=17;
            m_View.Portrait.rectTransform.sizeDelta=Vector2.one*(portraitOnly?76:68);
            m_View.Portrait.rectTransform.anchoredPosition=new Vector2(portraitOnly?0:-152,0);m_View.Portrait.color=Color.white;
            m_View.RecruitedCheck.SetActive(false);((RectTransform)m_View.RecruitedCheck.transform).anchoredPosition=new Vector2(25,-24);
        }
        protected override void OnUiClose()
        {
            m_UnitId=null;m_Select=m_Hover=null;m_View.Portrait.sprite=null;m_View.RecruitedCheck.SetActive(false);
            m_View.RecruitmentPrompt.SetActive(false);m_View.SlotLock.gameObject.SetActive(false);
        }
    }
}
