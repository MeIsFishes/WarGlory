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
            m_View.Portrait.sprite=ResourceApi.LoadSprite(CrownUnitPortrait.Key(data));CrownPlayerColors.Apply(m_View.Portrait,playerColor);
            m_View.Name.text=data.DisplayName;
            SetLocked(locked);
            m_View.Cost.gameObject.SetActive(false);m_View.ResourceRow.SetActive(true);
            m_View.ResourceValues[0].text=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0702")+data.Food;m_View.ResourceValues[1].text=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0703")+data.Gold;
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
