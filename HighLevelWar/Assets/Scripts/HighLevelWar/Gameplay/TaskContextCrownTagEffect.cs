using System;
using BbxCommon;

namespace HighLevelWar
{
    [Flags] public enum CrownUnitFlags { None=0, IgnoreTerrain=1, TraverseEnemies=2 }

    public sealed class TaskContextCrownTagEffect : TaskContextBase
    {
        internal CrownUnitFlags PendingFlags;
        public enum EField { }
        public override Type GetFieldEnumType()=>typeof(EField);
        protected override void RegisterFields() { }
        protected override void OnContextCollect()=>PendingFlags=CrownUnitFlags.None;
    }

    [TaskComment("累加本次标签派生标志；全部标签图成功后由调用方发布，不直接结算地形")]
    public sealed class TaskOnceCrownUnitFlag : TaskOnceBase
    {
        public CrownUnitFlags Flags;
        public enum EField { Flags }
        protected override void RegisterFields()
            =>RegisterField(EField.Flags,Flags,(f,c)=>Flags=ReadEnum<CrownUnitFlags>(f,c));
        protected override EOnceState OnExecute()
        {
            if((Flags & ~(CrownUnitFlags.IgnoreTerrain|CrownUnitFlags.TraverseEnemies))!=0)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0446")+Flags);
            ((TaskContextCrownTagEffect)TaskContext).PendingFlags|=Flags;
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect()=>Flags=CrownUnitFlags.None;
    }

    public static class CrownTagEffectRules
    {
        public static CrownUnitFlags Resolve(ECrownUnitTag tags)
        {
            TaskContextCrownTagEffect context=null;
            try
            {
                foreach(var effect in DataApi.GetEnumerator<CrownTagEffectCsvData>())
                {
                    if((tags & effect.Tag)!=effect.Tag)continue;
                    context??=TaskApi.CreateContext<TaskContextCrownTagEffect>();
                    if(TaskApi.RunImmediate(effect.TaskKey,context)!=ETaskRunState.Succeeded)
                        throw new InvalidOperationException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0447")+effect.TaskKey);
                }
                return context?.PendingFlags??CrownUnitFlags.None;
            }
            finally { context?.CollectToPool(); }
        }
    }
}
