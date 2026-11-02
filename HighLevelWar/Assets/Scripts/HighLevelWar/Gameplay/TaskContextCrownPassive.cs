using System;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Unit-owned, nonserialized passive mount; event payload is borrowed only during dispatch.</summary>
    public sealed class TaskContextCrownPassive : TaskContextBase
    {
        internal CrownUnitState Unit;
        internal CrownSkillCsvData Skill;
        internal bool Describe;
        internal CrownAttributeSource Source;
        internal TaskBase Root;
        internal TaskContextCrownBuff CurrentEvent;
        internal readonly MessageHandler<CrownCombatEventKind> Events=new();
        internal readonly MessageHandler<CrownMovementPresentationEvent> MovementEvents=new();
        internal long MovementModelOperation;
        public enum EField { }
        public override Type GetFieldEnumType()=>typeof(EField);
        protected override void RegisterFields() { }
        protected override void OnContextCollect()
        {
            var root=Root;Root=null;
            try { TaskApi.DetachTask(root); }
            finally { Events.RemoveAllListeners();MovementEvents.RemoveAllListeners();MovementModelOperation=0;Unit=null;Skill=null;CurrentEvent=null;Describe=false;Source=null; }
        }
    }

    [TaskComment("单位被动作用域内持续监听事件，并用技能黑板执行同步效果图；卸载时退订")]
    public sealed class TaskCrownPassiveListener : TaskBase,IMessageListener<CrownCombatEventKind>
    {
        public CrownCombatEventKind Event;
        public string EffectTask;
        private TaskContextCrownPassive bound;
        public enum EField { Event,EffectTask }
        protected override void RegisterFields()
        {
            RegisterField(EField.Event,Event,(f,c)=>Event=ReadEnum<CrownCombatEventKind>(f,c));
            RegisterField(EField.EffectTask,EffectTask,(f,c)=>EffectTask=ReadString(f,c));
        }
        protected override void OnEnter()
        {
            if(!Enum.IsDefined(typeof(CrownCombatEventKind),Event) || string.IsNullOrWhiteSpace(EffectTask))
                throw new ArgumentException("Invalid passive listener");
            var problem=TaskApi.ValidateImmediateDefinition(EffectTask,typeof(TaskContextCrownBuff));
            if(problem!=null)throw new ArgumentException("Invalid passive effect: "+problem);
            bound=TaskContext as TaskContextCrownPassive??throw new InvalidOperationException("Passive context required");
            if(!bound.Describe)bound.Events.AddListener(Event,this);
        }
        protected override ETaskRunState OnUpdate(float deltaTime)=>ETaskRunState.Running;
        public void OnRespond(CrownCombatEventKind key,MessageData data)
        {
            var source=bound.CurrentEvent;
            if(source==null || bound.Unit.Hp<=0)return;
            var c=TaskApi.CreateContext<TaskContextCrownBuff>();
            try
            {
                c.State=source.State;c.Unit=bound.Unit;c.Player=bound.Unit.Owner;c.Target=source.Target;
                c.Event=key;c.Deaths=source.Deaths;c.HealingRoll=source.HealingRoll;c.PrimaryHealing=source.PrimaryHealing;
                c.AttackId=source.AttackId;c.SkillId=bound.Skill.Id;c.Damage=source.Damage;
                c.SourceId="skill:"+bound.Skill.Id;c.SourceName=bound.Skill.DisplayName;
                c.ApplyBlackBoardInjection(bound.Skill.PassiveBlackboard);
                if(TaskApi.RunImmediate(EffectTask,c)!=ETaskRunState.Succeeded)
                    throw new InvalidOperationException("Passive effect failed: "+bound.Skill.Id);
            }
            finally { c.CollectToPool(); }
        }
        private void Unbind()
        {
            if(bound!=null && !bound.Describe)bound.Events.RemoveListener(Event,this);
            bound=null;
        }
        protected override void OnExit()=>Unbind();
        protected override void OnTaskCollect(){Unbind();Event=default;EffectTask=null;}
    }

    [TaskComment("从被动黑板一次性登记单位属性来源；描述模式只输出来源，不改单位")]
    public sealed class TaskOnceCrownPassiveAttributes : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownPassive)TaskContext;
            var source=CrownTaskInputs.Source(c,c.Skill.Id,c.Skill.DisplayName);
            source.Id="skill:"+c.Skill.Id;
            if(!string.IsNullOrEmpty(CrownTaskInputs.Text(c,"LevelChanges")))
            {
                var levels=CrownTaskInputs.Source(c,c.Skill.Id,c.Skill.DisplayName,"Level");
                int level=c.Unit==null?1:Math.Max(1,c.Unit.HeroLevel);
                foreach(var change in levels.Changes){var scaled=change;scaled.Flat=checked(change.Flat*level);source.Changes.Add(scaled);}
            }
            if(c.Describe)c.Source=source;
            else CrownAttributeRules.SetTemporary(c.Unit,source);
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect() { }
    }
}
