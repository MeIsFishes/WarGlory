using System;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownSettlementEffectRowController : CrownUiControllerBase<CrownSettlementEffectRowView>
    {
        private string m_Id;
        private Action<string> m_Select,m_Delete;
        protected override void OnCrownInit()
        {
            m_View.Select.onClick.AddListener(()=>m_Select?.Invoke(m_Id));
            m_View.Delete.onClick.AddListener(()=>m_Delete?.Invoke(m_Id));
        }
        public void Bind(CrownSettlementEffectDefinition effect,int index,bool selected,Action<string> select,Action<string> delete)
        {
            m_Id=effect.Id;m_Select=select;m_Delete=delete;
            var rect=(RectTransform)transform;rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);rect.pivot=new Vector2(.5f,1);
            rect.anchoredPosition=new Vector2(0,-index*112);rect.sizeDelta=new Vector2(242,104);
            bool resource=effect.Kind==ECrownSettlementEffectKind.Resource;
            m_View.ResourceIcon.gameObject.SetActive(resource);
            m_View.ResourceIcon.uvRect=new Rect(effect.Resource==ECrownSettlementResource.Gold?1/3f:0,0,1/3f,1);
            m_View.Name.text=CrownSettlementEffectText.Property(effect);
            m_View.Name.rectTransform.anchoredPosition=new Vector2(resource?5:-13,26);
            m_View.Name.rectTransform.sizeDelta=new Vector2(resource?142:175,34);
            m_View.Details.text=CrownSettlementEffectText.Value(effect);
            m_View.Selection.color=selected?new Color(.83f,.64f,.26f,.34f):new Color(1,1,1,.5f);
        }
        protected override void OnUiClose(){m_Id=null;m_Select=m_Delete=null;}
    }
}
