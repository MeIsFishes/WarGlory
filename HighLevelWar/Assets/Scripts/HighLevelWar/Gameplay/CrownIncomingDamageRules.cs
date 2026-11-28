using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Snapshot of applicable configuration listeners, never a live army or unit reference.</summary>
    public sealed class CrownIncomingDamageListeners
    {
        private readonly CrownTaskResponseBinding[] bindings;
        private CrownIncomingDamageListeners(CrownTaskResponseBinding[] bindings){this.bindings=bindings;}
        internal static CrownIncomingDamageListeners Create(CrownArmyState army,ICrownUnitStats target)
        {
            List<CrownTaskResponseBinding> listeners=null;
            if(army?.Progression.CompletedTechnologies!=null)foreach(var id in army.Progression.CompletedTechnologies)
            {
                var data=DataApi.GetData<CrownTechnologyCsvData>(id);
                if(data==null || !data.Responses.Has(ECrownTaskResponse.IncomingDamage) || !data.Applies(target))continue;
                listeners??=new List<CrownTaskResponseBinding>();
                // Blackboard injections contain immutable value entries; copy the mutable binding arrays.
                int index=Array.IndexOf(data.Responses.Targets,ECrownTaskResponse.IncomingDamage);
                listeners.Add(new CrownTaskResponseBinding{Targets=new[]{ECrownTaskResponse.IncomingDamage},
                    Keys=new[]{data.Responses.Keys[index]},Blackboard=data.Responses.Blackboard});
            }
            return listeners==null?null:new CrownIncomingDamageListeners(listeners.ToArray());
        }
        public static int Reduction(ECrownAttackTag sourceTags,ICrownUnitStats target)
        {
            if(target is not CrownUnitStats stats)return 0;
            int existing=stats.IncomingDamageListeners?.Reduction(sourceTags)??0;
            if((sourceTags&ECrownAttackTag.Magical)==0)return existing;
            int temporary=Math.Clamp(stats.Attribute(ECrownAttribute.MagicalDamageReduction).Value(),0,100);
            return 100-(100-existing)*(100-temporary)/100;
        }
        public int Reduction(ECrownAttackTag sourceTags)
        {
            var context=TaskApi.CreateContext<TaskContextCrownIncomingDamage>();
            try
            {
                context.SourceTags=sourceTags;
                foreach(var binding in bindings)binding.Run(ECrownTaskResponse.IncomingDamage,context);
                return context.Reduction;
            }
            finally{context.CollectToPool();}
        }
    }

    public sealed class TaskContextCrownIncomingDamage : TaskContextBase
    {
        public ECrownAttackTag SourceTags;
        public int Reduction;
        public enum EField {}
        public override Type GetFieldEnumType()=>typeof(EField);
        protected override void RegisterFields(){}
        protected override void OnContextCollect(){SourceTags=ECrownAttackTag.None;Reduction=0;}
    }

    [TaskComment("匹配本次攻击来源标签，累计受击减伤；不读取或修改战局")]
    public sealed class TaskOnceCrownIncomingDamage : TaskOnceBase
    {
        public string SourceTags;
        public int Reduction;
        public enum EField { SourceTags,Reduction }
        protected override void RegisterFields()
        {
            RegisterField(EField.SourceTags,SourceTags,(f,c)=>SourceTags=ReadString(f,c));
            RegisterField(EField.Reduction,Reduction,(f,c)=>Reduction=ReadInt(f,c));
        }
        protected override EOnceState OnExecute()
        {
            if(Reduction<0 || Reduction>100)return EOnceState.Failed;
            var c=(TaskContextCrownIncomingDamage)TaskContext;
            if((c.SourceTags&CrownTaskInputs.AttackTags(SourceTags??""))!=0)c.Reduction=Math.Min(100,c.Reduction+Reduction);
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){SourceTags=null;Reduction=0;}
    }
}
