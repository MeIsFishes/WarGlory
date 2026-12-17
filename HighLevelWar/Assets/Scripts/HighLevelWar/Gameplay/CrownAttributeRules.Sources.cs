using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static partial class CrownAttributeRules
    {
        /// <summary>Replace one namespace as a single transaction, without healing existing units.</summary>
        public static void ReplacePermanentSources(CrownBattleState state, int player, string sourcePrefix,
            IReadOnlyList<CrownAttributeSource> sources)
        {
            if (state == null || player < 0 || player >= state.Armies.Length || sources == null ||
                string.IsNullOrWhiteSpace(sourcePrefix) || sourcePrefix.Length < 3 ||
                !sourcePrefix.EndsWith(":", StringComparison.Ordinal) || sourcePrefix[0] == ':')
                throw new ArgumentException("Invalid attribute source-set input");
            var army = state.Armies[player] ?? throw new ArgumentException("Missing source-set owner");
            if (army.Progression.AttributeSources == null) throw new ArgumentException("Missing army attribute sources");
            var replacement = new List<CrownAttributeSource>(army.Progression.AttributeSources.Count + sources.Count);
            foreach (var existing in army.Progression.AttributeSources)
            {
                if (existing == null || existing.Id == null) throw new ArgumentException("Invalid attribute source");
                if (!existing.Id.StartsWith(sourcePrefix, StringComparison.Ordinal)) replacement.Add(existing);
            }
            foreach (var source in sources)
            {
                if (source == null || source.Id == null || source.Id.Length <= sourcePrefix.Length ||
                    !source.Id.StartsWith(sourcePrefix, StringComparison.Ordinal))
                    throw new ArgumentException("Source is outside the requested namespace");
                source.Validate();
                replacement.Add(source.Copy());
            }
            ValidateSources(replacement);

            // An explicit inclusion list is a hard filter even for tag grants. Consider both
            // removed and new sources so narrowing a filter cannot leave stale projections.
            var ids = SimplePool<HashSet<string>>.Alloc();
            bool allTypes = false;
            void Include(CrownAttributeSource source)
            {
                if (source.IncludedUnitIds == null || source.IncludedUnitIds.Length == 0) allTypes = true;
                else ids.UnionWith(source.IncludedUnitIds);
            }

            // Prepare every affected projection before changing the authority or current HP/shield.
            var affected = SimplePool<List<CrownUnitState>>.Alloc();
            var projections = SimplePool<List<CrownUnitStats>>.Alloc();
            try
            {
                foreach (var old in army.Progression.AttributeSources)
                    if (old.Id.StartsWith(sourcePrefix, StringComparison.Ordinal)) Include(old);
                for (int i = 0; i < sources.Count; i++) Include(sources[i]);
                foreach (var unit in state.Units)
                {
                    if (unit.Owner != player || !allTypes && !ids.Contains(unit.UnitId)) continue;
                    var data = DataApi.GetData<CrownUnitCsvData>(unit.UnitId)
                        ?? throw new ArgumentException("Missing unit: " + unit.UnitId);
                    if (unit.AttributeSources == null) throw new ArgumentException("Missing unit attribute sources");
                    var projection = SimplePool<CrownUnitStats>.Alloc();
                    projections.Add(projection); // Retain ownership even if rebuilding or validation throws.
                    Rebuild(projection,data,army,unit.AttributeSources,replacement,unit);
                    ValidateSettlementRanges(projection);
                    affected.Add(unit);
                }
                // Include recruitable types with no current instances, so later recruitment is safe.
                var candidate = SimplePool<CrownUnitStats>.Alloc();
                try
                {
                    if (allTypes)
                    {
                        foreach (var data in DataApi.GetEnumerator<CrownUnitCsvData>()) ValidateType(data);
                    }
                    else foreach (var id in ids)
                    {
                        var data = DataApi.GetData<CrownUnitCsvData>(id);
                        if (data != null) ValidateType(data);
                    }
                    void ValidateType(CrownUnitCsvData data)
                    {
                        Rebuild(candidate, data, army, null, replacement);
                        ValidateSettlementRanges(candidate);
                    }
                }
                finally { candidate.Clear(); SimplePool<CrownUnitStats>.Collect(candidate); }

                army.Progression.AttributeSources = replacement;
                var cache = army.Progression.AttributeCache;
                if (allTypes) cache?.Clear();
                else if (cache != null) foreach (var id in ids) cache.Remove(id);
                for (int i = 0; i < affected.Count; i++)
                {
                    var unit = affected[i];
                    unit.Attributes ??= new CrownUnitStats();
                    unit.Attributes.CopyFrom(projections[i]);
                    unit.AttributeArmy = army;
                    unit.AttributesReady = true;
                    ClampCurrent(unit);
                }
            }
            finally
            {
                foreach (var projection in projections)
                {
                    projection.Clear();
                    SimplePool<CrownUnitStats>.Collect(projection);
                }
                ids.Clear(); ids.CollectToPool();
                affected.CollectToPool(); projections.CollectToPool();
            }
            CrownResourceRules.Changed(state);
        }

        private static void ClampCurrent(CrownUnitState unit)
        {
            if (unit.Hp <= 0) return;
            unit.Hp = Math.Min(unit.Hp, unit.Attributes.Hp);
            unit.Shield = Math.Min(unit.Shield, checked(unit.Attributes.Shield+unit.GrantedShieldRemaining));
            unit.Sp = Math.Min(unit.Sp, unit.Attributes.SpMax);
        }

        private static bool HasSettlementSources(List<CrownAttributeSource> sources)
        {
            if (sources == null) return false;
            foreach (var source in sources)
                if (source.Layer == ECrownAttributeLayer.Settlement) return true;
            return false;
        }

        /// <summary>Validate a proposed addition without changing a battle or retaining the projection.</summary>
        public static void ValidateAdditionalSources(ICrownUnitStats baseline, IReadOnlyList<CrownAttributeSource> sources)
            => VisitProjection(baseline, sources, ValidateSettlementRanges);

        // The visitor borrows the projection; it must not retain or mutate it.
        internal static void VisitProjection(ICrownUnitStats baseline, IReadOnlyList<CrownAttributeSource> sources,
            Action<CrownUnitStats> visitor)
        {
            if (baseline == null || sources == null || visitor == null) throw new ArgumentException("Missing attribute projection input");
            var projection = SimplePool<CrownUnitStats>.Alloc();
            try
            {
                if (baseline is CrownUnitStats stats) projection.CopyFrom(stats);
                else projection.Reset(baseline);
                foreach (var source in sources) { source.Validate(); projection.Add(source); }
                visitor(projection);
            }
            finally { projection.Clear(); SimplePool<CrownUnitStats>.Collect(projection); }
        }

        private static void ValidateProjection(CrownUnitCsvData data, CrownArmyState army,
            List<CrownAttributeSource> temporary, List<CrownAttributeSource> permanent = null)
        {
            if (data == null) throw new ArgumentException("Missing unit attribute definition");
            var projection = SimplePool<CrownUnitStats>.Alloc();
            try
            {
                Rebuild(projection, data, army, temporary, permanent);
                ValidateSettlementRanges(projection);
            }
            finally { projection.Clear(); SimplePool<CrownUnitStats>.Collect(projection); }
        }

        private static void ValidateSettlementRanges(CrownUnitStats stats)
        {
            bool hasSettlement = false;
            for(int i=0;i<(int)ECrownAttribute.Count && !hasSettlement;i++)
            {
                var key=(ECrownAttribute)i;
                if(!stats.HasModifiers(key))continue;
                foreach (var modifier in stats.Attribute(key).Modifiers)
                    if (modifier.Layer == ECrownAttributeLayer.Settlement) { hasSettlement = true; break; }
            }
            if (!hasSettlement) return; // Preserve pre-existing technology and temporary-effect semantics.
            foreach (var id in stats.AttackIds)
            {
                var attack = DataApi.GetData<CrownAttackCsvData>(id)
                    ?? throw new ArgumentException("Missing attack: " + id);
                var min = attack.IsHealing ? ECrownAttribute.HealMin : ECrownAttribute.DamageMin;
                if(!attack.IsHealing && stats.ValueOf(ECrownAttribute.Strikes,1,attack.Strikes,attack.Tags)>CrownSettlementAttributeInfo.MaximumAttackCount)
                    throw new ArgumentException(LocApi.GetLocText("CROWN_CONSTRUCTION_StrikeLimit",stats.Id,id,CrownSettlementAttributeInfo.MaximumAttackCount));
                var max = attack.IsHealing ? ECrownAttribute.HealMax : ECrownAttribute.DamageMax;
                var damage=attack.DamageBasis;
                if (stats.ValueOf(min,0,damage.DamageMin,damage.Tags|attack.ContextTags) > stats.ValueOf(max,0,damage.DamageMax,damage.Tags|attack.ContextTags))
                    throw new ArgumentException("Settlement effect reverses damage/healing interval: " + stats.Id + "/" + id);
                int minRange = attack.IsHealing ? attack.MinRange : stats.ValueOf(ECrownAttribute.MinRange,1,attack.MinRange,attack.Tags);
                int maxRange = stats.ValueOf(attack.IsHealing ? ECrownAttribute.HealRange : ECrownAttribute.MaxRange,1,attack.MaxRange,attack.Tags);
                if (minRange > maxRange)
                    throw new ArgumentException("Settlement effect reverses range interval: " + stats.Id + "/" + id);
            }
        }
    }
}
