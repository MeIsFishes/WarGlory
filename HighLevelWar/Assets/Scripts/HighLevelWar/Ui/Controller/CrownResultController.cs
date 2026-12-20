using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownResultController : CrownUiControllerBase<CrownResultView>
    {
        private float elapsed;
        private bool defeated;
        private CrownBoardController board;
        private CrownBattleComponent battle;
        protected override void OnCrownInit()
        {
            m_View.Map.onClick.AddListener(Hide);
            m_View.Inspect.onClick.AddListener(Hide);m_View.Menu.onClick.AddListener(()=>HighLevelWarGameEngine.Instance.EnterInitialStageGroup());
            m_View.Retry.onClick.AddListener(()=>{var state=EcsApi.GetSingletonRawComponent<CrownBattleComponent>()?.State;if(state!=null)HighLevelWarGameEngine.Instance.EnterBattleStageGroup(CrownBattleStageStartupData.FromState(state));});
            m_View.Setup.onClick.AddListener(()=>{EcsApi.GetSingletonRawComponent<CrownFrontEndComponent>().OpenSetup=true;HighLevelWarGameEngine.Instance.EnterInitialStageGroup();});
        }
        protected override void OnCrownShow()
        {transform.SetAsLastSibling();
            battle=EcsApi.GetSingletonRawComponent<CrownBattleComponent>();var s=battle?.State;if(s==null)return;
            battle.UiBlockers++;
            board=UiApi.GetUiController<CrownBoardController>();board?.ShowFinalMap(m_View.FinalMapViewport);
            int count=0,teams=0;
            for(int i=0;i<s.Armies.Length;i++)
            {
                if(!CrownTeamRules.IsParticipant(s,i))continue;
                count++;
                bool first=true;
                for(int j=0;j<i;j++)if(CrownTeamRules.SameTeam(s,i,j)){first=false;break;}
                if(first)teams++;
            }
            m_View.Players.ModifyCount<CrownResultPlayerRowController>(count);
            m_View.PlayerScroll.content.SetSizeWithCurrentAnchors(UnityEngine.RectTransform.Axis.Vertical,System.Math.Max(1,count*CrownResultPlayerRowController.RowPitch-(CrownResultPlayerRowController.RowPitch-CrownResultPlayerRowController.RowHeight)));
            int row=0;for(int player=0;player<s.Armies.Length;player++)
                if(CrownTeamRules.IsParticipant(s,player))m_View.Players.GetItem<CrownResultPlayerRowController>(row).Bind(row++,s,player);
            m_View.PlayerScroll.StopMovement();m_View.PlayerScroll.verticalNormalizedPosition=1;
            int team=CrownTeamRules.WinnerTeam(s);
            bool draw=s.Winner<0;
            defeated=!draw && !CrownObserver.IsSpectating(s) && s.Armies[CrownObserver.Player(s)].Info.Team!=team;
            CrownAudio.Play(defeated?"Defeat":"Victory");
            m_View.Meta.text=LocApi.GetLocText("CROWN_REPORT_META",LocApi.GetLocText(CrownBoardRules.Map(s).Name),s.Round);
            m_View.Result.text=LocApi.GetLocText(draw?"CROWN_TEXT_0704":defeated?"CROWN_REPORT_LOSS":"CROWN_REPORT_WIN");
            m_View.Result.color=defeated?new Color32(242,199,183,255):new Color32(255,220,141,255);
            m_View.Tint.color=defeated?new Color32(37,12,22,211):new Color32(4,17,34,198);
            m_View.Laurel.color=defeated?new Color32(211,159,145,135):new Color32(242,201,120,234);
            m_View.Laurel.rectTransform.localRotation=Quaternion.Euler(0,0,defeated?180:0);
            m_View.Laurel.rectTransform.localScale=Vector3.one*(defeated?.9f:1);
            m_View.Reason.text=draw?s.VictoryReason:LocApi.GetLocText("CROWN_REPORT_REASON",team,s.VictoryReason);
            m_View.Stats.text=LocApi.GetLocText("CROWN_REPORT_COUNT",count,teams);
            var flag=draw?null:ResourceApi.LoadSprite(CrownFactionCsvData.Get(s.Armies[s.Winner].Info.Faction).EmblemKey);
            m_View.LeftFlag.sprite=m_View.RightFlag.sprite=flag;
            m_View.LeftFlag.enabled=m_View.RightFlag.enabled=flag!=null;
            m_View.LeftFlag.color=m_View.RightFlag.color=defeated?new Color(.73f,.66f,.64f):Color.white;
            elapsed=0;
            OnCrownUpdate(0);
        }

        protected override void OnCrownUpdate(float deltaTime)
        {
            if(elapsed>=.58f)return;
            elapsed=CrownPreferences.Current.ReduceUiMotion?.58f:elapsed+deltaTime;
            m_View.Report.alpha=Mathf.Clamp01(elapsed/.28f);
            float rise=1-Mathf.SmoothStep(0,1,elapsed/.52f);
            m_View.LeftFlag.rectTransform.anchoredPosition=new Vector2(-427,412+rise*52);
            m_View.RightFlag.rectTransform.anchoredPosition=new Vector2(427,412+rise*52);
            float enter=1-Mathf.SmoothStep(0,1,elapsed/(defeated?.58f:.46f));
            m_View.Result.rectTransform.anchoredPosition=new Vector2(0,362+(defeated?28:0)*enter);
            m_View.Result.rectTransform.localScale=Vector3.one*(1+(defeated?0:.18f)*enter);
        }
        protected override void OnUiHide()
        {
            board?.RestoreFinalMap();board=null;
            if(battle!=null)battle.UiBlockers=System.Math.Max(0,battle.UiBlockers-1);
            battle=null;
        }
    }
}
