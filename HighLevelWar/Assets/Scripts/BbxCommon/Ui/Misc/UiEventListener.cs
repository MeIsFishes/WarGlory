using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace BbxCommon.Ui
{
    public enum EUiEvent
    {
        PointerDown,
        PointerUp,
        PointerEnter,
        PointerExit,
        PointerClick,
        PointerMove,
        Drag,
        Hover,
    }

    /// <summary>Shared dwell gate for UI targets and virtual targets such as map cells.</summary>
    public struct UiHoverDelay<T>
    {
        public const double DelaySeconds = 0.3;
        private T target;
        private bool hasTarget;
        private double readyAt;
        public bool IsWaiting { get; private set; }

        public bool IsTarget(T value) => hasTarget && EqualityComparer<T>.Default.Equals(target, value);

        // Remains ready until the target changes or Reset is called. Consumers decide
        // whether to deliver once or refresh an already visible preview after a model change.
        public bool IsReady(T value, double now)
        {
            if (!IsTarget(value))
            {
                target = value;
                hasTarget = true;
                readyAt = now + DelaySeconds;
                IsWaiting = true;
            }
            if (IsWaiting && now >= readyAt) IsWaiting = false;
            return !IsWaiting;
        }

        public void Reset()
        {
            target = default;
            hasTarget = false;
            IsWaiting = false;
            readyAt = 0;
        }
    }

    public class UiEventListener : BbxUiItem, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler,
        IPointerMoveHandler, IDragHandler, IInitializePotentialDragHandler, IBeginDragHandler, IEndDragHandler
    {
        public UnityAction<PointerEventData> OnPointerDown;
        public UnityAction<PointerEventData> OnPointerUp;
        public UnityAction<PointerEventData> OnPointerEnter;
        public UnityAction<PointerEventData> OnHover;
        public UnityAction<PointerEventData> OnPointerExit;
        public UnityAction<PointerEventData> OnPointerClick;
        public UnityAction<PointerEventData> OnPointerMove;
        public UnityAction<PointerEventData> OnDrag;
        // Opt-in for interactive rows inside a ScrollRect; pointer callbacks must not swallow scrolling.
        public bool ForwardScrollDrag;
        private UnityEngine.UI.ScrollRect scrollDrag;
        private UiHoverDelay<int> hoverDelay;
        private PointerEventData hoverData;
        private Coroutine hoverRoutine;

        public void CancelHover()
        {
            if (hoverRoutine != null) StopCoroutine(hoverRoutine);
            hoverRoutine = null;
            hoverData = null;
            hoverDelay.Reset();
        }

        private void OnDisable() => CancelHover();

        private IEnumerator WaitForHover()
        {
            while (hoverData != null)
            {
                TickHover(Time.unscaledTimeAsDouble, Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2) || hoverData.dragging);
                yield return null;
            }
            hoverRoutine = null;
        }

        private void TickHover(double now, bool pointerBusy)
        {
            if (hoverData == null) return;
            if (pointerBusy) { hoverDelay.Reset(); return; }
            if (!hoverDelay.IsReady(hoverData.pointerId, now)) return;
            var data = hoverData;
            hoverData = null;
            OnHover?.Invoke(data);
        }

        public void AddCallback(EUiEvent uiEvent, UnityAction<PointerEventData> callback)
        {
            switch (uiEvent)
            {
                case EUiEvent.PointerDown:
                    OnPointerDown += callback;
                    break;
                case EUiEvent.PointerUp:
                    OnPointerUp += callback;
                    break;
                case EUiEvent.PointerEnter:
                    OnPointerEnter += callback;
                    break;
                case EUiEvent.Hover:
                    OnHover += callback;
                    break;
                case EUiEvent.PointerExit:
                    OnPointerExit += callback;
                    break;
                case EUiEvent.PointerClick:
                    OnPointerClick += callback;
                    break;
                case EUiEvent.PointerMove:
                    OnPointerMove += callback;
                    break;
                case EUiEvent.Drag:
                    OnDrag += callback;
                    break;
            }
        }

        public void RemoveCallback(EUiEvent uiEvent, UnityAction<PointerEventData> callback)
        {
            switch (uiEvent)
            {
                case EUiEvent.PointerDown:
                    OnPointerDown -= callback;
                    break;
                case EUiEvent.PointerUp:
                    OnPointerUp -= callback;
                    break;
                case EUiEvent.PointerEnter:
                    OnPointerEnter -= callback;
                    break;
                case EUiEvent.Hover:
                    OnHover -= callback;
                    break;
                case EUiEvent.PointerExit:
                    OnPointerExit -= callback;
                    break;
                case EUiEvent.PointerClick:
                    OnPointerClick -= callback;
                    break;
                case EUiEvent.PointerMove:
                    OnPointerMove -= callback;
                    break;
                case EUiEvent.Drag:
                    OnDrag -= callback;
                    break;
            }
        }

        void IPointerDownHandler.OnPointerDown(PointerEventData eventData)
        {
            OnPointerDown?.Invoke(eventData);
        }

        void IPointerUpHandler.OnPointerUp(PointerEventData eventData)
        {
            OnPointerUp?.Invoke(eventData);
        }

        void IPointerEnterHandler.OnPointerEnter(PointerEventData eventData)
        {
            CancelHover();
            OnPointerEnter?.Invoke(eventData);
            if (OnHover != null && isActiveAndEnabled)
            {
                hoverData = eventData;
                hoverDelay.IsReady(eventData.pointerId, Time.unscaledTimeAsDouble);
                hoverRoutine = StartCoroutine(WaitForHover());
            }
        }

        void IPointerExitHandler.OnPointerExit(PointerEventData eventData)
        {
            CancelHover();
            OnPointerExit?.Invoke(eventData);
        }

        void IPointerClickHandler.OnPointerClick(PointerEventData eventData)
        {
            OnPointerClick?.Invoke(eventData);
        }

        void IPointerMoveHandler.OnPointerMove(PointerEventData eventData)
        {
            OnPointerMove?.Invoke(eventData);
        }

        void IDragHandler.OnDrag(PointerEventData eventData)
        {
            if(ForwardScrollDrag && scrollDrag!=null)scrollDrag.OnDrag(eventData);
            OnDrag?.Invoke(eventData);
        }
        void IInitializePotentialDragHandler.OnInitializePotentialDrag(PointerEventData eventData)
        {
            scrollDrag=ForwardScrollDrag?GetComponentInParent<UnityEngine.UI.ScrollRect>():null;
            if(scrollDrag!=null)scrollDrag.OnInitializePotentialDrag(eventData);
        }
        void IBeginDragHandler.OnBeginDrag(PointerEventData eventData)
        {
            if(scrollDrag!=null)scrollDrag.OnBeginDrag(eventData);
        }
        void IEndDragHandler.OnEndDrag(PointerEventData eventData)
        {
            if(scrollDrag!=null)scrollDrag.OnEndDrag(eventData);
            scrollDrag=null;
        }
    }
}
