using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private void OpenUnitOverview()
        {
            var state=component?.State;
            if(state==null || state.Winner!=-2 || component.UiBlockers>component.NonPausingUiBlockers ||
                !CrownObserver.IsLocal(state,CrownObserver.Player(state)))return;
            var menu=UiApi.GetUiController<CrownUnitOverviewController>();
            if(menu.IsShown()){menu.Dismiss();return;}
            CloseHeroMenu();CloseVillageActions();
            UiApi.GetUiController<CrownTechnologyController>().Hide();
            UiApi.GetUiController<CrownUnitOverviewController>().Open(component,(RectTransform)m_View.UnitOverview.transform);
        }
    }
}
