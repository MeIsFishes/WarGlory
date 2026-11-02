using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public sealed class TaskContextCrownAttributeSourceSet : TaskContextBase
    {
        public CrownBattleState State;
        public int Player;
        public string SourcePrefix;
        public IReadOnlyList<CrownAttributeSource> Sources;
        public enum EField { }
        public override Type GetFieldEnumType() => typeof(EField);
        protected override void RegisterFields() { }
        protected override void OnContextCollect()
        {
            State = null; Sources = null; SourcePrefix = null; Player = 0;
        }
    }

    [TaskComment("原子替换玩家指定命名空间的属性来源集；空集合撤回，不补生命护盾")]
    public sealed class TaskOnceCrownAttributeSourceSet : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var context = TaskContext as TaskContextCrownAttributeSourceSet;
            if (context == null) return EOnceState.Failed;
            CrownAttributeRules.ReplacePermanentSources(context.State, context.Player, context.SourcePrefix, context.Sources);
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect() { }
    }
}
