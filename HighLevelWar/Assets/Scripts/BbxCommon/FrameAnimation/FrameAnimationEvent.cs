using System;
using System.Collections.Generic;

namespace BbxCommon
{
    [Serializable]
    public sealed class FrameAnimationRandomString
    {
        public string Key;
        public string[] Values = Array.Empty<string>();
    }

    [Serializable]
    public sealed class FrameAnimationEvent
    {
        public int Frame;
        public string TaskKey;
        public string Parameters;
        public FrameAnimationRandomString[] RandomStrings = Array.Empty<FrameAnimationRandomString>();
        [NonSerialized] private TaskBlackboardInjection injection;
        public TaskBlackboardInjection Injection => injection ??= Parse();

        private TaskBlackboardInjection Parse()
        {
            if (!TaskBlackboardInjection.TryParse(Parameters, out var value, out var error))
                throw new ArgumentException(TaskKey + ": invalid animation event parameters: " + error);
            return value;
        }

        public void Validate(string id, int count)
        {
            if (Frame < 0 || Frame >= count || string.IsNullOrWhiteSpace(TaskKey) || RandomStrings == null)
                throw new ArgumentException(id + ": invalid animation event");
            injection = Parse();
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var pool in RandomStrings)
            {
                if (pool == null || string.IsNullOrWhiteSpace(pool.Key) || !keys.Add(pool.Key))
                    throw new ArgumentException(id + ": invalid animation random parameter");
                if (pool.Values != null)
                    foreach (var value in pool.Values)
                        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException(id + ": empty random parameter");
            }
        }

        public void Apply(TaskContextBase context, Random random)
        {
            context.ApplyBlackBoardInjection(Injection);
            foreach (var pool in RandomStrings)
                if (pool.Values != null && pool.Values.Length > 0)
                    context.SetBlackBoardObjectValue(pool.Key, pool.Values[random.Next(pool.Values.Length)]);
        }

        internal FrameAnimationEvent Copy()
        {
            var pools = new FrameAnimationRandomString[RandomStrings.Length];
            for (int i = 0; i < pools.Length; i++)
                pools[i] = new FrameAnimationRandomString { Key = RandomStrings[i].Key,
                    Values = RandomStrings[i].Values == null ? Array.Empty<string>() : (string[])RandomStrings[i].Values.Clone() };
            return new FrameAnimationEvent { Frame = Frame, TaskKey = TaskKey, Parameters = Parameters,
                RandomStrings = pools, injection = Injection };
        }
    }

    public static class FrameAnimationEventInvoker
    {
        private static readonly Random random = new();
        public static ETaskRunState Invoke(FrameAnimationEvent entry, TaskContextFrameAnimationEvent context,
            Random choices = null, Action<TaskContextFrameAnimationEvent> afterParameters = null)
        {
            Prepare(entry,context,choices);
            afterParameters?.Invoke(context);
            return InvokePrepared(entry,context);
        }
        public static void Prepare(FrameAnimationEvent entry,TaskContextFrameAnimationEvent context,Random choices=null)
        {
            if (entry == null || context == null) throw new ArgumentNullException();
            context.Frame = entry.Frame;
            entry.Apply(context, choices ?? random);
        }
        public static ETaskRunState InvokePrepared(FrameAnimationEvent entry,TaskContextFrameAnimationEvent context)
            =>TaskApi.RunImmediate(entry.TaskKey,context);
    }
}
