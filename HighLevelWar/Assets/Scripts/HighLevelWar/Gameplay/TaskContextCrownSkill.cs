using System;
using System.Collections.Generic;
using UnityEngine;
using BbxCommon;
namespace HighLevelWar
{
    public sealed class TaskContextCrownSkill : TaskContextBase
    {
        internal CrownBattleState State;
        internal CrownUnitState Unit,Target;
        internal CrownCell Cell;
        internal CrownSkillCsvData Skill;
        internal bool Resolved;
        internal readonly List<CrownSkillPoseStep> PoseSteps=new();
        internal CrownPoseRecovery Recovery;
        internal bool FacingLeft,DeclaringPoses;
        internal bool CheckTargetCell;
        internal bool OwnerOnly,WoundedOnly;
        internal CrownSkillChainSpec ChainSpec;
        internal readonly List<CrownSkillChainStep> ChainSteps=new();
        internal readonly HashSet<int> ChainVisited=new();
        internal string Problem;
        internal ECrownSkillTarget TargetType;
        internal int MinimumRange,MaximumRange;
        internal Color GridColor;
        internal readonly List<CrownCell> Cells=new(),HintCells=new(),TargetCells=new();
        internal TaskContextCrownBuff CombatEvents;
        public enum EField { }
        public override Type GetFieldEnumType()=>typeof(EField);
        protected override void RegisterFields() { }
        protected override void OnContextCollect(){State=null;Unit=Target=null;Skill=null;Cell=default;Resolved=OwnerOnly=WoundedOnly=CheckTargetCell=FacingLeft=DeclaringPoses=false;PoseSteps.Clear();Recovery=default;ChainSpec=default;ChainSteps.Clear();ChainVisited.Clear();Problem=null;TargetType=default;MinimumRange=MaximumRange=0;GridColor=default;Cells.Clear();HintCells.Clear();TargetCells.Clear();CombatEvents?.CollectToPool();CombatEvents=null;}
    }
    [TaskComment("按单位Id与足迹生成确定性链预览/规格；不消费随机数、不结算效果")]
    public sealed class TaskOnceCrownSkillChainTargets : TaskOnceBase
    {
        public int MaxTargets=3,BounceRange=2;
        public ECrownSkillChainPolicy Policy;
        public enum EField { MaxTargets,BounceRange,Policy }
        protected override void RegisterFields()
        {
            RegisterField(EField.MaxTargets,MaxTargets,(f,c)=>MaxTargets=ReadInt(f,c));
            RegisterField(EField.BounceRange,BounceRange,(f,c)=>BounceRange=ReadInt(f,c));
            RegisterField(EField.Policy,Policy,(f,c)=>Policy=ReadEnum<ECrownSkillChainPolicy>(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            c.ChainSpec=new CrownSkillChainSpec(MaxTargets,BounceRange,Policy);
            c.TargetCells.Clear();c.ChainSteps.Clear();
            if(!CrownSkillChainRules.Eligible(c.State,c.Unit,c.Target,c.ChainSpec))
            {c.Problem=LocApi.GetLocText("CROWN_SKILL_INVALID_TARGET");return EOnceState.Failed;}
            if((Policy==ECrownSkillChainPolicy.LowestHealthOwned)!=(c.Skill.SkillType==ECrownSkillType.Heal))
                throw new InvalidOperationException("Chain policy does not match the skill payload: "+c.Skill.Id);
            var grid=CrownSkillRules.QueryCells(c.State,c.Unit,c.Skill,c.Cell);
            try
            {
                int distance=CrownBoardRules.Footprint(c.Unit).DistanceTo(CrownBoardRules.Footprint(c.Target));
                if(distance<grid.MinimumRange || distance>grid.MaximumRange)
                {c.Problem=LocApi.GetLocText("CROWN_SKILL_OUT_OF_RANGE");return EOnceState.Failed;}
            }
            finally{grid.CollectToPool();}
            CrownSkillChainRules.Preview(c.State,c.Unit,c.Target,c.ChainSpec,c.ChainSteps);
            foreach(var step in c.ChainSteps)c.TargetCells.Add(step.Footprint.Anchor);
            return c.ChainSteps.Count>0?EOnceState.Succeeded:EOnceState.Failed;
        }
        protected override void OnTaskCollect(){MaxTargets=3;BounceRange=2;Policy=default;}
    }
    [TaskComment("将技能攻击请求交给既有攻击结算；不复制伤害规则")]
    public sealed class TaskOnceCrownSkillAttack : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            if(c.Skill.SkillType==ECrownSkillType.Other || c.TargetCells.Count==0)return EOnceState.Failed;
            var attack=DataApi.GetData<CrownAttackCsvData>(c.Skill.AttackId);
            if(attack==null)return EOnceState.Failed;
            if(c.ChainSpec.Enabled)return ResolveChain(c);
            if(attack.Scatter)
            {
                if(!CrownCombatRules.Resolve(c.State,c.Unit,null,c.Cell,true,c.Skill.AttackId,true,c.TargetCells,
                    c.PoseSteps.Count>0?c.PoseSteps:null,
                    c.PoseSteps.Count>0?c.GetBlackBoardDoubleValue("DamageScale")+CrownHeroRules.ModifierAmount(c.Unit,CrownTaskInputs.Text(c,"DamagePercentModifier"))/100d:1))return EOnceState.Failed;
            }
            else foreach(var cell in c.TargetCells)
            {
                if(c.Unit.Hp<=0)break;
                var target=CrownBoardRules.UnitAt(c.State,cell);
                if(target==null || target.Hp<=0)continue;
                if(c.Skill.SkillType==ECrownSkillType.Heal)
                {
                    if(CrownHealingRules.Resolve(c.State,c.Unit,target,c.Skill.AttackId,true)!=null)return EOnceState.Failed;
                }
                else CrownCombatRules.Resolve(c.State,c.Unit,target,cell,false,c.Skill.AttackId,true,c.TargetCells);
            }
            // Listeners belong to this effect graph and must receive deaths before it is recycled.
            if(c.CombatEvents!=null && c.State.PendingAttackDeaths.Count>0)
            {
                c.CombatEvents.Deaths=c.State.PendingAttackDeaths;c.CombatEvents.Event=CrownCombatEventKind.DeathsSettled;
                try{c.CombatEvents.Events.Dispatch(CrownCombatEventKind.DeathsSettled);}finally{c.CombatEvents.Deaths=null;}
            }
            c.Resolved=true;return EOnceState.Succeeded;
        }
        private static EOnceState ResolveChain(TaskContextCrownSkill c)
        {
            var spec=c.ChainSpec;var target=c.Target;
            if(!CrownSkillChainRules.Eligible(c.State,c.Unit,target,spec))return EOnceState.Failed;
            c.ChainVisited.Clear();c.ChainSteps.Clear();
            var source=CrownBoardRules.Footprint(c.Unit);
            while(target!=null && c.ChainSteps.Count<spec.MaxTargets && c.Unit.Hp>0 && c.State.Winner==-2)
            {
                // Capture before damage or any synchronous callback can invalidate the target.
                var step=new CrownSkillChainStep(target,source);
                int firstEvent=c.State.Events.Count,firstDeath=c.State.PendingAttackDeaths.Count;
                c.ChainVisited.Add(target.Id);
                if(c.Skill.SkillType==ECrownSkillType.Heal)
                {
                    if(CrownHealingRules.Resolve(c.State,c.Unit,target,c.Skill.AttackId,true)!=null)
                        return c.Resolved?EOnceState.Succeeded:EOnceState.Failed;
                }
                else CrownCombatRules.Resolve(c.State,c.Unit,target,target.Cell,false,c.Skill.AttackId,true,c.TargetCells);
                c.ChainSteps.Add(step);c.Resolved=true;
                for(int i=firstEvent;i<c.State.Events.Count;i++)
                {
                    var e=c.State.Events[i];
                    if(e.Actor!=c.Unit.Id || e.Target!=step.TargetId || e.AttackId!=c.Skill.AttackId || !e.HasDamageRoll ||
                        e.Kind!="攻击" && e.Kind!="治疗")continue;
                    e.ChainIndex=c.ChainSteps.Count;e.HasEffectOrigin=e.ChainIndex>1;e.EffectOrigin=step.Origin;
                    c.State.Events[i]=e;
                }
                // Skill-local death listeners see each new death once, before choosing the next hop.
                if(c.CombatEvents!=null && c.State.PendingAttackDeaths.Count>firstDeath)
                {
                    var deaths=SimplePool<List<CrownAttackDeath>>.Alloc();deaths.Clear();
                    try
                    {
                        for(int i=firstDeath;i<c.State.PendingAttackDeaths.Count;i++)deaths.Add(c.State.PendingAttackDeaths[i]);
                        c.CombatEvents.Deaths=deaths;c.CombatEvents.Event=CrownCombatEventKind.DeathsSettled;
                        c.CombatEvents.Events.Dispatch(CrownCombatEventKind.DeathsSettled);
                    }
                    finally{c.CombatEvents.Deaths=null;deaths.Clear();deaths.CollectToPool();}
                }
                source=step.Footprint;
                target=CrownSkillChainRules.Next(c.State,c.Unit,spec,source,c.ChainVisited);
            }
            return c.Resolved?EOnceState.Succeeded:EOnceState.Failed;
        }
    }
    [TaskComment("主动移除配置类型的Buff；实际移除才成功，动画由技能配置请求")]
    public sealed class TaskOnceCrownSkillRemoveBuff : TaskOnceBase
    {
        public CrownBuffKind Kind;
        public enum EField { Kind }
        protected override void RegisterFields()=>RegisterField(EField.Kind,Kind,(f,c)=>Kind=ReadEnum<CrownBuffKind>(f,c));
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            if(c.Unit.Buffs.RemoveAll(x=>x.Kind==Kind)==0)return EOnceState.Failed;
            if(!string.IsNullOrEmpty(c.Skill.AnimationGroup))CrownBattleLog.Add(c.State,new CrownBattleEvent{Kind="技能动画",Actor=c.Unit.Id,Target=c.Unit.Id,Cell=c.Unit.Cell,SubjectId=c.Skill.AnimationGroup});
            c.Resolved=true;return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){Kind=default;}
    }
    [TaskComment("只读技能范围与鼠标区域；不改变战局或消耗随机数")]
    public sealed class TaskOnceCrownSkillCells : TaskOnceBase
    {
        public ECrownSkillTarget TargetType;
        public int MinRange,Range,AreaRadius;
        public bool OwnerOnly,WoundedOnly;
        public string GridColor;
        public enum EField { TargetType,MinRange,Range,AreaRadius,GridColor,OwnerOnly,WoundedOnly }
        protected override void RegisterFields()
        {
            RegisterField(EField.TargetType,TargetType,(f,c)=>TargetType=ReadEnum<ECrownSkillTarget>(f,c));
            RegisterField(EField.MinRange,MinRange,(f,c)=>MinRange=ReadInt(f,c));
            RegisterField(EField.Range,Range,(f,c)=>Range=ReadInt(f,c));
            RegisterField(EField.AreaRadius,AreaRadius,(f,c)=>AreaRadius=ReadInt(f,c));
            RegisterField(EField.GridColor,GridColor,(f,c)=>GridColor=ReadString(f,c));
            RegisterField(EField.OwnerOnly,OwnerOnly,(f,c)=>OwnerOnly=ReadBool(f,c));
            RegisterField(EField.WoundedOnly,WoundedOnly,(f,c)=>WoundedOnly=ReadBool(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            if(MinRange<0 || Range<MinRange || AreaRadius<0 || !Enum.IsDefined(typeof(ECrownSkillTarget),TargetType) ||
                !ColorUtility.TryParseHtmlString(GridColor,out var color))throw new ArgumentException("Invalid skill cell inputs");
            c.Problem=CrownSkillRules.RequirementProblem(c.State,c.Unit,(ECrownSkillRequirement)c.GetBlackBoardLongValue("Requirement"));
            c.TargetType=TargetType;c.MinimumRange=MinRange;c.MaximumRange=Range;c.GridColor=color;
            c.OwnerOnly=OwnerOnly;c.WoundedOnly=WoundedOnly;
            if(!string.IsNullOrEmpty(c.Skill.AttackId))
            {
                var definition=DataApi.GetData<CrownAttackCsvData>(c.Skill.AttackId);
                var attack=new CrownAttackProfile(CrownBoardRules.UnitData(c.Unit),c.Skill.AttackId);
                c.MinimumRange=Math.Max(0,checked(MinRange+attack.MinRange-definition.MinRange));
                c.MaximumRange=Math.Max(c.MinimumRange,checked(Range+attack.MaxRange-definition.MaxRange));
            }
            c.Cells.Clear();c.HintCells.Clear();
            if(TargetType==ECrownSkillTarget.Instant){c.Cells.Add(c.Unit.Cell);return EOnceState.Succeeded;}
            var map=CrownBoardRules.Map(c.State);var footprint=CrownBoardRules.Footprint(c.Unit);
            for(int y=(int)Math.Max(0,(long)footprint.Top-c.MaximumRange);y<=Math.Min(map.Height-1,(long)footprint.Bottom+c.MaximumRange);y++)
                for(int x=(int)Math.Max(0,(long)c.Unit.Cell.X-c.MaximumRange);x<=Math.Min(map.Width-1,(long)footprint.Right+c.MaximumRange);x++)
                {
                    var cell=new CrownCell(x,y);int distance=CrownBoardRules.Footprint(c.Unit).DistanceTo(cell);
                    if(distance<c.MinimumRange || distance>c.MaximumRange || !CrownBoardRules.CellVisible(c.State,c.Unit.Owner,cell))continue;
                    if(!string.IsNullOrEmpty(c.Skill.SummonId) && CrownChannelRules.PlacementProblem(c.State,c.Unit,c.Skill.SummonId,cell)!=null)continue;
                    c.Cells.Add(cell);
                }
            for(int y=(int)Math.Max(0,(long)c.Cell.Y-AreaRadius);y<=Math.Min(map.Height-1,(long)c.Cell.Y+AreaRadius);y++)
                for(int x=(int)Math.Max(0,(long)c.Cell.X-AreaRadius);x<=Math.Min(map.Width-1,(long)c.Cell.X+AreaRadius);x++)c.HintCells.Add(new CrownCell(x,y));
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){TargetType=default;MinRange=Range=AreaRadius=0;GridColor=null;OwnerOnly=WoundedOnly=false;}
    }
    [TaskComment("从施放区域格子无放回抽样；只用于正式技能执行")]
    public sealed class TaskOnceCrownSkillTargets : TaskOnceBase
    {
        public int Count=1;
        public string SequenceTask;
        public bool AppendPose;
        public int OffsetX,OffsetY,Frame;
        public float Seconds,RecoverySeconds;
        public string AnimationGroup,RecoveryGroup,RecoveryTask,RecoveryParameters;
        public enum EField { Count,SequenceTask,AppendPose,OffsetX,OffsetY,Frame,Seconds,AnimationGroup,RecoveryGroup,RecoveryTask,RecoveryParameters,RecoverySeconds }
        protected override void RegisterFields()
        {
            RegisterField(EField.Count,Count,(f,c)=>Count=ReadInt(f,c));
            RegisterField(EField.SequenceTask,SequenceTask,(f,c)=>SequenceTask=ReadString(f,c));
            RegisterField(EField.AppendPose,AppendPose,(f,c)=>AppendPose=ReadBool(f,c));
            RegisterField(EField.OffsetX,OffsetX,(f,c)=>OffsetX=ReadInt(f,c));
            RegisterField(EField.OffsetY,OffsetY,(f,c)=>OffsetY=ReadInt(f,c));
            RegisterField(EField.Frame,Frame,(f,c)=>Frame=ReadInt(f,c));
            RegisterField(EField.Seconds,Seconds,(f,c)=>Seconds=ReadFloat(f,c));
            RegisterField(EField.AnimationGroup,AnimationGroup,(f,c)=>AnimationGroup=ReadString(f,c));
            RegisterField(EField.RecoveryGroup,RecoveryGroup,(f,c)=>RecoveryGroup=ReadString(f,c));
            RegisterField(EField.RecoveryTask,RecoveryTask,(f,c)=>RecoveryTask=ReadString(f,c));
            RegisterField(EField.RecoveryParameters,RecoveryParameters,(f,c)=>RecoveryParameters=ReadString(f,c));
            RegisterField(EField.RecoverySeconds,RecoverySeconds,(f,c)=>RecoverySeconds=ReadFloat(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            if(!string.IsNullOrEmpty(SequenceTask))
            {
                if(AppendPose || c.DeclaringPoses)throw new InvalidOperationException("Recursive pose declaration");
                var recovery=new CrownPoseRecovery{Group=RecoveryGroup,TaskKey=RecoveryTask,Parameters=RecoveryParameters,Seconds=RecoverySeconds};
                recovery.Validate();CrownSkillRules.BuildPoseSequence(c,SequenceTask,recovery);return EOnceState.Succeeded;
            }
            if(AppendPose)
            {
                if(!c.DeclaringPoses)throw new InvalidOperationException("Pose declarations require a sequence builder");
                var pose=new CrownActionPose{AnimationGroup=AnimationGroup,Frame=Frame,Seconds=Seconds,FacingLeft=c.FacingLeft,Recovery=c.Recovery};
                pose.Validate();
                var cell=new CrownCell(checked(c.Unit.Cell.X+(c.FacingLeft?-OffsetX:OffsetX)),checked(c.Unit.Cell.Y-OffsetY));
                c.PoseSteps.Add(new CrownSkillPoseStep{Cell=cell,Pose=pose});return EOnceState.Succeeded;
            }
            if(c.DeclaringPoses)throw new InvalidOperationException("Pose sequence contains a non-declaration");
            if(Count<1)return EOnceState.Failed;
            c.TargetCells.Clear();c.TargetCells.AddRange(c.HintCells);
            int count=Math.Min(Count,c.TargetCells.Count);
            for(int i=0;i<count;i++)
            {
                int pick=i+(int)CrownCombatRules.NextRandom(c.State,(uint)(c.TargetCells.Count-i));
                var swap=c.TargetCells[i];c.TargetCells[i]=c.TargetCells[pick];c.TargetCells[pick]=swap;
            }
            if(count<c.TargetCells.Count)c.TargetCells.RemoveRange(count,c.TargetCells.Count-count);
            return count>0?EOnceState.Succeeded:EOnceState.Failed;
        }
        protected override void OnTaskCollect(){Count=1;SequenceTask=AnimationGroup=RecoveryGroup=RecoveryTask=RecoveryParameters=null;AppendPose=false;OffsetX=OffsetY=Frame=0;Seconds=RecoverySeconds=0;}
    }

}
