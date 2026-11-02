using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Publication checks over reachable building states and faction-specific technology subsets.</summary>
    public static class CrownSettlementCombinationRules
    {
        public static void Validate(CrownMapDefinition map)
        {
            if (map?.Buildings == null) throw new ArgumentException("Missing settlement map");
            var buildings = SimplePool<List<CrownBuildingDefinition>>.Alloc();
            var technologies = SimplePool<List<(CrownFaction Faction, CrownAttributeSource Source)>>.Alloc();
            try
            {
                bool attributes = false;
                foreach (var building in map.Buildings)
                {
                    var menu = building.SettlementMenu;
                    var template = Template(building);
                    CrownSettlementMenuRules.ValidateStructure(menu, template);
                    if (menu == null || menu.Routes.Count == 0) continue;
                    buildings.Add(building);
                    foreach (var route in menu.Routes)
                        foreach (var stage in route.Stages)
                        {
                            CrownSettlementEffectRules.ValidateStage(stage);
                            foreach (var effect in stage.Effects)
                                attributes |= effect.Kind == ECrownSettlementEffectKind.Attribute;
                        }
                }
                ValidateIncome(map.Buildings);
                if (!attributes) return;
                foreach (var technology in DataApi.GetEnumerator<CrownTechnologyCsvData>())
                {
                    if (technology.Placeholder || !technology.Responses.Has(ECrownTaskResponse.Attributes)) continue;
                    // Describe is the existing read-only Task route; it does not research or grant the technology.
                    var source = technology.Source();
                    if (source == null) continue;
                    source.Validate();
                    if (AffectsIntervals(source)) technologies.Add((technology.Faction, source));
                }
                foreach (var unit in DataApi.GetEnumerator<CrownUnitCsvData>())
                {
                    bool matched = false;
                    foreach (var building in buildings)
                        foreach (var route in building.SettlementMenu.Routes)
                            foreach (var stage in route.Stages)
                                foreach (var effect in stage.Effects)
                                    matched |= effect.Kind == ECrownSettlementEffectKind.Attribute && effect.Filter.Matches(unit);
                    if (!matched) continue;
                    foreach (CrownFaction faction in Enum.GetValues(typeof(CrownFaction)))
                        VisitBaselines(unit, faction, technologies, (stats, selected) => ValidateIntervals(stats, faction, buildings));
                }
            }
            finally { buildings.CollectToPool(); technologies.CollectToPool(); }
        }

        private static CrownSettlementTemplateCsvData Template(CrownBuildingDefinition building)
            => string.IsNullOrEmpty(building.SettlementTemplateId) ? null :
                DataApi.GetData<CrownSettlementTemplateCsvData>(building.SettlementTemplateId);

        private static bool AffectsIntervals(CrownAttributeSource source)
        {
            foreach (var change in source.Changes)
                if (change.Attribute is ECrownAttribute.DamageMin or ECrownAttribute.DamageMax or
                    ECrownAttribute.MinRange or ECrownAttribute.MaxRange or ECrownAttribute.HealMin or
                    ECrownAttribute.HealMax or ECrownAttribute.HealRange) return true;
            return false;
        }

        private static void VisitBaselines(CrownUnitCsvData unit, CrownFaction faction,
            List<(CrownFaction Faction, CrownAttributeSource Source)> technologies, Action<CrownUnitStats,IReadOnlyList<CrownAttributeSource>> visitor)
        {
            if(!unit.SupportsFaction(faction))return;
            var candidates = SimplePool<List<CrownAttributeSource>>.Alloc();
            var selected = SimplePool<List<CrownAttributeSource>>.Alloc();
            try
            {
                foreach (var technology in technologies)
                    if (technology.Faction == faction && technology.Source.Applies(unit)) candidates.Add(technology.Source);
                Visit(0);
            }
            finally { candidates.CollectToPool(); selected.CollectToPool(); }
            void Visit(int start)
            {
                CrownAttributeRules.VisitProjection(unit, selected, stats=>visitor(stats,selected));
                for (int i = start; i < candidates.Count; i++)
                {
                    selected.Add(candidates[i]);
                    try { Visit(i + 1); }
                    finally { selected.RemoveAt(selected.Count - 1); }
                }
            }
        }

        /// <summary>Borrowed, read-only projections over the same technology subset traversal as publication.
        /// Does not research technologies, create armies or retain the visitor's projections.</summary>
        public static void VisitEffectPreviews(CrownUnitCsvData unit,IReadOnlyList<CrownSettlementEffectDefinition> effects,
            Action<CrownFaction,IReadOnlyList<CrownAttributeSource>,CrownUnitStats,CrownUnitStats,string> visitor)
        {
            if(unit==null || effects==null || visitor==null)throw new ArgumentNullException();
            var sources=SimplePool<List<CrownAttributeSource>>.Alloc();
            var technologies=SimplePool<List<(CrownFaction Faction,CrownAttributeSource Source)>>.Alloc();
            try
            {
                foreach(var effect in effects)
                {
                    CrownSettlementEffectRules.Validate(effect);
                    if(effect.Kind==ECrownSettlementEffectKind.Attribute)
                        sources.Add(CrownSettlementEffectRules.BuildSource(effect,"preview:"+effect.Id,null));
                }
                foreach(var technology in DataApi.GetEnumerator<CrownTechnologyCsvData>())
                {
                    if(technology.Placeholder || !unit.SupportsFaction(technology.Faction) || !technology.Responses.Has(ECrownTaskResponse.Attributes))continue;
                    var source=technology.Source();if(source==null || !source.Applies(unit))continue;
                    source.Validate();bool relevant=AffectsIntervals(source);
                    foreach(var change in source.Changes)foreach(var effect in effects)
                        relevant|=effect.Kind==ECrownSettlementEffectKind.Attribute && effect.Filter.Matches(unit) && change.Attribute==effect.Attribute;
                    if(relevant)technologies.Add((technology.Faction,source));
                }
                foreach(CrownFaction faction in Enum.GetValues(typeof(CrownFaction)))
                    VisitBaselines(unit,faction,technologies,(baseline,selected)=>
                    {
                        string problem=null;
                        foreach(var effect in effects)
                        {
                            if(effect.Kind!=ECrownSettlementEffectKind.Attribute || !effect.Filter.Matches(baseline))continue;
                            problem=CrownSettlementEffectRules.ApplicabilityProblem(effect.Attribute,baseline);if(problem!=null)break;
                        }
                        if(problem==null)
                            try{CrownAttributeRules.ValidateAdditionalSources(baseline,sources);}
                            catch(ArgumentException error){problem=error.Message;}
                        CrownAttributeRules.VisitProjection(baseline,sources,after=>visitor(faction,selected,baseline,after,problem));
                    });
            }
            finally{sources.CollectToPool();technologies.CollectToPool();}
        }

        private static void ValidateIntervals(CrownUnitStats baseline, CrownFaction faction, List<CrownBuildingDefinition> buildings)
        {
            foreach (var attackId in baseline.AttackIds)
            {
                var attack = DataApi.GetData<CrownAttackCsvData>(attackId)
                    ?? throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_AttackMissing", attackId);
                var lower = attack.IsHealing ? ECrownAttribute.HealMin : ECrownAttribute.DamageMin;
                var upper = attack.IsHealing ? ECrownAttribute.HealMax : ECrownAttribute.DamageMax;
                var damage=attack.DamageBasis;
                CheckPair(lower, upper, baseline.Attribute(lower).Value(0, 1, damage.DamageMin,damage.Tags),
                    baseline.Attribute(upper).Value(0, 1, damage.DamageMax,damage.Tags), attackId);
                lower = ECrownAttribute.MinRange;
                upper = attack.IsHealing ? ECrownAttribute.HealRange : ECrownAttribute.MaxRange;
                CheckPair(attack.IsHealing ? null : lower, upper,
                    attack.IsHealing ? attack.MinRange : baseline.Attribute(lower).Value(1, 1, attack.MinRange,attack.Tags),
                    baseline.Attribute(upper).Value(1, 1, attack.MaxRange,attack.Tags), attackId);
            }

            void CheckPair(ECrownAttribute? lower, ECrownAttribute upper, int baseLower, int baseUpper, string attackId)
            {
                decimal difference = (decimal)baseLower - baseUpper;
                var witnesses = SimplePool<List<string>>.Alloc();
                try
                {
                    foreach (var building in buildings)
                    {
                        decimal worst = 0; // An absent/captured/demolished building contributes nothing.
                        string witness = null;
                        CrownSettlementMenuRules.VisitReachable(building.SettlementMenu, Template(building), selection =>
                        {
                            decimal delta = 0;
                            foreach (var stage in selection)
                                foreach (var effect in stage.Effects)
                                {
                                    if (effect.Kind != ECrownSettlementEffectKind.Attribute || !effect.Filter.Matches(baseline)) continue;
                                    int sign = effect.Attribute == lower ? 1 : effect.Attribute == upper ? -1 : 0;
                                    if (sign == 0) continue;
                                    int value = sign > 0 ? baseLower : baseUpper;
                                    decimal contribution = effect.Operation == ECrownSettlementEffectOperation.Flat ?
                                        (decimal)effect.Amount : value * ((decimal)(1 + effect.Amount / 100) - 1m);
                                    delta += sign * contribution;
                                }
                            if (delta <= worst) return;
                            worst = delta;
                            witness = building.Id + "[" + string.Join(",", StageIds(selection)) + "]";
                        });
                        difference += worst;
                        if (witness != null) witnesses.Add(witness);
                    }
                    // Rounding and equal clamps are monotone. This sufficient bound deliberately rejects
                    // fractional boundary cases instead of silently repairing or allowing a reversed range.
                    if (difference > 0)
                        throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_CombinedInterval", baseline.Id, attackId,
                            lower.HasValue ? CrownAttributeRules.AttributeName(lower.Value) : BbxCommon.LocApi.GetLocText("CROWN_CONSTRUCTION_FixedHealingMinRange"),
                            CrownAttributeRules.AttributeName(upper), faction, string.Join("; ", witnesses), TechnologySources(baseline, lower, upper));
                }
                finally { witnesses.CollectToPool(); }
            }
        }

        private static IEnumerable<string> StageIds(IReadOnlyList<CrownSettlementStageDefinition> stages)
        {
            foreach (var stage in stages) yield return stage.Id;
        }

        private static string TechnologySources(CrownUnitStats baseline, ECrownAttribute? lower, ECrownAttribute upper)
        {
            var names = SimplePool<List<string>>.Alloc();
            try
            {
                if (lower.HasValue) Add(lower.Value);
                Add(upper);
                return names.Count == 0 ? BbxCommon.LocApi.GetLocText("CROWN_CONSTRUCTION_NoTechnology") : string.Join(", ", names);
            }
            finally { names.CollectToPool(); }
            void Add(ECrownAttribute attribute)
            {
                foreach (var modifier in baseline.Attribute(attribute).Modifiers)
                    if (modifier.Layer == ECrownAttributeLayer.Legacy && !names.Contains(modifier.Source)) names.Add(modifier.Source);
            }
        }

        private static void ValidateIncome(List<CrownBuildingDefinition> buildings)
        {
            var extra = SimplePool<List<(long Food, long Gold)>>.Alloc();
            var candidates = SimplePool<List<CrownTechnologyCsvData>>.Alloc();
            var selected = SimplePool<List<CrownTechnologyCsvData>>.Alloc();
            string witness = "";
            try
            {
                foreach (var building in buildings)
                {
                    witness = building.Id;
                    long maximumFood = 0, maximumGold = 0;
                    CrownSettlementMenuRules.VisitReachable(building.SettlementMenu, Template(building), selection =>
                    {
                        long food = 0, gold = 0;
                        foreach (var stage in selection)
                            foreach (var effect in stage.Effects)
                            {
                                if (effect.Kind != ECrownSettlementEffectKind.Resource) continue;
                                if (effect.Resource == ECrownSettlementResource.Food) food = checked(food + (int)effect.Amount);
                                else gold = checked(gold + (int)effect.Amount);
                            }
                        maximumFood = Math.Max(maximumFood, food);
                        maximumGold = Math.Max(maximumGold, gold);
                    });
                    extra.Add((maximumFood, maximumGold));
                }
                foreach (CrownFaction faction in Enum.GetValues(typeof(CrownFaction)))
                {
                    candidates.Clear();
                    foreach (var technology in DataApi.GetEnumerator<CrownTechnologyCsvData>())
                        if (!technology.Placeholder && technology.Faction == faction &&
                            (technology.Responses.Has(ECrownTaskResponse.GlobalIncome) || technology.Responses.Has(ECrownTaskResponse.VillageIncome)))
                            candidates.Add(technology);
                    Visit(0);
                }
            }
            catch (OverflowException) { throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_CombinedIncome", witness); }
            finally { extra.CollectToPool(); candidates.CollectToPool(); selected.CollectToPool(); }

            void Visit(int start)
            {
                // Tech subsets preserve branches and diminishing multipliers; different factions never mix.
                witness = string.Join(",", selected.ConvertAll(t => t.Id));
                var global = CrownEconomyRules.ProjectGlobalIncome(selected);
                long totalFood = global.Food, totalGold = global.Gold;
                for (int i = 0; i < buildings.Count; i++)
                {
                    var building = buildings[i];witness = building.Id;
                    long maximumFood = 0, maximumGold = 0;
                    for (int prosperity = 0; prosperity <= 3; prosperity++)
                    {
                        var income = CrownEconomyRules.ProjectBuildingIncome(building, 3, prosperity, selected);
                        maximumFood = Math.Max(maximumFood, checked(income.Food + extra[i].Food));
                        maximumGold = Math.Max(maximumGold, checked(income.Gold + extra[i].Gold));
                    }
                    if (building.SpawnPoint)
                    {
                        // Active spawn replaces the village and its menu; a closed slot retains both.
                        var headquarters = CrownEconomyRules.HeadquartersIncome(3);
                        maximumFood = Math.Max(maximumFood, headquarters.Food);
                        maximumGold = Math.Max(maximumGold, headquarters.Gold);
                    }
                    totalFood = checked(totalFood + maximumFood);totalGold = checked(totalGold + maximumGold);
                    // Conservatively allow one owner to hold every site, with each at its greatest yield.
                    if (totalFood > int.MaxValue || totalGold > int.MaxValue)
                        throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_CombinedIncome", witness);
                }
                for (int i = start; i < candidates.Count; i++)
                {
                    selected.Add(candidates[i]);
                    try { Visit(i + 1); }
                    finally { selected.RemoveAt(selected.Count - 1); }
                }
            }
        }
    }
}
