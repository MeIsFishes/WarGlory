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
            root.sizeDelta=new Vector2(448,RowHeight);root.anchoredPosition=new Vector2(0,-RowHeight*.5f-index*RowPitch);
            ((RectTransform)m_View.transform).anchoredPosition=Vector2.zero;
            var army=state.Armies[player];
            m_View.Flag.sprite=ResourceApi.LoadSprite(CrownFactionCsvData.Get(army.Info.Faction).EmblemKey);
            m_View.Color.color=CrownPlayerColors.Color(CrownPlayerColors.ForPlayer(state,player));
            m_View.Identity.text=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0024")+(player+1)+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0596")+army.Info.Team+" · "+(CrownFactionCsvData.Get(army.Info.Faction).DisplayName);
            m_View.Result.text=(army.Info.Defeated?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0708"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0709"))+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0710")+army.Info.Recruited+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0711")+army.Info.Lost+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0712")+army.Info.Captured;
        }
    }
}
