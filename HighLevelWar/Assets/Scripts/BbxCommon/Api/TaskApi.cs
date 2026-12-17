using System;
using System.Collections.Generic;
using BbxCommon.Internal;

namespace BbxCommon
{
    /// <summary>A caller-clocked Task graph. Never enters the global TaskSystem queue.
    /// Dispose this scope before returning its caller-owned context to the pool.</summary>
    public sealed class TaskExecutionScope : IDisposable
    {
        private TaskBase task;
        public ETaskRunState State {get;private set;}
        internal void Initialize(TaskBase root)
        {
            task=root;task.Enter();State=task.Update(0);
        }
        public ETaskRunState Tick(float deltaTime)
        {
            if(task==null)throw new ObjectDisposedException(nameof(TaskExecutionScope));
            if(float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime<0)
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            if(State==ETaskRunState.Running)State=task.Update(deltaTime);
            return State;
        }
        public void Dispose()
        {
            var root=task;task=null;State=default;
            if(root!=null)try{root.Exit();}finally{root.CollectToPool();}
        }
    }


    /// <summary>Optional contract for a once node whose only effect is to subscribe until collection.
    /// A compiled callback must capture only constant configuration, never the pooled node or context.
    /// Return null to keep normal graph execution.</summary>
    public interface IImmediateEventListener
    {
        Action<TaskContextBase> CompileListener(out int key);
    }

    /// <summary>Terminal dispatch paired with one listener type. The selector must be independent
    /// of the node instance and return null when runtime listeners require ordinary dispatch.</summary>
    public interface IImmediateEventDispatch
    {
        Type ListenerType { get; }
        Func<TaskContextBase, int?> EventSelector { get; }
    }

    public static class TaskApi
    {
        private static readonly Unity.Profiling.ProfilerMarker immediateExecuteMarker = new("BbxCommon.Task.Immediate.Execute");
        private static readonly Unity.Profiling.ProfilerMarker immediateReleaseMarker = new("BbxCommon.Task.Immediate.Release");
        #region Task Store
        public static void RegisterTask(string key, TaskGroupInfo value)
        {
            TaskManager.Instance.RegisterTask(key, value);
        }

        /// <summary>Identity of the loaded, inspectable definition. Zero means metadata cannot be cached.</summary>
        public static long DefinitionVersion(string key) => TaskManager.Instance.DefinitionVersion(key);

        public static void RunTask(TaskBase task)
        {
            TaskManager.Instance.RunTask(task);
        }

        public static TaskBase RunTask(string key, TaskContextBase context)
        {
            return TaskManager.Instance.CreateTask(key, context, true);
        }

        public static TaskBase CreateTask(string key, TaskContextBase context)
        {
            return TaskManager.Instance.CreateTask(key, context, false);
        }

        /// <summary>Start a graph driven only by the returned scope's Tick clock.
        /// The caller owns this scope and its context; dispose in that order.</summary>
        public static TaskExecutionScope CreateScopedTask(string key,TaskContextBase context)
        {
            var root=CreateTask(key,context)??throw new InvalidOperationException("Cannot create scoped task: "+key);
            var scope=new TaskExecutionScope();
            try{scope.Initialize(root);return scope;}
            catch{scope.Dispose();throw;}
        }

        /// <summary>Enter an event-driven graph owned by an external scope, outside the frame queue.
        /// The owner must detach it before recycling its context. With allowCompleted, a successful
        /// one-shot graph is immediately released and returns null; failure still throws.</summary>
        public static TaskBase AttachTask(string key, TaskContextBase context, bool allowCompleted = false)
        {
            var task = CreateTask(key, context) ?? throw new InvalidOperationException("Cannot attach task: " + key);
            try
            {
                task.Enter();
                var result = task.Update(0);
                if (allowCompleted && result == ETaskRunState.Succeeded)
                {
                    var completed = task; task = null;
                    DetachTask(completed);
                    return null;
                }
                if (result != ETaskRunState.Running)
                    throw new InvalidOperationException("Attached task must remain running: " + key);
                return task;
            }
            catch { DetachTask(task); throw; }
        }

        /// <summary>Exit and recycle a caller-owned graph created by AttachTask.</summary>
        public static void DetachTask(TaskBase task)
        {
            if (task == null) return;
            try { task.Exit(); }
            finally { task.CollectToPool(); }
        }

        /// <summary>
        /// Evaluate a finite decision tree synchronously, outside the frame queue.
        /// Only Root/Selector/Sequence/Parallel, conditions and once nodes are permitted.
        /// Once nodes must not start asynchronous work. The caller owns the context;
        /// this method owns and releases every task instance, including on failure.
        /// </summary>
        public static ETaskRunState RunImmediate(string key, TaskContextBase context)
        {
            var task = TaskManager.Instance.CreateImmediateTask(key, context, out var registration, out var callback);
            if (callback != null)
            {
                using var profile = immediateExecuteMarker.Auto();
                callback(context);
                return ETaskRunState.Succeeded;
            }
            if (task == null) throw new InvalidOperationException("Cannot load immediate task: " + key);
            bool completed = false, entered = false;
            try
            {
                using var profile = immediateExecuteMarker.Auto();
                task.Enter();
                entered = true;
                var result = task.Update(0);
                if (result == ETaskRunState.Running)
                    throw new InvalidOperationException("Immediate task did not finish: " + key);
                completed = true;
                return result;
            }
            finally
            {
                using var profile = immediateReleaseMarker.Auto();
                bool exited = false;
                // A normal root exits its leaf only after the leaf entered successfully.
                try { if (entered || !registration.IsDirectLeaf(task)) task.Exit(); exited = true; }
                finally
                {
                    if (completed && exited) registration.Release(task);
                    else task.CollectToPool();
                }
            }
        }

        public static bool PreloadTaskDefinition(string key)
        {
            return TaskManager.Instance.PreloadTaskDefinition(key);
        }

        /// <summary>Checks a finite decision graph without constructing or executing business nodes.
        /// A domain validator may restrict node types and constant fields. Null means valid.</summary>
        public static string ValidateImmediateDefinition(string key, Type contextType,
            Func<Type, IReadOnlyList<TaskFieldInfo>, string> validateNode = null)
            => TaskManager.Instance.ValidateImmediateDefinition(key, contextType, validateNode);


        public static T CreateContext<T>() where T : TaskContextBase, new()
        {
            return ObjectPool<T>.Alloc();
        }
        #endregion

        #region Create Task by Code
        public static TaskGroupInfo CreateTaskInfo<T>(int rootId) where T : TaskContextBase
        {
            var groupInfo = new TaskGroupInfo();
            groupInfo.BindingContextFullType = typeof(T).FullName;
            groupInfo.RootTaskId = rootId;
            return groupInfo;
        }
        #endregion

        #region Export Task
        internal static TaskExportTypeInfo GenerateTaskTypeInfo(Type type, object obj = null)
        {
            var res = new TaskExportTypeInfo();
            if (type == typeof(bool))
                res.TypeName = "bool";
            else if (type == typeof(char))
                res.TypeName = "char";
            else if (type == typeof(short))
                res.TypeName = "short";
            else if (type == typeof(ushort))
                res.TypeName = "ushort";
            else if (type == typeof(int))
                res.TypeName = "int";
            else if (type == typeof(uint))
                res.TypeName = "uint";
            else if (type == typeof(long))
                res.TypeName = "long";
            else if (type == typeof(ulong))
                res.TypeName = "ulong";
            else if (type == typeof(float))
                res.TypeName = "float";
            else if (type == typeof(double))
                res.TypeName = "double";
            else if (type == typeof(string))
                res.TypeName = "string";
            else if (type.IsGenericType)
            {
                if (type.GetGenericTypeDefinition() == typeof(List<>))
                {
                    res.TypeName = "List";
                    res.GenericType1 = GenerateTaskTypeInfo(type.GenericTypeArguments[0]);
                }
                else if (type.GetGenericTypeDefinition() == typeof(HashSet<>))
                {
                    res.TypeName = "HashSet";
                    res.GenericType1 = GenerateTaskTypeInfo(type.GenericTypeArguments[0]);
                }
                else if (type.GetGenericTypeDefinition() == typeof(SerializableHashSet<>))
                {
                    res.TypeName = "SerializableHashSet";
                    res.GenericType1 = GenerateTaskTypeInfo(type.GenericTypeArguments[0]);
                }
                else if (type.GetGenericTypeDefinition() == typeof(Dictionary<,>))
                {
                    res.TypeName = "Dictionary";
                    res.GenericType1 = GenerateTaskTypeInfo(type.GenericTypeArguments[0]);
                    res.GenericType2 = GenerateTaskTypeInfo(type.GenericTypeArguments[1]);
                }
                else if (type.GetGenericTypeDefinition() == typeof(SerializableDic<,>))
                {
                    res.TypeName = "SerializableDic";
                    res.GenericType1 = GenerateTaskTypeInfo(type.GenericTypeArguments[0]);
                    res.GenericType2 = GenerateTaskTypeInfo(type.GenericTypeArguments[1]);
                }
            }
            else if (type == typeof(TaskConnectPoint))
            {
                res.TypeName = "TaskConnectPoint";
                if (obj == null)
                {
                    DebugApi.LogError("You passed a null object to GenerateTaskTypeInfo for TaskConnectPoint. This is not expected!");
                }
                else
                {
                    switch ((obj as TaskConnectPoint).ConnectPointType)
                    {
                        case ETaskConnectPointType.Single:
                            res.TypeName += ".Single";
                            break;
                        case ETaskConnectPointType.Multiple:
                            res.TypeName += ".Multiple";
                            break;
                    }
                }
            }
            else if (type.IsEnum)
            {
                res.TypeName = type.FullName;
#if UNITY_EDITOR
                if (ExportTaskInfo.EnumDic.ContainsKey(type.FullName) == false)
                {
                    ExportTaskInfo.EnumDic.Add(type.FullName, type);
                }
#endif
            }
            else
            {
                res.TypeName = type.Name;
            }
            return res;
        }
        #endregion
    }
}
