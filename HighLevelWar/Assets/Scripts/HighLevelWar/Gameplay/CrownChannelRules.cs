using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public enum ECrownChannelKind { Construction, Prayer, LifeDrain }
    [Serializable] public sealed class CrownChannelState
    {
        public ECrownChannelKind Kind;
        internal CrownChannelPolicy Policy=>CrownChannelRules.Policy(Kind);
        public int CasterOwner,TargetOwner,PaidSp;
        public string AttackId;
        public string DefinitionId,SkillId;
        public int TargetUnitId,ReadyOwnTurn;
        public int RemainingTicks,LastTickOwnTurn,BreakDistance;
        public CrownCell OriginCell;
        public CrownChannelState Copy()=>(CrownChannelState)MemberwiseClone();
    }
    [Serializable] public sealed class CrownSummonState
    {
        public string DefinitionId,AttackId;
        public int SummonerId,ReadyOwnTurn,ExpiresOwnTurn,LastActedOwnTurn=-1,LifetimeBonus;
        public bool Completed;
        public List<string> InheritedUpgrades=new();
        public CrownSummonState Copy()
        {
            var copy=(CrownSummonState)MemberwiseClone();copy.InheritedUpgrades=new List<string>(InheritedUpgrades);return copy;
        }
    }
    // Policies are shared by all channels. Only the existing kind and per-cast state enter saves.
    internal sealed class CrownChannelPolicy
    {
        internal delegate bool TargetTest(CrownBattleState state,CrownUnitState caster,CrownChannelState channel,CrownUnitState target);
        internal delegate void Callback(CrownBattleState state,CrownUnitState caster,CrownChannelState channel);
        internal readonly TargetTest Valid;
        internal delegate void OnCancel(CrownBattleState state,CrownUnitState caster,CrownChannelState channel,string reason);
        internal readonly OnCancel Interrupted;
        internal readonly Callback Restore,AtStart,AtEnd;
        internal readonly bool InterruptOnAction,SuppressRecovery,DeferAttackCost;
        internal CrownChannelPolicy(TargetTest valid,OnCancel interrupted,Callback restore=null,
            Callback atStart=null,Callback atEnd=null,bool suppressRecovery=false,bool deferAttackCost=false)
        {
            Valid=valid;Interrupted=interrupted;Restore=restore;AtStart=atStart;AtEnd=atEnd;
            InterruptOnAction=restore!=null;SuppressRecovery=suppressRecovery;DeferAttackCost=deferAttackCost;
        }
    }

    public static class CrownChannelRules
    {
        private static readonly CrownChannelPolicy Construction=new(
            (s,u,c,t)=>u.Hp>0 && u.Cell.Equals(c.OriginCell) && t!=null && t.Hp>0,RemoveScaffold);
        private static readonly CrownChannelPolicy Prayer=new(PrayerValid,RefundPrayer,atStart:ResolvePrayer,suppressRecovery:true);
        private static readonly CrownChannelPolicy Drain=new(CrownLifeDrainRules.Valid,(s,u,c,_)=>CrownLifeDrainRules.End(s,u,c),
            CrownLifeDrainRules.RestoreInterruptedCast,atEnd:CrownLifeDrainRules.Advance,deferAttackCost:true);

        internal static CrownChannelPolicy Policy(ECrownChannelKind kind)=>kind switch
        {
            ECrownChannelKind.Construction=>Construction,
            ECrownChannelKind.Prayer=>Prayer,
            ECrownChannelKind.LifeDrain=>Drain,
            _=>throw new ArgumentOutOfRangeException(nameof(kind))
        };

        internal static void Start(CrownBattleState state,CrownUnitState caster,CrownChannelState channel)
        {
            caster.Channel=channel;
            if(!channel.Policy.InterruptOnAction)caster.Acted=caster.Moved=true;
            Capture(state,caster);
        }
        internal static void Complete(CrownBattleState state,CrownUnitState caster)
        {
            caster.Channel=null;
            Capture(state,caster);
        }
        internal static bool BlocksActions(CrownUnitState unit)
            =>unit.Channel?.Policy.InterruptOnAction==false ||
                unit.Buffs.Exists(buff=>buff.Kind==CrownBuffKind.PendingAttributeSource);

        internal static bool ValidDelay(CrownSkillCsvData skill)=>skill.EffectBlackboard.GetLong("DelayOwnTurns") is >=1 and <=int.MaxValue;
        public static int PrayerRange(CrownUnitState caster,CrownSkillCsvData skill)
        {
            var cells=skill.CastCellBlackboard;
            return CrownSkillRules.AdjustedRange(caster,skill,checked((int)cells.GetLong("MinRange")),
                checked((int)cells.GetLong("Range")),cells.GetString("SpellRangeModifier")).max;
        }
        internal static bool BeginPrayer(CrownBattleState state,CrownUnitState caster,CrownUnitState target,CrownSkillCsvData skill)
        {
            if(state==null || caster==null || target==null || skill?.ChannelHealing!=true || caster.Channel!=null ||
                caster.Acted || caster.Hp<=0 || target.Hp<=0 || caster.Owner!=state.CurrentPlayer ||
                !state.Units.Contains(caster) || !state.Units.Contains(target) ||
                !CrownTeamRules.SameTeam(state,caster.Owner,target.Owner) ||
                CrownBoardRules.Distance(caster,caster.Cell,target)>PrayerRange(caster,skill))return false;
            int cost=CrownSkillRules.Cost(caster,skill);
            if(caster.Sp<cost)return false;
            Start(state,caster,new CrownChannelState{Kind=ECrownChannelKind.Prayer,SkillId=skill.Id,AttackId=skill.AttackId,
                TargetUnitId=target.Id,CasterOwner=caster.Owner,TargetOwner=target.Owner,PaidSp=cost,
                OriginCell=caster.Cell,ReadyOwnTurn=checked(state.Armies[caster.Owner].Info.OwnTurn+(int)skill.EffectBlackboard.GetLong("DelayOwnTurns"))});
            if(CrownBattleLog.FlowEnabled)UnityEngine.Debug.Log("[CrownFlow] prayer-start caster="+caster.Id+" target="+target.Id+" paid="+cost+" ready="+caster.Channel.ReadyOwnTurn);
            return true;
        }
        private static bool PrayerValid(CrownBattleState state,CrownUnitState caster,CrownChannelState channel,CrownUnitState target)
            =>caster.Hp>0 && caster.Owner==channel.CasterOwner && caster.Cell.Equals(channel.OriginCell) &&
              target!=null && target.Hp>0 && CrownTeamRules.SameTeam(state,caster.Owner,target.Owner) &&
              CrownBoardRules.Distance(caster,caster.Cell,target)<=PrayerRange(caster,DataApi.GetData<CrownSkillCsvData>(channel.SkillId));
        internal static void Capture(CrownBattleState state,CrownUnitState caster)
            =>CrownBattleLog.Add(state,new CrownBattleEvent{Kind=CrownEventKind.Channel,Actor=caster.Id,Target=caster.Id,Cell=caster.Cell,
                ChannelStateCaptured=true,ChannelAfter=caster.Channel?.Copy()});
        public static void CompletePrayers(CrownBattleState state)=>OwnTurnStarted(state);
        internal static void OwnTurnStarted(CrownBattleState state)=>Advance(state,true);
        internal static void OwnTurnEnded(CrownBattleState state)=>Advance(state,false);
        private static void Advance(CrownBattleState state,bool start)
        {
            Validate(state);
            int player=state.CurrentPlayer,turn=CrownBuffRules.OwnTurn(state,player);
            var due=SimplePool<List<CrownUnitState>>.Alloc();due.Clear();
            bool death=false;
            try
            {
                foreach(var unit in state.Units)
                    if(unit.Owner==player && unit.Channel is {} c && c.ReadyOwnTurn<=turn &&
                        (start?c.Policy.AtStart:c.Policy.AtEnd)!=null)due.Add(unit);
                foreach(var caster in due)
                {
                    var channel=caster.Channel;
                    if(channel==null || channel.ReadyOwnTurn>turn)continue;
                    var tick=start?channel.Policy.AtStart:channel.Policy.AtEnd;
                    if(tick==null)continue;
                    var target=state.UnitById(channel.TargetUnitId);
                    if(!channel.Policy.Valid(state,caster,channel,target)){Cancel(state,caster,"interrupted");continue;}
                    tick(state,caster,channel);
                    death|=target.Hp<=0;
                }
                if(death)CrownCombatRules.CollectDead(state);
            }
            finally{due.Clear();due.CollectToPool();}
        }
        private static void ResolvePrayer(CrownBattleState state,CrownUnitState caster,CrownChannelState channel)
        {
            var target=state.UnitById(channel.TargetUnitId);
            string error=CrownHealingRules.Resolve(state,caster,target,channel.AttackId,true,true);
            if(error!=null){Cancel(state,caster,"invalid-target");return;}
            caster.SpRecoveryBlockedOwnTurn=CrownBuffRules.OwnTurn(state,caster.Owner);
            Complete(state,caster);
            if(CrownBattleLog.FlowEnabled)UnityEngine.Debug.Log("[CrownFlow] prayer-complete caster="+caster.Id+" target="+target.Id+" ownTurn="+caster.SpRecoveryBlockedOwnTurn+" hp="+target.Hp+" sp="+caster.Sp);
        }
        internal static bool Begin(CrownBattleState state,CrownUnitState caster,string summonId,CrownCell cell,CrownSkillCsvData skill)
        {
            if(skill==null || string.IsNullOrWhiteSpace(skill.ChannelTask) || string.IsNullOrWhiteSpace(skill.ChannelAnimationGroup))
                throw new InvalidOperationException("A channeling skill requires its own animation Task");
            if(string.IsNullOrEmpty(skill.SummonId) || !string.IsNullOrEmpty(summonId) && summonId!=skill.SummonId)return false;
            var definition=DataApi.GetData<CrownSummonCsvData>(skill.SummonId);
            if(definition?.ControlMode!=CrownSummonControlMode.Automatic)return false;
            var summon=CrownSummonRules.Create(state,caster,skill,definition,cell);
            if(summon==null)return false;
            int ready=summon.Summon.ReadyOwnTurn;
            Start(state,caster,new CrownChannelState{Kind=ECrownChannelKind.Construction,DefinitionId=definition.Id,
                SkillId=skill.Id,TargetUnitId=summon.Id,OriginCell=caster.Cell,ReadyOwnTurn=ready});
            CrownSummonRules.RecordSpawn(state,summon);
            if(CrownBattleLog.FlowEnabled)UnityEngine.Debug.Log("[CrownFlow] channel-start caster="+caster.Id+" summon="+summon.Id+" ready="+ready+" cell="+summon.Cell);
            return true;
        }
        public static void Cancel(CrownBattleState state,CrownUnitState caster,string reason)
        {
            var channel=caster.Channel;if(channel==null)return;
            caster.Channel=null;
            CrownUnitChanges.Detail(caster);
            CrownBattleLog.Add(state,new CrownBattleEvent{Kind=CrownEventKind.Channel,Actor=caster.Id,Target=caster.Id,Cell=caster.Cell,
                ChannelStateCaptured=true});
            channel.Policy.Interrupted(state,caster,channel,reason);
            if(CrownBattleLog.FlowEnabled)UnityEngine.Debug.Log("[CrownFlow] channel-cancel caster="+caster.Id+" reason="+reason);
        }
        private static void RefundPrayer(CrownBattleState state,CrownUnitState caster,CrownChannelState channel,string reason)
        {
            if(caster.Hp>0)
            {
                int before=caster.Sp;
                caster.Sp=(int)Math.Min(CrownBoardRules.UnitData(caster).SpMax,(long)before+channel.PaidSp);
                caster.SpRecoveryBlockedOwnTurn=state.Armies[caster.Owner].Info.OwnTurn;
                CrownBattleLog.Add(state,new CrownBattleEvent{Kind=CrownEventKind.SpRestore,Actor=caster.Id,Target=caster.Id,Cell=caster.Cell,
                    SpChange=caster.Sp-before,SpAfter=caster.Sp,SpFeedbackLocKey="CROWN_PRAYER_INTERRUPTED"});
                state.LastMessage=LocApi.GetLocText("CROWN_PRAYER_INTERRUPTED",caster.Sp-before);
            }
        }
        private static void RemoveScaffold(CrownBattleState state,CrownUnitState caster,CrownChannelState channel,string reason)
        {
            var tower=state.Units.Find(u=>u.Id==channel.TargetUnitId && u.Summon?.Completed==false);
            if(tower!=null)CrownSummonRules.Remove(state,tower,reason);
        }
        public static void Validate(CrownBattleState state)
        {
            // Cancel can remove a scaffold. Do not enumerate the mutable unit list directly.
            var casters=SimplePool<List<CrownUnitState>>.Alloc();casters.Clear();
            try
            {
                foreach(var unit in state.Units)if(unit.Channel!=null)casters.Add(unit);
                foreach(var unit in casters)
                {
                    var channel=unit.Channel;
                    if(channel==null)continue;
                    var tower=state.Units.Find(u=>u.Id==channel.TargetUnitId);
                    if(!channel.Policy.Valid(state,unit,channel,tower))
                        Cancel(state,unit,"interrupted");
                }
            }
            finally{casters.Clear();casters.CollectToPool();}
        }
        public static void Copy(CrownUnitState source,CrownUnitState target)
        {target.Channel=source.Channel?.Copy();target.Summon=source.Summon?.Copy();target.SpRecoveryBlockedOwnTurn=source.SpRecoveryBlockedOwnTurn;target.UsedFirstAttackModes=source.UsedFirstAttackModes;}
    }

    [TaskComment("同步登记单体祷告；跨回合治疗和退款由单位Channel维护，不在Task等待或重复扣费")]
    public sealed class TaskOnceCrownPrayer : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            c.Resolved=CrownChannelRules.BeginPrayer(c.State,c.Unit,c.Target,c.Skill);
            return c.Resolved?EOnceState.Succeeded:EOnceState.Failed;
        }
        protected override void OnTaskCollect() { }
    }

    [TaskComment("同步登记或取消持续施法；跨回合状态由单位持有")]
    public sealed class TaskOnceCrownSummon : TaskOnceBase
    {
        public string SummonId;
        public bool Cancel;
        public enum EField{SummonId,Cancel}
        protected override void RegisterFields()
        {
            RegisterField(EField.SummonId,SummonId,(f,c)=>SummonId=ReadString(f,c));
            RegisterField(EField.Cancel,Cancel,(f,c)=>Cancel=ReadBool(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            if(Cancel){if(c.Unit.Channel==null)return EOnceState.Failed;CrownChannelRules.Cancel(c.State,c.Unit,"player");c.Resolved=true;}
            else c.Resolved=CrownChannelRules.Begin(c.State,c.Unit,SummonId,c.Cell,c.Skill);
            return c.Resolved?EOnceState.Succeeded:EOnceState.Failed;
        }
        protected override void OnTaskCollect(){SummonId=null;Cancel=false;}
    }
}
