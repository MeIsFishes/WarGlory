using System;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownUnitCardController : CrownUiControllerBase<CrownUnitCardView>
    {
        private string id;private Action<string> select;
        private Action<string,bool> hover;
        private Action<string> recruit;
        public int Tier {get;private set;}
        public string UnitId=>id;
        protected override void OnCrownInit()
        {
            m_View.Select.onClick.AddListener(()=>select?.Invoke(id));
            m_View.Hover.AddCallback(EUiEvent.Hover,_=>hover?.Invoke(id,true));
            m_View.Hover.AddCallback(EUiEvent.PointerExit,_=>hover?.Invoke(id,false));
            m_View.Hover.AddCallback(EUiEvent.PointerClick,e=>
            {
                if(e.button==UnityEngine.EventSystems.PointerEventData.InputButton.Left && e.clickCount==2 && !e.dragging)recruit?.Invoke(id);
            });
        }
        protected override void OnTypographyChanged()
        {
            float scale=1f;
            ((RectTransform)m_View.transform).sizeDelta=new Vector2(380,80*scale);
            ((RectTransform)m_View.Select.transform).sizeDelta=new Vector2(380,80*scale);
            m_View.Name.rectTransform.sizeDelta=new Vector2(232,42*scale);
            m_View.Name.rectTransform.anchoredPosition=new Vector2(23,18*scale);
            m_View.Cost.rectTransform.sizeDelta=new Vector2(270,36*scale);
            m_View.Cost.rectTransform.anchoredPosition=new Vector2(42,-19*scale);
            ((RectTransform)m_View.ResourceRow.transform).anchoredPosition=new Vector2(0,-19*scale);
            foreach(var value in m_View.ResourceValues)value.rectTransform.sizeDelta=new Vector2(108,30*scale);
        }
        public void Bind(ICrownUnitStats data,int index,bool locked,Action<string> clicked,int playerColor,Action<string,bool> hovering=null,Action<string> doubleClicked=null)
        {
            id=data.Id;Tier=data.Tier;select=clicked;hover=hovering;recruit=doubleClicked;((RectTransform)m_View.transform).anchoredPosition=new Vector2(0,-44-index*92);
            m_View.transform.localScale=Vector3.one;
            SetSelected(null);
            var hero=CrownHeroRules.Definition(data.Id);
            if (hero?.PortraitKey == null)
                CrownUnitPortrait.BindAvatar(m_View.Portrait, data.Id, playerColor);
            else
            {
                m_View.Portrait.sprite = ResourceApi.LoadSprite(hero.PortraitKey);
                m_View.Portrait.material = null;
            }
            m_View.Name.text=data.DisplayName;
            SetLocked(locked);
            m_View.Cost.gameObject.SetActive(false);m_View.ResourceRow.SetActive(true);
            m_View.ResourceValues[0].text=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0702")+data.Food;m_View.ResourceValues[1].text=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0703")+data.Gold;
            SetResourceLayout(false);
        }
        public void SetRecruitCost(CrownBattleState state,CrownBuildingState building)
        {
            var unit=BbxCommon.DataApi.GetData<CrownUnitCsvData>(id);
            bool tribute=CrownFactionCsvData.Get(state.Armies[building.Owner].Info.Faction).UsesTribute;
            int cost=CrownEconomyRules.RecruitTributeCost(state,building,id);
            var stats=CrownAttributeRules.ForPlayer(state,building.Owner,id);
            m_View.ResourceValues[2].text=cost.ToString();
            bool outside=cost>unit.Tribute;
            m_View.Name.text=unit.DisplayName+(outside?" <size=60%>"+LocApi.GetLocText("CROWN_TRIBUTE_OUTSIDE")+"</size>":string.Empty);
            var payment=CrownEconomyRules.RecruitmentCost(state,building,stats);
            m_View.ResourceValues[0].text=payment.Food.ToString();m_View.ResourceValues[1].text=payment.Gold.ToString();
            SetResourceLayout(tribute);
        }
        private void SetResourceLayout(bool tribute)
        {
            int count=tribute?3:2;
            for(int i=0;i<3;i++)
            {
                bool active=i<count;m_View.ResourceIcons[i].gameObject.SetActive(active);m_View.ResourceValues[i].gameObject.SetActive(active);
                if(!active)continue;
                float stride=tribute?90:134,x=-84+i*stride;
                m_View.ResourceIcons[i].rectTransform.anchoredPosition=new Vector2(x,0);
                m_View.ResourceValues[i].rectTransform.anchoredPosition=new Vector2(x+(tribute?46:66),0);
                m_View.ResourceValues[i].rectTransform.sizeDelta=new Vector2(tribute?64:108,30);
            }
        }
        protected override void OnUiClose(){hover?.Invoke(id,false);id=null;Tier=0;select=null;hover=null;recruit=null;}
        public void SetSelected(string selectedId)
        {
            bool selected=id!=null&&id==selectedId;
            m_View.Selection.enabled=selected;
            // Tint the background only; labels and portraits retain their contrast.
            m_View.Select.targetGraphic.color=CrownUiColors.Panel*(selected?Color.white:new Color(.46f,.58f,.72f));
        }
        public void SetLocked(bool locked)
        {
            m_View.Portrait.color=locked?new Color(.5f,.5f,.5f):Color.white;
            m_View.PortraitBackdrop.color=locked?new Color(.05f,.075f,.135f):new Color(.10f,.15f,.27f);
            m_View.Name.color=locked?new Color(.65f,.68f,.69f):new Color(.91f,.86f,.71f);
            m_View.LockIcon.gameObject.SetActive(locked);
        }
        public void SetPosition(Vector2 position)
        {
            // UiList owns the controller wrapper. Position its view from the current
            // content top so resizing the scroll content cannot shift the rows.
            var content=(RectTransform)transform.parent;
            m_View.transform.position=content.TransformPoint(new Vector3(position.x,content.rect.yMax+position.y,0));
        }
    }
}
