using System;
using BbxCommon;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownSettlementStageRowController : CrownUiControllerBase<CrownSettlementStageRowView>
    {
        private string m_Route, m_Stage, m_Visual;
        private Action<string,string> m_Select;
        private Action<string,bool> m_Enable;
        protected override void OnCrownInit()
        {
            m_View.Select.onClick.AddListener(()=>m_Select?.Invoke(m_Route,m_Stage));
            m_View.Enabled.onValueChanged.AddListener(value=>m_Enable?.Invoke(m_Visual,value));
        }
        public void Bind(CrownSettlementVisualCsvData node,CrownSettlementRouteDefinition route,CrownSettlementStageDefinition stage,int index,int routeNumber,bool selected,bool canEnable,
            Action<string,string> select,Action<string,bool> enable)
        {
            m_Route=route?.Id;m_Stage=stage?.Id;m_Visual=node.Id;m_Select=select;m_Enable=enable;
            var rect=(RectTransform)transform;rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);rect.pivot=new Vector2(.5f,1);
            rect.anchoredPosition=new Vector2(0,-index*100);rect.sizeDelta=new Vector2(342,92);
            string name=stage?.DisplayName??LocApi.GetLocText(node.DisplayName);
            m_View.Name.text=node.Level>1?LocApi.GetLocText("CROWN_MENU_UpgradeNode",name):name;
            m_View.Details.text=stage!=null?LocApi.GetLocText("CROWN_MENU_StageRow",routeNumber,node.Level,stage.Food,stage.Gold)
                :LocApi.GetLocText(canEnable?"CROWN_MENU_NodeClosed":"CROWN_MENU_NodePrerequisite",routeNumber,node.Level);
            m_View.Select.interactable=stage!=null;m_View.Enabled.SetIsOnWithoutNotify(stage!=null);
            m_View.Enabled.interactable=stage!=null || canEnable;
            m_View.Selection.color=selected?new Color(.85f,.64f,.25f,.32f):new Color(.1f,.16f,.21f,.82f);
        }
        protected override void OnUiClose(){m_Select=null;m_Enable=null;m_Route=m_Stage=m_Visual=null;}
    }
}
