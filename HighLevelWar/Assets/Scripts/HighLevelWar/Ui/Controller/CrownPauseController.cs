using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;

namespace HighLevelWar
{
    public sealed class CrownPauseController : CrownUiControllerBase<CrownPauseView>
    {
        private CrownBattleComponent battle;
        private readonly CrownDropdownController dropdown=new();

        protected override void OnCrownInit()
        {
            m_View.Outside.onClick.AddListener(dropdown.Dismiss);
            m_View.Log.onClick.AddListener(()=>{Hide();UiApi.GetUiController<CrownLogController>().Show();});
            m_View.Settings.onClick.AddListener(()=>{Hide();UiApi.GetUiController<CrownSettingsController>().Show();});
            m_View.Menu.onClick.AddListener(()=>{Hide();UiApi.GetUiController<CrownConfirmationController>().AskReturnMenu();});
            m_View.Surrender.onClick.AddListener(()=>
            {
                Hide();
                UiApi.GetUiController<CrownConfirmationController>().Ask(LocApi.GetLocText("CROWN_TEXT_0689"),
                    new CrownAction{Kind=CrownActionKind.Surrender});
            });
        }

        protected override void OnCrownShow()
        {
            transform.SetAsLastSibling();
            battle=EcsApi.GetSingletonRawComponent<CrownBattleComponent>();
            if(battle==null){Hide();return;}
            battle.UiBlockers++;
            var board=UiApi.GetUiController<CrownBoardController>();
            var inset=board.PanelTopLeftInset(m_View.Panel);
            m_View.Clip.anchoredPosition=new Vector2(-24+inset.x,-board.ResourceBarHeight-12-inset.y);
            dropdown.Open(true);
            OnCrownUpdate(0);
        }
        internal void Dismiss()=>dropdown.Dismiss();
        protected override void OnCrownUpdate(float deltaTime)
        {
            if(battle?.State==null || dropdown.Update(deltaTime)){Hide();return;}
            var state=battle.State;
            bool ready=state.Phase==CrownPhase.Ready && battle.Movements.Count==0;
            m_View.Menu.interactable=ready || state.Phase==CrownPhase.Finished;
            m_View.Surrender.interactable=ready && state.Winner==-2 && battle.Commands.Count==0 && CrownObserver.CanControl(state);
            m_View.Panel.anchoredPosition=Vector2.up*(m_View.Panel.rect.height*(1-dropdown.Reveal));
        }
        protected override void OnUiHide()
        {
            dropdown.Reset();
            if(battle!=null)battle.UiBlockers=System.Math.Max(0,battle.UiBlockers-1);
            battle=null;
        }
    }
}
