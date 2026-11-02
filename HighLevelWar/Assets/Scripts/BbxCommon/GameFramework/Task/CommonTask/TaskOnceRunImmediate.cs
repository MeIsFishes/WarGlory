using System;
using System.Collections.Generic;

namespace BbxCommon
{
    [TaskComment("Synchronously evaluate a finite child decision tree using the current Context and Blackboard.")]
    public sealed class TaskOnceRunImmediate : TaskOnceBase
    {
        public string TaskKey;
        [ThreadStatic] private static HashSet<(TaskContextBase context, string key)> s_ActiveCalls;
        public enum EField { TaskKey }

        protected override void RegisterFields()
            => RegisterField(EField.TaskKey, TaskKey, (f, c) => TaskKey = ReadString(f, c));

        protected override EOnceState OnExecute()
        {
            if (string.IsNullOrWhiteSpace(TaskKey)) return EOnceState.Failed;
            s_ActiveCalls ??= new HashSet<(TaskContextBase, string)>();
            var call = (TaskContext, TaskKey);
            if (!s_ActiveCalls.Add(call))
                throw new InvalidOperationException("Recursive immediate Task call: " + TaskKey);
            try
            {
                return TaskApi.RunImmediate(TaskKey, TaskContext) == ETaskRunState.Succeeded
                    ? EOnceState.Succeeded : EOnceState.Failed;
            }
            finally { s_ActiveCalls.Remove(call); }
        }

        protected override void OnTaskCollect() => TaskKey = null;
    }
}
