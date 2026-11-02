using System;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownSkillItemController : CrownUiControllerBase<CrownSkillItemView>
    {
        private CrownSkillCsvData data;
        private Action<string> select;
        private Func<string> status;
        private Action<string,bool> hoverChanged;
        private bool hovering;
        protected override void OnCrownInit()
        {
            m_View.Select.onClick.AddListener(()=>{if(data!=null && !data.IsPassive)select?.Invoke(data.Id);});
            m_View.Hover.AddCallback(EUiEvent.Hover,_=>
            {
                hovering=true;hoverChanged?.Invoke(data?.Id,true);
                if(data!=null)UiApi.GetUiController<CrownAttributeTooltipController>().Open(m_View.Icon.rectTransform,data.DisplayName,()=>data?.Description+"\n\n"+status?.Invoke());
            });
            m_View.Hover.AddCallback(EUiEvent.PointerExit,_=>EndHover());
        }
        private void EndHover()
        {if(hovering)hoverChanged?.Invoke(data?.Id,false);hovering=false;UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseFor(m_View.Icon.rectTransform);}
        public void Bind(CrownSkillCsvData skill,int index,bool chosen,Action<string> click,Func<string> readStatus,int availableSp,Action<string,bool> onHover,int effectiveCost=-1)
        {
            if(data?.Id!=skill.Id)EndHover();
            data=skill;select=click;status=readStatus;hoverChanged=onHover;
            transform.localPosition=new Vector3(CrownSkillItemView.ButtonSize*.5f+index*CrownSkillItemView.Stride,0,0);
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
            m_View.Icon.material=!skill.IsPassive && availableSp<cost?m_View.Grayscale:null;
            m_View.SpCostIcon.gameObject.SetActive(cost>0);m_View.SpCostText.text=cost.ToString();
            if(hovering)hoverChanged?.Invoke(skill.Id,true);
        }
        protected override void OnUiClose()
        {EndHover();data=null;select=null;status=null;hoverChanged=null;m_View.Icon.texture=null;m_View.Icon.uvRect=new Rect(0,0,1,1);m_View.Icon.material=null;}
        protected override void OnUiHide(){EndHover();}
    }
}
