using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private void ToggleUnitOverview()
        {
            var state=component?.State;
            if(state==null || state.Winner!=-2 || component.UiBlockers>component.NonPausingUiBlockers ||
                CrownUnitBonusRules.Pending(state,state.CurrentPlayer)!=null || !CrownObserver.IsLocal(state,CrownObserver.Player(state)))return;
            CloseHeroMenu();CloseVillageActions();
            UiApi.GetUiController<CrownTechnologyController>().Hide();UiApi.GetUiController<CrownUpgradeController>().Hide();
            UiApi.GetUiController<CrownUnitOverviewController>().Open(component,(RectTransform)m_View.UnitOverview.transform);
        }
        private void SyncMandatoryUnitBonus()
        {
            var state=component?.State;var page=UiApi.GetUiController<CrownUnitBonusAssignmentController>();
            if(state==null || page==null)return;
            if(page.IsShown() && page.IsPlanningConstruction)return;
            if(!CrownObserver.CanControl(state) || state.Winner!=-2 || CrownUnitBonusRules.Pending(state,state.CurrentPlayer)==null)
            {if(page.IsShown())page.Hide();return;}
            if(page.IsShown())return;
            // A query menu opened during an AI turn must not hold up the incoming owner's banner.
            CloseUnitBonusConflicts();
            if(state.Phase!=CrownPhase.Ready || component.TurnBannerPending || component.Movements.Count>0 || component.Presentations.Count>0)return;
            page.Open(component);
        }
        private void CloseUnitBonusConflicts()
        {
            CloseHeroMenu();CloseVillageActions();CloseToolDropdown();m_View.ConfirmPanel.SetActive(false);pending=null;
            UiApi.GetUiController<CrownUnitOverviewController>().Hide();
            UiApi.GetUiController<CrownTechnologyController>().Hide();UiApi.GetUiController<CrownUpgradeController>().Hide();
            UiApi.GetUiController<CrownProductionController>().Hide();UiApi.GetUiController<CrownBuildingController>().Hide();
            UiApi.GetUiController<CrownPauseController>().Hide();UiApi.GetUiController<CrownSettingsController>().Hide();
            UiApi.GetUiController<CrownLogController>().Hide();
            UiApi.GetUiController<CrownConfirmationController>().Hide();
            UiApi.GetUiController<CrownHeroPreviewController>().Hide();
            UiApi.GetUiController<CrownAttributeTooltipController>().Hide();UiApi.GetUiController<CrownTechnologyTooltipController>().Hide();
        }
        private void CloseUnitBonusPages()
        {
            UiApi.GetUiController<CrownUnitBonusAssignmentController>()?.Hide();
            UiApi.GetUiController<CrownUnitOverviewController>()?.Hide();
            UiApi.GetUiController<CrownUnitBonusTooltipController>()?.Hide();
        }
    }
}
