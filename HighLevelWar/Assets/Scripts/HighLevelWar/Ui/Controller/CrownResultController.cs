using BbxCommon;
using BbxCommon.Ui;
namespace HighLevelWar
{
    public sealed class CrownResultController : CrownUiControllerBase<CrownResultView>
    {
        private CrownBoardController board;
        private CrownBattleComponent battle;
        protected override void OnCrownInit()
        {
            m_View.Inspect.onClick.AddListener(Hide);m_View.Menu.onClick.AddListener(()=>HighLevelWarGameEngine.Instance.EnterInitialStageGroup());
            m_View.Retry.onClick.AddListener(()=>{var state=EcsApi.GetSingletonRawComponent<CrownBattleComponent>()?.State;if(state!=null)HighLevelWarGameEngine.Instance.EnterBattleStageGroup(CrownBattleStageStartupData.FromState(state));});
            m_View.Setup.onClick.AddListener(()=>{EcsApi.GetSingletonRawComponent<CrownFrontEndComponent>().OpenSetup=true;HighLevelWarGameEngine.Instance.EnterInitialStageGroup();});
        }
        protected override void OnCrownShow()
        {transform.SetAsLastSibling();
            battle=EcsApi.GetSingletonRawComponent<CrownBattleComponent>();var s=battle?.State;if(s==null)return;
            battle.UiBlockers++;
            board=UiApi.GetUiController<CrownBoardController>();board?.ShowFinalMap(m_View.FinalMapViewport);
            int count=0;foreach(var army in s.Armies)if(army.Info.Control!=CrownPlayerControl.Closed)count++;
            m_View.Players.ModifyCount<CrownResultPlayerRowController>(count);
            m_View.PlayerScroll.content.SetSizeWithCurrentAnchors(UnityEngine.RectTransform.Axis.Vertical,System.Math.Max(1,count*CrownResultPlayerRowController.RowPitch-(CrownResultPlayerRowController.RowPitch-CrownResultPlayerRowController.RowHeight)));
            int row=0;for(int player=0;player<s.Armies.Length;player++)
                if(CrownTeamRules.IsParticipant(s,player))m_View.Players.GetItem<CrownResultPlayerRowController>(row).Bind(row++,s,player);
            m_View.PlayerScroll.StopMovement();m_View.PlayerScroll.verticalNormalizedPosition=1;
            int team=CrownTeamRules.WinnerTeam(s),observer=CrownObserver.Player(s);
            CrownAudio.Play(s.Winner<0 || s.Armies[observer].Info.Team==team?"Victory":"Defeat");
            m_View.Result.text=(s.Winner==-1?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0704"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0705")+team+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0706"))+"\n<size=24>"+s.VictoryReason+"</size>";
            m_View.Stats.text=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0680")+s.Round+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0707");

        }
        protected override void OnUiHide()
        {
            board?.RestoreFinalMap();board=null;
            if(battle!=null)battle.UiBlockers=System.Math.Max(0,battle.UiBlockers-1);
            battle=null;
        }
    }
}
