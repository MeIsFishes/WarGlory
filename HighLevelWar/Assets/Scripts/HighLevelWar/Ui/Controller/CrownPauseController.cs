using BbxCommon;
using BbxCommon.Ui;
namespace HighLevelWar
{
    public sealed class CrownPauseController : CrownUiControllerBase<CrownPauseView>
    {
        private CrownBattleComponent battle;
        protected override void OnCrownInit()
        {
            m_View.Resume.onClick.AddListener(Hide);
            m_View.Settings.onClick.AddListener(()=>UiApi.GetUiController<CrownSettingsController>().Show());
            m_View.Menu.onClick.AddListener(()=>UiApi.GetUiController<CrownConfirmationController>().AskReturnMenu());
            m_View.Surrender.onClick.AddListener(()=>{Hide();UiApi.GetUiController<CrownConfirmationController>().Ask(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0689"),new CrownAction{Kind=CrownActionKind.Surrender});});
        }
        protected override void OnCrownShow()
        {transform.SetAsLastSibling();
            battle=EcsApi.GetSingletonRawComponent<CrownBattleComponent>();if(battle==null)return;battle.UiBlockers++;
            
            bool presenting=battle.State.Phase==CrownPhase.Presenting || battle.Movements.Count>0;
            m_View.Menu.interactable=!presenting;
            m_View.Objective.text=BbxCommon.LocApi.GetLocText(CrownBoardRules.Map(battle.State).Objective);
            m_View.Surrender.interactable=!presenting && battle.State.Winner==-2 && CrownObserver.CanControl(battle.State);
        }
        protected override void OnUiHide(){if(battle!=null)battle.UiBlockers=System.Math.Max(0,battle.UiBlockers-1);battle=null;}
    }
}
