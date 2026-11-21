using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    internal static class CrownBaptismRules
    {
        internal const string AttackId = "Empire_John_Baptism";
        internal const string CostModifier = "BaptismSpCost";

        internal static int HealingBonus(CrownBattleState state, CrownUnitState healer, CrownUnitState target)
        {
            if (healer.Id != target.Id)
                return (long)target.Hp * 4 < CrownBoardRules.UnitData(target).Hp
                    && CrownTeamRules.SameTeam(state, healer.Owner, target.Owner)
                    ? CrownHeroRules.ModifierAmount(healer, "BaptismCriticalAllyHeal")
                    : 0;

            int bonusPerEnemy = CrownHeroRules.ModifierAmount(healer, "BaptismSelfHealPerEnemy");
            if (bonusPerEnemy == 0) return 0;
            var origin = CrownBoardRules.Footprint(healer);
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
        public enum EField { }
        protected override void RegisterFields() { }

        protected override EOnceState OnExecute()
        {
            var context = (TaskContextCrownSkill)TaskContext;
            var caster = context.Unit;
            var target = context.Target;
            if (target == null || context.Skill.AttackId != CrownBaptismRules.AttackId)
                return EOnceState.Failed;

            int percent = CrownHeroRules.ModifierAmount(caster, "BaptismSplashPercentOverride");
            if (percent == 0) percent = checked((int)context.GetBlackBoardLongValue("SplashPercent"));
            if (percent <= 0) return EOnceState.Failed;
            bool diagonals = CrownHeroRules.ModifierRange(caster, CrownBaptismRules.CostModifier) > 0;
            var origin = CrownBoardRules.Footprint(target);
            if (CrownHealingRules.Resolve(context.State, caster, target, context.Skill.AttackId, true, false, out int actual) != null)
                return EOnceState.Failed;

            int damage = checked((int)((long)actual * percent / 100));
            if (damage > 0)
            {
                var victims = SimplePool<List<CrownUnitState>>.Alloc();
                victims.Clear();
                try
                {
                    foreach (var enemy in context.State.Units)
                        if (enemy.Hp > 0 && CrownTeamRules.IsEnemy(context.State, caster.Owner, enemy.Owner) &&
                            CrownSkillAreaRules.IsNeighbor(origin, CrownBoardRules.Footprint(enemy), diagonals))
                            victims.Add(enemy);

                    using var resources = CrownResourceRules.Batch(context.State);
                    foreach (var enemy in victims)
                        CrownCombatRules.ApplyAreaDamage(context.State, caster.Id, caster.Owner, enemy, damage, context.Skill.Id);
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
