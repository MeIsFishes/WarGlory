using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BbxCommon.Internal;

namespace BbxCommon
{
    public abstract class TaskContextBase : PooledObject
    {
        #region Interfaces
        internal int TypeId;
        internal TaskBridgeGroupInfo BindingTaskGroupInfo;
        private bool m_Inited;

        internal void Init(TaskBridgeGroupInfo taskGroupInfo)
        {
            if (m_Inited == false)
            {
                TypeId = ClassTypeId<TaskContextBase>.GetId(this.GetType());
            }
            BindingTaskGroupInfo = taskGroupInfo;
            RegisterFields();
            m_Inited = true;
            TaskDeserialiser.GetContextData(TypeId).Inited = true;
        }
        #endregion

        #region override
        protected sealed override void OnAllocate()
        {
            OnContextAllocate();
        }

        protected virtual void OnContextAllocate() { }

        protected sealed override void OnCollect()
        {
            try { OnContextCollect(); }
            finally
            {
                BindingTaskGroupInfo = null;
                // Registered object values are snapshots too; pooled contexts must not retain their previous owners.
                m_FieldList.Clear();
                ClearBlackboard();
            }
        }

        protected virtual void OnContextCollect() { }

        #endregion
        
        #region BlackBoard

        // Blackboard values belong to this context; task-key schemas only describe names.
        private readonly Dictionary<string, int> m_BlackboardKeyIndexes = new(StringComparer.Ordinal);
        private readonly List<BlackboardEntry> m_BlackboardEntries = new();
        private readonly Dictionary<TaskBlackboardSchema, TaskBlackboardBinding> m_BlackboardBindings = new();
        internal ulong BlackboardVersion { get; private set; }

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Explicit)]
        private struct IntegerValue
        {
            [System.Runtime.InteropServices.FieldOffset(0)] public long Signed;
            [System.Runtime.InteropServices.FieldOffset(0)] public ulong Unsigned;
        }

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Explicit)]
        private struct FloatingValue
        {
            [System.Runtime.InteropServices.FieldOffset(0)] public double Double;
            [System.Runtime.InteropServices.FieldOffset(0)] public decimal Decimal;
        }

        private sealed class BlackboardEntry
        {
            public string Key;
            public object Object;
            public IntegerValue Integer;
            public FloatingValue Floating;
            // 0 = absent, 1 = signed/double, 2 = unsigned/decimal.
            public byte IntegerKind;
            public byte FloatingKind;
            public bool HasObject;

            public BlackboardEntry() { }

            public void Reset()
            {
                Key = null;
                Object = null;
                Integer = default;
                Floating = default;
                IntegerKind = 0;
                FloatingKind = 0;
                HasObject = false;
            }
        }

        private static class BlackboardType<T>
        {
            public static readonly Type Type = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
            public static readonly bool Integer = IsLongCompatibleType(Type);
            public static readonly bool Floating = IsDoubleCompatibleType(Type);
            public static readonly bool Unsigned = Type == typeof(ulong) ||
                (Type.IsEnum && Enum.GetUnderlyingType(Type) == typeof(ulong));
            public static readonly bool Decimal = Type == typeof(decimal);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal int GetOrCreateBlackBoardIndex(string key)
        {
            if (m_BlackboardKeyIndexes.TryGetValue(key, out var index))
                return index;
            return AddBlackboardKey(key);
        }

        private int AddBlackboardKey(string key)
        {
            var index = m_BlackboardKeyIndexes.Count;
            // Slots are owned by the pooled context and reused at its high-water mark.
            if (index == m_BlackboardEntries.Count)
                m_BlackboardEntries.Add(new BlackboardEntry());
            m_BlackboardEntries[index].Key = key;
            m_BlackboardKeyIndexes.Add(key, index);
            return index;
        }

        internal TaskBlackboardBinding GetBlackboardBinding(TaskBlackboardSchema schema)
        {
            if (!m_BlackboardBindings.TryGetValue(schema, out var binding))
            {
                binding = SimplePool<TaskBlackboardBinding>.Alloc();
                binding.Schema = schema;
                m_BlackboardBindings.Add(schema, binding);
            }
            return binding;
        }

        private void ClearBlackboard()
        {
            foreach (var binding in m_BlackboardBindings.Values)
            {
                binding.Reset();
                SimplePool<TaskBlackboardBinding>.Collect(binding);
            }
            m_BlackboardBindings.Clear();
            for (var i = 0; i < m_BlackboardKeyIndexes.Count; i++)
                m_BlackboardEntries[i].Reset();
            m_BlackboardKeyIndexes.Clear();
            BlackboardVersion++;
        }

        /// <summary>Strict typed lookup. Missing, null or incompatible values retain their existing failure behavior.</summary>
        public T GetBlackBoardValue<T>(string key)
        {
            if (m_BlackboardKeyIndexes.TryGetValue(key, out var index))
                return GetBlackBoardValue<T>(index);
            throw MissingBlackboardValue(key);
        }

        internal T GetBlackBoardValue<T>(int index)
        {
            var entry = m_BlackboardEntries[index];
            if (!BlackboardType<T>.Type.IsValueType)
            {
                if (entry.HasObject && entry.Object is T value)
                    return value;
            }
            else if (BlackboardType<T>.Integer && entry.IntegerKind != 0)
            {
                if (entry.IntegerKind == 2)
                    return ConvertToType<T>(entry.Integer.Unsigned);
                return ConvertToType<T>(entry.Integer.Signed);
            }
            else if (BlackboardType<T>.Floating && entry.FloatingKind != 0)
            {
                if (entry.FloatingKind == 2)
                    return ConvertToType<T>(entry.Floating.Decimal);
                return ConvertToType<T>(entry.Floating.Double);
            }
            throw MissingBlackboardValue(entry.Key);
        }

        private static KeyNotFoundException MissingBlackboardValue(string key)
            => new($"Key '{key}' not found in compatible dictionary");

        internal T ReadBlackBoardValue<T>(int index)
        {
            var entry = m_BlackboardEntries[index];
            if ((BlackboardType<T>.Integer && entry.IntegerKind != 0) ||
                (BlackboardType<T>.Floating && entry.FloatingKind != 0))
                return GetBlackBoardValue<T>(index);
            return (T)GetBlackBoardObjectValue(index);
        }

        public object GetBlackBoardObjectValue(string key)
            => m_BlackboardKeyIndexes.TryGetValue(key, out var index) ? GetBlackBoardObjectValue(index) : null;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal object GetBlackBoardObjectValue(int index) => m_BlackboardEntries[index].Object;

        public long GetBlackBoardLongValue(string key)
            => m_BlackboardKeyIndexes.TryGetValue(key, out var index) ? GetBlackBoardLongValue(index) : 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal long GetBlackBoardLongValue(int index)
        {
            var entry = m_BlackboardEntries[index];
            return entry.IntegerKind == 2 ? checked((long)entry.Integer.Unsigned) : entry.Integer.Signed;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal ulong GetBlackBoardUlongValue(int index)
        {
            var entry = m_BlackboardEntries[index];
            return entry.IntegerKind == 2 ? entry.Integer.Unsigned : unchecked((ulong)entry.Integer.Signed);
        }

        public double GetBlackBoardDoubleValue(string key)
            => m_BlackboardKeyIndexes.TryGetValue(key, out var index) ? GetBlackBoardDoubleValue(index) : 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal double GetBlackBoardDoubleValue(int index)
        {
            var entry = m_BlackboardEntries[index];
            return entry.FloatingKind == 2 ? (double)entry.Floating.Decimal : entry.Floating.Double;
        }

        public void SetBlackBoardValue<T>(string key, T value)
        {
            if (BlackboardType<T>.Integer)
            {
                if (BlackboardType<T>.Unsigned)
                    SetBlackBoardUlongValue(GetOrCreateBlackBoardIndex(key), ConvertToType<ulong>(value));
                else
                    SetBlackBoardLongValue(key, ConvertToType<long>(value));
            }
            else if (BlackboardType<T>.Floating)
            {
                if (BlackboardType<T>.Decimal)
                    SetBlackBoardDecimalValue(GetOrCreateBlackBoardIndex(key), ConvertToType<decimal>(value));
                else
                    SetBlackBoardDoubleValue(key, ConvertToType<double>(value));
            }
            else if (!BlackboardType<T>.Type.IsValueType)
                SetBlackBoardObjectValue(key, value);
            else
                throw new InvalidOperationException($"Unsupported type: {typeof(T)}");
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetBlackBoardObjectValue(string key, object value)
            => SetBlackBoardObjectValue(GetOrCreateBlackBoardIndex(key), value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void SetBlackBoardObjectValue(int index, object value)
        {
            var entry = m_BlackboardEntries[index];
            entry.Object = value;
            entry.HasObject = true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetBlackBoardLongValue(string key, long value)
            => SetBlackBoardLongValue(GetOrCreateBlackBoardIndex(key), value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void SetBlackBoardLongValue(int index, long value)
        {
            var entry = m_BlackboardEntries[index];
            entry.Integer.Signed = value;
            entry.IntegerKind = 1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void SetBlackBoardUlongValue(int index, ulong value)
        {
            var entry = m_BlackboardEntries[index];
            entry.Integer.Unsigned = value;
            entry.IntegerKind = 2;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetBlackBoardDoubleValue(string key, double value)
            => SetBlackBoardDoubleValue(GetOrCreateBlackBoardIndex(key), value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void SetBlackBoardDoubleValue(int index, double value)
        {
            var entry = m_BlackboardEntries[index];
            entry.Floating.Double = value;
            entry.FloatingKind = 1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void SetBlackBoardDecimalValue(int index, decimal value)
        {
            var entry = m_BlackboardEntries[index];
            entry.Floating.Decimal = value;
            entry.FloatingKind = 2;
        }

        /// <summary>Applies typed CSV values through the same blackboard storage as runtime writes.</summary>
        public void ApplyBlackBoardInjection(TaskBlackboardInjection injection)
        {
            if (injection == null) return;
            for (var i = 0; i < injection.Count; i++)
            {
                var entry = injection[i];
                switch (entry.ValueType)
                {
                    case ETaskBlackboardInjectionValueType.Bool:
                    case ETaskBlackboardInjectionValueType.Int:
                    case ETaskBlackboardInjectionValueType.Long:
                        SetBlackBoardLongValue(entry.Key, entry.LongValue);
                        break;
                    case ETaskBlackboardInjectionValueType.Float:
                    case ETaskBlackboardInjectionValueType.Double:
                        SetBlackBoardDoubleValue(entry.Key, entry.DoubleValue);
                        break;
                    case ETaskBlackboardInjectionValueType.String:
                        SetBlackBoardObjectValue(entry.Key, entry.StringValue);
                        break;
                    default: throw new ArgumentOutOfRangeException();
                }
            }
        }

        /// <summary>Merge written values by name, preserving exact numeric payloads and object references.</summary>
        public void CopyBlackBoardTo(TaskContextBase target)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (ReferenceEquals(this, target)) return;
            for (var i = 0; i < m_BlackboardKeyIndexes.Count; i++)
            {
                var entry = m_BlackboardEntries[i];
                if (entry.IntegerKind == 0 && entry.FloatingKind == 0 && !entry.HasObject) continue;
                var targetIndex = target.GetOrCreateBlackBoardIndex(entry.Key);
                if (entry.IntegerKind == 1) target.SetBlackBoardLongValue(targetIndex, entry.Integer.Signed);
                else if (entry.IntegerKind == 2) target.SetBlackBoardUlongValue(targetIndex, entry.Integer.Unsigned);
                if (entry.FloatingKind == 1) target.SetBlackBoardDoubleValue(targetIndex, entry.Floating.Double);
                else if (entry.FloatingKind == 2) target.SetBlackBoardDecimalValue(targetIndex, entry.Floating.Decimal);
                if (entry.HasObject) target.SetBlackBoardObjectValue(targetIndex, entry.Object);
            }
        }

        private static T ConvertToType<T>(object value)
        {
            Type targetType = typeof(T);
            Type underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;

            try
            {
                // 处理枚举类型转换
                if (underlyingType.IsEnum)
                {
                    return (T)Enum.ToObject(underlyingType, value);
                }

                return (T)Convert.ChangeType(value, underlyingType);
            }
            catch (InvalidCastException ex)
            {
                throw new InvalidCastException(
                    $"Cannot convert value {value} of type {value.GetType()} to {typeof(T)}", ex);
            }
        }
        
        private static bool IsLongCompatibleType(Type type)
        {
            // 包含枚举类型及其基础类型
            if (type.IsEnum)
            {
                Type underlyingType = Enum.GetUnderlyingType(type);
                return underlyingType == typeof(long) ||
                       underlyingType == typeof(int) ||
                       underlyingType == typeof(short) ||
                       underlyingType == typeof(byte) ||
                       underlyingType == typeof(ulong) ||
                       underlyingType == typeof(uint) ||
                       underlyingType == typeof(ushort) ||
                       underlyingType == typeof(sbyte);
            }
    
            // 标准整数类型
            return type == typeof(long) || 
                   type == typeof(bool) ||
                   type == typeof(int) ||
                   type == typeof(short) ||
                   type == typeof(byte) ||
                   type == typeof(ulong) ||
                   type == typeof(uint) ||
                   type == typeof(ushort) ||
                   type == typeof(sbyte) ||
                   type == typeof(char);
        }
    
        private static bool IsDoubleCompatibleType(Type type)
        {
            return type == typeof(double) || 
                   type == typeof(float) ||
                   type == typeof(decimal);
        }
        
        #endregion
        
        #region Virtual Functions
        public abstract Type GetFieldEnumType();
        protected abstract void RegisterFields();
        #endregion

        #region Register and Get Field
        private struct RegisteredField
        {
            public TaskBridgeConstValue Value;

            public RegisteredField(object value)
            {
                Value = new() { ObjectValue = value };
            }

            public RegisteredField(bool value)
            {
                Value = new() { BoolValue = value };
            }

            public RegisteredField(byte value)
            {
                Value = new() { ByteValue = value };
            }

            public RegisteredField(short value)
            {
                Value = new() { ShortValue = value };
            }

            public RegisteredField(ushort value)
            {
                Value = new() { UshortValue = value };
            }

            public RegisteredField(int value)
            {
                Value = new() { IntValue = value };
            }

            public RegisteredField(uint value)
            {
                Value = new() { UintValue = value };
            }

            public RegisteredField(long value)
            {
                Value = new() { LongValue = value };
            }

            public RegisteredField(ulong value)
            {
                Value = new() { UlongValue = value };
            }

            public RegisteredField(float value)
            {
                Value = new() { FloatValue = value };
            }

            public RegisteredField(double value)
            {
                Value = new() { DoubleValue = value };
            }

            public RegisteredField(string value)
            {
                Value = new() { StringValue = value };
            }
        }

        private List<RegisteredField> m_FieldList = new();

        internal TaskContextExportInfo GenerateExportInfo()
        {
            TypeId = ClassTypeId<TaskContextBase>.GetId(this.GetType());
            RegisterFields();
            var res = new TaskContextExportInfo();
            res.TaskContextTypeName = this.GetType().Name;
            foreach (var pair in TaskDeserialiser.GetContextData(TypeId).FieldTypeDic)
            {
                var exportFieldInfo = new TaskExportFieldInfo();
                exportFieldInfo.FieldName = pair.Key;
                exportFieldInfo.TypeInfo = TaskApi.GenerateTaskTypeInfo(pair.Value);
                res.FieldInfos.Add(exportFieldInfo);
            }
            return res;
        }

        protected void RegisterBool<T>(T fieldEnum, bool value) where T : Enum
        {
            var contextData = TaskDeserialiser.GetContextData(TypeId);
            var enumValue = fieldEnum.GetHashCode();
            if (m_FieldList.Count <= enumValue)
                m_FieldList.ModifyCount(enumValue + 1);
            if (contextData.Inited == false)
            {
                contextData.FieldTypeDic[fieldEnum.ToString()] = typeof(bool);
                contextData.FieldStrIndexDic[fieldEnum.ToString()] = enumValue;
            }
            m_FieldList[enumValue] = new RegisteredField(value);
        }

        protected void RegisterByte<T>(T fieldEnum, byte value) where T : Enum
        {
            var contextData = TaskDeserialiser.GetContextData(TypeId);
            var enumValue = fieldEnum.GetHashCode();
            if (m_FieldList.Count <= enumValue)
                m_FieldList.ModifyCount(enumValue + 1);
            if (contextData.Inited == false)
            {
                contextData.FieldTypeDic[fieldEnum.ToString()] = typeof(byte);
                contextData.FieldStrIndexDic[fieldEnum.ToString()] = enumValue;
            }
            m_FieldList[enumValue] = new RegisteredField(value);
        }

        protected void RegisterShort<T>(T fieldEnum, short value) where T : Enum
        {
            var contextData = TaskDeserialiser.GetContextData(TypeId);
            var enumValue = fieldEnum.GetHashCode();
            if (m_FieldList.Count <= enumValue)
                m_FieldList.ModifyCount(enumValue + 1);
            if (contextData.Inited == false)
            {
                contextData.FieldTypeDic[fieldEnum.ToString()] = typeof(short);
                contextData.FieldStrIndexDic[fieldEnum.ToString()] = enumValue;
            }
            m_FieldList[enumValue] = new RegisteredField(value);
        }

        protected void RegisterUshort<T>(T fieldEnum, ushort value) where T : Enum
        {
            var contextData = TaskDeserialiser.GetContextData(TypeId);
            var enumValue = fieldEnum.GetHashCode();
            if (m_FieldList.Count <= enumValue)
                m_FieldList.ModifyCount(enumValue + 1);
            if (contextData.Inited == false)
            {
                contextData.FieldTypeDic[fieldEnum.ToString()] = typeof(ushort);
                contextData.FieldStrIndexDic[fieldEnum.ToString()] = enumValue;
            }
            m_FieldList[enumValue] = new RegisteredField(value);
        }

        protected void RegisterInt<T>(T fieldEnum, int value) where T : Enum
        {
            var contextData = TaskDeserialiser.GetContextData(TypeId);
            var enumValue = fieldEnum.GetHashCode();
            if (m_FieldList.Count <= enumValue)
                m_FieldList.ModifyCount(enumValue + 1);
            if (contextData.Inited == false)
            {
                contextData.FieldTypeDic[fieldEnum.ToString()] = typeof(int);
                contextData.FieldStrIndexDic[fieldEnum.ToString()] = enumValue;
            }
            m_FieldList[enumValue] = new RegisteredField(value);
        }

        protected void RegisterUint<T>(T fieldEnum, uint value) where T : Enum
        {
            var contextData = TaskDeserialiser.GetContextData(TypeId);
            var enumValue = fieldEnum.GetHashCode();
            if (m_FieldList.Count <= enumValue)
                m_FieldList.ModifyCount(enumValue + 1);
            if (contextData.Inited == false)
            {
                contextData.FieldTypeDic[fieldEnum.ToString()] = typeof(uint);
                contextData.FieldStrIndexDic[fieldEnum.ToString()] = enumValue;
            }
            m_FieldList[enumValue] = new RegisteredField(value);
        }

        protected void RegisterLong<T>(T fieldEnum, long value) where T : Enum
        {
            var contextData = TaskDeserialiser.GetContextData(TypeId);
            var enumValue = fieldEnum.GetHashCode();
            if (m_FieldList.Count <= enumValue)
                m_FieldList.ModifyCount(enumValue + 1);
            if (contextData.Inited == false)
            {
                contextData.FieldTypeDic[fieldEnum.ToString()] = typeof(long);
                contextData.FieldStrIndexDic[fieldEnum.ToString()] = enumValue;
            }
            m_FieldList[enumValue] = new RegisteredField(value);
        }

        protected void RegisterUlong<T>(T fieldEnum, ulong value) where T : Enum
        {
            var contextData = TaskDeserialiser.GetContextData(TypeId);
            var enumValue = fieldEnum.GetHashCode();
            if (m_FieldList.Count <= enumValue)
                m_FieldList.ModifyCount(enumValue + 1);
            if (contextData.Inited == false)
            {
                contextData.FieldTypeDic[fieldEnum.ToString()] = typeof(ulong);
                contextData.FieldStrIndexDic[fieldEnum.ToString()] = enumValue;
            }
            m_FieldList[enumValue] = new RegisteredField(value);
        }

        protected void RegisterFloat<T>(T fieldEnum, float value) where T : Enum
        {
            var contextData = TaskDeserialiser.GetContextData(TypeId);
            var enumValue = fieldEnum.GetHashCode();
            if (m_FieldList.Count <= enumValue)
                m_FieldList.ModifyCount(enumValue + 1);
            if (contextData.Inited == false)
            {
                contextData.FieldTypeDic[fieldEnum.ToString()] = typeof(float);
                contextData.FieldStrIndexDic[fieldEnum.ToString()] = enumValue;
            }
            m_FieldList[enumValue] = new RegisteredField(value);
        }

        protected void RegisterDouble<T>(T fieldEnum, double value) where T : Enum
        {
            var contextData = TaskDeserialiser.GetContextData(TypeId);
            var enumValue = fieldEnum.GetHashCode();
            if (m_FieldList.Count <= enumValue)
                m_FieldList.ModifyCount(enumValue + 1);
            if (contextData.Inited == false)
            {
                contextData.FieldTypeDic[fieldEnum.ToString()] = typeof(double);
                contextData.FieldStrIndexDic[fieldEnum.ToString()] = enumValue;
            }
            m_FieldList[enumValue] = new RegisteredField(value);
        }

        protected void RegisterString<T>(T fieldEnum, string value) where T : Enum
        {
            var contextData = TaskDeserialiser.GetContextData(TypeId);
            var enumValue = fieldEnum.GetHashCode();
            if (m_FieldList.Count <= enumValue)
                m_FieldList.ModifyCount(enumValue + 1);
            if (contextData.Inited == false)
            {
                contextData.FieldTypeDic[fieldEnum.ToString()] = typeof(string);
                contextData.FieldStrIndexDic[fieldEnum.ToString()] = enumValue;
            }
            m_FieldList[enumValue] = new RegisteredField(value);
        }

        protected void RegisterObject<TEnum, TObject>(TEnum fieldEnum, TObject value) where TEnum : Enum
        {
            var contextData = TaskDeserialiser.GetContextData(TypeId);
            var enumValue = fieldEnum.GetHashCode();
            if (m_FieldList.Count <= enumValue)
                m_FieldList.ModifyCount(enumValue + 1);
            if (contextData.Inited == false)
            {
                contextData.FieldTypeDic[fieldEnum.ToString()] = typeof(TObject);
                contextData.FieldStrIndexDic[fieldEnum.ToString()] = enumValue;
            }
            m_FieldList[enumValue] = new RegisteredField(value);
        }

        internal TaskBridgeConstValue GetConstValue(int enumValue)
        {
            return m_FieldList[enumValue].Value;
        }

        /// <summary>Reserved index: Context field name was empty in export; do not pass to GetConstValue.</summary>
        internal const int UnboundContextFieldIndex = int.MaxValue;

        internal int GetStrIndex(string str)
        {
            if (string.IsNullOrEmpty(str))
                return UnboundContextFieldIndex;
            return TaskDeserialiser.GetContextData(TypeId).FieldStrIndexDic[str];
        }
        #endregion
    }
}
