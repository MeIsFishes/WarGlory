using System;
using UnityEngine;
using UnityEngine.EventSystems;
namespace HighLevelWar
{
    public sealed class CrownChoiceOptionController : CrownUiControllerBase<CrownChoiceOptionView>
    {
        private Action<int> m_Selected;
        private int m_Index;
        protected override void OnCrownInit()=>m_View.Button.onClick.AddListener(()=>{if(m_View.Button.IsInteractable())m_Selected?.Invoke(m_Index);});
        public void Bind(UiChoiceOption option,int index,bool selected,float width,Action<int> submit,bool colorsOnly=false,float colorRowHeight=0)
        {
            m_Index=index;m_Selected=submit;
            bool swatch=colorsOnly;float height=swatch?(colorRowHeight>0?colorRowHeight:width):52,step=swatch?height:54;
            var root=(RectTransform)transform;root.anchorMin=root.anchorMax=new Vector2(.5f,1);root.pivot=new Vector2(.5f,.5f);
            root.sizeDelta=new Vector2(width,height);root.anchoredPosition=new Vector2(0,-height*.5f-index*step);
            var rect=(RectTransform)m_View.transform;rect.sizeDelta=new Vector2(width,height);rect.anchoredPosition=Vector2.zero;
            m_View.Label.text=option.Label;m_View.Reason.text=option.Reason??"";m_View.Selected.enabled=selected && !swatch;
            m_View.Reason.gameObject.SetActive(!swatch);m_View.transform.Find("Separator").gameObject.SetActive(!swatch);
            m_View.Icon.rectTransform.anchorMin=m_View.Icon.rectTransform.anchorMax=swatch?new Vector2(.5f,.5f):new Vector2(0,.5f);
            m_View.Icon.rectTransform.anchoredPosition=swatch?Vector2.zero:new Vector2(24,0);
            m_View.Label.gameObject.SetActive(!string.IsNullOrEmpty(option.Label));
            m_View.Label.rectTransform.offsetMin=new Vector2(52,6);
            m_View.Label.rectTransform.offsetMax=new Vector2(string.IsNullOrEmpty(option.Reason)?-34:-134,-6);
            m_View.Icon.sprite=option.Icon;m_View.Icon.color=option.Color;m_View.Icon.enabled=option.Icon!=null || option.Color.a>0;m_View.Icon.preserveAspect=option.Icon!=null;
            float iconScale=Mathf.Min(1,40/Mathf.Max(1,option.IconSize.x),40/Mathf.Max(1,option.IconSize.y));
            m_View.Icon.rectTransform.sizeDelta=option.IconSize*iconScale;
            m_View.Button.interactable=option.Enabled;
            m_View.Label.color=option.Enabled?CrownUiColors.Text:new Color(.54f,.56f,.57f);
        }
        public void Focus(){if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(m_View.Button.gameObject);}
        public RectTransform ChoiceRect=>(RectTransform)m_View.Button.transform;
        public bool Contains(Vector2 screen,Camera camera)=>RectTransformUtility.RectangleContainsScreenPoint(ChoiceRect,screen,camera);
        protected override void OnUiClose(){m_Selected=null;}
    }
}
