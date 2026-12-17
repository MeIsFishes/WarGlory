using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public sealed class TaskContextCrownBuff : TaskContextBase
    {
        internal CrownBattleState State;
        internal CrownUnitState Unit, Target;
        internal CrownBuildingState Settlement;
        internal TaskContextCrownBuff DispatchScope;
        private HashSet<(string SourceId,int TargetId)> affectedTargets;
        internal System.Collections.Generic.List<CrownAttackDeath> Deaths;
        internal int Player;
        internal int CompletedCallbacks;
        internal int HealingRoll,PrimaryHealing;
        internal string AttackId,SkillId,TriggerSkillId;
        internal ECrownAttackTag? AttackTags;
        internal string SourceId,SourceName;
        internal CrownCombatEventKind Event;
        internal CrownDamageEvent Damage;
        internal bool EffectTriggered;
        internal readonly MessageHandler<CrownCombatEventKind> Events=new();
        public enum EField { Unit }
        public override Type GetFieldEnumType()=>typeof(EField);
        protected override void RegisterFields()=>RegisterObject(EField.Unit,Unit);
        internal bool TryAffectTargetOnce(string sourceId,int targetId)
        {
            affectedTargets??=SimplePool<HashSet<(string,int)>>.Alloc();
            return affectedTargets.Add((sourceId,targetId));
        }
        protected override void OnContextCollect()
        {
            if(affectedTargets!=null){affectedTargets.Clear();affectedTargets.CollectToPool();affectedTargets=null;}
            Settlement=null;DispatchScope=null;
            Events.RemoveAllListeners();State=null;Unit=Target=null;Deaths=null;Player=0;Event=default;CompletedCallbacks=0;
            HealingRoll=PrimaryHealing=0;Damage=null;EffectTriggered=false;
            AttackId=SkillId=TriggerSkillId=null;AttackTags=null;
            SourceId=SourceName=null;
        }
    }

    [TaskComment("在本次同步事件图内订阅战斗事件；图回收时退订，不跨帧持有订阅")]
    public sealed class TaskOnceCrownListenCombatEvent : TaskOnceBase, IMessageListener<CrownCombatEventKind>, IImmediateEventListener
    {
        public CrownCombatEventKind Event;
        public string EffectTask,EffectBlackboard;
        private TaskContextCrownBuff bound;
        public enum EField { Event,EffectTask,EffectBlackboard }
        protected override void RegisterFields()
        {
            RegisterField(EField.Event,Event,(f,c)=>Event=ReadEnum<CrownCombatEventKind>(f,c));
            RegisterField(EField.EffectTask,EffectTask,(f,c)=>EffectTask=ReadString(f,c));
            RegisterField(EField.EffectBlackboard,EffectBlackboard,(f,c)=>EffectBlackboard=ReadString(f,c));
        }
        protected override EOnceState OnExecute()
        {
            if(string.IsNullOrEmpty(EffectTask))throw new InvalidOperationException("Missing buff effect graph");
            bound=TaskContext as TaskContextCrownBuff ?? (TaskContext as TaskContextCrownSkill)?.CombatEvents;
            if(bound==null)throw new InvalidOperationException("Missing scoped combat event context");
            bound.Events.AddListener(Event,this);return EOnceState.Succeeded;
        }
        Action<TaskContextBase> IImmediateEventListener.CompileListener(out int key)
        {
            key=(int)Event;
            string task=EffectTask;
            if(string.IsNullOrEmpty(task) || !TaskBlackboardInjection.TryParse(EffectBlackboard,out var injection,out _))return null;
            // Only constant inputs live as long as the registration. Contexts are leased per dispatch.
            return context=>
            {
                var current=(TaskContextCrownBuff)context;
                Respond(current,current.Event,task,injection);
            };
        }

        public void OnRespond(CrownCombatEventKind key,MessageData data)
        {
            if(!TaskBlackboardInjection.TryParse(EffectBlackboard,out var injection,out var error))throw new ArgumentException(error);
            Respond(bound,key,EffectTask,injection);
        }

        private static void Respond(TaskContextCrownBuff bound,CrownCombatEventKind key,string task,TaskBlackboardInjection injection)
        {
            var effect=TaskApi.CreateContext<TaskContextCrownBuff>();
            try
            {
                effect.State=bound.State;effect.Unit=bound.Unit;effect.Player=bound.Player;effect.Event=key;effect.Target=bound.Target;effect.Deaths=bound.Deaths;
                effect.HealingRoll=bound.HealingRoll;effect.PrimaryHealing=bound.PrimaryHealing;
                effect.AttackId=bound.AttackId;effect.AttackTags=bound.AttackTags;effect.SkillId=bound.SkillId;
                effect.SourceId=bound.SourceId;effect.SourceName=bound.SourceName;
                effect.ApplyBlackBoardInjection(injection);
                if(TaskApi.RunImmediate(task,effect)!=ETaskRunState.Succeeded)
                    throw new InvalidOperationException("Buff effect graph failed: "+task);
                if(key!=CrownCombatEventKind.DeathsSettled)CrownTechnologyRules.DispatchEffects(effect);
                bound.CompletedCallbacks++;
                if(CrownBattleLog.FlowEnabled)UnityEngine.Debug.Log("[CrownFlow] callback event="+key+" task="+task+" actor="+(bound.Unit==null?-1:bound.Unit.Id));
            }
            finally {effect.CollectToPool();}
        }
        protected override void OnTaskCollect()
        {
            if(bound!=null)bound.Events.RemoveListener(Event,this);
            bound=null;Event=default;EffectTask=EffectBlackboard=null;
        }
    }

    [TaskComment("同步派发本次已完成攻击或己方回合开始事件")]
    public sealed class TaskOnceCrownDispatchCombatEvent : TaskOnceBase, IImmediateEventDispatch
    {
        Type IImmediateEventDispatch.ListenerType=>typeof(TaskOnceCrownListenCombatEvent);
        Func<TaskContextBase,int?> IImmediateEventDispatch.EventSelector=>SelectEvent;
        private static int? SelectEvent(TaskContextBase context)
        {
            if(context is not TaskContextCrownBuff c || c.Events.HasListeners(c.Event))return null;
            return (int)c.Event;
        }
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownBuff)TaskContext;c.Events.Dispatch(c.Event);return EOnceState.Succeeded;
        }
    }

    [TaskComment("施加回合禁攻Buff，或按所属玩家回合移除已到期Buff")]
    public sealed class TaskOnceCrownBuff : TaskOnceBase
    {
        public CrownBuffOperation Operation;
        public CrownBuffKind Kind;
        public int Turns=1;
        public bool UseAttackReloadTurns;
        public enum EField { Operation,Kind,Turns,UseAttackReloadTurns }
        protected override void RegisterFields()
        {
            RegisterField(EField.Operation,Operation,(f,c)=>Operation=ReadEnum<CrownBuffOperation>(f,c));
            RegisterField(EField.Kind,Kind,(f,c)=>Kind=ReadEnum<CrownBuffKind>(f,c));
            RegisterField(EField.Turns,Turns,(f,c)=>Turns=ReadInt(f,c));
            RegisterField(EField.UseAttackReloadTurns,UseAttackReloadTurns,(f,c)=>UseAttackReloadTurns=ReadBool(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownBuff)TaskContext;
            if(Operation==CrownBuffOperation.ApplyReload)
            {
                if(Turns<1)throw new InvalidOperationException("Reload must cover at least one own turn");
                if(c.Unit!=null && c.Unit.Hp>0)
                {
                    var stats=CrownBoardRules.UnitData(c.Unit);
                    string attackId=string.IsNullOrEmpty(c.AttackId)?(stats.AttackIds.Length>0?stats.AttackIds[0]:null):c.AttackId;
                    if(attackId!=null)
                    {
                        var attack=new CrownAttackProfile(stats,attackId);
                        int turns=UseAttackReloadTurns?attack.ReloadTurns:Turns;
                        if(turns<0)throw new InvalidOperationException("Negative reload turns");
                        if(attack.Definition.Reload && turns>0)
                            CrownBuffRules.Apply(c.Unit,Kind,checked(CrownBuffRules.OwnTurn(c.State,c.Unit.Owner)+turns+1));
                    }
                }
            }
            else if(Operation==CrownBuffOperation.ActivateScheduled || Operation==CrownBuffOperation.ExpireScheduled)
                CrownBuffRules.UpdateScheduled(c.State,c.Player,Operation==CrownBuffOperation.ActivateScheduled);
            else if(Operation==CrownBuffOperation.Expire)
            {
                int turn=CrownBuffRules.OwnTurn(c.State,c.Player);
                foreach(var unit in c.State.Units)
                    if(unit.Owner==c.Player)
                        CrownBuffRules.Remove(unit,CrownBuffKind.AttackBlocked,throughTurn:turn);
            }
            else throw new InvalidOperationException("Unknown buff operation");
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){Operation=default;Kind=default;Turns=1;UseAttackReloadTurns=false;}
    }
    [TaskComment("为单位实例登记动态身份标签；可限定召唤物定义，不登记玩家科技来源")]
    public sealed class TaskOnceCrownUnitTags : TaskOnceBase
    {
        public ECrownUnitTag AddedTags;
        public bool SummonDefinitionsOnly;
        public string SourceId;
        public enum EField { AddedTags,SummonDefinitionsOnly,SourceId }
        protected override void RegisterFields()
        {
            RegisterField(EField.AddedTags,AddedTags,(f,c)=>AddedTags=ReadEnum<ECrownUnitTag>(f,c));
            RegisterField(EField.SummonDefinitionsOnly,SummonDefinitionsOnly,(f,c)=>SummonDefinitionsOnly=ReadBool(f,c));
            RegisterField(EField.SourceId,SourceId,(f,c)=>SourceId=ReadString(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownBuff)TaskContext;
            if(c.Unit==null || string.IsNullOrWhiteSpace(SourceId))return EOnceState.Failed;
            CrownTaskInputs.ValidateUnitTags(AddedTags);
            var definition=DataApi.GetData<CrownUnitCsvData>(c.Unit.UnitId);
            if(definition==null)return EOnceState.Failed;
            if(SummonDefinitionsOnly && !definition.IsSummon)return EOnceState.Succeeded;
            CrownAttributeRules.SetTemporary(c.Unit,new CrownAttributeSource{Id=SourceId,AddedTags=AddedTags});
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){AddedTags=default;SummonDefinitionsOnly=false;SourceId=null;}
    }

}
