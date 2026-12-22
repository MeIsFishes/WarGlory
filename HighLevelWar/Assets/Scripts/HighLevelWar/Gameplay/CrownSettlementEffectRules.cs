using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Authoring validation and Task-backed effects of the current completed building stages.</summary>
    public static class CrownSettlementEffectRules
    {
        internal static void FireBuildingShots(CrownBattleState state)
        {
            int owner = state.CurrentPlayer;
            var army = state.Armies[owner];
            foreach (var site in CrownBoardRules.Map(state).Buildings)
            {
                var building=CrownBoardRules.Building(state,site.Id);
                if (building?.Owner != owner) continue;
                string attackId=AttackId(state,site,owner,true,building.CompletedConstruction);
                if (string.IsNullOrEmpty(attackId)) continue;
                var attack = new CrownAttackProfile(army, attackId);
                int minRange = attack.MinRange, maxRange = attack.MaxRange;
                CrownUnitState target = null;
                uint count = 0;
                foreach (var unit in state.Units)
                {
                    if (unit.Hp <= 0 || !CrownTeamRules.IsEnemy(state, owner, unit.Owner)) continue;
                    var footprint = CrownBoardRules.Footprint(unit);
                    if (!CrownAttackRules.InRange(footprint.DistanceTo(site), minRange, maxRange)) continue;
                    // Reservoir sampling gives each unit one chance regardless of its footprint size.
                    if (++count == 1 || CrownCombatRules.NextRandom(state, count) == 0) target = unit;
                }
                if (target == null) continue;
                CrownCombatRules.ApplyBuildingAttack(state, site, owner, target, attack);
            }
        }

        internal static string AttackId(CrownBattleState state, CrownBuildingDefinition site, int owner, bool includeTechnology,
            IReadOnlyList<CrownSettlementBuiltStage> completed=null)
        {
            if (owner < -1 || owner >= state.Armies.Length) return null;
            if (site.Headquarters) return owner<0?null:CrownHeadquartersCsvData.Get(state.Armies[owner].Info.Faction).AttackId;
            if(completed!=null)
                foreach(var built in completed)
                {
                    string attack=CrownSettlementConstructionRules.CompletedVisual(site,built)?.SettlementAttackId;
                    if(!string.IsNullOrEmpty(attack))return attack;
                }
            string baseAttack=CrownSettlementConstructionRules.Template(site)?.SettlementAttackId;
            if(!string.IsNullOrEmpty(baseAttack))return baseAttack;
            return owner>=0 && includeTechnology ? CrownTechnologyRules.Capability(state, owner, null, "SettlementAttack")?.AttackId : null;
        }

        private static readonly ECrownUnitTag m_KnownTags = BuildKnownTags();
        private static ECrownUnitTag BuildKnownTags()
        {
            ECrownUnitTag result = 0;
            foreach (ECrownUnitTag tag in Enum.GetValues(typeof(ECrownUnitTag))) result |= tag;
            return result;
        }

        public static void Validate(CrownSettlementEffectDefinition effect)
        {
            if (effect == null) throw Error("CROWN_CONSTRUCTION_EffectMissing");
            CrownSettlementMenuRules.ValidateId(effect.Id);
            if (!Enum.IsDefined(typeof(ECrownSettlementEffectKind), effect.Kind) ||
                !Enum.IsDefined(typeof(ECrownSettlementEffectOperation), effect.Operation) ||
                double.IsNaN(effect.Amount) || double.IsInfinity(effect.Amount))
                throw Error("CROWN_CONSTRUCTION_EffectValue", effect.Id);
            if (effect.Kind == ECrownSettlementEffectKind.Resource)
            {
                if (!Enum.IsDefined(typeof(ECrownSettlementResource), effect.Resource) ||
                    effect.Operation != ECrownSettlementEffectOperation.Flat || effect.Amount < 0 || effect.Amount > int.MaxValue ||
                    Math.Truncate(effect.Amount) != effect.Amount)
                    throw Error("CROWN_CONSTRUCTION_EffectValue", effect.Id);
                return;
            }
            if (!Enum.IsDefined(typeof(ECrownAttribute), effect.Attribute) || effect.Attribute == ECrownAttribute.Count ||
                effect.Operation == ECrownSettlementEffectOperation.Flat &&
                    (effect.Amount < 0 || effect.Amount > int.MaxValue || Math.Truncate(effect.Amount) != effect.Amount) ||
                effect.Operation == ECrownSettlementEffectOperation.Percent && (effect.Amount < -100 || effect.Amount > 9900))
                throw Error("CROWN_CONSTRUCTION_EffectValue", effect.Id);
            var filter = effect.Filter;
            if (filter == null || ((filter.AllTags | filter.AnyTags | filter.ExcludedTags) & ~m_KnownTags) != 0)
                throw Error("CROWN_CONSTRUCTION_EffectFilter", effect.Id);
            ValidateUnitIds(filter.IncludedUnitIds, effect.Id);
            ValidateUnitIds(filter.ExcludedUnitIds, effect.Id);
        }

        private static void ValidateUnitIds(string[] ids, string effectId)
        {
            if (ids == null) return; // Older or empty filters impose no identity restriction.
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in ids)
                if (string.IsNullOrWhiteSpace(id) || !seen.Add(id) || DataApi.GetData<CrownUnitCsvData>(id) == null)
                    throw Error("CROWN_CONSTRUCTION_EffectFilter", effectId);
        }

        public static CrownAttributeSource BuildSource(CrownSettlementEffectDefinition effect, string sourceId, string description,
            ECrownUnitBonusKind bonusKind = ECrownUnitBonusKind.None)
        {
            Validate(effect);
            if (effect.Kind != ECrownSettlementEffectKind.Attribute) throw Error("CROWN_CONSTRUCTION_EffectValue", effect.Id);
            var filter = effect.Filter;
            var source = new CrownAttributeSource
            {
                Id = sourceId, Description = description, Layer = ECrownAttributeLayer.Settlement,
                // The whole army receives the source. Only ordinary damage attacks consume the forge bonus.
                AttackExcludedTags = bonusKind == ECrownUnitBonusKind.Attack
                    ? ECrownAttackTag.Healing | ECrownAttackTag.Skill : ECrownAttackTag.None,
                AllTags = filter.AllTags, AnyTags = filter.AnyTags, ExcludedTags = filter.ExcludedTags,
                IncludedUnitIds = filter.IncludedUnitIds == null ? Array.Empty<string>() : (string[])filter.IncludedUnitIds.Clone(),
                ExcludedUnitIds = filter.ExcludedUnitIds == null ? Array.Empty<string>() : (string[])filter.ExcludedUnitIds.Clone()
            };
            source.Changes.Add(new CrownAttributeChange
            {
                Attribute = effect.Attribute,
                Flat = effect.Operation == ECrownSettlementEffectOperation.Flat ? (int)effect.Amount : 0,
                Multiplier = effect.Operation == ECrownSettlementEffectOperation.Percent ? 1 + effect.Amount / 100 : 1
            });
            source.Validate();
            return source;
        }

        public static string ApplicabilityProblem(ECrownAttribute attribute, ICrownUnitStats unit)
        {
            if (!Enum.IsDefined(typeof(ECrownAttribute), attribute) || attribute == ECrownAttribute.Count)
                return BbxCommon.LocApi.GetLocText("CROWN_CONSTRUCTION_EffectValue", attribute);
            bool attack = false, healing = false, scatter = false;
            foreach (var id in unit.AttackIds)
            {
                var data = DataApi.GetData<CrownAttackCsvData>(id);
                if (data == null) return BbxCommon.LocApi.GetLocText("CROWN_CONSTRUCTION_AttackMissing", id);
                if (data.IsHealing) healing = true;
                else { attack = true; scatter |= data.Scatter; }
            }
            bool supported = attribute switch
            {
                ECrownAttribute.Shield => unit.Shield > 0,
                ECrownAttribute.HealMin or ECrownAttribute.HealMax or ECrownAttribute.HealRange => healing,
                ECrownAttribute.ScatterCount => scatter,
                ECrownAttribute.DamageMin or ECrownAttribute.DamageMax or ECrownAttribute.Strikes or
                ECrownAttribute.MinRange or ECrownAttribute.MaxRange or
                ECrownAttribute.ArmorPenetration or ECrownAttribute.AntiCavalryOrFlying or ECrownAttribute.AntiArcher or
                ECrownAttribute.AntiArcherOrMage or ECrownAttribute.AntiMage => attack,
                _ => true
            };
            return supported ? null : BbxCommon.LocApi.GetLocText("CROWN_CONSTRUCTION_EffectNotApplicable", unit.DisplayName, CrownAttributeRules.AttributeName(attribute));
        }

        public static void ValidateStage(CrownSettlementStageDefinition stage, IEnumerable<ICrownUnitStats> candidates = null,
            ECrownUnitBonusKind bonusKind = ECrownUnitBonusKind.None)
        {
            if (stage?.Effects == null) throw Error("CROWN_CONSTRUCTION_EffectMissing");
            var sources = SimplePool<List<CrownAttributeSource>>.Alloc();
            try
            {
                var ids = new HashSet<string>(StringComparer.Ordinal);
                long food = 0, gold = 0;
                foreach (var effect in stage.Effects)
                {
                    Validate(effect);
                    if (!ids.Add(effect.Id)) throw Error("CROWN_CONSTRUCTION_DuplicateId", effect.Id);
                    if (effect.Kind == ECrownSettlementEffectKind.Resource)
                    {
                        if (effect.Resource == ECrownSettlementResource.Food) food = checked(food + (int)effect.Amount);
                        else gold = checked(gold + (int)effect.Amount);
                        if (food > int.MaxValue || gold > int.MaxValue) throw Error("CROWN_CONSTRUCTION_IncomeOverflow", stage.Name);
                    }
                    else sources.Add(BuildSource(effect, "validation:" + effect.Id, null, bonusKind));
                }
                if (sources.Count == 0) return;
                var matched = new bool[sources.Count];
                foreach (var unit in candidates ?? DataApi.GetEnumerator<CrownUnitCsvData>())
                {
                    for (int i = 0; i < sources.Count; i++)
                    {
                        if (!sources[i].Applies(unit)) continue;
                        matched[i] = true;
                        string problem = ApplicabilityProblem(sources[i].Changes[0].Attribute, unit);
                        if (problem != null) throw new ArgumentException(stage.Name + ": " + problem);
                    }
                    CrownAttributeRules.ValidateAdditionalSources(unit, sources);
                }
                for (int i = 0; i < matched.Length; i++)
                    if (!matched[i]) throw Error("CROWN_CONSTRUCTION_NoMatchingUnits", stage.Name, sources[i].Id);
            }
            finally { sources.CollectToPool(); }
        }

        internal static string SourcePrefix(string buildingId)
        {
            CrownSettlementMenuRules.ValidateId(buildingId);
            return "settlement:"+buildingId+":";
        }

        public static void ReplaceBuildingSources(CrownBattleState state,CrownBuildingState building,
            CrownBuildingDefinition definition,IReadOnlyList<CrownSettlementBuiltStage> completed)
        {
            if(state==null || building==null || definition==null || definition.Id!=building.Id ||
                building.Owner<0 || building.Owner>=state.Armies.Length || completed==null)
                throw Error("CROWN_CONSTRUCTION_TargetMissing");
            var sources=SimplePool<List<CrownAttributeSource>>.Alloc();
            try
            {
                string prefix=SourcePrefix(building.Id);
                CollectBuildingSources(definition,completed,sources);
                ApplySources(state,building.Owner,prefix,sources);
            }
            finally{sources.CollectToPool();}
        }
        private static void CollectBuildingSources(CrownBuildingDefinition definition,IReadOnlyList<CrownSettlementBuiltStage> completed,List<CrownAttributeSource> sources)
        {
            string prefix=SourcePrefix(definition.Id);
            foreach(var built in completed)
            {
                var stage=CrownSettlementConstructionRules.Stage(definition,built.StageId,out var route);
                if(stage==null || route.Id!=built.RouteId)throw Error("CROWN_CONSTRUCTION_ConstructionState",definition.Id);
                foreach(var effect in stage.Effects)
                    if(effect.Kind==ECrownSettlementEffectKind.Attribute)
                    {
                        sources.Add(BuildSource(effect,prefix+route.Id+":"+effect.Id,
                            LocApi.GetLocText(definition.Name)+" / "+stage.DisplayName,definition.SettlementMenu.BonusKind));
                    }
            }
        }
        // Validation never repairs authoritative sources. Descriptions can differ after a language change.
        public static void ValidateBuildingSources(CrownBattleState state,CrownBuildingState building,CrownBuildingDefinition definition)
        {
            var expected=SimplePool<List<CrownAttributeSource>>.Alloc();
            var found=SimplePool<HashSet<string>>.Alloc();
            try
            {
                CollectBuildingSources(definition,building.CompletedConstruction,expected);
                string prefix=SourcePrefix(building.Id);
                for(int player=0;player<state.Armies.Length;player++)
                {
                    var sources=state.Armies[player]?.Progression.AttributeSources;
                    if(sources==null)throw Error("CROWN_CONSTRUCTION_ConstructionSources",building.Id);
                    foreach(var actual in sources)
                    {
                        if(actual?.Id==null || !actual.Id.StartsWith(prefix,StringComparison.Ordinal))continue;
                        var wanted=expected.Find(source=>source.Id==actual.Id);
                        if(player!=building.Owner || wanted==null || !found.Add(actual.Id) || !SameSource(wanted,actual))
                            throw Error("CROWN_CONSTRUCTION_ConstructionSources",building.Id);
                    }
                }
                if(found.Count!=expected.Count)throw Error("CROWN_CONSTRUCTION_ConstructionSources",building.Id);
            }
            finally{expected.CollectToPool();found.CollectToPool();}
        }
        private static bool SameSource(CrownAttributeSource a,CrownAttributeSource b)
        {
            if(a.MinimumBaseMove!=b.MinimumBaseMove || a.MinimumBaseArmor!=b.MinimumBaseArmor || a.Layer!=b.Layer || a.AllTags!=b.AllTags || a.AnyTags!=b.AnyTags || a.ExcludedTags!=b.ExcludedTags ||
                a.AttackAllTags!=b.AttackAllTags || a.AttackAnyTags!=b.AttackAnyTags || a.AttackExcludedTags!=b.AttackExcludedTags ||
                (a.UnitId??"")!=(b.UnitId??"") || (a.ExcludedUnitId??"")!=(b.ExcludedUnitId??"") ||
                (a.Duration??"")!=(b.Duration??"") ||
                !SameIds(a.AnyUnitIds,b.AnyUnitIds) || !SameIds(a.IncludedUnitIds,b.IncludedUnitIds) || !SameIds(a.ExcludedUnitIds,b.ExcludedUnitIds) ||
                (a.RollRules?.Length??0)!=(b.RollRules?.Length??0) ||
                (a.IncomingRollRules?.Length??0)!=(b.IncomingRollRules?.Length??0) ||
                b.Changes==null || a.Changes.Count!=b.Changes.Count)return false;
            if(a.RollRules!=null)foreach(var rule in a.RollRules)
            {
                bool equal=false;
                if(b.RollRules!=null)foreach(var actual in b.RollRules)
                    if(rule.SameAs(actual)){equal=true;break;}
                if(!equal)return false;
            }
            if(a.IncomingRollRules!=null)foreach(var rule in a.IncomingRollRules)
            {
                bool equal=false;
                if(b.IncomingRollRules!=null)foreach(var actual in b.IncomingRollRules)
                    if(rule.SameAs(actual)){equal=true;break;}
                if(!equal)return false;
            }
            foreach(var change in a.Changes)
            {
                bool equal=false;
                foreach(var actual in b.Changes)if(change.Attribute==actual.Attribute && change.Flat==actual.Flat && change.Multiplier.Equals(actual.Multiplier))equal=true;
                if(!equal)return false;
            }
            return true;
        }
        private static bool SameIds(string[] a,string[] b)
        {
            int count=a?.Length??0;if(count!=(b?.Length??0))return false;
            if(count==0)return true;
            var ids=SimplePool<HashSet<string>>.Alloc();
            try
            {
                foreach(string id in a)if(!ids.Add(id))return false;
                foreach(string id in b)if(!ids.Remove(id))return false;
                return ids.Count==0;
            }
            finally{ids.CollectToPool();}
        }

        public static void RemoveBuildingSources(CrownBattleState state,int owner,string buildingId)
        {
            if(owner<0)return;
            ApplySources(state,owner,SourcePrefix(buildingId),Array.Empty<CrownAttributeSource>());
        }

        private static void ApplySources(CrownBattleState state,int owner,string prefix,IReadOnlyList<CrownAttributeSource> sources)
        {
            ValidateExecutionGraph("CrownAttributeSourceSet",typeof(TaskContextCrownAttributeSourceSet));
            var context=TaskApi.CreateContext<TaskContextCrownAttributeSourceSet>();
            try
            {
                context.State=state;context.Player=owner;context.SourcePrefix=prefix;context.Sources=sources;
                if(TaskApi.RunImmediate("CrownAttributeSourceSet",context)!=ETaskRunState.Succeeded)
                    throw Error("CROWN_CONSTRUCTION_EffectExecution");
            }
            finally{context.CollectToPool();}
        }

        // Both live settlement and last-observed projections supply their own explicit stage list.
        public static CrownEconomyRules.BuildingYield Income(int owner,CrownBuildingDefinition definition,
            IReadOnlyList<CrownSettlementBuiltStage> completed,bool preview=true,CrownBattleState state=null,int prosperity=0)
        {
            if(owner<0 || definition.Headquarters || completed==null || completed.Count==0)
                return new CrownEconomyRules.BuildingYield(0,0);
            long food=0,gold=0;
            foreach(var built in completed)
            {
                var stage=CrownSettlementConstructionRules.Stage(definition,built.StageId,out var route);
                if(stage==null || route.Id!=built.RouteId)throw Error("CROWN_CONSTRUCTION_ConstructionState",definition.Id);
                int rate=CrownPortRules.Rate(stage);
                if(rate>0 && state!=null)
                    gold=checked(gold+CrownPortRules.Bonus(rate,CrownPortRules.Connections(state,definition),prosperity));
                foreach(var effect in stage.Effects)
                {
                    if(effect.Kind!=ECrownSettlementEffectKind.Resource)continue;
                    Validate(effect);
                    if(effect.Resource==ECrownSettlementResource.Food)food=checked(food+(int)effect.Amount);
                    else gold=checked(gold+(int)effect.Amount);
                }
            }
            int inputFood=checked((int)food),inputGold=checked((int)gold);
            ValidateExecutionGraph("CrownGlobalIncome",typeof(TaskContextCrownGlobalIncome));
            var context=TaskApi.CreateContext<TaskContextCrownGlobalIncome>();
            try
            {
                context.Player=owner;context.IsPreview=preview;
                context.SetBlackBoardLongValue("Food",inputFood);context.SetBlackBoardLongValue("Gold",inputGold);
                if(TaskApi.RunImmediate("CrownGlobalIncome",context)!=ETaskRunState.Succeeded)throw Error("CROWN_CONSTRUCTION_EffectExecution");
                return new CrownEconomyRules.BuildingYield(context.Food,context.Gold);
            }
            finally{context.CollectToPool();}
        }

        public static void ValidateExecution()
        {
            ValidateExecutionGraph("CrownAttributeSourceSet",typeof(TaskContextCrownAttributeSourceSet));
            ValidateExecutionGraph("CrownGlobalIncome",typeof(TaskContextCrownGlobalIncome));
        }
        private static void ValidateExecutionGraph(string key,Type context)
        {
            string problem=TaskApi.ValidateImmediateDefinition(key,context);
            if(problem!=null)throw Error("CROWN_CONSTRUCTION_ExecutionDefinition",key,problem);
        }
        internal static ArgumentException Error(string locKey, params object[] values) => new(BbxCommon.LocApi.GetLocText(locKey, values));
    }
}
