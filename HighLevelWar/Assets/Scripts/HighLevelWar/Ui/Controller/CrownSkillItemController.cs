using System;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownSkillItemController : CrownUiControllerBase<CrownSkillItemView>
    {
        private CrownSkillCsvData data;
        private CrownUnitState caster;
        private CrownBattleState battle;
        private Action<string> select;
        private Func<string> status;
        private Action<string,bool> hoverChanged;
        private bool hovering;
        private string m_UnitId;
        private float durationCenterX;
        protected override void OnCrownInit()
        {
            durationCenterX=m_View.DurationBackground.rectTransform.anchoredPosition.x;
            m_View.Select.onClick.AddListener(()=>{if(data!=null && !data.IsPassive)select?.Invoke(data.Id);});
            m_View.Hover.AddCallback(EUiEvent.PointerEnter,_=>
            {
                hovering=true;hoverChanged?.Invoke(data?.Id,true);
            });
            m_View.Hover.AddCallback(EUiEvent.Hover,_=>
            {
                if(data!=null)UiApi.GetUiController<CrownAttributeTooltipController>().Open(m_View.Icon.rectTransform,data.DisplayName,
                    ()=>data==null?null:(caster==null?CrownSkillRules.Description(data,m_UnitId):
                        CrownSkillRules.DescriptionFor(data,CrownBoardRules.UnitData(caster),battle,caster.Owner))+"\n\n"+status?.Invoke(),skill:data,caster:caster);
            });
            m_View.Hover.AddCallback(EUiEvent.PointerExit,_=>EndHover());
        }
        private void EndHover()
        {if(hovering)hoverChanged?.Invoke(data?.Id,false);hovering=false;UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseFor(m_View.Icon.rectTransform);}
        public void Bind(CrownSkillCsvData skill,int index,bool chosen,Action<string> click,Func<string> readStatus,bool unavailable,Action<string,bool> onHover,int effectiveCost=-1,string unitId=null,int durationTurns=0,string hotkey=null,float groupOffset=0,CrownUnitState owner=null,CrownBattleState state=null)
        {
            if(data?.Id!=skill.Id || caster!=owner)EndHover();
            caster=owner;battle=state;
            data=skill;select=click;status=readStatus;hoverChanged=onHover;
            m_UnitId=unitId;
            m_View.DurationBackground.gameObject.SetActive(durationTurns>0);m_View.DurationText.text=durationTurns>0?LocApi.GetLocText("CROWN_SKILL_DURATION_BADGE",durationTurns):string.Empty;
            transform.localPosition=new Vector3(CrownSkillItemView.ButtonSize*.5f+index*CrownSkillItemView.Stride+groupOffset,0,0);
            m_View.Hotkey.text=skill.IsPassive?string.Empty:hotkey??string.Empty;
            m_View.Hotkey.gameObject.SetActive(!string.IsNullOrEmpty(m_View.Hotkey.text));
            var sprite=ResourceApi.LoadSprite(skill.IconKey);
            m_View.Icon.texture=sprite==null?null:sprite.texture;
            var crop=skill.IconUv;
            var rect=sprite==null?new Rect(0,0,1,1):sprite.rect;
            var texture=sprite==null?Vector2.one:new Vector2(sprite.texture.width,sprite.texture.height);
            m_View.Icon.uvRect=new Rect((rect.x+crop.x*rect.width)/texture.x,(rect.y+crop.y*rect.height)/texture.y,
                crop.z*rect.width/texture.x,crop.w*rect.height/texture.y);
            m_View.Select.interactable=!skill.IsPassive;
            m_View.Selection.enabled=chosen && !skill.IsPassive;
            int cost=effectiveCost<0?skill.SpCost:effectiveCost;
            m_View.Icon.material=!skill.IsPassive && unavailable?m_View.Grayscale:null;
            BindCosts(cost,skill.GoldCost,skill.FoodCost);
            if(hovering)hoverChanged?.Invoke(skill.Id,true);
        }
        private void BindCosts(int sp,int gold,int food)
        {
            var list=m_View.Costs;
            int count=(sp>0?1:0)+(gold>0?1:0)+(food>0?1:0);
            ((RectTransform)list.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,count*list.AreaSlotSize.y);
            list.ModifyCount<CrownSkillCostBadgeController>(count);
            list.RefreshLayout();

            int index=0;
            if(sp>0)list.GetItem<CrownSkillCostBadgeController>(index++).Bind(m_View.SpCostTexture,new Rect(.08f,.02f,.84f,.96f),sp);
            if(gold>0)list.GetItem<CrownSkillCostBadgeController>(index++).Bind(m_View.ResourceCostAtlas,new Rect(1f/3,0,1f/3,1),gold);
            if(food>0)list.GetItem<CrownSkillCostBadgeController>(index).Bind(m_View.ResourceCostAtlas,new Rect(0,0,1f/3,1),food);

            var duration=m_View.DurationBackground.rectTransform;
            var position=duration.anchoredPosition;
            position.x=count==3?-durationCenterX:durationCenterX;
            duration.anchoredPosition=position;
        }
        protected override void OnUiClose()
        {EndHover();data=null;caster=null;battle=null;select=null;status=null;hoverChanged=null;m_UnitId=null;m_View.Icon.texture=null;m_View.Icon.uvRect=new Rect(0,0,1,1);m_View.Icon.material=null;m_View.DurationBackground.gameObject.SetActive(false);m_View.DurationText.text=string.Empty;m_View.Hotkey.text=string.Empty;m_View.Hotkey.gameObject.SetActive(false);}
        protected override void OnUiHide(){EndHover();}
    }
}
