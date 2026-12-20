using BbxCommon;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownResultPlayerRowController : CrownUiControllerBase<CrownResultPlayerRowView>
    {
        public const float RowHeight=80,RowPitch=88;
        public void Bind(int index,CrownBattleState state,int player)
        {
            var root=(RectTransform)transform;root.anchorMin=root.anchorMax=new Vector2(.5f,1);root.pivot=new Vector2(.5f,.5f);
            root.sizeDelta=new Vector2(840,RowHeight);root.anchoredPosition=new Vector2(0,-RowHeight*.5f-index*RowPitch);
            ((RectTransform)m_View.transform).anchoredPosition=Vector2.zero;
            var army=state.Armies[player];
            m_View.Flag.sprite=ResourceApi.LoadSprite(CrownFactionCsvData.Get(army.Info.Faction).HeaderFlagKey);
            m_View.Color.color=CrownPlayerColors.Color(CrownPlayerColors.ForPlayer(state,player));
            var info=army.Info;
            string name=info.Identity?.Name;
            if(string.IsNullOrWhiteSpace(name))name=LocApi.GetLocText("CROWN_TEXT_0024")+(player+1);
            m_View.Identity.text=name;
            m_View.Team.text=LocApi.GetLocText("CROWN_REPORT_TEAM",CrownFactionCsvData.Get(info.Faction).DisplayName,info.Team);
            m_View.Recruited.text=info.Recruited.ToString();
            m_View.Lost.text=info.Lost.ToString();
            m_View.Captured.text=info.Captured.ToString();
            m_View.Result.text=LocApi.GetLocText(info.Defeated?"CROWN_TEXT_0708":"CROWN_TEXT_0709");
            m_View.Result.color=info.Defeated?new Color(.51f,.14f,.10f):new Color(.11f,.29f,.17f);
        }
    }
}
