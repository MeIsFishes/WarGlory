using System;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownEditorUnitRowController : CrownUiControllerBase<CrownEditorUnitRowView>
    {
        public const float Width=92f*1920/855, Height=66f*1080/483, StepX=100f*1920/855, StepY=72f*1080/483;
        private string m_Id;
        private Action<string> m_Select;
        private Action<string,RectTransform> m_Hover;
        protected override void OnCrownInit()
        {
            m_View.Button.onClick.AddListener(()=>m_Select?.Invoke(m_Id));
            m_View.Events.AddCallback(EUiEvent.Hover,_=>m_Hover?.Invoke(m_Id,(RectTransform)m_View.Button.transform));
            m_View.Events.AddCallback(EUiEvent.PointerExit,_=>UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseFor((RectTransform)m_View.Button.transform));
        }
        public void Bind(CrownUnitCsvData data,int index,bool selected,bool available,Action<string> select,Action<string,RectTransform> hover)
        {
            m_Id=data.Id;m_Select=select;m_Hover=hover;
            var root=(RectTransform)transform;root.anchorMin=root.anchorMax=root.pivot=new Vector2(0,1);
            root.sizeDelta=new Vector2(Width,Height);root.anchoredPosition=new Vector2(index%2*StepX,-index/2*StepY);
            m_View.Name.text=data.DisplayName;
            m_View.Details.text=LocApi.GetLocText("CROWN_EDITOR_UnitCardMeta",data.Tier);
            m_View.Portrait.sprite=ResourceApi.LoadSprite(data.PortraitKey);m_View.Portrait.enabled=m_View.Portrait.sprite!=null;
            m_View.Selection.gameObject.SetActive(selected);m_View.Button.interactable=available;
        }
        protected override void OnUiClose()
        {
            UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseFor((RectTransform)m_View.Button.transform);
            m_Id=null;m_Select=null;m_Hover=null;m_View.Portrait.sprite=null;
        }
    }
}
