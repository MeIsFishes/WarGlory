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

        private Dictionary<string, TaskBridgeGroupInfo> m_Tasks = new();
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
            m_Tasks[key] = value;
        }

        internal void RegisterTask(string key, TaskGroupInfo value)
        {
            var bridge = new TaskBridgeGroupInfo();
            bridge.FromTaskGroupInfo(value);
            RegisterTask(key, bridge);
            m_Definitions[key] = value;
        }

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
            if (!TryGetTaskDefinition(key, out var taskGroupInfo))
                return null;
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
            var taskList = SimplePool<List<TaskBase>>.Alloc();
            for (int i = 0; i < taskGroupInfo.TaskValueInfos.Count; i++)
            {
                // deserialize tasks
                var taskValueInfo = taskGroupInfo.TaskValueInfos[i];
                var task = TaskDeserialiser.GetTaskPool(taskValueInfo.TaskTypeId, taskValueInfo.TaskType).AllocObj() as TaskBase;
                task.TaskValueInfo = taskValueInfo;
                task.TaskContext = context;
                task.BindBlackboard(blackboardBinding);
                for (int j = 0; j < taskValueInfo.FieldInfos.Count; j++)
                {
                    var fieldInfo = taskValueInfo.FieldInfos[j];
                    task.ReadFieldInfo(fieldInfo.FieldEnumValue, fieldInfo, context);
                    fieldInfo.Inited = true;
                }
                taskList.Add(task);
            }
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

        internal TaskBase CreateImmediateTask(string key, TaskContextBase context)
        {
            if (!TryGetTaskDefinition(key, out var definition)) return null;
            foreach (var node in definition.TaskValueInfos)
            {
                var type = node.TaskType;
                if (type != typeof(TaskBtRoot) && type != typeof(TaskNodeSelector) &&
                    type != typeof(TaskNodeSequence) && type != typeof(TaskNodeParallel) && !typeof(TaskOnceBase).IsAssignableFrom(type) &&
                    !typeof(TaskConditionBase).IsAssignableFrom(type))
                    throw new InvalidOperationException("Non-immediate node in " + key + ": " + type.FullName);
            }
            return CreateTask(key, context, false);
        }

        private bool TryGetTaskDefinition(string key, out TaskBridgeGroupInfo taskGroupInfo)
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
            taskGroupInfo = bridge;
            return true;
        }
    }
}
