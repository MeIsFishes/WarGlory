using System;
using System.Collections.Generic;
using UnityEngine;
using Sirenix.OdinInspector;
using Unity.Entities.UniversalDelegates;

namespace BbxCommon.Ui
{
    public class UiList : BbxUiItem, IUiPreInit, IUiInit, IUiOpen, IUiShow, IUiHide, IUiClose, IUiDestroy, IUiUpdate
    {
        #region Wrapper
        /// <summary>
        /// Functions for getting, adding and removing items.
        /// </summary>
        public ItemWpData ItemWrapper => new ItemWpData(this);

        [Serializable]
        public struct ItemWpData
        {
            [SerializeField]
            private UiList m_Ref;
            public ItemWpData(UiList obj) { m_Ref = obj; }
            /// <summary>
            /// Item count in the <see cref="UiList"/>.
            /// </summary>
            public readonly int Count => m_Ref.m_UiItems.Count;
            public readonly int VisibleCount => m_Ref.VisibleCount;
            public void SetItemVisible(int index, bool visible) => m_Ref.SetItemVisible(index, visible);
            public T AddItem<T>(int index) where T :UiControllerBase => m_Ref.AddItem<T>(index);
            public T AddItem<T>() where T : UiControllerBase => m_Ref.AddItem<T>();
            public T GetItem<T>(int index) where T : UiControllerBase => m_Ref.GetItem<T>(index);
            public void RemoveItem(int index) => m_Ref.RemoveItem(index);
            public void ClearItems() => m_Ref.ClearItems();
            /// <summary>
            /// Modify item count. Remove excessive items or create items in type T to achieve the required quantity.
            /// If there are items in multiple types, it's strongly recommended to think of modifying manually.
            /// </summary>
            public void ModifyCount<T>(int count) where T : UiControllerBase => m_Ref.ModifyCount<T>(count);
        }
        #endregion

        #region Structs and Variables
        private struct ItemInfo
        {
            public GameObject GameObject;
            public UiControllerBase UiController;
            public Vector3 FromPosition;
            public Vector3 ToPosition;
            public bool IsInTranslation;
            public bool Hidden;
            public float TranslationElapsedTime;
        }

        public enum EArrangement
        {
            /// <summary>
            /// Giving numbers of a single line and padding space, set each item to the calculated slot.
            /// </summary>
            ConstantSlot,
            /// <summary>
            /// Giving a area space, spread items evenly on it.
            /// </summary>
            AreaFit,
            /// <summary>
            /// Only manage item lifecycle. Item positions are controlled by the caller.
            /// </summary>
            Manual,
        }

        public enum EDirection
        {
            Horizontal,
            Vertical,
        }

        [InfoBox("ConstantSlot: Set items to calculated positions, without any fix." +
            "\nAreaFit: Spread items evenly on the area space, which identical to the RectTransform.size value." +
            "\nManual: Only manage item lifecycle and preserve positions assigned by callers.")]
        public EArrangement ArragementType;

        [FoldoutGroup("ConstantSlot"), LabelText("Direction")]
        [ShowIf("@ArragementType == EArrangement.ConstantSlot")]
        public EDirection ConstantSlotDirection;
        [FoldoutGroup("ConstantSlot"), LabelText("SlotSize")]
        [ShowIf("@ArragementType == EArrangement.ConstantSlot")]
        public Vector2 ConstantSlotSize;

        [FoldoutGroup("AreaFit"), LabelText("Direction")]
        [ShowIf("@ArragementType == EArrangement.AreaFit")]
        public EDirection AreaDirection;
        [FoldoutGroup("AreaFit"), LabelText("SlotSize")]
        [ShowIf("@ArragementType == EArrangement.AreaFit")]
        public Vector2 AreaSlotSize;

        [FoldoutGroup("Translation")]
        [Tooltip("Check this option to make items to do a smooth translation, or items will flicker to target positions.")]
        public bool UseTranslation;
        [FoldoutGroup("Translation"), ShowIf("UseTranslation")]
        public AnimationCurve TranslationCurve;
        [FoldoutGroup("Translation"), ShowIf("UseTranslation")]
        public float TranslationTime;
        #endregion

        #region Life Cycle
        private bool m_ListShown;

        bool IUiPreInit.OnUiPreInit(UiViewBase uiView)
        {
            return true;
        }

        void IUiInit.OnUiInit(UiControllerBase uiController)
        {
            if (TranslationCurve != null && TranslationCurve.keys.Length > 0)
                m_TranslationCurveTime = TranslationCurve[TranslationCurve.keys.Length - 1].time;
            m_ConstantSlotHelper = new ConstantSlotHelper(this);
        }

        void IUiOpen.OnUiOpen(UiControllerBase uiController)
        {
            SimplePool.Alloc(out m_InTranslationItemIndexes);
        }

        void IUiShow.OnUiShow(UiControllerBase uiController)
        {
            m_ListShown = true;
            for (int i = 0; i < m_UiItems.Count; i++)
                if (!m_UiItems[i].Hidden) SetItemShown(m_UiItems[i], true);
        }

        void IUiHide.OnUiHide(UiControllerBase uiController)
        {
            m_ListShown = false;
            for (int i = 0; i < m_UiItems.Count; i++)
                SetItemShown(m_UiItems[i], false);
        }

        void IUiClose.OnUiClose(UiControllerBase uiController)
        {
            ClearItems();
            m_InTranslationItemIndexes.CollectToPool();
            m_InTranslationItemIndexes = null;
        }

        void IUiDestroy.OnUiDestroy(UiControllerBase uiController)
        {
            for (int i = 0; i < m_UiItems.Count; i++)
            {
                if (m_UiItems[i].UiController != null)
                    m_UiItems[i].UiController.Destroy();
            }
        }

        void IUiUpdate.OnUiUpdate(UiControllerBase uiController, float deltaTime)
        {
            UpdateTranslation(deltaTime);
        }
        #endregion

        #region Item Interfaces
        public T AddItem<T>(int index) where T : UiControllerBase
        {
            var uiController = UiApi.OpenUiController<T>(transform);
            if (uiController == null)
            {
#if UNITY_EDITOR
                DebugApi.LogError("You are creating a UiController has not been pre-loaded.");
#endif
                return null;
            }
            var itemInfo = new ItemInfo();
            uiController.Show();
            itemInfo.GameObject = uiController.gameObject;
            itemInfo.UiController = uiController;
            itemInfo.GameObject.transform.localPosition = Vector3.zero;   // create at center point
            if (index < m_UiItems.Count) ShiftTranslationIndexes(index, 1);
            m_UiItems.Insert(index, itemInfo);
            RefreshLayout();
            return uiController;
        }

        public T AddItem<T>() where T : UiControllerBase
        {
            return AddItem<T>(m_UiItems.Count);
        }

        public T GetItem<T>(int index) where T : UiControllerBase
        {
            return (T)(m_UiItems[index].UiController);
        }

        /// <summary>Hides or shows an owned item without closing it or changing its item index.</summary>
        public void SetItemVisible(int index, bool visible)
        {
            var item = m_UiItems[index];
            bool hidden = !visible;
            if (item.Hidden == hidden) return;

            item.Hidden = hidden;
            if (item.Hidden && item.IsInTranslation)
            {
                item.IsInTranslation = false;
                m_InTranslationItemIndexes.Remove(index);
            }
            m_UiItems[index] = item;
            m_LayoutItemIndexes ??= new List<int>(m_UiItems.Count);
            RefreshLayout();
            if (!visible || m_ListShown) SetItemShown(item, visible);
        }

        private static void SetItemShown(ItemInfo item, bool shown)
        {
            if (item.UiController == null) item.GameObject.SetActive(shown);
            else if (shown) item.UiController.Show();
            else item.UiController.Hide();
        }

        public void RemoveItem(int index)
        {
            if (m_UiItems[index].UiController != null)
                m_UiItems[index].UiController.Close();
            else
                m_UiItems[index].GameObject.Destroy();
            m_UiItems.RemoveAt(index);
            m_InTranslationItemIndexes.Remove(index);
            if (index < m_UiItems.Count) ShiftTranslationIndexes(index + 1, -1);
            RefreshLayout();
        }

        public void ClearItems()
        {
            if (m_UiItems.Count == 0)
                return;
            for (int i = m_UiItems.Count - 1; i >= 0; i--)
            {
                RemoveItem(i);
            }
        }

        /// <summary>
        /// Modify item count. Remove excessive items or create items in type T to achieve the required quantity.
        /// If there are items in multiple types, it's strongly recommended to think of modifying manually.
        /// </summary>
        public void ModifyCount<T>(int count) where T : UiControllerBase
        {
            while (m_UiItems.Count > count)
            {
                RemoveItem(m_UiItems.Count - 1);
            }
            while (m_UiItems.Count < count)
            {
                AddItem<T>();
            }
        }
        #endregion

        #region Layout
        private List<ItemInfo> m_UiItems = new();
        // Ordinary lists use their item order directly. Only a filtered list needs a slot map.
        private List<int> m_LayoutItemIndexes;
        public int VisibleCount => m_LayoutItemIndexes?.Count ?? m_UiItems.Count;

        /// <summary>
        /// Reapply the configured automatic layout. Manual lists preserve caller-assigned positions.
        /// </summary>
        public void RefreshLayout()
        {
            if (m_LayoutItemIndexes != null)
            {
                m_LayoutItemIndexes.Clear();
                for (int i = 0; i < m_UiItems.Count; i++)
                    if (!m_UiItems[i].Hidden) m_LayoutItemIndexes.Add(i);
            }
            switch (ArragementType)
            {
                case EArrangement.ConstantSlot:
                    RefreshConstantSlot();
                    break;
                case EArrangement.AreaFit:
                    RefreshAreaFit();
                    break;
                case EArrangement.Manual:
                    CancelTranslations();
                    break;
            }
        }

        #region ConstantSlot
        private class ConstantSlotHelper
        {
            // Cache calculated results to avoid calculating them at every visiting.
            private UiList m_UiList;
            private bool m_LockedRefresh;   // ban refreshing cached info to reduce cost
            private int m_CachedHorizontalCapacity;
            private int m_CachedVerticalCapacity;
            private Rect m_CachedRect;
            private Vector2 m_CachedSize;

            public ConstantSlotHelper(UiList uiList)
            {
                m_UiList = uiList;
            }

            public int HorizontalCapacity
            {
                get
                {
                    RefreshCachedInfo();
                    return m_CachedHorizontalCapacity;
                }
            }

            public int VerticalCapacity
            {
                get
                {
                    RefreshCachedInfo();
                    return m_CachedVerticalCapacity;
                }
            }

            public int Capacity
            {
                get { return HorizontalCapacity * VerticalCapacity; }
            }

            private void RefreshCachedInfo()
            {
                if (m_LockedRefresh == true)
                    return;
                var rect = ((RectTransform)m_UiList.transform).rect;
                if (m_CachedRect != rect || m_CachedSize != m_UiList.ConstantSlotSize)
                {
                    m_CachedRect = rect;
                    m_CachedSize = m_UiList.ConstantSlotSize;
                    m_CachedHorizontalCapacity = (int)(m_CachedRect.width / m_CachedSize.x);
                    m_CachedVerticalCapacity = (int)(m_CachedRect.height / m_CachedSize.y);
                }
            }

            /// <summary>
            /// Claim a ban on refreshing caching info to reduce cost.
            /// </summary>
            public void ForceLockRefreshInfo()
            {
                RefreshCachedInfo();
                m_LockedRefresh = true;
            }

            public void ForceUnlockRefreshInfo()
            {
                m_LockedRefresh = false;
            }

            public Vector2 GetLocalPosition(int verticalIndex, int horizontalIndex)
            {
                RefreshCachedInfo();
                return new Vector2(m_CachedRect.xMin + m_CachedSize.x * (horizontalIndex + 0.5f),
                    m_CachedRect.yMax - m_CachedSize.y * (verticalIndex + 0.5f));
            }
        }

        private ConstantSlotHelper m_ConstantSlotHelper;

        private void RefreshConstantSlot()
        {
            int count = VisibleCount;
            if (count == 0)
                return;

            m_ConstantSlotHelper.ForceLockRefreshInfo();
            switch (ConstantSlotDirection)
            {
                case EDirection.Horizontal:
                    for (int i = 0; i < m_ConstantSlotHelper.VerticalCapacity; i++)
                    {
                        for (int j = 0; j < m_ConstantSlotHelper.HorizontalCapacity; j++)
                        {
                            int index = i * m_ConstantSlotHelper.HorizontalCapacity + j;
                            if (index >= count)
                                goto ConstHoriEndLoop;
                            SetToLocalPosition(index, m_ConstantSlotHelper.GetLocalPosition(i, j));
                        }
                    }
                ConstHoriEndLoop:
                    break;
                /*
                 * In fact, the most easy way to set position is writting like this:
                 * for (int i = 0; i < count; i++)
                 * {
                 *     SetToLocalPosition(i, m_ConstantSlotHelper.GetLocalPosition(i % m_ConstantSlotHelper.HorizontalCapacity, i / m_ConstantSlotHelper.HorizontalCapacity));
                 * }
                 * The reason why I wrote it in a seems more complex way is that division and modulus operation cost very much.
                 */
                case EDirection.Vertical:
                    for (int i = 0; i < m_ConstantSlotHelper.HorizontalCapacity; i++)
                    {
                        for (int j = 0; j < m_ConstantSlotHelper.VerticalCapacity; j++)
                        {
                            int index = i * m_ConstantSlotHelper.VerticalCapacity + j;
                            if (index >= count)
                                goto ConstVertEndLoop;
                            SetToLocalPosition(index, m_ConstantSlotHelper.GetLocalPosition(j, i));
                        }
                    }
                ConstVertEndLoop:
                    break;
            }
            m_ConstantSlotHelper.ForceUnlockRefreshInfo();
        }
        #endregion

        #region AreaFit
        private void RefreshAreaFit()
        {
            int count = VisibleCount;
            if (count == 0)
                return;

            var rect = ((RectTransform)transform).rect;
            if (count == 1)   // keep it in center
                SetToLocalPosition(0, rect.position);

            // initialize variables
            float areaSize = 0;
            float slotSize = 0;
            switch (AreaDirection)
            {
                case EDirection.Horizontal:
                    areaSize = rect.width;
                    slotSize = AreaSlotSize.x;
                    break;
                case EDirection.Vertical:
                    areaSize = rect.height;
                    slotSize = AreaSlotSize.y;
                    break;
            }

            // if area size can hold the items' requirement
            var requireSize = slotSize * count;
            if (requireSize <= areaSize + 0.01f)
            {
                var startPos = (areaSize - requireSize) * 0.5f;
                switch (AreaDirection)
                {
                    case EDirection.Horizontal:
                        for (int i = 0; i < count; i++)
                        {
                            SetToLocalPosition(i, new Vector2(rect.xMin + startPos + slotSize * (0.5f + i), rect.center.y));
                        }
                        break;
                    case EDirection.Vertical:
                        for (int i = 0; i < count; i++)
                        {
                            SetToLocalPosition(i, new Vector2(rect.center.x, rect.yMin + startPos + slotSize * (0.5f + i)));
                        }
                        break;
                }
            }
            // or respread them
            else
            {
                // keep items not to go beyond the border
                switch (AreaDirection)
                {
                    case EDirection.Horizontal:
                        SetToLocalPosition(0, new Vector2(rect.xMin + slotSize * 0.5f, rect.center.y));
                        SetToLocalPosition(count - 1, new Vector2(rect.xMax - slotSize * 0.5f, rect.center.y));
                        break;
                    case EDirection.Vertical:
                        SetToLocalPosition(0, new Vector2(rect.center.x, rect.yMin + slotSize * 0.5f));
                        SetToLocalPosition(count - 1, new Vector2(rect.center.x, rect.yMax - slotSize * 0.5f));
                        break;
                }
                // then spread other ones
                if (count > 2)
                {
                    var interval = (areaSize - slotSize) / (count - 1);
                    switch (AreaDirection)
                    {
                        case EDirection.Horizontal:
                            for (int i = 1; i < count - 1; i++)
                            {
                                SetToLocalPosition(i, new Vector2(rect.xMin + slotSize * 0.5f + interval * i, rect.center.y));
                            }
                            break;
                        case EDirection.Vertical:
                            for (int i = 1; i < count - 1; i++)
                            {
                                SetToLocalPosition(i, new Vector2(rect.center.x, rect.yMin + slotSize * 0.5f + interval * i));
                            }
                            break;
                    }
                }
            }
        }
        #endregion
        #endregion

        #region Translation
        private List<int> m_InTranslationItemIndexes;
        private float m_TranslationCurveTime;

        private void ShiftTranslationIndexes(int firstIndex, int offset)
        {
            for (int i = 0; i < m_InTranslationItemIndexes.Count; i++)
                if (m_InTranslationItemIndexes[i] >= firstIndex) m_InTranslationItemIndexes[i] += offset;
        }

        private void CancelTranslations()
        {
            if (m_InTranslationItemIndexes == null || m_InTranslationItemIndexes.Count == 0)
                return;
            m_InTranslationItemIndexes.Clear();
            for (int i = 0; i < m_UiItems.Count; i++)
            {
                var item = m_UiItems[i];
                item.IsInTranslation = false;
                item.TranslationElapsedTime = 0f;
                m_UiItems[i] = item;
            }
        }

        /// <summary>
        /// Set position translation request, and enable its translation.
        /// </summary>
        private void SetToLocalPosition(int slot, Vector2 toPosition)
        {
            int index = m_LayoutItemIndexes == null ? slot : m_LayoutItemIndexes[slot];
            if (UseTranslation)
            {
                var item = m_UiItems[index];
                item.FromPosition = m_UiItems[index].GameObject.transform.localPosition;
                item.ToPosition = toPosition;
                if (item.IsInTranslation == false)
                {
                    m_InTranslationItemIndexes.Add(index);
                    item.IsInTranslation = true;
                }
                item.TranslationElapsedTime = 0;
                m_UiItems[index] = item;
            }
            else
            {
                var info = m_UiItems[index];
                info.GameObject.transform.localPosition = toPosition;
            }
        }

        private void UpdateTranslation(float deltaTime)
        {
            if (m_InTranslationItemIndexes == null) return;
            var translationEndIndexs = SimplePool<List<int>>.Alloc();
            // translate position
            for (int i = 0; i < m_InTranslationItemIndexes.Count; i++)
            {
                var index = m_InTranslationItemIndexes[i];
                var item = m_UiItems[index];
                item.TranslationElapsedTime += deltaTime;
                if (item.TranslationElapsedTime >= TranslationTime)
                {
                    item.TranslationElapsedTime = TranslationTime;
                    translationEndIndexs.Add(i);
                }
                var timeRatio = item.TranslationElapsedTime / TranslationTime;
                var evaluateTime = timeRatio * m_TranslationCurveTime;
                var deltaVector = (m_UiItems[index].ToPosition - m_UiItems[index].FromPosition) * TranslationCurve.Evaluate(evaluateTime);
                m_UiItems[index].GameObject.transform.localPosition = m_UiItems[index].FromPosition + deltaVector;
                m_UiItems[index] = item;
            }
            // remove finished items
            for (int i = translationEndIndexs.Count - 1; i >= 0; i--)
            {
                var item = m_UiItems[m_InTranslationItemIndexes[translationEndIndexs[i]]];
                item.IsInTranslation = false;
                m_UiItems[m_InTranslationItemIndexes[translationEndIndexs[i]]] = item;
                m_InTranslationItemIndexes.UnorderedRemoveAt(translationEndIndexs[i]);
            }
            translationEndIndexs.CollectToPool();
        }
        #endregion
    }
}
