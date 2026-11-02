using System;
using System.Collections.Generic;
using System.Globalization;
using BbxCommon.Internal;

namespace BbxCommon
{
    // Definition-only validation: never allocates Task instances or invokes their callbacks.
    internal static class TaskDefinitionValidation
    {
        internal static string CheckSingleInput(TaskGroupInfo definition)
        {
            if (definition?.TaskInfos == null || !definition.TaskInfos.TryGetValue(definition.RootTaskId, out var root) || root == null)
                return "Missing root node";
            // Timeline items have their own scheduling semantics; this contract applies to behavior trees.
            if (ReflectionApi.GetType(root.FullTypeName) == typeof(TaskTimeline)) return null;
            var incoming = new Dictionary<int, string>();
            foreach (var pair in definition.TaskInfos)
            {
                var node = pair.Value;
                if (node?.FieldInfos == null) return "Missing node or fields: " + pair.Key;
                var type = ReflectionApi.GetType(node.FullTypeName);
                if (type == null) return "Unknown node type: " + node.FullTypeName;
                foreach (var field in node.FieldInfos)
                {
                    if (type.GetField(field.FieldName)?.FieldType != typeof(TaskConnectPoint)) continue;
                    if (field.ValueSource != ETaskFieldValueSource.Value) return "Dynamic behavior tree connection: " + pair.Key + "." + field.FieldName;
                    foreach (string token in (field.Value ?? "").Split(TaskExportCrossVariable.ListElementSplit, StringSplitOptions.RemoveEmptyEntries))
                    {
                        if (!int.TryParse(token, out int id)) return "Invalid connection target: " + token;
                        string error = Add(id, pair.Key + "." + field.FieldName);
                        if (error != null) return error;
                    }
                }
                string problem = Conditions(node.EnterConditionReferences, "Enter") ??
                    Conditions(node.ConditionReferences, "During") ?? Conditions(node.ExitConditionReferences, "Exit");
                if (problem != null) return problem;
                string Conditions(List<int> references, string port)
                {
                    if (references == null) return "Missing condition list";
                    foreach (int id in references)
                    {
                        string error = Add(id, pair.Key + "." + port);
                        if (error != null) return error;
                    }
                    return null;
                }
            }
            return null;

            string Add(int id, string source)
            {
                if (!definition.TaskInfos.ContainsKey(id)) return "Missing connection target: " + id;
                if (id == definition.RootTaskId) return "Behavior tree root cannot have an incoming connection: " + source;
                if (incoming.TryGetValue(id, out var first))
                    return "Behavior tree node " + id + " has multiple incoming connections: " + first + " and " + source;
                incoming.Add(id, source);
                return null;
            }
        }

        internal static string Check(TaskGroupInfo definition, Type contextType,
            Func<Type, IReadOnlyList<TaskFieldInfo>, string> validateNode,bool allowWait=false)
        {
            if (definition == null || definition.TaskInfos == null || definition.TaskInfos.Count == 0)
                return "Empty task definition";
            if (ReflectionApi.GetType(definition.BindingContextFullType) != contextType)
                return "Task context does not match " + contextType.Name;
            if (!definition.TaskInfos.ContainsKey(definition.RootTaskId)) return "Missing root node";
            string topologyError = CheckSingleInput(definition);
            if (topologyError != null) return topologyError;
            var edges = new Dictionary<int, List<int>>();
            foreach (var pair in definition.TaskInfos)
            {
                var node = pair.Value;
                if (node == null || node.FieldInfos == null) return "Missing node or fields";
                var type = ReflectionApi.GetType(node.FullTypeName);
                bool drive = type == typeof(TaskBtRoot) || type == typeof(TaskNodeSelector) || type == typeof(TaskNodeSequence) || type == typeof(TaskNodeParallel);
                if (type == null || !drive && !typeof(TaskOnceBase).IsAssignableFrom(type) && !typeof(TaskConditionBase).IsAssignableFrom(type) && !(allowWait && type==typeof(TaskNodeWaitForTime)))
                    return "Non-immediate node: " + node.FullTypeName;
                if (node.TimelineItemInfos == null || node.TimelineItemInfos.Count != 0) return "Timeline is not an immediate decision";
                var children = new List<int>(); edges.Add(pair.Key, children);
                var names = new HashSet<string>();
                foreach (var field in node.FieldInfos)
                {
                    if (string.IsNullOrEmpty(field.FieldName) || !names.Add(field.FieldName)) return "Missing or repeated field";
                    var fieldEnum = type.GetNestedType("EField");
                    if (fieldEnum == null || !Enum.IsDefined(fieldEnum, field.FieldName)) return "Unknown field: " + field.FieldName;
                    if (!Enum.IsDefined(typeof(ETaskFieldValueSource), field.ValueSource)) return "Invalid field source";
                    var member = type.GetField(field.FieldName);
                    if (member != null && member.FieldType == typeof(TaskConnectPoint))
                    {
                        if (field.ValueSource != ETaskFieldValueSource.Value) return "Dynamic task connection is not finite";
                        foreach (string token in (field.Value ?? "").Split(TaskExportCrossVariable.ListElementSplit, StringSplitOptions.RemoveEmptyEntries))
                        {
                            if (!int.TryParse(token, out int id) || !definition.TaskInfos.ContainsKey(id)) return "Missing connection target";
                            children.Add(id);
                        }
                    }
                    else if (member != null && member.FieldType.IsEnum && field.ValueSource == ETaskFieldValueSource.Value)
                    {
                        if (!Enum.TryParse(member.FieldType, field.Value, out var value) || !IsEnumValueValid(member.FieldType, value))
                            return "Invalid enum field: " + field.FieldName;
                    }
                }
                if (drive && (children.Count == 0 || type == typeof(TaskBtRoot) && children.Count != 1)) return "Invalid drive connections";
                string error = Conditions(node.EnterConditionReferences) ?? Conditions(node.ConditionReferences) ?? Conditions(node.ExitConditionReferences);
                if (error != null) return error;
                error = validateNode?.Invoke(type, node.FieldInfos.AsReadOnly());
                if (error != null) return error;
                string Conditions(List<int> references)
                {
                    if (references == null) return "Missing condition list";
                    foreach (int id in references)
                    {
                        if (!definition.TaskInfos.TryGetValue(id, out var condition) || condition == null) return "Missing condition node";
                        var conditionType = ReflectionApi.GetType(condition.FullTypeName);
                        if (conditionType == null || !typeof(TaskConditionBase).IsAssignableFrom(conditionType)) return "Invalid condition node";
                        children.Add(id);
                    }
                    return null;
                }
            }
            var visiting = new HashSet<int>(); var visited = new HashSet<int>();
            string Walk(int id)
            {
                if (visiting.Contains(id)) return "Cyclic immediate graph";
                if (visited.Contains(id)) return null;
                visiting.Add(id);
                foreach (int child in edges[id]) { var error = Walk(child); if (error != null) return error; }
                visiting.Remove(id); visited.Add(id); return null;
            }
            var problem = Walk(definition.RootTaskId);
            return problem ?? (visited.Count != definition.TaskInfos.Count ? "Unreachable decision node" : null);
        }

        internal static bool IsEnumValueValid(Type type,object value)
        {
            if(Enum.IsDefined(type,value))return true;
            if(!Attribute.IsDefined(type,typeof(FlagsAttribute)))return false;
            var code=Type.GetTypeCode(Enum.GetUnderlyingType(type));
            bool unsigned=code==TypeCode.Byte || code==TypeCode.UInt16 || code==TypeCode.UInt32 || code==TypeCode.UInt64;
            ulong Bits(object item)=>unsigned?Convert.ToUInt64(item):unchecked((ulong)Convert.ToInt64(item));
            ulong allowed=0;foreach(var item in Enum.GetValues(type))allowed|=Bits(item);
            return (Bits(value)&~allowed)==0;
        }
    }
}
