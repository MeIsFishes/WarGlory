using System;
using System.Collections.Generic;
using System.Reflection;
using BbxCommon.Internal;
using LitJson;
using Unity.Entities.UniversalDelegates;

namespace BbxCommon
{
    internal class TaskManager : Singleton<TaskManager>
    {
        private static readonly Unity.Profiling.ProfilerMarker taskBuildMarker = new("BbxCommon.Task.Build");
        private static readonly Unity.Profiling.ProfilerMarker taskLoadMarker = new("BbxCommon.Task.Definition.Miss");
        private static readonly Unity.Profiling.ProfilerMarker taskReadMarker = new("BbxCommon.Task.Definition.Read");
        private static readonly Unity.Profiling.ProfilerMarker taskParseMarker = new("BbxCommon.Task.Definition.Parse");
        private static readonly Unity.Profiling.ProfilerMarker taskBridgeMarker = new("BbxCommon.Task.Definition.Bridge");
        internal enum ERunningTaskState
        {
            NewEnter,
            Keep,
        }

        internal struct RunningTaskInfo
        {
            public TaskBase Task;
            public ERunningTaskState State;

            public RunningTaskInfo(TaskBase task, ERunningTaskState state)
            {
                Task = task;
                State = state;
            }
        }

        internal List<TaskBase> NewEnterTasks = new();
        internal List<TaskBase> CurrentTickEnterTasks = new();
        internal List<RunningTaskInfo> RunningTasks = new();

        private readonly Dictionary<string, Registration> m_Tasks = new();
        private readonly Dictionary<string, TaskGroupInfo> m_Definitions = new();
        private readonly Dictionary<string, TaskBlackboardSchema> m_BlackboardSchemas = new();

        internal void RegisterTask(string key, TaskBridgeGroupInfo value)
        {
            if (!m_BlackboardSchemas.TryGetValue(key, out var schema))
            {
                schema = new TaskBlackboardSchema();
                m_BlackboardSchemas.Add(key, schema);
            }
            value.BlackboardSchema = schema;
            if (m_Tasks.TryGetValue(key, out var previous))
                previous.Invalidate();
            m_Definitions.Remove(key);
            m_Tasks[key] = new Registration(value);
        }

        internal void RegisterTask(string key, TaskGroupInfo value)
        {
            var bridge = new TaskBridgeGroupInfo();
            bridge.FromTaskGroupInfo(value);
            RegisterTask(key, bridge);
            m_Definitions[key] = value;
        }

        internal long DefinitionVersion(string key)
            => TryGetTaskDefinition(key,out var registration) && m_Definitions.ContainsKey(key) ? registration.Version : 0;

        internal string ValidateImmediateDefinition(string key, Type contextType,
            Func<Type, IReadOnlyList<TaskFieldInfo>, string> validateNode)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(key)) return "Empty task key";
                if (!m_Definitions.TryGetValue(key, out var definition))
                {
                    var asset = ResourceApi.LoadTextAsset(key);
                    if (asset == null) return "Missing task: " + key;
                    definition = JsonApi.Deserialize<TaskGroupInfo>(JsonMapper.ToObject(asset.text));
                }
                return TaskDefinitionValidation.Check(definition, contextType, validateNode);
            }
            catch (Exception exception) { return "Invalid task " + key + ": " + exception.Message; }
        }

        internal void RunTask(TaskBase task)
        {
            NewEnterTasks.Add(task);
        }


        internal void RunTaskInCurrentTick(TaskBase task)
        {
            CurrentTickEnterTasks.Add(task);
        }

        internal TaskBase CreateTask(string key, TaskContextBase context, bool run)
        {
            return TryGetTaskDefinition(key, out var registration)
                ? BuildTask(key, context, registration, run, false) : null;
        }

        private static TaskBase RentNode(TaskBridgeValueInfo info, TaskContextBase context, TaskBlackboardBinding binding)
        {
            var node = (TaskBase)TaskDeserialiser.GetTaskPool(info.TaskTypeId, info.TaskType).AllocObj();
            try
            {
                node.TaskValueInfo = info;
                node.TaskContext = context;
                node.BindBlackboard(binding);
                for (int i = 0; i < info.FieldInfos.Count; i++)
                {
                    var field = info.FieldInfos[i];
                    node.ReadFieldInfo(field.FieldEnumValue, field, context);
                    field.Inited = true;
                }
                return node;
            }
            catch
            {
                node.CollectToPool();
                throw;
            }
        }

        private TaskBase BuildTask(string key, TaskContextBase context, Registration registration, bool run, bool immediate)
        {
            var taskGroupInfo = registration.Definition;
            if (taskGroupInfo.BindingContextType != context.GetType())
            {
                DebugApi.LogError("Context doesn't match! You pass in " + context.GetType().FullName + ", but the task " + key +
                    " requires " + taskGroupInfo.BindingContextType.Name);
                return null;
            }
            using var profile = taskBuildMarker.Auto();
            // generate tasks
            context.Init(taskGroupInfo);
            var blackboardBinding = context.GetBlackboardBinding(taskGroupInfo.BlackboardSchema);
            if (immediate && registration.IdleRoot != null)
            {
                var cached = registration.IdleRoot;
                registration.IdleRoot = null;
                cached.BindImmediateTree(context, blackboardBinding);
                return cached;
            }
            if (immediate && registration.DirectLeaf != null)
                return RentNode(registration.DirectLeaf, context, blackboardBinding);

            var taskList = SimplePool<List<TaskBase>>.Alloc();
            for (int i = 0; i < taskGroupInfo.TaskValueInfos.Count; i++)
                taskList.Add(RentNode(taskGroupInfo.TaskValueInfos[i], context, blackboardBinding));
            for (int i = 0; i < taskGroupInfo.TaskValueInfos.Count; i++)
            {
                taskList[i].InitConnectPoint(taskList);
            }
            // read task reference
            for (int i = 0; i < taskGroupInfo.TaskValueInfos.Count; i++)
            {
                var task = taskList[i];
                var taskInfo = taskGroupInfo.TaskValueInfos[i];
                // read timeline info
                if (taskInfo.IsTimeline == true && task is TaskTimeline taskTimeline)
                {
                    for (int j = 0; j < taskInfo.TimelineItemInfos.Count; j++)
                    {
                        var timelineItemInfo = taskInfo.TimelineItemInfos[j];
                        var timelineItemIndex = timelineItemInfo.Id;
                        if (timelineItemIndex < 0 || timelineItemIndex >= taskList.Count)
                        {
                            DebugApi.LogError("Timeline required child key not found! Id: " + timelineItemInfo.Id + ", task key: " + key);
                        }
                        taskTimeline.ReadTimelineItem(timelineItemInfo, taskList[timelineItemIndex]);
                    }
                }
                // read conditions
                if (taskInfo.HasCondition)
                {
                    for (int j = 0; j < taskInfo.EnterConditionReferences.Count; j++)
                    {
                        var taskRef = taskList[taskInfo.EnterConditionReferences[j]];
                        if (taskRef is TaskConditionBase condition)
                        {
                            task.AddEnterCondition(condition);
                        }
                        else
                        {
                            DebugApi.LogError("The task you require is not a TaskCondition! Id: " + taskInfo.EnterConditionReferences[j] + ", task key: " + key);
                        }
                    }
                    for (int j = 0; j < taskInfo.ConditionReferences.Count; j++)
                    {
                        var taskRef = taskList[taskInfo.ConditionReferences[j]];
                        if (taskRef is TaskConditionBase condition)
                        {
                            task.AddCondition(condition);
                        }
                        else
                        {
                            DebugApi.LogError("The task you require is not a TaskCondition! Id: " + taskInfo.ConditionReferences[j] + ", task key: " + key);
                        }
                    }
                    for (int j = 0; j < taskInfo.ExitConditionReferences.Count; j++)
                    {
                        var taskRef = taskList[taskInfo.ExitConditionReferences[j]];
                        if (taskRef is TaskConditionBase condition)
                        {
                            task.AddExitCondition(condition);
                        }
                        else
                        {
                            DebugApi.LogError("The task you require is not a TaskCondition! Id: " + taskInfo.ExitConditionReferences[j] + ", task key: " + key);
                        }
                    }
                }
            }
            // get root task and run
            if (taskGroupInfo.RootTaskId < 0 || taskGroupInfo.RootTaskId >= taskList.Count)
            {
                DebugApi.LogError("Cannot find root task! id: " + taskGroupInfo.RootTaskId + ", task key: " + key);
                for (var i = 0; i < taskList.Count; i++)
                    taskList[i]?.CollectToPool();
                taskList.CollectToPool();
                return null;
            }
            var root = taskList[taskGroupInfo.RootTaskId];
            root.OwnTaskInstances(taskList);
            root.SourceTaskKey = key;
            if (run)
            {
                RunTask(root);
            }
            return root;
        }

        internal bool PreloadTaskDefinition(string key)
        {
            return TryGetTaskDefinition(key, out _);
        }

        // A registration owns at most one idle synchronous tree. Nested calls always rent a
        // different tree. Replacing a definition also retires any trees still executing.
        internal sealed class Registration
        {
            private static long nextVersion;
            internal readonly long Version = System.Threading.Interlocked.Increment(ref nextVersion);
            internal readonly TaskBridgeGroupInfo Definition;
            internal TaskBase IdleRoot;
            private bool m_Checked;
            private bool m_Reusable;
            internal bool Inspected { get; private set; }
            internal TaskBridgeValueInfo DirectLeaf { get; private set; }
            private Func<TaskContextBase, int?> m_EventKey;
            private Action<TaskContextBase>[] m_Handlers;
            private static readonly Action<TaskContextBase> NoOp = _ => { };

            internal bool IsDirectLeaf(TaskBase task) => DirectLeaf != null && task.TaskValueInfo == DirectLeaf;

            // Inspect resolved connections once, without assuming that node IDs are execution order.
            // Only the definition and detached callbacks survive the first full execution.
            internal void Inspect(TaskBase root)
            {
                Inspected = true;
                if (root.GetType() != typeof(TaskBtRoot) || !StaticNode(root.TaskValueInfo)) return;
                var children = ((TaskBtRoot)root).Tasks.Tasks;
                if (children.Count != 1) return;
                var child = children[0];
                if (Definition.TaskValueInfos.Count == 2 && child is TaskOnceBase && !child.TaskValueInfo.HasCondition)
                {
                    // Built-ins eligible for whole-tree reuse are already cheaper than renting a node.
                    if (!m_Reusable && !child.TaskValueInfo.IsTimeline)
                        DirectLeaf = child.TaskValueInfo;
                    return;
                }
                if (child.GetType() != typeof(TaskNodeSequence) || !StaticNode(child.TaskValueInfo)) return;
                var steps = ((TaskNodeSequence)child).Tasks.Tasks;
                if (steps.Count + 2 != Definition.TaskValueInfos.Count) return;
                if (steps.Count == 0)
                {
                    m_Handlers = Array.Empty<Action<TaskContextBase>>();
                    m_Reusable = false;
                    return;
                }
                if (!(steps[steps.Count - 1] is IImmediateEventDispatch dispatch) ||
                    !StaticNode(steps[steps.Count - 1].TaskValueInfo)) return;
                var handlers = Array.Empty<Action<TaskContextBase>>();
                for (int i = 0; i < steps.Count - 1; i++)
                {
                    var step = steps[i];
                    if (step.GetType() != dispatch.ListenerType || !(step is IImmediateEventListener listener) ||
                        !StaticNode(step.TaskValueInfo)) return;
                    var callback = listener.CompileListener(out int key);
                    // Bound the dense table. Keep the original listener ordering for duplicate keys.
                    if (callback == null || (uint)key >= 1024) return;
                    if (key >= handlers.Length) Array.Resize(ref handlers, Math.Max(key + 1, handlers.Length * 2));
                    if (handlers[key] != null) return;
                    handlers[key] = callback;
                }
                var selector = dispatch.EventSelector;
                if (selector == null) return;
                m_EventKey = selector;
                m_Handlers = handlers;
            }

            private static bool StaticNode(TaskBridgeValueInfo node)
            {
                if (node.HasCondition || node.IsTimeline || node.BlackboardFieldInfos.Count != 0) return false;
                foreach (var field in node.FieldInfos)
                    if (field.ValueSource != ETaskFieldValueSource.Value) return false;
                return true;
            }

            internal Action<TaskContextBase> SelectCallback(TaskContextBase context)
            {
                if (m_Handlers == null || context.GetType() != Definition.BindingContextType) return null;
                if (m_EventKey == null) return NoOp;
                int? key = m_EventKey(context);
                if (!key.HasValue) return null;
                return (uint)key.Value < m_Handlers.Length ? m_Handlers[key.Value] ?? NoOp : NoOp;
            }

            internal Registration(TaskBridgeGroupInfo definition) => Definition = definition;

            internal void ValidateImmediate(string key)
            {
                if (m_Checked) return;
                bool reusable = true;
                foreach (var node in Definition.TaskValueInfos)
                {
                    var type = node.TaskType;
                    bool control = type == typeof(TaskBtRoot) || type == typeof(TaskNodeSelector) ||
                        type == typeof(TaskNodeSequence) || type == typeof(TaskNodeParallel);
                    if (!control && !typeof(TaskOnceBase).IsAssignableFrom(type) && !typeof(TaskConditionBase).IsAssignableFrom(type))
                        throw new InvalidOperationException("Non-immediate node in " + key + ": " + type.FullName);

                    // Only these exact built-ins reset their execution state on Enter/Exit and
                    // contain no user callbacks, retained context fields or rollback snapshots.
                    if (!control && type != typeof(TaskOnceBlackboardNumber) && type != typeof(TaskConditionCompare) &&
                        type != typeof(TaskOnceRunImmediate))
                        reusable = false;
                    if (!reusable) continue;
                    foreach (var field in node.FieldInfos)
                        if (field.ValueSource != ETaskFieldValueSource.Value) reusable = false;
                    // Numeric operands are refreshed on Enter. Dynamic strings could retain
                    // context data, and dynamic control fields could change the connections.
                    foreach (var field in node.BlackboardFieldInfos)
                        if (type != typeof(TaskConditionCompare) && !(type == typeof(TaskOnceBlackboardNumber) &&
                            (field.FieldEnumValue == (int)TaskOnceBlackboardNumber.EField.Value ||
                             field.FieldEnumValue == (int)TaskOnceBlackboardNumber.EField.Scale)))
                            reusable = false;
                }
                m_Reusable = reusable;
                m_Checked = true;
            }

            internal void Release(TaskBase root)
            {
                if (!m_Reusable || IdleRoot != null)
                {
                    root.CollectToPool();
                    return;
                }
                root.BindImmediateTree(null, null);
                IdleRoot = root;
            }

            internal void Invalidate()
            {
                m_Reusable = false;
                IdleRoot?.CollectToPool();
                IdleRoot = null;
            }
        }

        internal TaskBase CreateImmediateTask(string key, TaskContextBase context, out Registration registration,
            out Action<TaskContextBase> callback)
        {
            callback = null;
            if (!TryGetTaskDefinition(key, out registration)) return null;
            registration.ValidateImmediate(key);
            callback = registration.SelectCallback(context);
            if (callback != null)
            {
                context.Init(registration.Definition);
                return null;
            }
            var root = BuildTask(key, context, registration, false, true);
            if (root == null || registration.Inspected) return root;
            try { registration.Inspect(root); }
            catch { root.CollectToPool(); throw; }
            return root;
        }

        private bool TryGetTaskDefinition(string key, out Registration taskGroupInfo)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                taskGroupInfo = null;
                return false;
            }
            if (m_Tasks.TryGetValue(key, out taskGroupInfo))
                return true;
            using var load = taskLoadMarker.Auto();
            UnityEngine.TextAsset textAsset;
            using (taskReadMarker.Auto())
                textAsset = ResourceApi.LoadTextAsset(key);
            if (textAsset == null)
            {
                DebugApi.LogError("No such task: " + key);
                return false;
            }
            TaskGroupInfo readTaskGroupInfo;
            using (taskParseMarker.Auto())
            {
                var jsonData = JsonMapper.ToObject(textAsset.text);
                readTaskGroupInfo = JsonApi.Deserialize<TaskGroupInfo>(jsonData);
            }
            var bridge = new TaskBridgeGroupInfo();
            using (taskBridgeMarker.Auto())
                bridge.FromTaskGroupInfo(readTaskGroupInfo);
            RegisterTask(key, bridge);
            m_Definitions[key] = readTaskGroupInfo;
            taskGroupInfo = m_Tasks[key];
            return true;
        }
    }
}
