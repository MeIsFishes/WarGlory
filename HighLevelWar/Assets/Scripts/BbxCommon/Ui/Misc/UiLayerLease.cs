using System;
using System.Collections.Generic;
using UnityEngine;

namespace BbxCommon.Ui
{
    /// <summary>A temporary hierarchy request. Dispose restores the base parent/order after the last request.</summary>
    public sealed class UiLayerLease : IDisposable
    {
        private sealed class Entry : PooledObject
        {
            public Transform Target,Parent;
            public int Index;
            public readonly List<UiLayerLease> Requests=new();
            protected override void OnCollect(){Target=Parent=null;Index=0;Requests.Clear();}
        }
        private sealed class ParentOrder : PooledObject
        {
            public readonly List<Transform> Children=new();
            public int Count;
            protected override void OnCollect(){Children.Clear();Count=0;}
        }
        private static readonly Dictionary<Transform,Entry> entries=new();
        private static readonly Dictionary<Transform,ParentOrder> parentOrders=new();
        private static long nextOrder;
        private Entry entry;
        private Transform destination;
        private int priority;
        private long order;
        private UiLayerLease(){}
        public static UiLayerLease Acquire(Transform target,Transform parent=null,int priority=0)
        {
            if(target==null)throw new ArgumentNullException(nameof(target));
            if(parent==target || parent!=null && parent.IsChildOf(target))throw new ArgumentException("A temporary UI layer cannot be its own descendant");
            if(!entries.TryGetValue(target,out var entry))
            {
                entry=ObjectPool<Entry>.Alloc();entry.Target=target;entry.Parent=target.parent;entry.Index=target.GetSiblingIndex();entries.Add(target,entry);
                if(entry.Parent!=null)
                {
                    if(!parentOrders.TryGetValue(entry.Parent,out var order))
                    {
                        order=ObjectPool<ParentOrder>.Alloc();
                        for(int i=0;i<entry.Parent.childCount;i++)order.Children.Add(entry.Parent.GetChild(i));
                        parentOrders.Add(entry.Parent,order);
                    }
                    else if(!order.Children.Contains(target))order.Children.Insert(Mathf.Clamp(entry.Index,0,order.Children.Count),target);
                    order.Count++;
                }
            }
            var lease=new UiLayerLease{entry=entry,destination=parent??entry.Parent,priority=priority,order=++nextOrder};
            entry.Requests.Add(lease);Apply(entry);return lease;
        }
        public void SetPriority(int value)
        {if(entry==null || priority==value)return;priority=value;Apply(entry);}
        public void Dispose()
        {
            var current=entry;if(current==null)return;entry=null;current.Requests.Remove(this);
            var previous=current.Target!=null?current.Target.parent:null;
            if(current.Requests.Count>0)Apply(current);
            else
            {
                entries.Remove(current.Target);
                if(current.Target!=null)
                {
                    var restoredParent=current.Parent!=null?current.Parent:null;
                    if(current.Target.parent!=restoredParent)current.Target.SetParent(restoredParent,false);
                    int index=current.Index;
                    if(current.Parent!=null && parentOrders.TryGetValue(current.Parent,out var baseOrder))
                    {
                        int own=baseOrder.Children.IndexOf(current.Target);
                        if(own>=0)index=current.Parent.childCount-1;
                        for(int i=own+1;own>=0 && i<baseOrder.Children.Count;i++)
                        {
                            var next=baseOrder.Children[i];
                            if(next==null || next.parent!=current.Parent || entries.ContainsKey(next))continue;
                            index=next.GetSiblingIndex();if(current.Target.GetSiblingIndex()<index)index--;break;
                        }
                    }
                    current.Target.SetSiblingIndex(index);
                }
                if(!ReferenceEquals(current.Parent,null) && parentOrders.TryGetValue(current.Parent,out var parentOrder) && --parentOrder.Count==0)
                {parentOrders.Remove(current.Parent);parentOrder.CollectToPool();}
                var parent=current.Parent;current.CollectToPool();RefreshParent(parent);
            }
            if(previous!=null)RefreshParent(previous);
        }
        // Normal layout/sorting can update the desired order without undoing an active request.
        public static void SetBaseSiblingIndex(Transform target,int index)
        {
            if(target==null)return;
            entries.TryGetValue(target,out var entry);
            var parent=entry!=null?entry.Parent:target.parent;
            if(parent!=null && parentOrders.TryGetValue(parent,out var order))
            {order.Children.Remove(target);order.Children.Insert(Mathf.Clamp(index,0,order.Children.Count),target);}
            if(entry!=null){entry.Index=index;return;}
            if(target.GetSiblingIndex()!=index)target.SetSiblingIndex(index);
        }
        private static UiLayerLease Winner(Entry entry)
        {
            UiLayerLease winner=null;
            foreach(var request in entry.Requests)
                if(winner==null || request.priority>winner.priority || request.priority==winner.priority && request.order>winner.order)winner=request;
            return winner;
        }
        private static void Apply(Entry entry)
        {
            if(entry.Target==null)return;var winner=Winner(entry);if(winner==null)return;
            var parent=winner.destination!=null?winner.destination:null;
            if(entry.Target.parent!=parent)entry.Target.SetParent(parent,false);
            if(parent==null){entry.Target.SetAsLastSibling();return;}
            RefreshParent(entry.Target.parent);
        }
        // Called only on request changes or a sibling's Show, never from Update.
        internal static void RefreshParent(Transform parent)
        {
            if(parent==null || entries.Count==0)return;var active=SimplePool<List<UiLayerLease>>.Alloc();active.Clear();
            try
            {
                if(parentOrders.TryGetValue(parent,out var baseOrder))
                    for(int i=0;i<parent.childCount;i++)
                    {
                        var child=parent.GetChild(i);
                        if(!baseOrder.Children.Contains(child) && (!entries.TryGetValue(child,out var owner) || owner.Parent==parent))baseOrder.Children.Add(child);
                    }
                foreach(var entry in entries.Values)
                    if(entry.Target!=null && entry.Target.parent==parent){var winner=Winner(entry);if(winner!=null)active.Add(winner);}
                active.Sort(Compare);
                foreach(var request in active)
                {var target=request.entry.Target;if(target.GetSiblingIndex()!=parent.childCount-1)target.SetAsLastSibling();}
            }
            finally{active.Clear();active.CollectToPool();}
        }
        private static int Compare(UiLayerLease a,UiLayerLease b)
        {int value=a.priority.CompareTo(b.priority);return value!=0?value:a.order.CompareTo(b.order);}
    }
}
