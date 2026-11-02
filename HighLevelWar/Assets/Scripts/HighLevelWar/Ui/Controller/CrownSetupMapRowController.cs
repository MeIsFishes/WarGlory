using System;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownSetupMapRowController : CrownUiControllerBase<CrownSetupMapRowView>
    {
        private string m_Id;
        private Action<string> m_Select;
        protected override void OnCrownInit()=>m_View.Button.onClick.AddListener(()=>m_Select?.Invoke(m_Id));
        public void Bind(CrownMapDefinition map,int index,bool selected,bool valid,Action<string> select)
            => BindLabel(map.Id,BbxCommon.LocApi.GetLocText(map.Name),
                valid?map.MaxPlayers+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0776"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0766"),index,selected,select);
        public void BindLabel(string id,string title,string detail,int index,bool selected,Action<string> select)
        {
            m_Id=id;m_Select=select;
            var root=(RectTransform)transform;root.anchorMin=root.anchorMax=new Vector2(.5f,1);root.pivot=new Vector2(.5f,.5f);
            root.sizeDelta=new Vector2(560,44);root.anchoredPosition=new Vector2(0,-22-index*50);
            ((RectTransform)m_View.transform).anchoredPosition=Vector2.zero;
            m_View.Name.text=title;m_View.Capacity.text=detail;
            m_View.Selection.color=selected?new Color(.08f,.30f,.57f):Color.clear;
        }
        protected override void OnUiClose(){m_Select=null;m_Id=null;}
    }
}
