using System;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;

namespace HighLevelWar
{
    public sealed class CrownGlobalSkillController : CrownUiControllerBase<CrownGlobalSkillView>
    {
        private CrownFactionSkillCsvData skill;
        private CrownArmyState army;
        private Action<CrownFactionSkillCsvData> select;
        private Color rim;
        private bool hovering;

        protected override void OnCrownInit()
        {
            m_View.Select.onClick.AddListener(()=>select?.Invoke(skill));
            m_View.Hover.AddCallback(EUiEvent.PointerEnter,_=>{hovering=true;m_View.Rim.color=Color.white;});
            m_View.Hover.AddCallback(EUiEvent.PointerExit,_=>EndHover());
            m_View.Hover.AddCallback(EUiEvent.Hover,_=>
            {
                if(skill!=null)UiApi.GetUiController<CrownAttributeTooltipController>().Open(
                    m_View.Rim.rectTransform,LocApi.GetLocText(skill.NameKey),Description);
            });
        }

        private string Description()
        {
            if(skill==null)return null;
            string rules=LocApi.GetLocText(skill.DescriptionKey,skill.Duration,skill.Cooldown);
            string problem=CrownFactionAbilityRules.Problem(army,skill.Id);
            return problem==null?rules:rules+"\n"+problem;
        }

        public void Bind(CrownArmyState owner,CrownFactionSkillCsvData data,float center,bool chosen,bool canCast,
            Action<CrownFactionSkillCsvData> click)
        {
            if(skill!=data || army!=owner)
            {
                EndHover();
                m_View.Icon.sprite=ResourceApi.LoadSprite(data.IconKey);
            }
            skill=data;army=owner;select=click;
            ((RectTransform)transform).anchoredPosition=new Vector2(center,0);
            var status=CrownFactionAbilityRules.Status(owner,data.Id);
            bool active=status.EndsOwnTurn>0;
            int turns=(active?status.EndsOwnTurn:status.ReadyOwnTurn)-owner.Info.OwnTurn;
            bool ready=canCast && turns<=0 && !active;
            m_View.Select.interactable=ready;
            rim=chosen?Color.white:active?new Color32(109,237,231,255):
                ready?new Color32(255,215,139,255):new Color32(125,145,166,255);
            m_View.Rim.color=hovering?Color.white:rim;
            m_View.Stud.color=chosen?Color.cyan:rim;
            m_View.Icon.color=ready || active?Color.white:new Color(.56f,.60f,.68f);
            m_View.Shade.fillAmount=active || turns<=0?0:Mathf.Clamp01((float)turns/Math.Max(1,data.Cooldown));
            m_View.Counter.gameObject.SetActive(turns>0);
            m_View.Turns.color=active?rim:Color.white;
            m_View.Turns.text=turns>0?turns.ToString():string.Empty;
        }

        private void EndHover()
        {
            hovering=false;m_View.Rim.color=rim;
            UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseFor(m_View.Rim.rectTransform);
        }
        protected override void OnUiHide()=>EndHover();
        protected override void OnUiClose()
        {
            EndHover();skill=null;army=null;select=null;m_View.Icon.sprite=null;
        }
    }
}
