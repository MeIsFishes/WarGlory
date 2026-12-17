using System;

namespace BbxCommon
{
    public enum EBlackboardNumberOperation { Set, Add, Multiply }

    [TaskComment("Set or add a finite number in the shared Blackboard; negative additions subtract.")]
    public sealed class TaskOnceBlackboardNumber : TaskOnceBase
    {
        public string Key;
        public EBlackboardNumberOperation Operation;
        public double Value;
        public double Scale=1;

        private TaskBlackboardKeyBinding m_OutputBinding;

        public enum EField { Key, Operation, Value, Scale }

        protected override void RegisterFields()
        {
            RegisterField(EField.Key, Key, (f, c) => Key = ReadString(f, c));
            RegisterField(EField.Operation, Operation, (f, c) => Operation = ReadEnum<EBlackboardNumberOperation>(f, c));
            RegisterField(EField.Value, Value, (f, c) => Value = ReadDouble(f, c));
            RegisterField(EField.Scale, Scale, (f, c) => Scale = ReadDouble(f, c));
        }

        protected override EOnceState OnExecute()
        {
            if (string.IsNullOrWhiteSpace(Key) || double.IsNaN(Value) || double.IsInfinity(Value))
                return EOnceState.Failed;
            double operand=Value*Scale;
            if(double.IsNaN(operand)||double.IsInfinity(operand))return EOnceState.Failed;
            var slot = ResolveBlackboardKey(ref m_OutputBinding, Key);
            double result;
            switch (Operation)
            {
                case EBlackboardNumberOperation.Set: result = operand; break;
                case EBlackboardNumberOperation.Add: result = TaskContext.GetBlackBoardDoubleValue(slot) + operand; break;
                case EBlackboardNumberOperation.Multiply:
                    try { result = TaskContext.GetBlackBoardValue<double>(slot) * operand; }
                    catch (System.Collections.Generic.KeyNotFoundException) { return EOnceState.Failed; }
                    break;
                default: return EOnceState.Failed;
            }
            if (double.IsNaN(result) || double.IsInfinity(result)) return EOnceState.Failed;
            TaskContext.SetBlackBoardDoubleValue(slot, result);
            return EOnceState.Succeeded;
        }

        internal void ResetOutputBinding() => m_OutputBinding = default;

        protected override void OnTaskCollect()
        {
            ResetOutputBinding();
            Key = null;
            Operation = EBlackboardNumberOperation.Set;
            Value = 0;
            Scale = 1;
        }
    }
}
