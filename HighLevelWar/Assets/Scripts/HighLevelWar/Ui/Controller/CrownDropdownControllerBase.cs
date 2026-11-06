using BbxCommon.Ui;

namespace HighLevelWar
{
    public abstract class CrownDropdownControllerBase<TView> : CrownUiControllerBase<TView> where TView : UiViewBase
    {
        protected readonly CrownDropdownController Dropdown=new();
        public void Dismiss(){if(IsShown())Dropdown.Dismiss();}
        protected sealed override void OnCrownShow()
        {
            Dropdown.Open(true);
            OnDropdownShow();
        }
        protected sealed override void OnUiHide()
        {
            Dropdown.Reset();
            OnDropdownHide();
        }
        protected virtual void OnDropdownShow(){}
        protected virtual void OnDropdownHide(){}
    }
}
