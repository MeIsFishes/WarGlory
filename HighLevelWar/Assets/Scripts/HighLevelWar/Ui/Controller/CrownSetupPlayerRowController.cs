using System;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
using Unity.Profiling;
namespace HighLevelWar
{
    public sealed class CrownSetupPlayerRowController : CrownUiControllerBase<CrownSetupPlayerRowView>
    {
        private static readonly ProfilerMarker BindMarker=new("CrownSetup.PlayerRow.Bind");
        private int m_Slot;
        private Action<int,int> m_ChangeLevel;
        protected override void OnCrownInit()
        {
            BindLevelTooltip(m_View.IncreaseLevelHover);
            BindLevelTooltip(m_View.DecreaseLevelHover);
            m_View.IncreaseLevel.onClick.AddListener(()=>m_ChangeLevel?.Invoke(m_Slot,1));
            m_View.DecreaseLevel.onClick.AddListener(()=>m_ChangeLevel?.Invoke(m_Slot,-1));
        }
        private static void BindLevelTooltip(UiEventListener hover)
        {
            var anchor=(RectTransform)hover.transform;
            hover.AddCallback(EUiEvent.Hover,_=>UiApi.GetUiController<CrownAttributeTooltipController>().Open(
                anchor,null,()=>LocApi.GetLocText("CROWN_AI_RESOURCE_LEVEL_HINT")));
            hover.AddCallback(EUiEvent.PointerExit,_=>UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseFor(anchor));
        }
        public void Bind(int index,CrownPlayerSetup row,RectTransform clip,UiChoicePopup popup,Action<int,int,UiChoiceButton> open,Action<int,int> changeLevel)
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
            m_Slot=index;m_ChangeLevel=changeLevel;
            m_View.ResourceLevelGroup.gameObject.SetActive(role!=null);
            m_View.ResourceLevel.text=row.AiResourceLevel>0?"+"+row.AiResourceLevel:"0";
            m_View.IncreaseLevel.interactable=row.AiResourceLevel<CrownSetupRules.MaxAiResourceLevel;
            m_View.DecreaseLevel.interactable=row.AiResourceLevel>0;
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
        protected override void OnUiClose(){UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseForPanel(m_View.ResourceLevelGroup);m_ChangeLevel=null;m_View.Control.Requested=m_View.Faction.Requested=m_View.Color.Requested=m_View.Team.Requested=null;}
    }
}
