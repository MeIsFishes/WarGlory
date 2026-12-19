using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    internal static class CrownKillGrowth
    {
        // The description key is also the persistent stack identity used by older battle saves.
        internal static void Settle(CrownUnitState caster,TaskContextCrownBuff context)
        {
            if(context.Deaths.Count==0)return;
            foreach(var owned in caster.Skills)
            {
                var skill=DataApi.GetData<CrownSkillCsvData>(owned.Id);
                string key=skill?.EffectBlackboard?.GetString("GrowthKey");
                if(!string.IsNullOrEmpty(key))Credit(context,caster,skill,key);
            }
        }

        private static int Index(CrownUnitState unit,string key)
        {
            for(int i=0;i<unit.Buffs.Count;i++)
                if(unit.Buffs[i].Kind==CrownBuffKind.LifeDrainProgress && unit.Buffs[i].SourceId==key)return i;
            return -1;
        }
        internal static int Bonus(CrownUnitState unit,CrownSkillCsvData skill)
        {
            int index=Index(unit,skill.EffectBlackboard.GetString("GrowthKey"));
            return index<0?0:Bonus(skill,unit.Buffs[index].Stacks);
        }

        internal static void Validate(CrownSkillCsvData skill)
        {
            var (interval,cap)=Growth(skill);
            _=checked(interval*cap);
        }
        private static (int interval,int cap) Growth(CrownSkillCsvData skill)
        {
            int interval=checked((int)skill.EffectBlackboard.GetLong("GrowthInterval"));
            int cap=checked((int)skill.EffectBlackboard.GetLong("GrowthCap",-1));
            if(interval<=0 || cap<0)throw new InvalidOperationException("Invalid kill growth");
            return (interval,cap);
        }

        private static void Credit(TaskContextCrownBuff context,CrownUnitState caster,CrownSkillCsvData skill,string key)
        {
            var (interval,cap)=Growth(skill);
            int limit=checked(interval*cap);
            int index=Index(caster,key);
            var progress=index>=0?caster.Buffs[index]:new CrownUnitBuff{Kind=CrownBuffKind.LifeDrainProgress,
                SourceId=key,ExpiresOnOwnTurn=int.MaxValue};
            if(progress.Stacks>=limit)return;
            var seen=SimplePool<HashSet<int>>.Alloc();
            seen.Clear();
            try
            {
                foreach(var death in context.Deaths)
                    if(death.IsEnemyKillBy(context.State,caster))seen.Add(death.TargetId);
                if(seen.Count==0)return;
                progress.Stacks+=Math.Min(seen.Count,limit-progress.Stacks);
                CrownBuffRules.StoreStatus(caster,progress);
            }
            finally{seen.Clear();seen.CollectToPool();}
        }

        private static int Bonus(CrownSkillCsvData skill,int kills)
        {
            var (interval,cap)=Growth(skill);
            return Math.Min(cap,kills/interval);
        }

        internal static string ProgressDescription(CrownUnitState unit,CrownUnitBuff buff)
        {
            foreach(var owned in unit.Skills)
            {
                var skill=DataApi.GetData<CrownSkillCsvData>(owned.Id);
                if(skill?.EffectBlackboard?.GetString("GrowthKey")==buff.SourceId)
                    return LocApi.GetLocText(buff.SourceId,buff.Stacks,Bonus(skill,buff.Stacks));
            }
            return string.Empty;
        }
    }

    public static class CrownLifeDrainRules
    {

        internal static bool Begin(TaskContextCrownSkill context,int duration,int breakDistance)
        {
            var caster=context.Unit;
            var target=context.Target;
            if(duration<=0 || breakDistance<=0 || caster.Channel!=null || target==null || target.Hp<=0)
                return false;
            var state=context.State;
            int turn=CrownBuffRules.OwnTurn(state,caster.Owner);
            var channel=new CrownChannelState
            {
                Kind=ECrownChannelKind.LifeDrain,SkillId=context.Skill.Id,OriginCell=caster.Cell,
                CasterOwner=caster.Owner,TargetOwner=target.Owner,TargetUnitId=target.Id,
                ReadyOwnTurn=turn,LastTickOwnTurn=turn-1,RemainingTicks=duration,BreakDistance=breakDistance
            };
            ApplyWeakness(caster,target);
            CrownChannelRules.Start(state,caster,channel);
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
        }

        public static void OwnTurnEnded(CrownBattleState state)=>CrownChannelRules.OwnTurnEnded(state);
        internal static void Advance(CrownBattleState state,CrownUnitState caster,CrownChannelState channel)
        {
            int turn=CrownBuffRules.OwnTurn(state,caster.Owner);
            if(channel.LastTickOwnTurn>=turn)return;
            var target=state.UnitById(channel.TargetUnitId);
            caster.Acted=true;
            CrownUnitChanges.Detail(caster);
            channel.LastTickOwnTurn=turn;
            channel.RemainingTicks--;
            ApplyWeakness(caster,target);
            Tick(state,caster,target,channel);
            if(caster.Channel!=channel)return;
            if(target.Hp<=0 || channel.RemainingTicks<=0)CrownChannelRules.Cancel(state,caster,"resolved");
            else CrownChannelRules.Capture(state,caster);
        }

        private static void Tick(CrownBattleState state,CrownUnitState caster,CrownUnitState target,CrownChannelState channel)
        {
            var skill=DataApi.GetData<CrownSkillCsvData>(channel.SkillId);
            int amount=checked((int)skill.EffectBlackboard.GetLong("DrainAmount"));
            if(amount<=0)throw new InvalidOperationException("Invalid life drain configuration");
            using var resources=CrownResourceRules.Batch(state);
            int growth=CrownKillGrowth.Bonus(caster,skill);
            int first=state.Events.Count;
            int pendingFirst=state.PendingLog?.Entries.Count??-1;
            int loss=CrownCombatRules.ApplyEffectLifeLoss(state,caster,target,
                checked(amount+growth),channel.SkillId);
            if(loss<=0)return;
            if(CrownHealingRules.ApplySingle(state,caster,caster,loss,regeneration:true)>0)
                CrownBattleLog.CompleteAreaBurst(state,first,pendingFirst);
            int sp=Math.Min(target.Sp,CrownHeroRules.ModifierAmount(caster,"LifeDrainSp"));
            if(sp<=0 || !CrownSkillRules.HasSpResource(target))return;
            target.Sp-=sp;
            CrownBattleLog.Add(state,new CrownBattleEvent{Kind=CrownEventKind.SpRestore,Actor=caster.Id,Target=target.Id,
                Cell=target.Cell,SpChange=-sp,SpAfter=target.Sp});
            int before=caster.Sp;
            CrownSkillRules.Restore(caster,sp);
            if(caster.Sp>before)CrownBattleLog.Add(state,new CrownBattleEvent{Kind=CrownEventKind.SpRestore,Actor=caster.Id,
                Target=caster.Id,Cell=caster.Cell,SpChange=caster.Sp-before,SpAfter=caster.Sp});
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
