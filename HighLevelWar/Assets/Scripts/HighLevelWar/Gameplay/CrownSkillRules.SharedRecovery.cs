using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    internal static class CrownSharedRecovery
    {
        internal static bool Wounded(CrownBattleState state, CrownUnitState caster, CrownUnitState unit,
            CrownCell center, int radius) =>
            unit.Hp > 0 && CrownTeamRules.SameTeam(state, caster.Owner, unit.Owner) &&
            CrownBoardRules.Footprint(unit).DistanceTo(center) <= radius && unit.Hp < CrownBoardRules.UnitData(unit).Hp;

        internal static bool CanRefresh(CrownBattleState state, CrownUnitState caster, CrownUnitState target)
        {
            if (target == null || target == caster || target.Owner != caster.Owner || target.Hp <= 0 ||
                !CrownSkillRecovery.ActionSpent(target) || CrownHeroRules.IsHero(CrownBoardRules.UnitData(target)) ||
                CrownBuffRules.IsFrozen(target) || CrownBuffRules.IsStunned(target) ||
                CrownChannelRules.BlocksActions(target) || CrownSummonRules.ActionBlocked(target)) return false;
            if (target.Summon == null) return true;
            var summon = target.Summon;
            int turn = CrownBuffRules.OwnTurn(state, target.Owner);
            return summon.Completed && (summon.ReadyOwnTurn < turn || summon.ReadyOwnTurn == turn &&
                DataApi.GetData<CrownSummonCsvData>(summon.DefinitionId).CanActOnSpawn);
        }

        // Run the recipient's recovery effect without granting the skill or charging a second cost.
        internal static bool Recover(CrownBattleState state, CrownUnitState unit, string skillId,
            CrownHitPresentationOptions presentation=default)
        {
            if (unit.Hp <= 0 || unit.Hp >= CrownBoardRules.UnitData(unit).Hp) return false;
            var skill = DataApi.GetData<CrownSkillCsvData>(skillId);
            if (skill?.EffectTask != "CrownSkillRestore" || skill.EffectBlackboard.GetLong("RestoreAction") != 0)
                throw new ArgumentException("Expected a health recovery effect: " + skillId);
            var effect = TaskApi.CreateContext<TaskContextCrownSkill>();
            try
            {
                effect.State = state;
                effect.Unit = effect.Target = unit;
                effect.Cell = unit.Cell;
                effect.Skill = skill;
                effect.HealingPresentation = presentation;
                effect.ApplyBlackBoardInjection(skill.EffectBlackboard);
                if (TaskApi.RunImmediate(skill.EffectTask, effect) != ETaskRunState.Succeeded || !effect.Resolved)
                    return false;
                for (int i = 0; i < unit.Skills.Count; ++i)
                {
                    var owned = unit.Skills[i];
                    if (owned.Id != skill.Id) continue;
                    owned.ReadyOwnTurn = checked(CrownBuffRules.OwnTurn(state, unit.Owner) + skill.Cooldown);
                    CrownSkillRules.SetCooldown(unit, i, owned);
                    break;
                }
                CrownBuffRules.Dispatch(state, CrownCombatEventKind.SkillCompleted, unit, target: unit, skillId: skill.Id);
                return true;
            }
            finally { effect.CollectToPool(); }
        }

        internal static void Mark(TaskContextCrownSkill c, CrownUnitState target, CrownBuffKind kind, CrownHeroUpgradeCsvData upgrade)
        {
            bool protect = kind == CrownBuffKind.DeathWard;
            CrownBuffRules.Remove(target, kind);
            CrownBuffRules.AddLayer(target, new CrownUnitBuff
            {
                Kind = kind, SourceActorId = c.Unit.Id, SourcePlayer = c.Unit.Owner, SourceId = c.Skill.Id,
                ExpiresAtSourceTurnStart = protect,
                ExpiresOnOwnTurn = CrownBuffRules.OwnTurn(c.State, c.Unit.Owner) + (protect ? 1 : 0),
                DisplayName = upgrade.DisplayName, EffectDescription = upgrade.Description, IconKey = upgrade.IconKey
            });
        }
    }

    [TaskComment("按十字范围内每名伤员自身的技能配置和科技结算免费恢复")]
    public sealed class TaskOnceCrownSkillShareRecovery : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override void OnTaskCollect() { }

        protected override EOnceState OnExecute()
        {
            var c = (TaskContextCrownSkill)TaskContext;
            int radius = checked((int)c.GetBlackBoardLongValue("AreaRadius"));
            var targets = SimplePool<List<CrownUnitState>>.Alloc();
            targets.Clear();
            try
            {
                foreach (var unit in c.State.Units)
                    if (CrownSharedRecovery.Wounded(c.State, c.Unit, unit, c.Cell, radius)) targets.Add(unit);

                CrownSkillUtility.RequestAnimation(c, presentation: CrownHitPresentationOptions.DewBlessing);
                string recovery = CrownTaskInputs.Text(c, "RecoverySkillId");
                int growth = CrownHeroRules.ModifierAmount(c.Unit, CrownTaskInputs.Text(c, "HealthModifier"), out var healthSource);
                int refund = CrownHeroRules.ModifierAmount(c.Unit, CrownTaskInputs.Text(c, "ShareModifier"));
                bool protect = CrownHeroRules.ModifierAmount(c.Unit, CrownTaskInputs.Text(c, "ProtectionModifier"), out var protectionSource) > 0;
                int healed = 0;
                // Only the free drinks share an impact. The cast and the caster's refund keep their own clocks.
                int firstDrink = c.State.Events.Count;
                int pendingDrink = c.State.PendingLog?.Entries.Count ?? -1;
                foreach (var unit in targets)
                {
                    bool ward = protect && CrownBoardRules.Footprint(unit).Contains(c.Cell);
                    var cues = ward ? CrownHitPresentationOptions.GrantWard : CrownHitPresentationOptions.None;
                    if (growth > 0 && !unit.AttributeSources.Exists(s => s.Id == "blessing:" + healthSource.Id))
                    {
                        var source = new CrownAttributeSource
                        {
                            Id = "blessing:" + healthSource.Id, Description = healthSource.DisplayName,
                            Changes = { new CrownAttributeChange { Attribute = ECrownAttribute.Hp, Multiplier = 1 + growth / 100d } }
                        };
                        CrownAttributeRules.SetTemporary(unit, source);
                        cues |= CrownHitPresentationOptions.Spring;
                    }
                    if (!CrownSharedRecovery.Recover(c.State, unit, recovery, cues)) continue;
                    ++healed;
                    if (ward)
                        CrownSharedRecovery.Mark(c, unit, CrownBuffKind.DeathWard, protectionSource);
                }
                if (healed > 1)
                    CrownBattleLog.CompleteAreaBurst(c.State, firstDrink, pendingDrink);
                if (refund > 0 && healed >= c.GetBlackBoardLongValue("ShareMinimum"))
                {
                    CrownSkillRules.Restore(c.Unit, refund);
                    CrownHealingRules.ApplySingle(c.State, c.Unit, c.Unit, checked((int)c.GetBlackBoardLongValue("ShareHp")), regeneration: true,
                        presentation: CrownHitPresentationOptions.SharedDew);
                }
                c.Resolved = targets.Count == 0 || healed > 0;
                return c.Resolved ? EOnceState.Succeeded : EOnceState.Failed;
            }
            finally { targets.Clear(); targets.CollectToPool(); }
        }
    }

    [TaskComment("恢复已消耗的移动和攻击行动，按施法者升级给予临盾及下次命中疲劳")]
    public sealed class TaskOnceCrownSkillRefreshAlly : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override void OnTaskCollect() { }

        protected override EOnceState OnExecute()
        {
            var c = (TaskContextCrownSkill)TaskContext;
            var target = c.Target;
            if (!CrownSharedRecovery.CanRefresh(c.State, c.Unit, target)) return EOnceState.Failed;
            int shield = CrownHeroRules.ModifierAmount(c.Unit, CrownTaskInputs.Text(c, "ShieldModifier"));
            var cues = CrownHitPresentationOptions.Foresight;
            if (shield > 0) cues |= CrownHitPresentationOptions.ForesightShield;
            CrownSkillUtility.RequestAnimation(c, target, presentation: cues);
            CrownSkillRecovery.RefreshAction(target);
            CrownTemporaryShieldRules.Add(c.State, target, shield, c.Skill.Id);
            if (CrownHeroRules.ModifierAmount(c.Unit, CrownTaskInputs.Text(c, "FatigueModifier"), out var fatigueSource) > 0)
                CrownSharedRecovery.Mark(c, target, CrownBuffKind.FatiguingStrike, fatigueSource);
            c.Resolved = true;
            return EOnceState.Succeeded;
        }
    }
}
