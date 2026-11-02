using System;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownSettlementFilterTagRowController : CrownUiControllerBase<CrownSettlementFilterTagRowView>
    {
        private string m_Id;
        private Action<string,bool> m_Changed;
        protected override void OnCrownInit()=>m_View.Check.onValueChanged.AddListener(value=>m_Changed?.Invoke(m_Id,value));
        public void Bind(string id,string label,int index,bool selected,bool excluded,Action<string,bool> changed)
        {
            m_Id=id;m_Changed=changed;
            var rect=(RectTransform)transform;rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);rect.pivot=new Vector2(.5f,1);
            rect.anchoredPosition=new Vector2(0,-index*48);rect.sizeDelta=new Vector2(370,44);
            m_View.Label.text=excluded?BbxCommon.LocApi.GetLocText("CROWN_EFFECT_ExcludeLabel",label):label;
            m_View.Check.SetIsOnWithoutNotify(selected);
            m_View.Selection.color=selected?(excluded?new Color(.70f,.25f,.13f,.22f):new Color(.87f,.65f,.24f,.35f)):new Color(.1f,.1f,.1f,.04f);
        }
        protected override void OnUiClose(){m_Id=null;m_Changed=null;}
    }
}
