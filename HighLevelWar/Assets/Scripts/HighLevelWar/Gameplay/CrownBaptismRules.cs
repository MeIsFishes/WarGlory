using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    internal static class CrownBaptismRules
    {
        internal static bool ValidInputs(CrownSkillCsvData skill)
            =>skill.EffectBlackboard.GetLong("CriticalAllyHpPercent",-1) is >=0 and <=100 && skill.EffectBlackboard.GetLong("AreaRadius")>=1;

        internal static int HealingBonus(CrownBattleState state, CrownUnitState healer, CrownUnitState target,CrownUnitFootprint origin,TaskBlackboardInjection inputs)
        {
            if (healer.Id != target.Id)
                return (long)target.Hp * 100 < CrownBoardRules.UnitData(target).Hp * inputs.GetLong("CriticalAllyHpPercent")
                    && CrownTeamRules.SameTeam(state, healer.Owner, target.Owner)
                    ? CrownHeroRules.ModifierAmount(healer, inputs.GetString("CriticalAllyModifier"))
                    : 0;

            int bonusPerEnemy = CrownHeroRules.ModifierAmount(healer, inputs.GetString("SelfHealModifier"));
            if (bonusPerEnemy == 0) return 0;
            int enemies = 0;
            foreach (var enemy in state.Units)
                if (enemy.Hp > 0 && CrownTeamRules.IsEnemy(state, healer.Owner, enemy.Owner) &&
                    CrownSkillAreaRules.IsNeighbor(origin, CrownBoardRules.Footprint(enemy), true))
                    enemies++;
            return checked(bonusPerEnemy * enemies);
        }
    }

    [TaskComment("按实际主治疗量结算邻域魔法溅射，复用现有治疗、区域伤害与死亡归属")]
    public sealed class TaskOnceCrownSkillBaptism : TaskOnceBase
    {
        private CrownHitType hitType=CrownHitType.Physical;
        public enum EField { HitType }
        protected override void RegisterFields()=>RegisterField(EField.HitType,hitType,(f,c)=>hitType=ReadEnum<CrownHitType>(f,c));
        protected override void OnTaskCollect()=>hitType=CrownHitType.Physical;

        protected override EOnceState OnExecute()
        {
            var context = (TaskContextCrownSkill)TaskContext;
            var caster = context.Unit;
            var target = context.Target;
            if (target == null || DataApi.GetData<CrownAttackCsvData>(context.Skill.AttackId)?.BuildBlackboard.GetString("HealingSkillId") != context.Skill.Id)
                return EOnceState.Failed;

            int percent = CrownHeroRules.ModifierAmount(caster, CrownTaskInputs.Text(context,"SplashModifier"));
            if (percent == 0) percent = checked((int)context.GetBlackBoardLongValue("SplashPercent"));
            if (percent <= 0) return EOnceState.Failed;
            bool diagonals = CrownHeroRules.ModifierRange(caster, CrownTaskInputs.Text(context,"CornerAreaModifier")) > 0;
            int radius = checked((int)context.GetBlackBoardLongValue("AreaRadius"));
            var origin = CrownBoardRules.Footprint(target);
            int healStart = context.State.Events.Count;
            int pendingHealStart = context.State.PendingLog?.Entries.Count ?? 0;
            if (CrownHealingRules.Resolve(context.State, caster, target, context.Skill.AttackId, true, false, out int actual) != null)
                return EOnceState.Failed;

            int damage = checked((int)((long)actual * percent / 100));
            if (damage > 0)
            {
                var presentation = CrownHitPresentationOptions.None;
                if (context.GetBlackBoardLongValue("KeepHitPosition") != 0) presentation |= CrownHitPresentationOptions.KeepPosition;
                if (context.GetBlackBoardLongValue("KeepHitFacing") != 0) presentation |= CrownHitPresentationOptions.KeepFacing;
                if (context.GetBlackBoardLongValue("MuteHitSound") != 0) presentation |= CrownHitPresentationOptions.MuteSound;
                bool simultaneous = context.GetBlackBoardLongValue("SimultaneousHits") != 0;
                if (simultaneous) presentation |= CrownHitPresentationOptions.Simultaneous;
                var victims = SimplePool<List<CrownUnitState>>.Alloc();
                victims.Clear();
                try
                {
                    foreach (var enemy in context.State.Units)
                        if (enemy.Hp > 0 && CrownTeamRules.IsEnemy(context.State, caster.Owner, enemy.Owner) &&
                            CrownSkillAreaRules.IsNeighbor(origin, CrownBoardRules.Footprint(enemy), diagonals,radius))
                            victims.Add(enemy);

                    using var resources = CrownResourceRules.Batch(context.State);
                    int first = context.State.Events.Count;
                    foreach (var enemy in victims)
                        CrownCombatRules.ApplyAreaDamage(context.State, caster.Id, caster.Owner, enemy, damage, context.Skill.Id,
                            hitType==CrownHitType.Inherit?CrownHitType.Physical:hitType,presentation);
                    if (simultaneous) CrownBattleLog.CompleteHealingImpactBatch(context.State,healStart,pendingHealStart,first,caster.Id,target.Id,context.Skill.AttackId);
                }
                finally { victims.Clear(); victims.CollectToPool(); }
            }
            context.Resolved = true;
            return EOnceState.Succeeded;
        }
    }

    [TaskComment("指定普通攻击完成单次有效命中时，将敌方目标立即推进到既有疲劳阈值")]
    public sealed class TaskOnceCrownAttackFatigue : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }

        protected override EOnceState OnExecute()
        {
            var context = (TaskContextCrownBuff)TaskContext;
            var damage = context.Damage;
            var round = damage?.AttackRound;
            if (context.Event == CrownCombatEventKind.DamageCompleted && round != null &&
                !round.Counter && !round.Skill && damage.Actor == context.Unit &&
                context.AttackId == CrownTaskInputs.Text(context, "AttackId") &&
                CrownTeamRules.IsEnemy(context.State, damage.Actor.Owner, damage.Target.Owner))
                CrownBuffRules.ApplyFatigue(damage.Target);
            return EOnceState.Succeeded;
        }
    }
}
