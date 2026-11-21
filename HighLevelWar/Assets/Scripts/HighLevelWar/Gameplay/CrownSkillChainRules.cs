using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public enum ECrownSkillChainPolicy { NearestEnemy, LowestHealthOwned, LowestCurrentHealthOwned }

    public readonly struct CrownSkillChainSpec
    {
        public readonly int MaxTargets, BounceRange, BounceDecayPercent;
        public readonly ECrownSkillChainPolicy Policy;
        public bool Enabled => MaxTargets > 0;
        public bool Healing => Policy != ECrownSkillChainPolicy.NearestEnemy;
        public CrownSkillChainSpec(int maximum, int range, ECrownSkillChainPolicy policy, int bounceDecayPercent = 0)
        {
            if (maximum < 1 || range < 0 || bounceDecayPercent < 0 || bounceDecayPercent > 100 ||
                !Enum.IsDefined(typeof(ECrownSkillChainPolicy), policy) ||
                policy == ECrownSkillChainPolicy.NearestEnemy && bounceDecayPercent != 0)
                throw new ArgumentException("Invalid skill chain specification");
            MaxTargets = maximum; BounceRange = range; Policy = policy; BounceDecayPercent = bounceDecayPercent;
        }
        public double HealingScale(int hopIndex) => Math.Pow(1 - BounceDecayPercent / 100d, hopIndex);
    }

    /// <summary>Values survive a target's death and its eventual return to the unit pool.</summary>
    public readonly struct CrownSkillChainStep
    {
        public readonly int TargetId;
        public readonly CrownUnitFootprint Footprint;
        public readonly Vector2 Origin;
        public CrownSkillChainStep(CrownUnitState target, CrownUnitFootprint source)
        {
            TargetId = target.Id; Footprint = CrownBoardRules.Footprint(target);
            var center = source.Center; Origin = new Vector2(center.x, -center.y);
        }
    }

    /// <summary>Deterministic unit queries shared by preview and each authoritative chain hop.</summary>
    public static class CrownSkillChainRules
    {
        public static bool Eligible(CrownBattleState state, CrownUnitState caster, CrownUnitState candidate,
            CrownSkillChainSpec spec, bool first = false)
        {
            if (state == null || caster == null || caster.Hp <= 0 || !CrownTeamRules.IsParticipant(state,caster.Owner) || candidate == null || candidate.Hp <= 0 ||
                candidate.Owner < 0 || !CrownTeamRules.IsParticipant(state, candidate.Owner) ||
                !CrownBoardRules.UnitVisible(state, caster.Owner, candidate)) return false;
            if (spec.Policy == ECrownSkillChainPolicy.LowestCurrentHealthOwned)
                return first ? CrownTeamRules.SameTeam(state,caster.Owner,candidate.Owner) : candidate.Owner == caster.Owner;
            if (spec.Healing)
                return candidate.Owner == caster.Owner && candidate.Hp < CrownBoardRules.UnitData(candidate).Hp;
            return CrownTeamRules.IsEnemy(state, caster.Owner, candidate.Owner);
        }

        public static CrownUnitState Next(CrownBattleState state, CrownUnitState caster, CrownSkillChainSpec spec,
            CrownUnitFootprint source, ISet<int> visited)
        {
            CrownUnitState best = null;
            foreach (var candidate in state.Units)
            {
                if (visited.Contains(candidate.Id) || !Eligible(state, caster, candidate, spec) ||
                    source.DistanceTo(CrownBoardRules.Footprint(candidate)) > spec.BounceRange) continue;
                if (best == null || Compare(candidate, best, source, spec.Policy) < 0) best = candidate;
            }
            return best;
        }

        private static int Compare(CrownUnitState first, CrownUnitState second, CrownUnitFootprint source,
            ECrownSkillChainPolicy policy)
        {
            int result;
            if (policy == ECrownSkillChainPolicy.LowestHealthOwned)
            {
                long a = (long)first.Hp * CrownBoardRules.UnitData(second).Hp;
                long b = (long)second.Hp * CrownBoardRules.UnitData(first).Hp;
                result = a.CompareTo(b); if (result != 0) return result;
            }
            if (policy == ECrownSkillChainPolicy.LowestCurrentHealthOwned)
            { result = first.Hp.CompareTo(second.Hp); if (result != 0) return result; }
            var firstFootprint = CrownBoardRules.Footprint(first);
            var secondFootprint = CrownBoardRules.Footprint(second);
            result = source.DistanceTo(firstFootprint).CompareTo(source.DistanceTo(secondFootprint));
            if (result != 0) return result;
            if (policy == ECrownSkillChainPolicy.NearestEnemy)
            { result = first.Hp.CompareTo(second.Hp); if (result != 0) return result; }
            result = firstFootprint.Top.CompareTo(secondFootprint.Top); if (result != 0) return result;
            result = firstFootprint.Anchor.X.CompareTo(secondFootprint.Anchor.X);
            return result != 0 ? result : first.Id.CompareTo(second.Id);
        }

        public static void Preview(CrownBattleState state, CrownUnitState caster, CrownUnitState first,
            CrownSkillChainSpec spec, List<CrownSkillChainStep> result)
        {
            result.Clear();
            if (!spec.Enabled || !Eligible(state, caster, first, spec, first:true)) return;
            var visited = SimplePool<HashSet<int>>.Alloc(); visited.Clear();
            try
            {
                var source = CrownBoardRules.Footprint(caster); var target = first;
                while (target != null && result.Count < spec.MaxTargets)
                {
                    var step = new CrownSkillChainStep(target, source);
                    result.Add(step); visited.Add(target.Id); source = step.Footprint;
                    target = Next(state, caster, spec, source, visited);
                }
            }
            finally { visited.Clear(); visited.CollectToPool(); }
        }
    }
}
