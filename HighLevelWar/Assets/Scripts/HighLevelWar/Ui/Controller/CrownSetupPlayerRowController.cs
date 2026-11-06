using System;
using BbxCommon;
using UnityEngine;
using Unity.Profiling;
namespace HighLevelWar
{
    public sealed class CrownSetupPlayerRowController : CrownUiControllerBase<CrownSetupPlayerRowView>
    {
        private static readonly ProfilerMarker BindMarker=new("CrownSetup.PlayerRow.Bind");
        public void Bind(int index,CrownPlayerSetup row,RectTransform clip,UiChoicePopup popup,Action<int,int,UiChoiceButton> open)
        {
            using var sample=BindMarker.Auto();
            var root=(RectTransform)transform;root.anchorMin=root.anchorMax=new Vector2(.5f,1);root.pivot=new Vector2(.5f,.5f);
            root.sizeDelta=new Vector2(1120,48);root.anchoredPosition=new Vector2(0,-24-index*56);
            ((RectTransform)m_View.transform).anchoredPosition=Vector2.zero;
            m_View.Number.text=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0024")+(index+1);m_View.Spawn.text=row.Enabled?(index+1).ToString():BbxCommon.LocApi.GetLocText("CROWN_TEXT_0759");
            m_View.Identity.alpha=row.Enabled?1:.48f;
            var choices=new[]{m_View.Control,m_View.Faction,m_View.Color,m_View.Team};
            for(int i=0;i<choices.Length;i++)
            {
                int column=i;var choice=choices[i];choice.ClipViewport=clip;choice.Requested=button=>open(index,column,button);popup.Register(choice);
            }
            var role=row.Control==CrownPlayerControl.RoleAi?CrownSetupRules.Role(row.RoleId):null;
            var portrait=string.IsNullOrEmpty(role?.PortraitKey)?null:ResourceApi.LoadSprite(role.PortraitKey);
            m_View.Control.Set(role?.DisplayName??ControlName(row.Control),portrait,role==null?Color.clear:portrait==null?Color.black:Color.white,true,new Vector2(24,24));
            m_View.Faction.Set(CrownFactionCsvData.Get(row.Faction).DisplayName,ResourceApi.LoadSprite(CrownFactionCsvData.Get(row.Faction).EmblemKey),Color.white,row.Enabled);
            m_View.Faction.SetSelectable(row.Enabled && row.Control!=CrownPlayerControl.RoleAi);
            m_View.Faction.Label.color=row.Control==CrownPlayerControl.RoleAi?new Color(.055f,.09f,.14f):CrownUiColors.Text;
            m_View.Color.Set(null,null,CrownPlayerColors.Color(row.ColorRgb),row.Enabled,new Vector2(16,16));
            m_View.Team.Set(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0774")+row.Team,null,Color.clear,row.Enabled);
            m_View.Error.text="";
        }
        public void SetError(bool error)=>m_View.Error.text=error?"!":"";
        public void FocusControl()
        {
            if(UnityEngine.EventSystems.EventSystem.current!=null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(m_View.Control.Button.gameObject);
        }
        public static string ControlName(CrownPlayerControl control)=>control==CrownPlayerControl.Local?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0763"):control==CrownPlayerControl.Closed?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0750"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0778");
        protected override void OnUiClose(){m_View.Control.Requested=m_View.Faction.Requested=m_View.Color.Requested=m_View.Team.Requested=null;}
    }
}
