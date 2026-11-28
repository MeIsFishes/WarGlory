using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    [TaskComment("从最高重数开始判定，只返回本次施法重数")]
    public sealed class TaskOnceCrownRollSpellCount : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }

        protected override EOnceState OnExecute()
        {
            var context = (TaskContextCrownSkill)TaskContext;
            context.SpellCastCount =
                Roll(context, "SpellQuadrupleChance") ? 4 :
                Roll(context, "SpellTripleChance") ? 3 :
                Roll(context, "SpellDoubleChance") ? 2 : 1;
            return EOnceState.Succeeded;
        }

        private static bool Roll(TaskContextCrownSkill context, string modifier)
        {
            int chance = CrownHeroRules.ModifierAmount(context.Unit, modifier);
            return chance > 0 && CrownCombatRules.NextRandom(context.State, 100) < chance;
        }
    }

    public enum ECrownSpellTargetMode { Same, EnemySquare, FriendlySquare }

    [TaskComment("按本重序号与目标策略选取一名单位。友方方形优先本次被选次数最少的单位")]
    public sealed class TaskOnceCrownSelectSpellTarget : TaskOnceBase
    {
        public int CastIndex, Radius;
        public ECrownSpellTargetMode TargetMode;
        public enum EField { CastIndex, Radius, TargetMode }

        protected override void RegisterFields()
        {
            RegisterField(EField.CastIndex, CastIndex, (f,c) => CastIndex = ReadInt(f,c));
            RegisterField(EField.Radius, Radius, (f,c) => Radius = ReadInt(f,c));
            RegisterField(EField.TargetMode, TargetMode, (f,c) => TargetMode = ReadEnum<ECrownSpellTargetMode>(f,c));
        }

        protected override EOnceState OnExecute()
        {
            var context = (TaskContextCrownSkill)TaskContext;
            context.SpellTarget = null;
            if (CastIndex >= context.SpellCastCount) return EOnceState.Succeeded;
            if (CastIndex == 0 || TargetMode == ECrownSpellTargetMode.Same)
            {
                if (context.Target is { Hp: > 0 }) SetTarget(context, context.Target);
                return EOnceState.Succeeded;
            }

            var center = context.Cell;
            var square = new CrownUnitFootprint(new CrownCell(center.X - Radius, center.Y + Radius),
                checked(Radius * 2 + 1), checked(Radius * 2 + 1));
            var candidates = SimplePool<List<CrownUnitState>>.Alloc();
            try
            {
                bool spread = TargetMode == ECrownSpellTargetMode.FriendlySquare;
                int fewestSelections = int.MaxValue;
                foreach (var unit in context.State.Units)
                {
                    if (unit.Hp <= 0 || !square.Overlaps(CrownBoardRules.Footprint(unit)) ||
                        !CrownBoardRules.UnitVisible(context.State, context.Unit.Owner, unit)) continue;
                    bool eligible = spread
                        ? CrownTeamRules.SameTeam(context.State, context.Unit.Owner, unit.Owner)
                        : CrownTeamRules.IsEnemy(context.State, context.Unit.Owner, unit.Owner);
                    if (!eligible) continue;
                    int selections = 0;
                    if (spread) context.FriendlySpellTargetCounts.TryGetValue(unit.Id, out selections);
                    if (selections > fewestSelections) continue;
                    if (selections < fewestSelections)
                    {
                        candidates.Clear();
                        fewestSelections = selections;
                    }
                    candidates.Add(unit);
                }
                if (candidates.Count > 0)
                    SetTarget(context, candidates[(int)CrownCombatRules.NextRandom(context.State, (uint)candidates.Count)]);
                return EOnceState.Succeeded;
            }
            finally { candidates.Clear(); candidates.CollectToPool(); }
        }

        private void SetTarget(TaskContextCrownSkill context, CrownUnitState target)
        {
            context.SpellTarget = target;
            if (TargetMode != ECrownSpellTargetMode.FriendlySquare) return;
            context.FriendlySpellTargetCounts.TryGetValue(target.Id, out int selections);
            context.FriendlySpellTargetCounts[target.Id] = selections + 1;
        }

        protected override void OnTaskCollect()
        {
            CastIndex = Radius = 0;
            TargetMode = default;
        }
    }

    public enum ECrownSpellEffect { Fireblast, Ignite, Bloodlust }

    [TaskComment("只结算图中已选中的一重施法，使用共享伤害、状态和动画结算")]
    public sealed class TaskOnceCrownSpellEffect : TaskOnceBase
    {
        public int CastIndex;
        public ECrownSpellEffect Operation;
        public enum EField { CastIndex, Operation }

        protected override void RegisterFields()
        {
            RegisterField(EField.CastIndex, CastIndex, (f,c) => CastIndex = ReadInt(f,c));
            RegisterField(EField.Operation, Operation, (f,c) => Operation = ReadEnum<ECrownSpellEffect>(f,c));
        }

        protected override EOnceState OnExecute()
        {
            var context = (TaskContextCrownSkill)TaskContext;
            var target = context.SpellTarget;
            if (CastIndex >= context.SpellCastCount || target == null) return EOnceState.Succeeded;

            int turns = checked((int)context.GetBlackBoardLongValue("Turns"));
            int beatIndex = context.State.Events.Count;
            CrownSkillUtility.RequestAnimation(context, target, CastIndex + 1, Operation);
            switch (Operation)
            {
                case ECrownSpellEffect.Fireblast:
                    int minimum = checked((int)context.GetBlackBoardLongValue("DamageMin"));
                    int maximum = checked((int)context.GetBlackBoardLongValue("DamageMax"));
                    int damage = CrownCombatRules.RollDamage(context.State, minimum, maximum);
                    CrownCombatRules.ApplyAreaDamage(context.State, context.Unit.Id, context.Unit.Owner, target,
                        damage, context.Skill.Id, CrownHitType.FireLight, CrownHitPresentationOptions.CenteredFireBurst);
                    if (target.Hp > 0) CrownBuffRules.Stun(context.State, target, turns);
                    break;
                case ECrownSpellEffect.Ignite:
                    CrownBuffRules.Ignite(context.Unit, target, context.Skill.Id,
                        checked((int)context.GetBlackBoardLongValue("TickDamage")), turns);
                    break;
                case ECrownSpellEffect.Bloodlust:
                    CrownBuffRules.Bloodlust(context.Unit, target,
                        checked((int)context.GetBlackBoardLongValue("MoveBonus")));
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(Operation));
            }
            if (target.Hp > 0 && beatIndex < context.State.Events.Count)
            {
                var beat = context.State.Events[beatIndex];
                if (beat.SpellBeat > 0)
                {
                    var kind = Operation switch
                    {
                        ECrownSpellEffect.Ignite => CrownBuffKind.Burning,
                        ECrownSpellEffect.Bloodlust => CrownBuffKind.Bloodlust,
                        _ => CrownBuffKind.Stunned
                    };
                    beat.SpellStatus = target.Buffs.Find(buff => buff.Kind == kind);
                    context.State.Events[beatIndex] = beat;
                }
            }
            context.Resolved = true;
            return EOnceState.Succeeded;
        }

        protected override void OnTaskCollect()
        {
            CastIndex = 0;
            Operation = default;
        }
    }

    [TaskComment("每重单独执行四次幸运治疗判定，合并本重恢复值")]
    public sealed class TaskOnceCrownSpellFortune : TaskOnceBase
    {
        public int CastIndex;
        public enum EField { CastIndex }

        protected override void RegisterFields()
            => RegisterField(EField.CastIndex, CastIndex, (f,c) => CastIndex = ReadInt(f,c));

        protected override EOnceState OnExecute()
        {
            var context = (TaskContextCrownSkill)TaskContext;
            if (CastIndex >= context.SpellCastCount || CrownHeroRules.ModifierAmount(context.Unit, "SpellFortune") <= 0)
                return EOnceState.Succeeded;

            var parameters = DataApi.GetData<CrownHeroUpgradeCsvData>("GEORI-FORTUNE").Responses.Blackboard;
            int healing = RollHealing(context, parameters, "Chance1", "Heal1") +
                RollHealing(context, parameters, "Chance2", "Heal2") +
                RollHealing(context, parameters, "Chance3", "Heal3") +
                RollHealing(context, parameters, "Chance4", "Heal4");
            if (healing > 0)
                CrownHealingRules.ApplySingle(context.State, context.Unit, context.Unit, healing, regeneration: true);
            return EOnceState.Succeeded;
        }

        private static int RollHealing(TaskContextCrownSkill context, TaskBlackboardInjection parameters,
            string chance, string amount)
            => CrownCombatRules.NextRandom(context.State, 100) < parameters.GetLong(chance)
                ? checked((int)parameters.GetLong(amount))
                : 0;

        protected override void OnTaskCollect() => CastIndex = 0;
    }
}
