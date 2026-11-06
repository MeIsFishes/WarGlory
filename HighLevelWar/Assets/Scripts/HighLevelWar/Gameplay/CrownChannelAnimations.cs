using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public sealed class TaskContextCrownChannelAnimation : TaskContextBase
    {
        public CrownUnitState Unit;
        public FrameAnimationRuntime Animation;
        public int Frame=-1;
        public enum EField { Unit,Animation,Frame }
        public override Type GetFieldEnumType()=>typeof(EField);
        protected override void RegisterFields()
        {RegisterObject(EField.Unit,Unit);RegisterObject(EField.Animation,Animation);RegisterInt(EField.Frame,Frame);}
        protected override void OnContextCollect(){Unit=null;Animation=null;Frame=-1;}
    }

    [TaskComment("持续施法期间按配置时间轮换正式姿态，超时大步长保持相位，不发声音或特效")]
    public sealed class TaskNodeCrownChannelAnimation : TaskBase
    {
        public float FrameInterval;
        private double phase;
        public enum EField { FrameInterval }
        protected override void RegisterFields()
        {RegisterField(EField.FrameInterval,FrameInterval,(f,c)=>FrameInterval=ReadFloat(f,c));}
        protected override void OnEnter()
        {
            var c=(TaskContextCrownChannelAnimation)TaskContext;
            if(c.Unit?.Channel==null || c.Animation==null || c.Animation.FrameCount<1 ||
                !CrownUnitPoses.PositiveFinite(FrameInterval))throw new InvalidOperationException("Channel Task requires its owner, at least one prepared pose and a positive interval");
            phase=0;c.Frame=0;
        }
        protected override ETaskRunState OnUpdate(float deltaTime)
        {
            var c=(TaskContextCrownChannelAnimation)TaskContext;
            if(c.Unit?.Channel==null || c.Unit.Hp<=0)return ETaskRunState.Succeeded;
            if(!CrownProjectileStyle.Finite(deltaTime))throw new InvalidOperationException("Invalid channel Task time step");
            double period=(double)c.Animation.FrameCount*FrameInterval;
            phase=(phase+Math.Max(0,deltaTime))%period;
            // Float frame deltas can sum infinitesimally below an exact boundary.
            c.Frame=(int)Math.Floor((phase+FrameInterval*1e-6)/FrameInterval)%c.Animation.FrameCount;
            return ETaskRunState.Running;
        }
        protected override void OnExit(){((TaskContextCrownChannelAnimation)TaskContext).Frame=-1;}
        protected override void OnTaskCollect(){phase=0;FrameInterval=0;}
    }

    public sealed class CrownChannelAnimation : PooledObject
    {
        private TaskExecutionScope task;
        private TaskContextCrownChannelAnimation context;
        private FrameAnimationResourceScope resources;
        private string skillId,definitionId,visual;
        private int targetId,readyTurn;
        private CrownCell origin;
        public CrownAnimationData Clip {get;private set;}
        public FrameAnimationRuntime Runtime=>context?.Animation;
        public int Frame=>context?.Frame??-1;
        public bool Running=>task!=null;

        public bool Matches(CrownUnitState owner)
            =>owner.Channel!=null && skillId==owner.Channel.SkillId && definitionId==owner.Channel.DefinitionId &&
              targetId==owner.Channel.TargetUnitId && readyTurn==owner.Channel.ReadyOwnTurn && origin.Equals(owner.Channel.OriginCell) &&
              visual==CrownBoardRules.UnitData(owner).VisualId;
        public void Initialize(CrownUnitState owner)
        {
            var channel=owner.Channel??throw new InvalidOperationException("A channel Task needs its channel state");
            var skill=DataApi.GetData<CrownSkillCsvData>(channel.SkillId)
                ??throw new InvalidOperationException("Missing channeling skill: "+channel.SkillId);
            if(string.IsNullOrWhiteSpace(skill.ChannelTask) || string.IsNullOrWhiteSpace(skill.ChannelAnimationGroup))
                throw new InvalidOperationException("Channeling skill has no animation Task: "+skill.Id);
            skillId=skill.Id;definitionId=channel.DefinitionId;targetId=channel.TargetUnitId;readyTurn=channel.ReadyOwnTurn;origin=channel.OriginCell;
            visual=CrownBoardRules.UnitData(owner).VisualId;
            Clip=CrownAnimationRules.Select(skill.ChannelAnimationGroup,visual);
            if(Clip.Kind!=CrownAnimationKind.SkillAction || Clip.Frames.Length<1 || Clip.Events.Length!=0 ||
                !string.IsNullOrEmpty(Clip.PresentationTaskKey) || !string.IsNullOrEmpty(Clip.ActionSettings.ProjectileKey))
                throw new InvalidOperationException("Channel Task requires at least one silent, effect-free authored pose: "+Clip.Id);
            resources=new FrameAnimationResourceScope();context=TaskApi.CreateContext<TaskContextCrownChannelAnimation>();context.Unit=owner;
        }
        public void Tick(CrownUnitState owner,float seconds)
        {
            context.Unit=owner;
            if(task==null)
            {
                var prepared=resources.Get(Clip);
                if(prepared==null)return;
                if(prepared.FrameCount<1 || prepared.Sequence.Events.Length!=0)throw new InvalidOperationException("Prepared channel poses must remain silent and non-empty");
                context.Animation=prepared;
                var skill=DataApi.GetData<CrownSkillCsvData>(skillId);
                task=TaskApi.CreateScopedTask(skill.ChannelTask,context);
                try{if(task.State!=ETaskRunState.Running || context.Frame<0 || context.Frame>=prepared.FrameCount)
                    throw new InvalidOperationException("Channel Task must remain running and submit a valid pose");}
                catch{StopTask();throw;}
                // Preparation does not consume a part of the first pose's hold time.
                return;
            }
            if(task.Tick(Math.Max(0,seconds))!=ETaskRunState.Running)
                throw new InvalidOperationException("Channel Task ended while the channel state was active");
            if(context.Frame<0 || context.Frame>=context.Animation.FrameCount)throw new InvalidOperationException("Channel Task submitted an invalid pose");
        }
        private void StopTask()
        {
            var old=task;task=null;
            old?.Dispose();
        }
        protected override void OnCollect()
        {
            try{StopTask();}
            finally
            {
                context?.CollectToPool();context=null;resources?.Dispose();resources=null;
                Clip=null;skillId=definitionId=visual=null;targetId=readyTurn=0;origin=default;
            }
        }
    }

    public static class CrownChannelAnimations
    {
        public static void Tick(CrownBattleComponent battle,float seconds,bool stateOnly=false)
        {
            if(battle.State.Phase==CrownPhase.Finished){Clear(battle);return;}
            var seen=SimplePool<HashSet<int>>.Alloc();seen.Clear();
            var expired=SimplePool<List<int>>.Alloc();expired.Clear();
            try
            {
                var units=stateOnly || !battle.VisualSnapshot || battle.State.Phase!=CrownPhase.Presenting?battle.State.Units:battle.VisualUnits;
                foreach(var owner in units)
                {
                    if(owner.Channel==null || owner.Hp<=0)continue;
                    seen.Add(owner.Id);
                    if(battle.ChannelAnimations.TryGetValue(owner.Id,out var playback) && !playback.Matches(owner))
                    {battle.ChannelAnimations.Remove(owner.Id);playback.CollectToPool();playback=null;}
                    if(playback==null)
                    {
                        playback=ObjectPool<CrownChannelAnimation>.Alloc();
                        try{playback.Initialize(owner);}catch{playback.CollectToPool();throw;}
                        battle.ChannelAnimations.Add(owner.Id,playback);
                    }
                    bool busy=battle.MovementFor(owner.Id)!=null;
                    if(!stateOnly && battle.State.Phase==CrownPhase.Presenting && battle.PresentationIndex<battle.State.Events.Count)
                    {
                        var e=battle.State.Events[battle.PresentationIndex];
                        busy|=e.Actor==owner.Id || e.Target==owner.Id;
                        foreach(int index in battle.ScatterEventIndices)busy|=battle.State.Events[index].Target==owner.Id;
                    }
                    try{playback.Tick(owner,battle.UiBlockers!=0 || busy?0:seconds);}
                    catch{battle.ChannelAnimations.Remove(owner.Id);playback.CollectToPool();throw;}
                }
                foreach(int id in battle.ChannelAnimations.Keys)if(!seen.Contains(id))expired.Add(id);
                foreach(int id in expired){var old=battle.ChannelAnimations[id];battle.ChannelAnimations.Remove(id);old.CollectToPool();}
            }
            finally{seen.Clear();seen.CollectToPool();expired.Clear();expired.CollectToPool();}
        }
        public static void Clear(CrownBattleComponent battle)
        {foreach(var playback in battle.ChannelAnimations.Values)playback.CollectToPool();battle.ChannelAnimations.Clear();}
    }
}
