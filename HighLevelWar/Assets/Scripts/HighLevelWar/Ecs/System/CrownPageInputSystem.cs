using BbxCommon;
using BbxCommon.Ui;
using Unity.Entities;
using UnityEngine;
namespace HighLevelWar
{
    [DisableAutoCreation]
    public partial class CrownPageInputSystem : EcsMixSystemBase
    {
        protected override void OnSystemUpdate()
        {
            var front=GetSingletonRawComponent<CrownFrontEndComponent>();
            if(front==null)return;
            front.Hotkeys.SyncBindings();
            HandlePageCancel();
            var board=UiApi.GetUiController<CrownBoardController>();
            if(board!=null && board.IsShown())board.HandleInput(UnityEngine.Time.unscaledDeltaTime);
        }
        private void HandlePageCancel()
        {
            if(!CrownPreferences.Pressed(CrownHotkey.Cancel))return;
            var front=GetSingletonRawComponent<CrownFrontEndComponent>();if(front==null)return;
            if(front.UiInputConsumedFrame==UnityEngine.Time.frameCount)return;
            var setup=UiApi.GetUiController<CrownSetupController>();
            if(setup!=null && setup.IsShown() && setup.CancelChoice()){front.UiInputConsumedFrame=UnityEngine.Time.frameCount;return;}
            var settings=UiApi.GetUiController<CrownSettingsController>();if(settings!=null && settings.IsShown() && settings.IsRebinding)return;
            var loading=UiApi.GetUiController<CrownLoadingController>();
            if(loading!=null && loading.IsShown()){front.UiInputConsumedFrame=UnityEngine.Time.frameCount;if(loading.IsFailure)HighLevelWarGameEngine.Instance.ReturnAfterFailure();return;}
            UiControllerBase top=null;int order=int.MinValue;
            Consider(UiApi.GetUiController<CrownSetupController>(),ref top,ref order);
            Consider(UiApi.GetUiController<CrownProductionController>(),ref top,ref order);Consider(UiApi.GetUiController<CrownUpgradeController>(),ref top,ref order);
            Consider(UiApi.GetUiController<CrownBuildingController>(),ref top,ref order);
            Consider(UiApi.GetUiController<CrownPauseController>(),ref top,ref order);
            Consider(UiApi.GetUiController<CrownResultController>(),ref top,ref order);
            Consider(UiApi.GetUiController<CrownLogController>(),ref top,ref order);
            Consider(settings,ref top,ref order);Consider(UiApi.GetUiController<CrownConfirmationController>(),ref top,ref order);
            if(top!=null){front.UiInputConsumedFrame=UnityEngine.Time.frameCount;if(top==settings && settings.CancelDisplayPreview())return;top.Hide();}
        }
        private static void Consider<TView>(UiControllerBase<TView> candidate,ref UiControllerBase top,ref int order) where TView : UiViewBase
        {
            if(candidate==null || !candidate.IsShown())return;var canvas=candidate.GetComponentInParent<Canvas>();
            int rank=(canvas==null?0:canvas.sortingOrder)*1000+candidate.transform.GetSiblingIndex();if(rank>order){top=candidate;order=rank;}
        }
    }
}
