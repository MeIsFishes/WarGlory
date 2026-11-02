using BbxCommon;
using BbxCommon.Ui;
namespace HighLevelWar
{
    public sealed class CrownConfirmationController : CrownUiControllerBase<CrownConfirmationView>
    {
        private CrownAction action;private bool armed;
        private int operation;private CrownBattleComponent battle;
        private System.Action m_Confirmed;
        protected override void OnCrownInit(){m_View.Back.onClick.AddListener(Hide);m_View.Confirm.onClick.AddListener(Confirm);}
        public void Ask(string message,CrownAction value)
        {
            var s=EcsApi.GetSingletonRawComponent<CrownBattleComponent>()?.State;if(s==null || !CrownObserver.CanControl(s) || s.Phase!=CrownPhase.Ready)return;
            m_Confirmed=null;operation=0;action=value;action.Player=s.CurrentPlayer;action.Revision=s.Revision;armed=true;m_View.Message.text=message;Show();
        }
        public void AskConfirmation(string message,System.Action confirmed)
        {
            if(IsShown())Hide();
            m_Confirmed=confirmed;operation=4;armed=confirmed!=null;m_View.Message.text=message;Show();
        }
        public void AskReturnMenu()
        {
            var state=EcsApi.GetSingletonRawComponent<CrownBattleComponent>()?.State;
            if(state==null || (state.Phase!=CrownPhase.Ready && state.Phase!=CrownPhase.Finished))return;
            m_Confirmed=null;operation=3;armed=true;
            m_View.Message.text=BbxCommon.LocApi.GetLocText("CROWN_RETURN_MENU");
            Show();
        }


        protected override void OnCrownShow()
        {
            transform.SetAsLastSibling();battle=EcsApi.GetSingletonRawComponent<CrownBattleComponent>();if(battle!=null)battle.UiBlockers++;
            bool danger=operation!=0 || action.Kind==CrownActionKind.CancelOrder || action.Kind==CrownActionKind.Surrender;
            m_View.Confirm.targetGraphic.color=danger?m_View.DangerConfirmTint:m_View.NormalConfirmTint;
        }
        private void Confirm()
        {
            var c=EcsApi.GetSingletonRawComponent<CrownBattleComponent>();
            if(!armed){Hide();return;}
            if(operation==4)
            {
                var confirmed=m_Confirmed;m_Confirmed=null;armed=false;Hide();confirmed?.Invoke();return;
            }

            if(operation==3){Hide();HighLevelWarGameEngine.Instance.EnterInitialStageGroup();return;}

            if(armed && c?.State!=null && c.Commands.Count==0 && c.State.Phase==CrownPhase.Ready)c.Commands.Enqueue(action);
            Hide();
        }
        protected override void OnUiHide(){armed=false;m_Confirmed=null;if(battle!=null)battle.UiBlockers=System.Math.Max(0,battle.UiBlockers-1);battle=null;}
        protected override void OnUiClose(){armed=false;m_Confirmed=null;}
    }
}
