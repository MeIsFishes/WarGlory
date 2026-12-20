using System;
using BbxCommon.Ui;
using UnityEngine.EventSystems;

namespace HighLevelWar
{
    // Pointer previews are handled by UiEventListener. A mouse click must not pin the detail.
    public sealed class UiPreviewFocus : BbxUiItem, ISelectHandler, IDeselectHandler
    {
        public Action<bool> Changed;
        public bool Active { get; private set; }
        public void OnSelect(BaseEventData data)
        {
            if(data is PointerEventData || Active)return;
            Active=true;
            Changed?.Invoke(true);
        }
        public void OnDeselect(BaseEventData data)=>Release();
        private void OnDisable()=>Release();
        private void Release()
        {
            if(!Active)return;
            Active=false;
            Changed?.Invoke(false);
        }
    }
}
