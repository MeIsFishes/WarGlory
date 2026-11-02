using System;
using System.Collections.Generic;
using BbxCommon;

namespace BbxCommon
{
    public class TaskOnceRandomNumber : TaskOnceBase
    {
        public float MinValue;
        public float MaxValue;
        public float Step;
        public string WriteToBlackboardKey;

        private TaskBlackboardKeyBinding m_OutputBinding;

        public enum EField
        {
            MinValue,
            MaxValue,
            Step,
            WriteToBlackboardKey,
        }

        protected override void RegisterFields()
        {
            RegisterField(EField.MinValue, MinValue, (fieldInfo, context) => { MinValue = ReadFloat(fieldInfo, context); });
            RegisterField(EField.MaxValue, MaxValue, (fieldInfo, context) => { MaxValue = ReadFloat(fieldInfo, context); });
            RegisterField(EField.Step, Step, (fieldInfo, context) => { Step = ReadFloat(fieldInfo, context); });
            RegisterField(EField.WriteToBlackboardKey, WriteToBlackboardKey, (fieldInfo, context) => { WriteToBlackboardKey = ReadString(fieldInfo, context); });
        }

        protected override void OnTaskCollect()
        {
            m_OutputBinding = default;
            MinValue = 0;
            MaxValue = 0;
            Step = 0;
            WriteToBlackboardKey = string.Empty;
        }

        protected override EOnceState OnExecute()
        {
            var randomNumber = Step > 0f
                ? GenerateQuantizedRandomNumber()
                : UnityEngine.Random.Range(MinValue, MaxValue);
            TaskContext.SetBlackBoardDoubleValue(ResolveBlackboardKey(ref m_OutputBinding, WriteToBlackboardKey), randomNumber);
            return EOnceState.Succeeded;
        }

        private float GenerateQuantizedRandomNumber()
        {
            var minimum = UnityEngine.Mathf.Min(MinValue, MaxValue);
            var maximum = UnityEngine.Mathf.Max(MinValue, MaxValue);
            var minimumStepIndex = UnityEngine.Mathf.CeilToInt(minimum / Step - 0.0001f);
            var maximumStepIndex = UnityEngine.Mathf.FloorToInt(maximum / Step + 0.0001f);
            if (minimumStepIndex > maximumStepIndex)
            {
                var midpoint = (minimum + maximum) * 0.5f;
                return UnityEngine.Mathf.Clamp(UnityEngine.Mathf.Round(midpoint / Step) * Step, minimum, maximum);
            }

            var stepIndex = minimumStepIndex == maximumStepIndex
                ? minimumStepIndex
                : UnityEngine.Random.Range(minimumStepIndex, maximumStepIndex + 1);
            return stepIndex * Step;
        }
    }
}
