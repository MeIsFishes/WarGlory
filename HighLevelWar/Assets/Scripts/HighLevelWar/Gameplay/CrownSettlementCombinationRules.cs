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
                            CrownSettlementEffectRules.ValidateStage(stage, bonusKind: menu.BonusKind);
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
                    technology.DescribeSources(source =>
                    {
                        source.Validate();
                        if (AffectsIntervals(source))
                            foreach(var faction in technology.Factions) technologies.Add((faction, source));
                    });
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
            Action<CrownFaction,IReadOnlyList<CrownAttributeSource>,CrownUnitStats,CrownUnitStats,string> visitor,
            ECrownUnitBonusKind bonusKind = ECrownUnitBonusKind.None)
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
                        sources.Add(CrownSettlementEffectRules.BuildSource(effect,"preview:"+effect.Id,null,bonusKind));
                }
                foreach(var technology in DataApi.GetEnumerator<CrownTechnologyCsvData>())
                {
                    if(technology.Placeholder || !technology.Responses.Has(ECrownTaskResponse.Attributes))continue;
                    technology.DescribeSources(source =>
                    {
                        if(!source.Applies(unit))return;
                        source.Validate();bool relevant=AffectsIntervals(source);
                        foreach(var change in source.Changes)foreach(var effect in effects)
                            relevant|=effect.Kind==ECrownSettlementEffectKind.Attribute && effect.Filter.Matches(unit) && change.Attribute==effect.Attribute;
                        if(relevant)foreach(var faction in technology.Factions)
                            if(unit.SupportsFaction(faction))technologies.Add((faction,source));
                    });
                }
                foreach(CrownFaction faction in Enum.GetValues(typeof(CrownFaction)))
                    VisitBaselines(unit,faction,technologies,(baseline,selected)=>
                    {
                        string problem=null;
                        foreach(var source in sources)
                        {
                            if(!source.Applies(baseline))continue;
                            problem=CrownSettlementEffectRules.ApplicabilityProblem(source.Changes[0].Attribute,baseline);if(problem!=null)break;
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
                CheckPair(lower, upper, damage.DamageMin, damage.DamageMax, damage.Tags|attack.ContextTags, attackId);
                lower = ECrownAttribute.MinRange;
                upper = attack.IsHealing ? ECrownAttribute.HealRange : ECrownAttribute.MaxRange;
                CheckPair(attack.IsHealing ? null : lower, upper,
                    attack.MinRange, attack.MaxRange, attack.Tags, attackId);
            }

            void CheckPair(ECrownAttribute? lower,ECrownAttribute upper,int lowerBasis,int upperBasis,ECrownAttackTag tags,string attackId)
            {
                var low=lower.HasValue?baseline.Attribute(lower.Value).CombinationTerms(lowerBasis,tags):(Fixed:(decimal)lowerBasis,Scale:1m,Legacy:1m);
                var high=baseline.Attribute(upper).CombinationTerms(upperBasis,tags);
                decimal difference=low.Fixed*low.Scale-high.Fixed*high.Scale;
                // Minimum-change nudges can add/subtract one when the independent legacy factors differ.
                if(low.Legacy!=high.Legacy)difference+=(low.Legacy>1?1:0)+(high.Legacy<1?1:0);
                var choices=SimplePool<List<List<IntervalContribution>>>.Alloc();
                var witnesses=SimplePool<List<string>>.Alloc();
                try
                {
                    foreach(var building in buildings)
                    {
                        var options=SimplePool<List<IntervalContribution>>.Alloc();choices.Add(options);options.Add(default);
                        CrownSettlementMenuRules.VisitReachable(building.SettlementMenu,Template(building),selection=>
                        {
                            var option=new IntervalContribution();
                            foreach(var stage in selection)foreach(var effect in stage.Effects)
                            {
                                if(effect.Kind!=ECrownSettlementEffectKind.Attribute || !effect.Filter.Matches(baseline))continue;
                                bool isLow=lower.HasValue && effect.Attribute==lower.Value,isHigh=effect.Attribute==upper;
                                if(!isLow && !isHigh)continue;
                                decimal amount=(decimal)effect.Amount;
                                if(effect.Operation==ECrownSettlementEffectOperation.Flat)
                                {if(isLow)option.LowFlat+=amount;if(isHigh)option.HighFlat+=amount;}
                                else
                                {if(isLow)option.LowPercent+=amount/100m;if(isHigh)option.HighPercent+=amount/100m;}
                            }
                            options.Add(option);
                        });
                        decimal worst=0;
                        foreach(var option in options)
                            worst=Math.Max(worst,low.Scale*(option.LowFlat+low.Fixed*option.LowPercent+option.LowFlat*option.LowPercent)-
                                high.Scale*(option.HighFlat+high.Fixed*option.HighPercent+option.HighFlat*option.HighPercent));
                        difference+=worst;
                        if(worst>0)witnesses.Add(building.Id);
                    }
                    // Flat-before-percent introduces cross-building products. Bound each pair jointly;
                    // taking separate maxima is conservative and avoids exponential state enumeration.
                    for(int i=0;i<choices.Count;i++)for(int j=i+1;j<choices.Count;j++)
                    {
                        decimal worst=0;
                        foreach(var first in choices[i])foreach(var second in choices[j])
                            worst=Math.Max(worst,low.Scale*(first.LowFlat*second.LowPercent+second.LowFlat*first.LowPercent)-
                                high.Scale*(first.HighFlat*second.HighPercent+second.HighFlat*first.HighPercent));
                        difference+=worst;
                        if(worst>0)witnesses.Add(buildings[i].Id+"+"+buildings[j].Id);
                    }
                    if(difference>0)
                        throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_CombinedInterval",baseline.Id,attackId,
                            lower.HasValue?CrownAttributeRules.AttributeName(lower.Value):BbxCommon.LocApi.GetLocText("CROWN_CONSTRUCTION_FixedHealingMinRange"),
                            CrownAttributeRules.AttributeName(upper),faction,string.Join("; ",witnesses),TechnologySources(baseline,lower,upper));
                }
                finally{foreach(var options in choices)options.CollectToPool();choices.CollectToPool();witnesses.CollectToPool();}
            }
        }
        private struct IntervalContribution
        {
            public decimal LowFlat,HighFlat,LowPercent,HighPercent;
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
                // Bound every destination even if later edits connect isolated coastlines.
                int ports = 0;
                foreach (var site in buildings) if (CrownPortRules.IsPort(site)) ports++;
                int destinations = Math.Max(0, ports - 1);
                foreach (var building in buildings)
                {
                    witness = building.Id;
                    long maximumFood = 0, maximumGold = 0;
                    CrownSettlementMenuRules.VisitReachable(building.SettlementMenu, Template(building), selection =>
                    {
                        long food = 0, gold = 0;
                        foreach (var stage in selection)
                        {
                            int rate = CrownPortRules.Rate(stage);
                            gold = checked(gold + CrownPortRules.Bonus(rate, destinations, 3));
                            foreach (var effect in stage.Effects)
                            {
                                if (effect.Kind != ECrownSettlementEffectKind.Resource) continue;
                                if (effect.Resource == ECrownSettlementResource.Food) food = checked(food + (int)effect.Amount);
                                else gold = checked(gold + (int)effect.Amount);
                            }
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
                        if (!technology.Placeholder && technology.SupportsFaction(faction) &&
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
