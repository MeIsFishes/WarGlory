using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static class CrownLifeDrainRules
    {
        private const string SkillId = "morgan-life-drain";
        private const string ProgressKey = "CROWN_MORGAN_DRAIN_GROWTH";

        internal static bool Begin(TaskContextCrownSkill context,int duration,int breakDistance)
        {
            var caster=context.Unit;
            var target=context.Target;
            if(duration<=0 || breakDistance<=0 || caster.Channel!=null || target==null || target.Hp<=0)
                return false;
            var state=context.State;
            int turn=CrownBuffRules.OwnTurn(state,caster.Owner);
            caster.Channel=new CrownChannelState
            {
                Kind=ECrownChannelKind.LifeDrain,SkillId=context.Skill.Id,OriginCell=caster.Cell,
                CasterOwner=caster.Owner,TargetOwner=target.Owner,TargetUnitId=target.Id,
                ReadyOwnTurn=turn,LastTickOwnTurn=turn-1,RemainingTicks=duration,BreakDistance=breakDistance
            };
            ApplyWeakness(caster,target);
            CrownChannelRules.Capture(state,caster);
            return true;
        }

        internal static bool Valid(CrownBattleState state,CrownUnitState caster,CrownChannelState channel,CrownUnitState target)
            =>caster.Hp>0 && caster.Owner==channel.CasterOwner && caster.Cell.Equals(channel.OriginCell) && target!=null && target.Hp>0 &&
              CrownTeamRules.IsEnemy(state,caster.Owner,target.Owner) &&
              CrownBoardRules.Distance(caster,caster.Cell,target)<=channel.BreakDistance;

        private static string WeaknessSource(CrownUnitState caster)=>"life-drain:"+caster.Id;

        private static void ApplyWeakness(CrownUnitState caster,CrownUnitState target)
        {
            int penalty=CrownHeroRules.ModifierAmount(caster,"LifeDrainWeakness");
            if(penalty<=0)return;
            string sourceId=WeaknessSource(caster);
            if(target.AttributeSources.Exists(source=>source.Id==sourceId))return;
            var source=new CrownAttributeSource{Id=sourceId,Description=LocApi.GetLocText("CROWN_MORGAN_FRAIL_NAME"),
                RollRules=new[]{new CrownAttackRollModifier{Disadvantage=1}}};
            source.Changes.Add(new CrownAttributeChange{Attribute=ECrownAttribute.Move,
                Flat=-penalty,Minimum=1,Multiplier=1});
            CrownAttributeRules.SetTemporary(target,source);
        }

        internal static void RestoreInterruptedCast(CrownBattleState state,CrownUnitState caster,CrownChannelState channel)
        {
            var target=state.Units.Find(unit=>unit.Id==channel.TargetUnitId);
            if(!Valid(state,caster,channel,target))return;
            caster.Channel=channel;
            ApplyWeakness(caster,target);
            CrownUnitChanges.Detail(caster);
        }

        internal static void End(CrownBattleState state,CrownUnitState caster,CrownChannelState channel)
        {
            var target=state.Units.Find(unit=>unit.Id==channel.TargetUnitId);
            if(target==null)return;
            string sourceId=WeaknessSource(caster);
            if(target.AttributeSources.Exists(source=>source.Id==sourceId))
                CrownAttributeRules.RemoveTemporary(target,sourceId);
            if(target.Hp>0 || caster.Hp<=0 || CrownHeroRules.ModifierAmount(caster,"LifeDrainRefresh")<=0)return;
            int index=caster.Skills.FindIndex(skill=>skill.Id==channel.SkillId);
            if(index<0)return;
            var owned=caster.Skills[index];
            owned.ReadyOwnTurn=CrownBuffRules.OwnTurn(state,caster.Owner);
            CrownSkillRules.SetCooldown(caster,index,owned);
            CrownResourceRules.Changed(state);
        }

        public static void OwnTurnEnded(CrownBattleState state)
        {
            CrownChannelRules.Validate(state);
            int player=state.CurrentPlayer;
            int turn=CrownBuffRules.OwnTurn(state,player);
            var casters=SimplePool<List<CrownUnitState>>.Alloc();
            casters.Clear();
            try
            {
                foreach(var unit in state.Units)
                    if(unit.Owner==player && unit.Channel?.Kind==ECrownChannelKind.LifeDrain)casters.Add(unit);
                bool death=false;
                foreach(var caster in casters)
                {
                    var channel=caster.Channel;
                    if(channel?.Kind!=ECrownChannelKind.LifeDrain || channel.LastTickOwnTurn>=turn)continue;
                    var target=state.Units.Find(unit=>unit.Id==channel.TargetUnitId);
                    if(!Valid(state,caster,channel,target))
                    {
                        CrownChannelRules.Cancel(state,caster,"interrupted");
                        continue;
                    }
                    caster.Acted=true;
                    CrownUnitChanges.Detail(caster);
                    channel.LastTickOwnTurn=turn;
                    channel.RemainingTicks--;
                    ApplyWeakness(caster,target);
                    Tick(state,caster,target,channel);
                    death|=target.Hp<=0;
                    if(caster.Channel!=channel)continue;
                    if(target.Hp<=0 || channel.RemainingTicks<=0)CrownChannelRules.Cancel(state,caster,"resolved");
                    else CrownChannelRules.Capture(state,caster);
                }
                if(death)CrownCombatRules.CollectDead(state);
            }
            finally
            {
                casters.Clear();
                casters.CollectToPool();
            }
        }

        private static (int interval,int cap) Growth(CrownSkillCsvData skill)
        {
            int interval=checked((int)skill.EffectBlackboard.GetLong("GrowthInterval"));
            int cap=checked((int)skill.EffectBlackboard.GetLong("GrowthCap"));
            if(interval<=0 || cap<0)throw new InvalidOperationException("Invalid life drain growth");
            return (interval,cap);
        }

        internal static void SettleKills(CrownBattleState state,CrownUnitState caster)
        {
            if(!caster.Skills.Exists(skill=>skill.Id==SkillId))return;
            var (interval,cap)=Growth(DataApi.GetData<CrownSkillCsvData>(SkillId));
            int limit=checked(interval*cap);
            int index=caster.Buffs.FindIndex(buff=>buff.Kind==CrownBuffKind.LifeDrainProgress);
            var progress=index>=0?caster.Buffs[index]:new CrownUnitBuff{Kind=CrownBuffKind.LifeDrainProgress,
                SourceId=ProgressKey,ExpiresOnOwnTurn=int.MaxValue};
            if(progress.Stacks>=limit)return;
            var seen=SimplePool<HashSet<int>>.Alloc();
            seen.Clear();
            try
            {
                foreach(var death in state.PendingAttackDeaths)
                    if(death.IsEnemyKillBy(state,caster))seen.Add(death.TargetId);
                if(seen.Count==0)return;
                progress.Stacks+=Math.Min(seen.Count,limit-progress.Stacks);
                if(index>=0)caster.Buffs[index]=progress;
                else caster.Buffs.Add(progress);
                CrownUnitChanges.Detail(caster);
            }
            finally{seen.Clear();seen.CollectToPool();}
        }

        private static int Bonus(CrownSkillCsvData skill,int kills)
        {
            var (interval,cap)=Growth(skill);
            return Math.Min(cap,kills/interval);
        }

        internal static string ProgressDescription(CrownUnitBuff buff)
            =>LocApi.GetLocText(buff.SourceId,buff.Stacks,Bonus(DataApi.GetData<CrownSkillCsvData>(SkillId),buff.Stacks));

        private static void Tick(CrownBattleState state,CrownUnitState caster,CrownUnitState target,CrownChannelState channel)
        {
            var skill=DataApi.GetData<CrownSkillCsvData>(channel.SkillId);
            int amount=checked((int)skill.EffectBlackboard.GetLong("DrainAmount"));
            if(amount<=0)throw new InvalidOperationException("Invalid life drain configuration");
            using var resources=CrownResourceRules.Batch(state);
            int kills=caster.Buffs.Find(buff=>buff.Kind==CrownBuffKind.LifeDrainProgress).Stacks;
            int first=state.Events.Count;
            int pendingFirst=state.PendingLog?.Entries.Count??-1;
            int loss=CrownCombatRules.ApplyEffectLifeLoss(state,caster,target,
                checked(amount+Bonus(skill,kills)),channel.SkillId);
            if(loss<=0)return;
            if(CrownHealingRules.ApplySingle(state,caster,caster,loss,regeneration:true)>0)
                CrownBattleLog.CompleteAreaBurst(state,first,pendingFirst);
            int sp=Math.Min(target.Sp,CrownHeroRules.ModifierAmount(caster,"LifeDrainSp"));
            if(sp<=0 || !CrownSkillRules.HasSpResource(target))return;
            target.Sp-=sp;
            CrownBattleLog.Add(state,new CrownBattleEvent{Kind="SP恢复",Actor=caster.Id,Target=target.Id,
                Cell=target.Cell,SpChange=-sp,SpAfter=target.Sp});
            int before=caster.Sp;
            CrownSkillRules.Restore(caster,sp);
            if(caster.Sp>before)CrownBattleLog.Add(state,new CrownBattleEvent{Kind="SP恢复",Actor=caster.Id,
                Target=caster.Id,Cell=caster.Cell,SpChange=caster.Sp-before,SpAfter=caster.Sp});
            CrownResourceRules.Changed(state);
        }
    }

    [TaskComment("登记单位间持续生命汲取；由战局持续施法规约按回合驱动")]
    public sealed class TaskOnceCrownLifeDrain : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var context=(TaskContextCrownSkill)TaskContext;
            int duration=checked((int)context.GetBlackBoardLongValue("Duration"));
            int breakDistance=checked((int)context.GetBlackBoardLongValue("BreakDistance"));
            context.Resolved=CrownLifeDrainRules.Begin(context,duration,breakDistance);
            return context.Resolved?EOnceState.Succeeded:EOnceState.Failed;
        }
    }
}
