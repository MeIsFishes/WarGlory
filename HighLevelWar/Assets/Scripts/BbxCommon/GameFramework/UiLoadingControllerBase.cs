using BbxCommon.Ui;

namespace BbxCommon
{
 
    public abstract class UiLoadingControllerBase<T> : UiControllerBase<T> where T : UiViewBase
    {
        public abstract void OnLoading(float process);

        protected override void InitListeners()
        {
            base.InitListeners();
            var progressChanged = ModelWrapper.CreateVariableDirtyListener<float>(EControllerLifeCycle.Show, OnLoading);
            progressChanged.RebindTarget(GameEngineFacade.ProgressChanged);
        }

        protected override void OnUiShow()
        {
            base.OnUiShow();
            OnLoading(GameEngineFacade.LoadingProgress);
        }
    }
}
