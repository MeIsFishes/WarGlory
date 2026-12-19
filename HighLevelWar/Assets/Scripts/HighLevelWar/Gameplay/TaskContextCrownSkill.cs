using System;
using System.Collections.Generic;
using UnityEngine;
using BbxCommon;
namespace HighLevelWar
{
    public enum ECrownUnitSearchCenter { Caster, CastCell, Coordinates }

    [TaskComment("在指定中心的欧氏半径内检索存活单位，可按阵营、可见性、身份和标签过滤")]
    public sealed class TaskOnceCrownFindUnits : TaskOnceBase
    {
        public ECrownUnitSearchCenter Center;
        public int CenterX,CenterY,MinimumCount;
        public double Radius;
        public ECrownScanRelation Relation;
        public ECrownUnitTag Tags;
        public ECrownTagMatch TagMatch;
        public bool ExcludeCaster;
        public string OutputPrefix;
        public enum EField { Center,CenterX,CenterY,MinimumCount,Radius,Relation,Tags,TagMatch,ExcludeCaster,OutputPrefix }
        protected override void RegisterFields()
        {
            RegisterField(EField.Center,Center,(f,c)=>Center=f.ValueSource==ETaskFieldValueSource.Blackboard?(ECrownUnitSearchCenter)ReadInt(f,c):ReadEnum<ECrownUnitSearchCenter>(f,c));
            RegisterField(EField.CenterX,CenterX,(f,c)=>CenterX=ReadInt(f,c));
            RegisterField(EField.CenterY,CenterY,(f,c)=>CenterY=ReadInt(f,c));
            RegisterField(EField.MinimumCount,MinimumCount,(f,c)=>MinimumCount=ReadInt(f,c));
            RegisterField(EField.Radius,Radius,(f,c)=>Radius=ReadDouble(f,c));
            RegisterField(EField.Relation,Relation,(f,c)=>Relation=f.ValueSource==ETaskFieldValueSource.Blackboard?(ECrownScanRelation)ReadInt(f,c):ReadEnum<ECrownScanRelation>(f,c));
            RegisterField(EField.Tags,Tags,(f,c)=>Tags=f.ValueSource==ETaskFieldValueSource.Blackboard?(ECrownUnitTag)ReadInt(f,c):ReadEnum<ECrownUnitTag>(f,c));
            RegisterField(EField.TagMatch,TagMatch,(f,c)=>TagMatch=f.ValueSource==ETaskFieldValueSource.Blackboard?(ECrownTagMatch)ReadInt(f,c):ReadEnum<ECrownTagMatch>(f,c));
            RegisterField(EField.ExcludeCaster,ExcludeCaster,(f,c)=>ExcludeCaster=ReadBool(f,c));
            RegisterField(EField.OutputPrefix,OutputPrefix,(f,c)=>OutputPrefix=ReadString(f,c));
        }
        protected override EOnceState OnExecute()
        {
            if(!double.IsFinite(Radius) || Radius<0 || MinimumCount<0 ||
                !Enum.IsDefined(typeof(ECrownScanRelation),Relation) || !Enum.IsDefined(typeof(ECrownTagMatch),TagMatch))
                throw new ArgumentException("Invalid unit search parameters");
            var c=(TaskContextCrownSkill)TaskContext;
            var center=Center switch
            {
                ECrownUnitSearchCenter.Caster=>c.Unit.Cell,
                ECrownUnitSearchCenter.CastCell=>c.Cell,
                ECrownUnitSearchCenter.Coordinates=>new CrownCell(CenterX,CenterY),
                _=>throw new ArgumentException("Invalid unit search center")
            };
            int count=0,firstId=-1,owner=c.Unit.Owner;
            foreach(var unit in c.State.Units)
            {
                if(unit.Hp<=0 || ExcludeCaster && unit==c.Unit ||
                    Relation==ECrownScanRelation.Enemy && !CrownTeamRules.IsEnemy(c.State,owner,unit.Owner) ||
                    Relation==ECrownScanRelation.Friendly && !CrownTeamRules.SameTeam(c.State,owner,unit.Owner) ||
                    Tags!=ECrownUnitTag.None && !CrownScanRules.Tags(unit,Tags,TagMatch) ||
                    !WithinRadius(center,CrownBoardRules.Footprint(unit),Radius))continue;
                if(count++==0)firstId=unit.Id;
            }
            if(!string.IsNullOrEmpty(OutputPrefix))
            {
                c.SetBlackBoardLongValue(OutputPrefix+".Count",count);
                c.SetBlackBoardLongValue(OutputPrefix+".FirstId",firstId);
            }
            if(count>=MinimumCount)return EOnceState.Succeeded;
            c.Problem=LocApi.GetLocText("CROWN_SKILL_INVALID_TARGET");
            return EOnceState.Failed;
        }
        internal static bool WithinRadius(CrownCell center,CrownUnitFootprint footprint,double radius)
        {
            double dx=Math.Max(0,Math.Max((long)footprint.Anchor.X-center.X,(long)center.X-footprint.Right));
            double dy=Math.Max(0,Math.Max((long)footprint.Top-center.Y,(long)center.Y-footprint.Bottom));
            return dx*dx+dy*dy<=radius*radius;
        }
        protected override void OnTaskCollect()
        {
            Center=default;CenterX=CenterY=MinimumCount=0;Radius=0;
            Relation=default;Tags=default;TagMatch=default;
            ExcludeCaster=false;OutputPrefix=null;
        }
    }

    public sealed class TaskContextCrownSkill : TaskContextBase
    {
        internal CrownBattleState State;
        internal CrownUnitState Unit,Target;
        internal CrownCell Cell;
        internal CrownCell? RelocationCell;
        internal CrownUnitFootprint? AimArea;
        internal CrownSkillCsvData Skill;
        internal bool Resolved;
        internal CrownHitPresentationOptions HealingPresentation;
        internal readonly List<CrownSkillPoseStep> PoseSteps=new();
        internal CrownPoseRecovery Recovery;
        internal bool FacingLeft,DeclaringPoses;
        internal bool CheckTargetCell;
        internal bool OwnerOnly,WoundedOnly;
        internal string TargetUnitId,ExcludedTargetSourceId;
        internal ECrownUnitTag BlockedTargetTags;
        internal bool MatchesTargetUnit(CrownUnitState target)
            => target!=null && target.Hp>0 && (BlockedTargetTags==0 || (CrownBoardRules.UnitData(target).Tags&BlockedTargetTags)==0) && (string.IsNullOrEmpty(TargetUnitId) || target.UnitId==TargetUnitId) &&
                (string.IsNullOrEmpty(ExcludedTargetSourceId) || !target.AttributeSources.Exists(source=>source.Id==ExcludedTargetSourceId));
        internal CrownSkillChainSpec ChainSpec;
        internal readonly List<CrownSkillChainStep> ChainSteps=new();
        internal readonly HashSet<int> ChainVisited=new();
        internal string Problem,ProblemKey;
        internal ECrownSkillTarget TargetType;
        internal int MinimumRange,MaximumRange;
        internal Color GridColor;
        internal readonly List<CrownCell> Cells=new(),HintCells=new(),TargetCells=new();
        // Borrowed only while exploring candidate cells of one caster, skill and board state.
        internal TaskContextCrownSkill GridSource;
        internal (int min,int max,string unitId,string excluded)? GridKey;
        internal readonly List<CrownCell> GridCells=new();
        internal TaskContextCrownBuff CombatEvents;
        internal int EffectEventStart;
        internal int SpellCastCount;
        internal CrownUnitState SpellTarget;
        internal readonly Dictionary<int,int> FriendlySpellTargetCounts=new();
        internal bool ScanPreview,FilterAiCells;
        internal readonly List<CrownCell> AiCells=new();
        public enum EField { }
        public override Type GetFieldEnumType()=>typeof(EField);
        protected override void RegisterFields() { }
        protected override void OnContextCollect(){HealingPresentation=default;BlockedTargetTags=0;GridSource=null;GridKey=null;GridCells.Clear();ScanPreview=FilterAiCells=false;AiCells.Clear();State=null;Unit=Target=SpellTarget=null;FriendlySpellTargetCounts.Clear();Skill=null;Cell=default;RelocationCell=null;AimArea=null;Resolved=OwnerOnly=WoundedOnly=CheckTargetCell=FacingLeft=DeclaringPoses=false;PoseSteps.Clear();Recovery=default;ChainSpec=default;ChainSteps.Clear();ChainVisited.Clear();ProblemKey=Problem=TargetUnitId=ExcludedTargetSourceId=null;TargetType=default;MinimumRange=MaximumRange=EffectEventStart=SpellCastCount=0;GridColor=default;Cells.Clear();HintCells.Clear();TargetCells.Clear();CombatEvents?.CollectToPool();CombatEvents=null;}
    }
    [TaskComment("仅为本次技能真实命中的存活敌人附加冻结；状态生命周期由Buff规则管理")]
    public sealed class TaskOnceCrownSkillFreezeHits : TaskOnceBase
    {
        private readonly HashSet<int> m_Targets=new();
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;m_Targets.Clear();
            int count=c.State.Events.Count;
            for(int i=c.EffectEventStart;i<count;i++)
            {
                var hit=c.State.Events[i];
                if(hit.Actor!=c.Unit.Id || hit.AttackId!=c.Skill.AttackId || hit.Kind!=CrownEventKind.Attack && hit.Kind!=CrownEventKind.Scatter || !hit.HasDamageRoll || !m_Targets.Add(hit.Target))continue;
                var target=c.State.Units.Find(x=>x.Id==hit.Target);
                if(target!=null && target.Hp>0 && CrownTeamRules.IsEnemy(c.State,c.Unit.Owner,target.Owner))CrownBuffRules.ApplyFrozen(c.State,target,c.Unit,checked((int)c.GetBlackBoardLongValue("FreezeOwnTurns")));
            }
            return c.Resolved?EOnceState.Succeeded:EOnceState.Failed;
        }
        protected override void OnTaskCollect()=>m_Targets.Clear();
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
            int maximum=checked(MaxTargets+CrownHeroRules.ModifierAmount(c.Unit,CrownTaskInputs.Text(c,"MaxTargetsModifier")));
            int decay=checked((int)c.GetBlackBoardLongValue("BounceDecayPercent")+
                CrownHeroRules.ModifierAmount(c.Unit,CrownTaskInputs.Text(c,"BounceDecayModifier")));
            c.ChainSpec=new CrownSkillChainSpec(maximum,BounceRange,Policy,decay);
            c.TargetCells.Clear();c.ChainSteps.Clear();
            if(!CrownSkillChainRules.Eligible(c.State,c.Unit,c.Target,c.ChainSpec,first:true))
            {c.Problem=LocApi.GetLocText("CROWN_SKILL_INVALID_TARGET");return EOnceState.Failed;}
            if(c.ChainSpec.Healing!=(c.Skill.SkillType==ECrownSkillType.Heal))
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
    [TaskComment("请求施法者的配置姿态或独立叠层；仅记录表现事件，不标记技能生效或等待播放")]
    public sealed class TaskOnceCrownSkillAnimation : TaskOnceBase
    {
        public string AnimationGroup;
        public bool UnitOverlay;
        public enum EField { AnimationGroup,UnitOverlay }
        protected override void RegisterFields()
        {
            RegisterField(EField.AnimationGroup,AnimationGroup,(f,c)=>AnimationGroup=ReadString(f,c));
            RegisterField(EField.UnitOverlay,UnitOverlay,(f,c)=>UnitOverlay=ReadBool(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            if(string.IsNullOrWhiteSpace(AnimationGroup))throw new InvalidOperationException("Skill animation group is required");
            c.Problem=CrownSkillRules.Error(c.State,c.Unit,c.Skill,c.Target,c.Cell);
            if(c.Problem!=null)return EOnceState.Failed;
            CrownBattleLog.Add(c.State,new CrownBattleEvent
            {
                Kind=UnitOverlay?CrownPresentation.UnitOverlayEventKind:CrownEventKind.SkillAnimation,
                Actor=c.Unit.Id,Target=c.Unit.Id,Cell=c.Unit.Cell,SubjectId=AnimationGroup
            });
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){AnimationGroup=null;UnitOverlay=false;}
    }

    [TaskComment("将技能攻击请求交给既有攻击结算；不复制伤害规则")]
    public sealed class TaskOnceCrownSkillAttack : TaskOnceBase
    {
        private CrownHitType hitType=CrownHitType.Inherit;
        public enum EField { HitType }
        protected override void RegisterFields()=>RegisterField(EField.HitType,hitType,(f,c)=>hitType=ReadEnum<CrownHitType>(f,c));
        protected override void OnTaskCollect()=>hitType=CrownHitType.Inherit;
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
                    c.PoseSteps.Count>0?c.GetBlackBoardDoubleValue("DamageScale")+CrownHeroRules.ModifierAmount(c.Unit,CrownTaskInputs.Text(c,"DamagePercentModifier"))/100d:1,hitType))return EOnceState.Failed;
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
                else CrownCombatRules.Resolve(c.State,c.Unit,target,cell,false,c.Skill.AttackId,true,c.TargetCells,hitType:hitType);
            }
            // Listeners belong to this effect graph and must receive deaths before it is recycled.
            if(c.CombatEvents!=null && c.State.PendingAttackDeaths.Count>0)
            {
                c.CombatEvents.Deaths=c.State.PendingAttackDeaths;c.CombatEvents.Event=CrownCombatEventKind.DeathsSettled;
                try{c.CombatEvents.Events.Dispatch(CrownCombatEventKind.DeathsSettled);}finally{c.CombatEvents.Deaths=null;}
            }
            c.Resolved=true;return EOnceState.Succeeded;
        }
        private EOnceState ResolveChain(TaskContextCrownSkill c)
        {
            var spec=c.ChainSpec;var target=c.Target;
            if(!CrownSkillChainRules.Eligible(c.State,c.Unit,target,spec,first:true))return EOnceState.Failed;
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
                    if(CrownHealingRules.Resolve(c.State,c.Unit,target,c.Skill.AttackId,true,
                        spec.Policy==ECrownSkillChainPolicy.LowestCurrentHealthOwned,out _,
                        spec.HealingScale(c.ChainSteps.Count))!=null)
                        return c.Resolved?EOnceState.Succeeded:EOnceState.Failed;
                }
                else CrownCombatRules.Resolve(c.State,c.Unit,target,target.Cell,false,c.Skill.AttackId,true,c.TargetCells,hitType:hitType);
                c.ChainSteps.Add(step);c.Resolved=true;
                for(int i=firstEvent;i<c.State.Events.Count;i++)
                {
                    var e=c.State.Events[i];
                    if(e.Actor!=c.Unit.Id || e.Target!=step.TargetId || e.AttackId!=c.Skill.AttackId || !e.HasDamageRoll ||
                        e.Kind!=CrownEventKind.Attack && e.Kind!=CrownEventKind.Heal)continue;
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
            if(CrownBuffRules.Remove(c.Unit,Kind)==0)return EOnceState.Failed;
            if(!string.IsNullOrEmpty(c.Skill.AnimationGroup))CrownBattleLog.Add(c.State,new CrownBattleEvent{Kind=CrownEventKind.SkillAnimation,Actor=c.Unit.Id,Target=c.Unit.Id,Cell=c.Unit.Cell,SubjectId=c.Skill.AnimationGroup});
            c.Resolved=true;return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){Kind=default;}
    }
    [TaskComment("主动技能为自身或本次命中的敌军施加标准限时属性来源")]
    public sealed class TaskOnceCrownSkillTimedAttributes : TaskOnceBase
    {
        public int DurationOwnTurns=2;
        public string InputPrefix="";
        public enum EField { DurationOwnTurns,InputPrefix }
        protected override void RegisterFields()
        {
            RegisterField(EField.DurationOwnTurns,DurationOwnTurns,(f,c)=>DurationOwnTurns=ReadInt(f,c));
            RegisterField(EField.InputPrefix,InputPrefix,(f,c)=>InputPrefix=ReadString(f,c)??"");
        }
        protected override EOnceState OnExecute()
        {
            if(DurationOwnTurns<1)throw new ArgumentException("Timed attributes require positive own-turn duration.");
            var c=(TaskContextCrownSkill)TaskContext;
            bool hitTarget=c.GetBlackBoardLongValue(InputPrefix+"ApplyToHitTarget")!=0;
            bool selectedFriendly=c.GetBlackBoardLongValue(InputPrefix+"ApplyToSelectedFriendly")!=0;
            if(hitTarget && !c.Resolved)return EOnceState.Failed;
            if(hitTarget && c.GetBlackBoardLongValue(InputPrefix+"AllHitTargets")!=0)
            {
                foreach(var victim in c.State.Units)
                    if(victim.Hp>0 && WasHit(c,victim))Apply(c,victim,true,false);
                return EOnceState.Succeeded;
            }
            var target=hitTarget || selectedFriendly?c.Target:c.Unit;
            if(selectedFriendly && (target==null || target==c.Unit || !CrownTeamRules.SameTeam(c.State,c.Unit.Owner,target.Owner)))return EOnceState.Failed;
            if(hitTarget && (target==null || target.Hp<=0 || !WasHit(c,target)))return EOnceState.Succeeded;
            return Apply(c,target,hitTarget,selectedFriendly);
        }
        private EOnceState Apply(TaskContextCrownSkill c,CrownUnitState target,bool hitTarget,bool selectedFriendly)
        {
            string sourceId=CrownBuffRules.SkillStatusPrefix+c.Skill.Id+(InputPrefix.Length>0?":"+InputPrefix:"");
            int existing=target.Buffs.FindIndex(b=>b.Kind==CrownBuffKind.TimedAttributes && b.SourceId==sourceId);
            if(target.Hp<=0 || !hitTarget && !selectedFriendly && existing>=0)return EOnceState.Failed;
            bool sourceTurnStart=c.GetBlackBoardLongValue(InputPrefix+"ExpireAtCasterTurnStart")!=0;
            int expires=sourceTurnStart?checked(CrownBuffRules.OwnTurn(c.State,c.Unit.Owner)+DurationOwnTurns):
                checked(CrownBuffRules.OwnTurn(c.State,target.Owner)+DurationOwnTurns-(target.Owner==c.State.CurrentPlayer?1:0));
            var source=CrownTaskInputs.Source(c,c.Skill.Id,c.Skill.DisplayName,InputPrefix);
            if(hitTarget)
            {
                int reduction=checked((int)c.GetBlackBoardLongValue(InputPrefix+"BaseMovePenalty"))+CrownHeroRules.ModifierAmount(c.Unit,CrownTaskInputs.Text(c,InputPrefix+"MovePenaltyModifier"));
                if(existing>=0)CrownAttributeRules.RemoveTemporary(target,sourceId);
                reduction=Math.Clamp(reduction,0,Math.Max(0,CrownBoardRules.UnitData(target).Move-1));
                if(reduction>0)source.Changes.Add(new CrownAttributeChange{Attribute=ECrownAttribute.Move,Flat=-reduction,Multiplier=1});
            }
            source.Id=sourceId;source.Duration=sourceTurnStart?LocApi.GetLocText("CROWN_SKILL_UNTIL_CASTER_TURN"):LocApi.GetLocText("CROWN_SKILL_UNTIL_OWN_END",expires);
            CrownBuffRules.SetTimedAttributes(target,source,c.Unit.Owner,expires,sourceTurnStart,
                sourceActorId:c.Unit.Id,iconKey:CrownTaskInputs.Text(c,InputPrefix+"StatusIcon") is { Length:>0 } icon?icon:c.Skill.IconKey,
                description:selectedFriendly?CrownSkillRules.DescriptionFor(c.Skill,CrownBoardRules.UnitData(c.Unit)):null,negative:hitTarget);
            if(!hitTarget && c.GetBlackBoardLongValue(InputPrefix+"SuppressAnimation")==0)
            {
                CrownSkillUtility.RequestAnimation(c);
                if(selectedFriendly)
                    CrownSkillUtility.TargetOverlay(c,target,InputPrefix+"TargetOverlay");
            }
            c.Resolved=true;return EOnceState.Succeeded;
        }
        private static bool WasHit(TaskContextCrownSkill c,CrownUnitState target)
        {
            if(!CrownTeamRules.IsEnemy(c.State,c.Unit.Owner,target.Owner))return false;
            for(int i=c.EffectEventStart;i<c.State.Events.Count;i++)
            {
                var hit=c.State.Events[i];
                if(hit.Actor==c.Unit.Id && hit.Target==target.Id && hit.AttackId==c.Skill.AttackId &&
                    hit.HasDamageRoll && (hit.Kind==CrownEventKind.Attack || hit.Kind==CrownEventKind.Scatter))return true;
            }
            return false;
        }
        protected override void OnTaskCollect(){DurationOwnTurns=2;InputPrefix="";}
    }
    [TaskComment("向施法者周围友军授予临时护盾，根据目标所在地结算疆域治疗")]
    public sealed class TaskOnceCrownSkillAreaBarrier : TaskOnceBase
    {
        internal const float WardRelease=.18f,WardSettle=.18f+.82f*.18f,WardExpand=.82f*.82f;
        internal static UnityEngine.Vector2 WardAxes(CrownMapDefinition map,CrownCell origin,int radius,float phase)
        {
            float x=(Math.Min(radius,Math.Max(origin.X,map.Width-1-origin.X))+.5f)/.858f;
            float depth=(Math.Min(radius,Math.Max(origin.Y,map.Height-1-origin.Y))+.5f)/(.018f+.84f*.88f);
            float start=Math.Min(depth,x*.384082f), spread=Math.Min(1,phase/.88f);
            float y=start+(depth-start)*spread*(2-spread);
            return new UnityEngine.Vector2(Math.Max(x,1.15f*y),y);
        }
        internal static float WardContact(CrownMapDefinition map,CrownCell origin,CrownCell cell,int radius)
        {
            float lo=0,hi=origin.X==cell.X && origin.Y==cell.Y?0:1;
            for(int i=0;i<16 && hi>0;i++)
            {
                float mid=(lo+hi)*.5f;
                var axes=WardAxes(map,origin,radius,mid);
                float dx=(cell.X-origin.X)/axes.x,dy=(cell.Y-origin.Y)/axes.y,front=.018f+.84f*mid;
                if(dx*dx+dy*dy<=front*front)hi=mid;else lo=mid;
            }
            return WardSettle+hi*WardExpand;
        }
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            int radius=checked((int)c.GetBlackBoardLongValue("AreaRadius"));
            bool square=c.GetBlackBoardLongValue("Shape")== (int)ECrownSkillAreaShape.HoverDistance;
            var origin=CrownBoardRules.Footprint(c.Unit);
            int bonus=CrownHeroRules.ModifierRange(c.Unit,CrownTaskInputs.Text(c,"BarrierModifier"));
            int heal=CrownHeroRules.ModifierAmount(c.Unit,CrownTaskInputs.Text(c,"TerritoryHealModifier"));
            int amount=checked((int)c.GetBlackBoardLongValue("Amount")+bonus);
            bool dispel=CrownTechnologyRules.HasCapability(c.State,c.Unit,"BarrierDispelFatigue");
            string configuredType=CrownTaskInputs.Text(c,"BarrierType");
            var barrierType=configuredType.Length==0?(bonus>0?CrownDamageType.Other:CrownDamageType.Magical):
                Enum.Parse<CrownDamageType>(configuredType);
            var map=CrownBoardRules.Map(c.State);
            using var lease=UnityEngine.Pool.ListPool<(float contact,CrownUnitState ally)>.Get(out var recipients);
            foreach(var ally in c.State.Units)
            {
                if(ally.Hp<=0 || !CrownTeamRules.SameTeam(c.State,c.Unit.Owner,ally.Owner) ||
                    ally!=c.Unit && !CrownSkillAreaRules.IsNeighbor(origin,CrownBoardRules.Footprint(ally),square,radius))continue;
                var footprint=CrownBoardRules.Footprint(ally);
                float contact=1;
                for(int i=0;i<footprint.Width*footprint.Height;i++)
                    contact=System.Math.Min(contact,WardContact(map,c.Unit.Cell,footprint.CellAt(i),radius));
                recipients.Add((contact,ally));
            }
            recipients.Sort((a,b)=>a.contact!=b.contact?a.contact.CompareTo(b.contact):a.ally.Id.CompareTo(b.ally.Id));
            int index=0;
            foreach(var (contact,ally) in recipients)
            {
                CrownBattleLog.Add(c.State,new CrownBattleEvent{Kind=CrownEventKind.SkillAnimation,Actor=c.Unit.Id,Target=ally.Id,Cell=ally.Cell,
                    SubjectId=c.Skill.AnimationGroup,SpellEffect=ECrownSpellEffect.FrostWard,SpellBeat=++index,FrostWidth=radius,WardContact=contact});
                CrownTemporaryShieldRules.Add(c.State,ally,amount,c.Skill.Id,barrierType);
                if(dispel && CrownBuffRules.IsFatigued(ally))
                {
                    CrownBuffRules.DispelFatigue(ally);
                    CrownSkillUtility.TargetOverlay(c,ally,"DispelOverlay");
                }
                if(heal>0 && c.State.Territory?.OwnerAt(ally.Cell)==c.Unit.Owner)
                    CrownHealingRules.ApplyArea(c.State,c.Unit.Id,ally,heal);
            }
            c.Resolved=true;
            return EOnceState.Succeeded;
        }
    }
    public enum ECrownSkillAreaShape { HoverDistance, SideRectangle, ManhattanDistance }
    [TaskComment("只读技能范围与鼠标区域；不改变战局或消耗随机数")]
    public sealed class TaskOnceCrownSkillCells : TaskOnceBase
    {
        public ECrownSkillTarget TargetType;
        public int MinRange,Range,AreaRadius;
        public bool OwnerOnly,WoundedOnly;
        public ECrownSkillAreaShape Shape;
        public int AreaWidth=1,AreaDepth=1;
        public string GridColor;
        public enum EField { TargetType,MinRange,Range,AreaRadius,GridColor,OwnerOnly,WoundedOnly,Shape,AreaWidth,AreaDepth }
        protected override void RegisterFields()
        {
            RegisterField(EField.TargetType,TargetType,(f,c)=>TargetType=ReadEnum<ECrownSkillTarget>(f,c));
            RegisterField(EField.MinRange,MinRange,(f,c)=>MinRange=ReadInt(f,c));
            RegisterField(EField.Range,Range,(f,c)=>Range=ReadInt(f,c));
            RegisterField(EField.AreaRadius,AreaRadius,(f,c)=>AreaRadius=ReadInt(f,c));
            RegisterField(EField.GridColor,GridColor,(f,c)=>GridColor=ReadString(f,c));
            RegisterField(EField.OwnerOnly,OwnerOnly,(f,c)=>OwnerOnly=ReadBool(f,c));
            RegisterField(EField.WoundedOnly,WoundedOnly,(f,c)=>WoundedOnly=ReadBool(f,c));
            RegisterField(EField.Shape,Shape,(f,c)=>Shape=ReadEnum<ECrownSkillAreaShape>(f,c));
            RegisterField(EField.AreaWidth,AreaWidth,(f,c)=>AreaWidth=ReadInt(f,c));
            RegisterField(EField.AreaDepth,AreaDepth,(f,c)=>AreaDepth=ReadInt(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            if(MinRange<0 || Range<MinRange || AreaRadius<0 || !Enum.IsDefined(typeof(ECrownSkillTarget),TargetType) ||
                !ColorUtility.TryParseHtmlString(GridColor,out var color))throw new ArgumentException("Invalid skill cell inputs");
            c.TargetType=TargetType;c.GridColor=color;
            c.OwnerOnly=OwnerOnly;c.WoundedOnly=WoundedOnly;
            c.TargetUnitId=CrownTaskInputs.Text(c,"TargetUnitId");
            c.ExcludedTargetSourceId=CrownTaskInputs.Text(c,"ExcludedTargetSourceId");
            if(c.GetBlackBoardLongValue("RestrictHero")!=0 && CrownHeroRules.ModifierAmount(c.Unit,CrownTaskInputs.Text(c,"HeroPermissionModifier"))==0)c.BlockedTargetTags|=ECrownUnitTag.Hero;
            if(c.GetBlackBoardLongValue("RestrictGiant")!=0 && CrownHeroRules.ModifierAmount(c.Unit,CrownTaskInputs.Text(c,"GiantPermissionModifier"))==0)c.BlockedTargetTags|=ECrownUnitTag.Giant;
            bool filterUnits=c.TargetUnitId.Length>0 || c.ExcludedTargetSourceId.Length>0;
            (c.MinimumRange,c.MaximumRange)=CrownSkillRules.AdjustedRange(c.Unit,c.Skill,MinRange,Range,
                CrownTaskInputs.Text(c,"SpellRangeModifier"));
            c.Cells.Clear();c.HintCells.Clear();
            string rangeBonus=CrownTaskInputs.Text(c,"TechnologyRange");
            if(rangeBonus.Length>0)c.MaximumRange+=CrownTechnologyRules.Capability(c.State,c.Unit.Owner,CrownBoardRules.UnitData(c.Unit),rangeBonus)?.EffectRange??0;
            if(TargetType==ECrownSkillTarget.Instant || c.Skill.CastMode!=ECrownSkillCastMode.Default)
            {
                c.Cells.Add(c.Unit.Cell);
                AddAreaHints(c,CrownBoardRules.Map(c.State),c.Unit.Cell);
                return EOnceState.Succeeded;
            }
            if(Shape==ECrownSkillAreaShape.SideRectangle)
            {
                if(AreaWidth<1 || AreaDepth<1)throw new ArgumentException("Side rectangles require positive dimensions");
                CrownSkillAreaRules.QuerySides(c,AreaWidth,AreaDepth);return EOnceState.Succeeded;
            }
            if(Shape!=ECrownSkillAreaShape.HoverDistance && Shape!=ECrownSkillAreaShape.ManhattanDistance)throw new ArgumentException("Unknown skill area shape");
            var map=CrownBoardRules.Map(c.State);
            var summon=string.IsNullOrEmpty(c.Skill.SummonId)?null:DataApi.GetData<CrownSummonCsvData>(c.Skill.SummonId);
            var placed=summon==null?null:DataApi.GetData<CrownUnitCsvData>(summon.UnitId);
            var source=c.GridSource;
            var key=(c.MinimumRange,c.MaximumRange,c.TargetUnitId,c.ExcludedTargetSourceId);
            if(source!=null && source!=c && source.GridKey==key)c.Cells.AddRange(source.GridCells);
            else
            {
                CollectRange(c,map,placed,filterUnits);
                if(source==c)
                {
                    c.GridKey=key;
                    c.GridCells.Clear();
                    c.GridCells.AddRange(c.Cells);
                }
            }
            if(placed!=null)
            {
                var area=CrownSkillAreaRules.FromRecordedCell(c.Cell,placed.FootprintWidth,placed.FootprintHeight);
                for(int i=0;i<area.Width*area.Height;i++)if(map.InBounds(area.CellAt(i)))c.HintCells.Add(area.CellAt(i));
                return EOnceState.Succeeded;
            }
            if (c.GetBlackBoardLongValue("RequireWoundedAllyInArea") != 0)
            {
                for (int i = c.Cells.Count - 1; i >= 0; --i)
                {
                    bool found = false;
                    foreach (var unit in c.State.Units)
                        if (CrownSharedRecovery.Wounded(c.State, c.Unit, unit, c.Cells[i], AreaRadius))
                        { found = true; break; }
                    if (!found) c.Cells.RemoveAt(i);
                }
            }
            if (c.GetBlackBoardLongValue("RequireSpentOrder") != 0)
                for (int i = c.Cells.Count - 1; i >= 0; --i)
                    if (!CrownSharedRecovery.CanRefresh(c.State, c.Unit, CrownBoardRules.UnitAt(c.State, c.Cells[i])))
                        c.Cells.RemoveAt(i);
            if(c.GetBlackBoardLongValue("NearestLanding")!=0)
            {
                for(int i=c.Cells.Count-1;i>=0;i--)
                    if(!TaskOnceCrownAdjacentLanding.Find(c,CrownBoardRules.UnitAt(c.State,c.Cells[i])).HasValue)c.Cells.RemoveAt(i);
                if(c.Cells.Contains(c.Cell) && TaskOnceCrownAdjacentLanding.Find(c,CrownBoardRules.UnitAt(c.State,c.Cell)) is CrownCell landing)
                    c.HintCells.Add(landing);
                return EOnceState.Succeeded;
            }
            AddAreaHints(c,map,c.Cell);
            return EOnceState.Succeeded;
        }
        private static void CollectRange(TaskContextCrownSkill c,CrownMapDefinition map,CrownUnitCsvData placed,bool filterUnits)
        {
            var footprint=CrownBoardRules.Footprint(c.Unit);
            int extraWidth=(placed?.FootprintWidth??1)-1,extraHeight=(placed?.FootprintHeight??1)-1;
            int scanRange=placed!=null && (extraWidth>0 || extraHeight>0)?Math.Max(1,c.MaximumRange):c.MaximumRange;
            for(int y=(int)Math.Max(0,(long)footprint.Top-scanRange);y<=Math.Min(map.Height-1,(long)footprint.Bottom+scanRange+extraHeight);y++)
                for(int x=(int)Math.Max(0,(long)c.Unit.Cell.X-scanRange-extraWidth);x<=Math.Min(map.Width-1,(long)footprint.Right+scanRange);x++)
                {
                    var cell=new CrownCell(x,y);
                    if(placed!=null)
                    {
                        var area=new CrownUnitFootprint(cell,placed);
                        if(!CrownSkillAreaRules.InCastRange(footprint,area,c.MinimumRange,c.MaximumRange))continue;
                        cell=CrownSkillAreaRules.RecordedCell(area);
                    }
                    else
                    {
                        int distance=footprint.DistanceTo(cell);
                        if(distance<c.MinimumRange || distance>c.MaximumRange)continue;
                    }
                    if(!string.IsNullOrEmpty(c.Skill.SummonId) && CrownSummonRules.PlacementProblem(c.State,c.Unit,c.Skill.SummonId,cell)!=null)continue;
                    if(c.BlockedTargetTags!=0 && CrownBoardRules.UnitAt(c.State,cell) is CrownUnitState occupant &&
                        !c.MatchesTargetUnit(occupant))continue;
                    if(filterUnits)
                    {
                        var target=CrownBoardRules.UnitAt(c.State,cell);
                        if(!c.MatchesTargetUnit(target) || !CrownTeamRules.SameTeam(c.State,c.Unit.Owner,target.Owner))continue;
                    }
                    c.Cells.Add(cell);
                }
        }
        private void AddAreaHints(TaskContextCrownSkill c,CrownMapDefinition map,CrownCell center)
        {
            // Keep the rear row out of Cells and TargetCells. Only the splash listener deals secondary damage.
            string spreadId=CrownTaskInputs.Text(c,"SpreadPassive");
            if(spreadId.Length>0)
            {
                var spread=DataApi.GetData<CrownSkillCsvData>(spreadId);
                if(spread==null || !spread.IsPassive || spread.PassiveBlackboard.GetLong("FanBehindPrimary")==0 ||
                    spread.PassiveBlackboard.GetString("AttackId")!=c.Skill.AttackId)
                    throw new InvalidOperationException("Invalid spread passive: "+spreadId);
                var actor=CrownBoardRules.Footprint(c.Unit);
                if(c.CheckTargetCell)
                {
                    // The skill diagram aims at an empty cell on its virtual board.
                    var target=CrownBoardRules.UnitAt(c.State,center);
                    var primary=target==null?new CrownUnitFootprint(center):CrownBoardRules.Footprint(target);
                    if(CrownSkillAreaRules.InCastRange(actor,primary,c.MinimumRange,c.MaximumRange))
                        AddFan(c,map,actor,primary);
                    return;
                }
                foreach(var cell in c.Cells)
                {
                    var target=CrownBoardRules.UnitAt(c.State,cell);
                    if(target!=null && CrownTeamRules.IsEnemy(c.State,c.Unit.Owner,target.Owner))
                        AddFan(c,map,actor,CrownBoardRules.Footprint(target));
                }
                return;
            }
            string cornerModifier=CrownTaskInputs.Text(c,"CornerAreaModifier");
            if(cornerModifier.Length>0)
            {
                CrownSkillAreaRules.QueryNeighbors(c,map,center,CrownHeroRules.ModifierRange(c.Unit,cornerModifier)>0,AreaRadius);
                return;
            }
            bool square=CrownHeroRules.ModifierRange(c.Unit,CrownTaskInputs.Text(c,"SquareAreaModifier"))>0;
            for(int y=(int)Math.Max(0,(long)center.Y-AreaRadius);y<=Math.Min(map.Height-1,(long)center.Y+AreaRadius);y++)
                for(int x=(int)Math.Max(0,(long)center.X-AreaRadius);x<=Math.Min(map.Width-1,(long)center.X+AreaRadius);x++)
                {
                    if(!square && Shape==ECrownSkillAreaShape.ManhattanDistance && Math.Abs((long)x-center.X)+Math.Abs((long)y-center.Y)>AreaRadius)continue;
                    c.HintCells.Add(new CrownCell(x,y));
                }
        }
        private static void AddFan(TaskContextCrownSkill c,CrownMapDefinition map,CrownUnitFootprint actor,CrownUnitFootprint primary)
        {
            var contact=CrownSkillAreaRules.NearestCell(actor,primary);
            var fan=CrownSkillAreaRules.BehindPrimary(actor.Anchor,primary,contact,true);
            if(c.CheckTargetCell)
            {
                c.AimArea=fan;
                c.HintCells.Add(contact);
            }
            for(int i=0;i<fan.Width*fan.Height;i++)
            {
                var cell=fan.CellAt(i);
                if(map.InBounds(cell) && !c.HintCells.Contains(cell))c.HintCells.Add(cell);
            }
        }
        protected override void OnTaskCollect(){TargetType=default;Shape=default;AreaWidth=AreaDepth=1;MinRange=Range=AreaRadius=0;GridColor=null;OwnerOnly=WoundedOnly=false;}
    }
    [TaskComment("为受勋单位登记持久属性来源；同一单位只可获得一次授勋")]
    public sealed class TaskOnceCrownSkillKnighthood : TaskOnceBase
    {
        internal const string SourceId="status:knighthood";
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            var target=c.Target;
            if(target==null || target.Hp<=0 || target.UnitId!=CrownTaskInputs.Text(c,"TargetUnitId") ||
                !CrownTeamRules.SameTeam(c.State,c.Unit.Owner,target.Owner) ||
                target.AttributeSources.Exists(source=>source.Id==SourceId))return EOnceState.Failed;

            CrownScanRules.RequireEffect(c);
            var source=CrownTaskInputs.Source(c,c.Skill.Id,c.Skill.DisplayName);
            source.Id=SourceId;
            string prefix=CrownTaskInputs.Text(c,"UpgradePrefix");
            bool armMagic=false;
            for(int i=0;prefix.Length>0 && i<c.Unit.HeroUpgrades.Count;i++)
            {
                string id=c.Unit.HeroUpgrades[i];
                var upgrade=DataApi.GetData<CrownHeroUpgradeCsvData>(id);
                var input=upgrade?.Responses?.Blackboard;
                if(input==null)continue;
                CrownTaskInputs.AddChanges(source.Changes,input.GetString(prefix+"Changes"),accumulate:true);
                if(input.GetLong(prefix+"ShareRollRules")!=0)
                    source.RollRules=CrownAttackRollRules.Parse(input.GetString("RollRules"));
                if(input.GetLong(prefix+"ShareDefense")!=0)
                {
                    var shield=new CrownAttributeSource
                    {
                        Id=upgrade.NameKey,Description=upgrade.DisplayName,Duration=source.Duration,
                        AttackAllTags=CrownTaskInputs.AttackTags(input.GetString("AttackAllTags")),
                        IncomingRollRules=CrownAttackRollRules.Parse(input.GetString("IncomingRollRules"))
                    };
                    shield.Validate();
                    CrownAttributeRules.SetTemporary(target,shield);
                }
                armMagic|=input.GetLong(prefix+"ArmMagic")!=0;
            }
            source.Validate();
            CrownAttributeRules.SetTemporary(target,source);
            if(armMagic)
            {
                CrownBuffRules.ArmMagicalAttack(c.Unit);
                CrownBuffRules.ArmMagicalAttack(target);
            }
            if(!string.IsNullOrEmpty(c.Skill.AnimationGroup))
                CrownBattleLog.Add(c.State,new CrownBattleEvent{Kind=CrownPresentation.UnitOverlayEventKind,
                    Actor=target.Id,Target=target.Id,Cell=target.Cell,Player=target.Owner,SubjectId=c.Skill.AnimationGroup});
            c.State.LastMessage=LocApi.GetLocText("CROWN_GEORGE_KNIGHT_SUCCESS",CrownBoardRules.UnitData(target).DisplayName);
            c.Resolved=true;
            return EOnceState.Succeeded;
        }
    }

    [TaskComment("从施放区域格子无放回抽样；只用于正式技能执行")]
    public sealed class TaskOnceCrownSkillTargets : TaskOnceBase
    {
        public int Count=1;
        public string SequenceTask;
        public bool AppendPose;
        public bool AllCells;
        public int OffsetX,OffsetY,Frame;
        public int AlternateFrame=-1;
        public float Seconds,RecoverySeconds;
        public string AnimationGroup,RecoveryGroup,RecoveryTask,RecoveryParameters;
        public enum EField { Count,SequenceTask,AppendPose,OffsetX,OffsetY,Frame,Seconds,AnimationGroup,RecoveryGroup,RecoveryTask,RecoveryParameters,RecoverySeconds,AlternateFrame,AllCells }
        protected override void RegisterFields()
        {
            RegisterField(EField.Count,Count,(f,c)=>Count=ReadInt(f,c));
            RegisterField(EField.SequenceTask,SequenceTask,(f,c)=>SequenceTask=ReadString(f,c));
            RegisterField(EField.AppendPose,AppendPose,(f,c)=>AppendPose=ReadBool(f,c));
            RegisterField(EField.AllCells,AllCells,(f,c)=>AllCells=ReadBool(f,c));
            RegisterField(EField.OffsetX,OffsetX,(f,c)=>OffsetX=ReadInt(f,c));
            RegisterField(EField.OffsetY,OffsetY,(f,c)=>OffsetY=ReadInt(f,c));
            RegisterField(EField.Frame,Frame,(f,c)=>Frame=ReadInt(f,c));
            RegisterField(EField.AlternateFrame,AlternateFrame,(f,c)=>AlternateFrame=ReadInt(f,c));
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
            if(AllCells)
            {
                if(AppendPose || c.DeclaringPoses || !string.IsNullOrEmpty(SequenceTask))throw new InvalidOperationException("AllCells cannot declare poses");
                c.TargetCells.Clear();
                bool enemiesOnly=c.GetBlackBoardLongValue("EnemiesOnly")!=0;
                foreach(var cell in c.HintCells)
                {
                    var occupant=enemiesOnly?CrownBoardRules.UnitAt(c.State,cell):null;
                    if(occupant!=null && !CrownTeamRules.IsEnemy(c.State,c.Unit.Owner,occupant.Owner))continue;
                    if(!c.TargetCells.Contains(cell))c.TargetCells.Add(cell);
                }
                return c.TargetCells.Count>0?EOnceState.Succeeded:EOnceState.Failed;
            }
            if(!string.IsNullOrEmpty(SequenceTask))
            {
                if(AppendPose || c.DeclaringPoses)throw new InvalidOperationException("Recursive pose declaration");
                var recovery=new CrownPoseRecovery{Group=RecoveryGroup,TaskKey=RecoveryTask,Parameters=RecoveryParameters,Seconds=RecoverySeconds};
                recovery.Validate();CrownSkillRules.BuildPoseSequence(c,SequenceTask,recovery);return EOnceState.Succeeded;
            }
            if(AppendPose)
            {
                if(!c.DeclaringPoses)throw new InvalidOperationException("Pose declarations require a sequence builder");
                if(AlternateFrame < -1)throw new InvalidOperationException("Invalid alternate pose frame");
                var pose=new CrownActionPose{AnimationGroup=AnimationGroup,Frame=Frame,Seconds=Seconds,FacingLeft=c.FacingLeft,Recovery=c.Recovery};
                pose.Validate();
                var cell=new CrownCell(checked(c.Unit.Cell.X+(c.FacingLeft?-OffsetX:OffsetX)),checked(c.Unit.Cell.Y-OffsetY));
                c.PoseSteps.Add(new CrownSkillPoseStep{Cell=cell,Pose=pose,AlternateFrame=AlternateFrame>=0?(int?)AlternateFrame:null});return EOnceState.Succeeded;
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
        protected override void OnTaskCollect(){Count=1;SequenceTask=AnimationGroup=RecoveryGroup=RecoveryTask=RecoveryParameters=null;AppendPose=AllCells=false;OffsetX=OffsetY=Frame=0;AlternateFrame=-1;Seconds=RecoverySeconds=0;}
    }

}
