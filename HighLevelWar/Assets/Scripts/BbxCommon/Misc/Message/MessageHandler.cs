using System.Collections.Generic;
using UnityEngine.Events;

namespace BbxCommon
{
    /// <summary>
    /// <para>
    /// A handler to dispatch and listen messages.
    /// </para><para>
    /// Responding messages with delegate is the easist way to process message data, and it shows a full calling
    /// stack of how message sends and be processed.
    /// </para><para>
    /// However, as delegates are often with closure data, GC is always a problem. In that case, if you need
    /// to avoid GC overhead, consider using <see cref="MessageQueueHandler{TMessageKey}"/> for listening.
    /// </para>
    /// </summary>
    public class MessageHandler<TMessageKey> : PooledObject, IMessageDispatcher<TMessageKey>, IMessageListener<TMessageKey>
    {
        #region Callback
        private Dictionary<TMessageKey, UnityAction<MessageData>> m_Callbacks = new();

        public bool HasListeners(TMessageKey messageKey)
            => (m_Callbacks.TryGetValue(messageKey, out var callback) && callback != null)
                || (Listeners.TryGetValue(messageKey, out var set) && set.Count != 0);

        public void AddCallback(TMessageKey messageKey, UnityAction<MessageData> callback)
        {
            m_Callbacks.TryGetValue(messageKey, out var existing);
            m_Callbacks[messageKey] = existing + callback;
        }

        public void RemoveCallback(TMessageKey messageKey, UnityAction<MessageData> callback)
        {
            if (!m_Callbacks.TryGetValue(messageKey, out var existing)) return;
            existing -= callback;
            if (existing == null) m_Callbacks.Remove(messageKey);
            else m_Callbacks[messageKey] = existing;
        }

        /// <summary>
        /// You can easily store an object into <see href="messageKey"/>, but notice that it still be past through a <see cref="MessageData"/>
        /// instance, and the listener should get it with the function <see cref="MessageData.Get{T}"/>.
        /// </summary>
        public void Dispatch(TMessageKey messageKey, object data)
        {
            if (!HasListeners(messageKey)) return;
            var messageData = ObjectPool<MessageData>.Alloc();
            messageData.Data = data;
            try { Dispatch(messageKey, messageData); }
            finally { messageData.Data = null; messageData.CollectToPool(); }
        }

        public void Dispatch(TMessageKey messageKey, MessageData messageData = null)
        {
            if (m_Callbacks.TryGetValue(messageKey, out var callback))
            {
                callback?.Invoke(messageData);
            }
            if (Listeners.TryGetValue(messageKey, out var set) && set.Count != 0)
            {
                // UI callbacks may hide a page and unsubscribe during notification.
                // Each nested dispatch owns a pooled snapshot; removed listeners are skipped.
                var snapshot = SimplePool<List<IMessageListener<TMessageKey>>>.Alloc();
                try
                {
                    snapshot.AddRange(set);
                    foreach (var listener in snapshot)
                        if (Listeners.TryGetValue(messageKey, out var current) && ReferenceEquals(current, set) && current.Contains(listener))
                            listener.OnRespond(messageKey, messageData);
                }
                finally { snapshot.Clear();snapshot.CollectToPool(); }
            }
        }

        void IMessageListener<TMessageKey>.OnRespond(TMessageKey messageKey, MessageData messageData)
        {
            Dispatch(messageKey, messageData);
        }
        #endregion

        #region Listener
        internal Dictionary<TMessageKey, HashSet<IMessageListener<TMessageKey>>> Listeners = new();

        public void AddListener(TMessageKey messageKey, IMessageListener<TMessageKey> listener)
        {
            if (Listeners.TryGetValue(messageKey, out var set) == false)
            {
                set = new();
                Listeners[messageKey] = set;
            }
            set.Add(listener);
        }

        public void RemoveListener(TMessageKey messageKey, IMessageListener<TMessageKey> listener)
        {
            if (Listeners.TryGetValue(messageKey, out var set))
                set.Remove(listener);
        }

        public void RemoveAllListeners()
        {
            foreach (var pair in Listeners)
            {
                if (pair.Value != null)
                    pair.Value.Clear();
            }
        }
        #endregion

        #region Collect to Pool
        public void ClearAndRelease()
        {
            m_Callbacks.Clear();
            foreach (var pair in Listeners)
            {
                pair.Value.CollectToPool();
            }
            Listeners.CollectToPool();
        }

        protected override void OnCollect()
        {
            ClearAndRelease();
        }
        #endregion
    }
}
