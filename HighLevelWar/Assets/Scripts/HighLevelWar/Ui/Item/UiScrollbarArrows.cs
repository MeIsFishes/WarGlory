using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    /// <summary>Two reusable step buttons for a native scrollbar; owns no page or gameplay state.</summary>
    public sealed class UiScrollbarArrows : BbxUiItem,IUiInit,IUiShow,IUiUpdate,IUiDestroy
    {
        public Scrollbar Scrollbar;
        public Button Decrease,Increase;
        [Range(.01f,1f)] public float Step=.1f;

        void IUiInit.OnUiInit(UiControllerBase controller)
        {
            Decrease.onClick.AddListener(DecreaseValue);
            Increase.onClick.AddListener(IncreaseValue);
        }
        void IUiShow.OnUiShow(UiControllerBase controller)=>Refresh();
        void IUiUpdate.OnUiUpdate(UiControllerBase controller,float deltaTime)=>Refresh();
        void IUiDestroy.OnUiDestroy(UiControllerBase controller)
        {
            Decrease.onClick.RemoveListener(DecreaseValue);
            Increase.onClick.RemoveListener(IncreaseValue);
        }
        private void DecreaseValue()=>Move(-Step);
        private void IncreaseValue()=>Move(Step);
        private void Move(float delta)
        {
            if(Scrollbar.IsActive() && Scrollbar.IsInteractable() && Scrollbar.size<.9999f)
                Scrollbar.value=Mathf.Clamp01(Scrollbar.value+delta);
            Refresh();
        }
        private void Refresh()
        {
            bool available=Scrollbar.IsActive() && Scrollbar.IsInteractable() && Scrollbar.size<.9999f;
            Decrease.interactable=available;
            Increase.interactable=available;
        }
    }
}
