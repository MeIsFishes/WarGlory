using System;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Unit-owned, nonserialized passive mount; event payload is borrowed only during dispatch.</summary>
    public sealed class TaskContextCrownPassive : TaskContextBase
    {
        internal CrownUnitState Unit;
        internal CrownSkillCsvData Skill;
        internal bool Describe,FillAddedLimits;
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
            finally { Events.RemoveAllListeners();MovementEvents.RemoveAllListeners();MovementModelOperation=0;Unit=null;Skill=null;CurrentEvent=null;Describe=FillAddedLimits=false;Source=null; }
        }
    }

    [TaskComment("单位被动作用域内持续监听事件，并用技能黑板执行同步效果图；卸载时退订")]
    public sealed class TaskCrownPassiveListener : TaskBase,IMessageListener<CrownCombatEventKind>
    {
        public CrownCombatEventKind Event;
        public string EffectTask;
        private TaskContextCrownPassive bound;
        private CrownCombatEventKind? additionalEvent;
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
            string additional=bound.Skill.PassiveBlackboard.GetString("AdditionalEvent");
            if(!string.IsNullOrEmpty(additional))
            {
                if(!Enum.TryParse(additional,out CrownCombatEventKind parsed) || !Enum.IsDefined(typeof(CrownCombatEventKind),parsed))
                    throw new ArgumentException("Invalid additional passive event: "+additional);
                if(parsed!=Event)additionalEvent=parsed;
            }
            if(bound.Describe && bound.CurrentEvent==null)return;
            bound.Events.AddListener(Event,this);
            if(additionalEvent.HasValue)bound.Events.AddListener(additionalEvent.Value,this);
        }
        protected override ETaskRunState OnUpdate(float deltaTime)=>ETaskRunState.Running;
        public void OnRespond(CrownCombatEventKind key,MessageData data)
        {
            var source=bound.CurrentEvent;
            if(source==null)return;
            if(bound.Unit.Hp<=0 && key!=CrownCombatEventKind.ArmyLeft &&
                !(key==CrownCombatEventKind.DamageCompleted && source.Damage?.Target==bound.Unit &&
                    bound.Skill.PassiveBlackboard.GetLong("IncludeLethalHit")!=0))return;
            var c=TaskApi.CreateContext<TaskContextCrownBuff>();
            try
            {
                c.State=source.State;c.Unit=bound.Unit;c.Player=bound.Unit.Owner;c.Target=source.Target;
                c.DispatchScope=source;
                c.Event=key;c.Deaths=source.Deaths;c.HealingRoll=source.HealingRoll;c.PrimaryHealing=source.PrimaryHealing;
                c.AttackId=source.AttackId;c.SkillId=bound.Skill.Id;c.Damage=source.Damage;
                c.TriggerSkillId=source.SkillId;
                c.SourceId="skill:"+bound.Skill.Id;c.SourceName=bound.Skill.DisplayName;
                c.ApplyBlackBoardInjection(bound.Skill.PassiveBlackboard);
                if(TaskApi.RunImmediate(EffectTask,c)!=ETaskRunState.Succeeded)
                    throw new InvalidOperationException("Passive effect failed: "+bound.Skill.Id);
            }
            finally { c.CollectToPool(); }
        }
        private void Unbind()
        {
            if(bound!=null)
            {
                bound.Events.RemoveListener(Event,this);
                if(additionalEvent.HasValue)bound.Events.RemoveListener(additionalEvent.Value,this);
            }
            bound=null;additionalEvent=null;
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
            source.IncludedModelIds=c.Skill.ModelIds;
            int level=c.Unit==null?1:Math.Max(1,c.Unit.HeroLevel);
            int upgrades=Math.Max(0,level-1);
            AddScaled("Level",level);
            AddScaled("Upgrade",upgrades);
            bool growth=!string.IsNullOrEmpty(CrownTaskInputs.Text(c,"GrowthChanges"));
            if(growth){source.Layer=ECrownAttributeLayer.Growth;AddScaled("Growth",upgrades);}
            if(!string.IsNullOrEmpty(CrownTaskInputs.Text(c,"IntervalChanges")))
            {
                int first=checked((int)c.GetBlackBoardLongValue("FirstIntervalLevel"));
                int interval=checked((int)c.GetBlackBoardLongValue("LevelInterval"));
                if(first<1 || interval<1)throw new ArgumentException("Positive first interval level and interval required");
                AddScaled("Interval",level<first?0:1+(level-first)/interval);
            }
            if(!string.IsNullOrEmpty(CrownTaskInputs.Text(c,"ThresholdChanges")))
            {
                int threshold=checked((int)c.GetBlackBoardLongValue("ThresholdLevel"));
                if(threshold<1)throw new ArgumentException("Positive threshold level required");
                AddScaled("Threshold",level>=threshold?1:0);
            }
            source.Validate();
            if(c.Describe)c.Source=source;
            else CrownAttributeRules.SetTemporary(c.Unit,source,c.FillAddedLimits);
            void AddScaled(string prefix,int count)
            {
                if(string.IsNullOrEmpty(CrownTaskInputs.Text(c,prefix+"Changes")))return;
                var changes=CrownTaskInputs.Source(c,c.Skill.Id,c.Skill.DisplayName,prefix);
                foreach(var change in changes.Changes)
                {
                    var scaled=change;
                    scaled.Flat=checked(change.Flat*count);
                    scaled.Multiplier=1+(change.Multiplier-1)*count;
                    int index=source.Changes.FindIndex(x=>x.Attribute==scaled.Attribute);
                    if(index<0)source.Changes.Add(scaled);
                    else
                    {
                        var existing=source.Changes[index];
                        existing.Flat=checked(existing.Flat+scaled.Flat);
                        existing.Multiplier+=scaled.Multiplier-1;
                        source.Changes[index]=existing;
                    }
                }
            }
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect() { }
    }
}
