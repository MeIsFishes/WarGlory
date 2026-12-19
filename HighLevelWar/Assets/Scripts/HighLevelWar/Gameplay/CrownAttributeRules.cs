using System;
using System.Collections.Generic;
using System.Text;
using BbxCommon;

namespace HighLevelWar
{
    public static partial class CrownAttributeRules
    {
        public static CrownUnitStats ForPlayer(CrownBattleState state, int player, string unitId)
        {
            var data = DataApi.GetData<CrownUnitCsvData>(unitId);
            if (data == null) return null;
            if (player < 0) return BaseStats(data);
            var army = state.Armies[player];
            army.Progression.AttributeCache ??= new Dictionary<string, CrownUnitStats>();
            if (!army.Progression.AttributeCache.TryGetValue(unitId, out var stats))
            {
                stats = new CrownUnitStats();
                army.Progression.AttributeCache.Add(unitId, stats);
                Rebuild(stats, data, army, null);
                try { ProjectSpawnSkills(data, stats, state, player, army); }
                catch { army.Progression.AttributeCache.Remove(unitId);throw; }
            }
            if(stats.HasFixedHeroCosts)stats.HeroRecruitmentGold=CrownHeroRules.RecruitmentCost(state,player);
            return stats;
        }

        internal static CrownUnitStats InnateStats(CrownUnitCsvData data)
        {
            if (data == null || data.InnateStats != null) return data?.InnateStats;
            var stats = new CrownUnitStats();
            Rebuild(stats, data, null, null);
            ProjectSpawnSkills(data, stats, null, -1, null);
            return data.InnateStats = stats;
        }

        private static void ProjectSpawnSkills(CrownUnitCsvData data, CrownUnitStats stats, CrownBattleState state, int player, CrownArmyState army)
        {
            var subject = ObjectPool<CrownUnitState>.Alloc();
            try
            {
                subject.UnitId = data.Id;
                subject.Owner = player;
                subject.Hp = 1;
                subject.AttributeArmy = army;
                subject.Attributes ??= new CrownUnitStats();
                subject.Attributes.CopyFrom(stats);
                subject.AttributesReady = true;
                foreach (string skillId in data.SkillIds) CrownSkillRules.Grant(subject, skillId);
                if (state != null) CrownTechnologyRules.ApplyOwnedToUnit(state, subject);
                stats.CopyFrom(ForUnit(subject));
                // Grant appends to the configured skills. Reuse the CSV array unless technology granted more.
                stats.SpawnSkillIds=data.SkillIds;
                if(subject.Skills.Count!=data.SkillIds.Length)
                {
                    stats.SpawnSkillIds=new string[subject.Skills.Count];
                    for(int i=0;i<subject.Skills.Count;i++)stats.SpawnSkillIds[i]=subject.Skills[i].Id;
                }
                if(army!=null && stats.SpawnSkillIds!=data.SkillIds)
                    stats.Technology=new CrownTechnologyIndex.UnitEffects(CrownTechnologyIndex.For(army),stats);
            }
            finally { subject.CollectToPool(); }
        }

        private static CrownUnitStats BaseStats(CrownUnitCsvData data)
        {
            // The immutable CSV owns its reusable base-only projection for its data-group lifetime.
            if (data.BaseStats == null) { data.BaseStats = new CrownUnitStats(); data.BaseStats.Reset(data); data.BaseStats.SetModel(CrownUnitModelRules.Select(data.Id)); }
            return data.BaseStats;
        }

        public static CrownUnitStats ForUnit(CrownUnitState unit)
        {
            if (!unit.AttributesReady)
            {
                var data = DataApi.GetData<CrownUnitCsvData>(unit.UnitId)
                    ?? throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0064") + unit.UnitId);
                unit.Attributes ??= new CrownUnitStats();
                Rebuild(unit.Attributes,data,unit.AttributeArmy,unit.AttributeSources,subject:unit);
                unit.AttributesReady = true;
                CrownUnitChanges.Detail(unit,CrownUnitChangeKind.AttackProfile);
                CrownBuffRules.ReconcileFatigue(unit);
            }
            unit.CombatStatus.Refresh(unit.Buffs);
            var stats=unit.Attributes;
            stats.ReceivedAttackRounds=unit.CombatStatus.Received;
            stats.MeleeCounterRounds=unit.CombatStatus.Counter;
            stats.UsedFirstAttackModes=unit.UsedFirstAttackModes;
            stats.NextAttackMagical=unit.CombatStatus.Magical;
            return stats;
        }

        public static void Bind(CrownBattleState state, CrownUnitState unit)
        {
            if (state == null || unit == null || unit.Owner < -1 || unit.Owner >= state.Armies.Length)
                throw new ArgumentException("Invalid unit attribute binding");
            if (unit.AttributeSources == null) throw new ArgumentException("Missing unit attribute sources");
            CrownBattleMigration.RestoreSources(state,unit);
            if(unit.HeroUpgrades.Count>0)CrownHeroRules.ValidateUpgradeSelection(unit.HeroUpgrades);
            var data = DataApi.GetData<CrownUnitCsvData>(unit.UnitId)
                ?? throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0064") + unit.UnitId);
            var army = unit.Owner >= 0 ? state.Armies[unit.Owner] : null;
            var projection = SimplePool<CrownUnitStats>.Alloc();
            try
            {
                Rebuild(projection,data,army,unit.AttributeSources,subject:unit);
                ValidateSettlementRanges(projection);
                BindProjection(state,unit,army,projection);
            }
            finally { projection.Clear(); SimplePool<CrownUnitStats>.Collect(projection); }
        }

        internal static void BindPreview(CrownBattleState source,CrownUnitState original,CrownBattleState preview,CrownUnitState copy)
        {
            // A dirty or detached projection cannot be trusted. Rebuild the copy, never the live unit.
            var army=copy.Owner>=0?preview.Armies[copy.Owner]:null;
            if(!original.AttributesReady || original.Attributes==null || original.ResourceState!=source || original.AttributeArmy!=army)
            {
                Bind(preview,copy);
                return;
            }
            BindProjection(preview,copy,army,original.Attributes);
        }

        private static void BindProjection(CrownBattleState state,CrownUnitState unit,CrownArmyState army,CrownUnitStats projection)
        {
            unit.ResourceState=state;unit.AttributeArmy=army;
            unit.Attributes??=new CrownUnitStats();
            unit.Attributes.CopyFrom(projection);
            unit.CombatStatus=default;
            unit.AttributesReady=true;
            CrownBuffRules.ReconcileFatigue(unit);
            CrownUnitChanges.Detail(unit,CrownUnitChangeKind.AttackProfile);
            ClampCurrent(unit); // Binding changes eligibility, never heals or grants actions.
        }

        private static void Rebuild(CrownUnitStats stats, ICrownUnitStats data,
            CrownArmyState army,List<CrownAttributeSource> temporary,List<CrownAttributeSource> permanentOverride=null,
            CrownUnitState subject=null)
        {
            var previous=subject?.Attributes?.Technology;
            stats.Reset(data);
            stats.SetModel(CrownUnitModelRules.Select(data.Id,army,subject));
            if(temporary!=null)
                foreach(var source in temporary)
                    if(source.AttackIdsOverride!=null && source.AppliesToModel(stats.Model) && source.Applies(stats))
                        stats.SetAttackOverrides(source.AttackIdsOverride);
            stats.SelectSummonAttack(subject?.Summon);
            var permanent=permanentOverride ?? army?.Progression.AttributeSources;
            if (permanent != null) foreach (var source in permanent) stats.AddTags(source);
            if (temporary != null) foreach (var source in temporary) stats.AddTags(source);
            stats.ResolveTagFlags();
            if (permanent != null) foreach (var source in permanent) stats.Add(source);
            if (temporary != null) foreach (var source in temporary) stats.Add(source);
            if(army!=null)
            {
                var index=CrownTechnologyIndex.For(army);
                stats.Technology=previous!=null && previous.Matches(index,stats)
                    ?previous:new CrownTechnologyIndex.UnitEffects(index,stats);
            }
        }

        public static void SetPermanent(CrownBattleState state, int player, CrownAttributeSource source)
        {
            source.Validate(); source=source.Copy();
            var army = state.Armies[player];
            // Capture the old limits before changing the shared authority, including units not yet queried.
            foreach (var unit in state.Units) if (unit.Owner == player) ForUnit(unit);
            if(army.Progression.AttributeSources==null)throw new ArgumentException("Missing army attribute sources");
            int index = army.Progression.AttributeSources.FindIndex(s => s.Id == source.Id);
            var candidate = SimplePool<List<CrownAttributeSource>>.Alloc();
            try
            {
                candidate.AddRange(army.Progression.AttributeSources);
                if (index < 0) candidate.Add(source); else candidate[index] = source;
                if (HasSettlementSources(candidate) || HasSettlementSources(army.Progression.AttributeSources))
                {
                    foreach (var unit in state.Units)
                        if (unit.Owner == player)
                            ValidateProjection(DataApi.GetData<CrownUnitCsvData>(unit.UnitId), army, unit.AttributeSources, candidate);
                    foreach (var data in DataApi.GetEnumerator<CrownUnitCsvData>())
                        ValidateProjection(data, army, null, candidate);
                }
                else
                {
                    foreach (var unit in state.Units)
                        if (unit.Owner == player && HasSettlementSources(unit.AttributeSources))
                            ValidateProjection(DataApi.GetData<CrownUnitCsvData>(unit.UnitId), army, unit.AttributeSources, candidate);
                }
            }
            finally { candidate.CollectToPool(); }
            if (index < 0) army.Progression.AttributeSources.Add(source); else army.Progression.AttributeSources[index] = source;
            army.Progression.AttributeCache?.Clear();
            foreach (var unit in state.Units)
                if (unit.Owner == player) Refresh(unit, true);
            CrownResourceRules.Changed(state);
        }

        public static void SetTemporary(CrownUnitState unit, CrownAttributeSource source, bool fillAddedLimit = false)
        {
            source.Validate(); source=source.Copy(); ForUnit(unit);
            if(unit.AttributeSources==null)throw new ArgumentException("Missing unit attribute sources");
            int index = unit.AttributeSources.FindIndex(s => s.Id == source.Id);
            var candidate = SimplePool<List<CrownAttributeSource>>.Alloc();
            try
            {
                candidate.AddRange(unit.AttributeSources);
                if (index < 0) candidate.Add(source); else candidate[index] = source;
                if (HasSettlementSources(candidate) || HasSettlementSources(unit.AttributeArmy?.Progression.AttributeSources))
                    ValidateProjection(DataApi.GetData<CrownUnitCsvData>(unit.UnitId), unit.AttributeArmy, candidate);
            }
            finally { candidate.CollectToPool(); }
            if (index < 0) unit.AttributeSources.Add(source); else unit.AttributeSources[index] = source;
            RefreshTemporary(unit,fillAddedLimit);
        }

        public static void RemoveTemporary(CrownUnitState unit, string sourceId)
        {
            ForUnit(unit);
            if (HasSettlementSources(unit.AttributeSources) || HasSettlementSources(unit.AttributeArmy?.Progression.AttributeSources))
            {
                var candidate = SimplePool<List<CrownAttributeSource>>.Alloc();
                try
                {
                    foreach (var source in unit.AttributeSources)
                        if (source.Id != sourceId) candidate.Add(source);
                    ValidateProjection(DataApi.GetData<CrownUnitCsvData>(unit.UnitId), unit.AttributeArmy, candidate);
                }
                finally { candidate.CollectToPool(); }
            }
            if (unit.AttributeSources.RemoveAll(s => s.Id == sourceId) > 0)
                RefreshTemporary(unit,false);
        }

        private static void RefreshTemporary(CrownUnitState unit,bool fillAddedLimit)
        {
            int supply=unit.Attributes.Supply;
            Refresh(unit,fillAddedLimit);
            if(unit.Attributes.Supply!=supply)CrownResourceRules.Changed(unit.ResourceState);
            else CrownResourceRules.RepairsChanged(unit.ResourceState);
        }
        private static void Refresh(CrownUnitState unit, bool fillAddedLimit)
        {
            int hp = unit.Attributes.Hp, shield = unit.Attributes.Shield;
            unit.AttributesReady = false;
            var next = ForUnit(unit);
            if (unit.Hp <= 0) return;
            if (fillAddedLimit)
            {
                unit.Hp = (int)Math.Min(int.MaxValue, (long)unit.Hp + Math.Max(0, next.Hp - hp));
                unit.Shield = (int)Math.Min(int.MaxValue, (long)unit.Shield + Math.Max(0, next.Shield - shield));
            }
            unit.Hp = Math.Min(unit.Hp, next.Hp);
            unit.Shield = Math.Min(unit.Shield, checked(next.Shield+unit.GrantedShieldRemaining));
        }

        public static void CopySnapshot(CrownUnitState source, CrownUnitState target)
        {
            target.Attributes ??= new CrownUnitStats();
            target.Attributes.CopyFrom(ForUnit(source));
            target.AttributesReady = true;
            target.ResourceState=null;target.AttributeArmy = null;
        }



        private static void ValidateSources(List<CrownAttributeSource> sources)
        {
            var keys = new HashSet<string>();
            foreach (var source in sources)
            {
                if (source == null || !keys.Add(source.Id)) throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0066"));
                source.Validate();
            }
        }

        public static string Describe(CrownUnitStats stats, ECrownAttribute key,double positionMultiplier=1,int? finalValue=null,bool showFinal=true)
        {
            if(stats.HasFixedHeroCosts && (key is ECrownAttribute.Food or ECrownAttribute.Gold or ECrownAttribute.ProductionCount or ECrownAttribute.Supply))
                return (showFinal?FinalNumber(key==ECrownAttribute.Supply?CrownEconomyRules.SupplyText(stats.Supply):FinalValue(stats,key).ToString())+"\n":"")+LocApi.GetLocText("CROWN_HERO_FIXED_COSTS");
            var attribute = stats.Attribute(key);
            var text = new StringBuilder(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0067")).Append(key==ECrownAttribute.Supply?CrownEconomyRules.SupplyText(attribute.BaseValue):attribute.BaseValue.ToString());
            bool hasSettlement = false;
            decimal settlementPercent = 0, settlementFlat = 0;
            foreach (var modifier in attribute.Modifiers)
                if (modifier.AppliesTo(stats.DefaultAttackTags(key)) && modifier.Layer == ECrownAttributeLayer.Growth)
                {
                    if(modifier.Multiplier!=1)text.Append("\n").Append(modifier.Source).Append(" +")
                        .Append((((decimal)modifier.Multiplier - 1m) * 100m).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture))
                        .Append("%").Append(Duration(modifier));
                    if(modifier.Flat!=0)text.Append("\n").Append(modifier.Source).Append(" +").Append(modifier.Flat).Append(Duration(modifier));
                }
            foreach (var modifier in attribute.Modifiers)
                if (modifier.AppliesTo(stats.DefaultAttackTags(key)) && modifier.Layer == ECrownAttributeLayer.Legacy && modifier.Flat != 0) text.Append("\n").Append(modifier.Source).Append(" ")
                    .Append(modifier.Flat > 0 ? "+" : "").Append(modifier.Flat).Append(Duration(modifier));
            foreach (var modifier in attribute.Modifiers)
                if (modifier.AppliesTo(stats.DefaultAttackTags(key)) && modifier.Layer == ECrownAttributeLayer.Legacy && modifier.Multiplier != 1)
                {
                    text.Append("\n").Append(modifier.Source).Append(" ");
                    if(key==ECrownAttribute.Supply)
                        text.Append(((decimal)modifier.Multiplier-1m).ToString("+0%;-0%;0%",System.Globalization.CultureInfo.InvariantCulture));
                    else text.Append("×").Append(modifier.Multiplier.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture));
                    text.Append(Duration(modifier));
                }
            if(positionMultiplier!=1)text.Append(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0068")).Append(positionMultiplier.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)).Append(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0069"));
            foreach (var modifier in attribute.Modifiers)
            {
                if (modifier.Layer != ECrownAttributeLayer.Settlement || !modifier.AppliesTo(stats.DefaultAttackTags(key))) continue;
                hasSettlement = true;
                decimal percent = ((decimal)modifier.Multiplier - 1m) * 100m;
                settlementPercent += percent;
                settlementFlat += modifier.Flat;
                text.Append("\n").Append(modifier.Source).Append(" +")
                    .Append(percent.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)).Append("% +")
                    .Append(modifier.Flat).Append(Duration(modifier));
            }
            if (hasSettlement)
                text.Append(LocApi.GetLocText("CROWN_ATTRIBUTE_SETTLEMENT_TOTAL",
                    settlementPercent.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture),
                    settlementFlat.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            int result=finalValue??(positionMultiplier==1?FinalValue(stats,key):attribute.Value(0,positionMultiplier,attackTags:stats.DefaultAttackTags(key)));
            return (showFinal?FinalNumber(key==ECrownAttribute.Supply?CrownEconomyRules.SupplyText(result):result.ToString())+"\n":"")+text.ToString();
        }



        public static int FinalValue(ICrownUnitStats s, ECrownAttribute key) => key switch
        {
            ECrownAttribute.Hp=>s.Hp, ECrownAttribute.Shield=>s.Shield,
            ECrownAttribute.DamageMin=>s.DamageMin, ECrownAttribute.DamageMax=>s.DamageMax,
            ECrownAttribute.Strikes=>s.Strikes, ECrownAttribute.Armor=>s.Armor,
            ECrownAttribute.Move=>s.Move, ECrownAttribute.MinRange=>s.MinRange, ECrownAttribute.MaxRange=>s.MaxRange,
            ECrownAttribute.Food=>s.Food, ECrownAttribute.Gold=>s.Gold,
            ECrownAttribute.Supply=>s.Supply,
            ECrownAttribute.CounterDamageReduction=>s.CounterDamageReduction,
            ECrownAttribute.HealMin=>s.HealMin, ECrownAttribute.HealMax=>s.HealMax, ECrownAttribute.HealRange=>s.HealRange,
            ECrownAttribute.ForestPassage=>s is CrownUnitStats walker?walker.ValueOf(key):0,
            ECrownAttribute.AntiRanged or ECrownAttribute.AntiCavalryOrGiant or ECrownAttribute.PoisonDamage=>s is CrownUnitStats modifier?modifier.CombatAttribute(key):0,
            ECrownAttribute.ArmorPenetration=>s is CrownUnitStats attacker?Math.Min(100,attacker.AttackValue(key)):0,
            ECrownAttribute.AntiInfantry=>s is CrownUnitStats infantry?infantry.CombatAttribute(key,ECrownAttackTag.Melee|ECrownAttackTag.Physical):0,
            ECrownAttribute.AntiCavalryOrFlying=>s.AntiCavalryOrFlying,
            ECrownAttribute.AntiArcher=>s.AntiArcher, ECrownAttribute.AntiArcherOrMage=>s.AntiArcherOrMage, ECrownAttribute.AntiMage=>s.AntiMage, ECrownAttribute.Regeneration=>s.Regeneration, ECrownAttribute.ProductionCount=>s.ProductionCount, 
            ECrownAttribute.SpMax=>s is CrownUnitStats runtime?runtime.SpMax:(s as CrownUnitCsvData)?.SpMax??20,
            ECrownAttribute.SpRecovery=>s is CrownUnitStats current?current.SpRecovery:(s as CrownUnitCsvData)?.SpRecovery??5,
            ECrownAttribute.ScatterCount=>s.ScatterCount, ECrownAttribute.TargetHealthDamagePercent or ECrownAttribute.AdvantageDamage or ECrownAttribute.DodgeAttackRounds or ECrownAttribute.FirstMeleeCounterDamage or ECrownAttribute.FirstMeleeAdvantage or ECrownAttribute.FirstRangedAdvantage=>s is CrownUnitStats combat?combat.CombatAttribute(key):0, _=>throw new ArgumentOutOfRangeException(nameof(key))
        };
        public static string DescribeGroup(CrownUnitStats s,int index)=>index switch
        {
            0=>Describe(s,ECrownAttribute.Hp),1=>Describe(s,ECrownAttribute.Shield),
            2=>DescribeAttacks(s),
            3=>Describe(s,ECrownAttribute.Strikes),4=>Describe(s,ECrownAttribute.Armor),5=>Describe(s,ECrownAttribute.Move),
            6=>FinalNumber(s.MinRange==s.MaxRange?s.MinRange.ToString():s.MinRange+"~"+s.MaxRange)+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0074")+Describe(s,ECrownAttribute.MinRange,showFinal:false)+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0075")+Describe(s,ECrownAttribute.MaxRange,showFinal:false),
            _=>Tags(s)
        };
        private static readonly string[] AttributeNames={"CROWN_TEXT_0076","CROWN_TEXT_0077","CROWN_TEXT_0078","CROWN_TEXT_0079","CROWN_TEXT_0080","CROWN_TEXT_0081","CROWN_TEXT_0018","CROWN_TEXT_0082","CROWN_TEXT_0083",null,"CROWN_TEXT_0085","CROWN_TEXT_0086",null,null,"CROWN_TEXT_0089","CROWN_TEXT_0090","CROWN_TEXT_0091",null,null,"CROWN_TEXT_0094","CROWN_ATTRIBUTE_ANTI_CAVALRY_OR_FLYING","CROWN_ATTRIBUTE_ANTI_ARCHER","CROWN_ATTRIBUTE_ANTI_MAGE",null,"CROWN_ATTRIBUTE_REGENERATION","CROWN_ATTRIBUTE_PRODUCTION_COUNT","CROWN_ATTRIBUTE_ANTI_ARCHER_OR_MAGE","CROWN_ATTRIBUTE_SP_MAX","CROWN_ATTRIBUTE_SP_RECOVERY","CROWN_SUPPLY","CROWN_ATTRIBUTE_COUNTER_DAMAGE_REDUCTION","CROWN_ATTRIBUTE_TARGET_HEALTH_DAMAGE_PERCENT","CROWN_ATTRIBUTE_ADVANTAGE_DAMAGE","CROWN_ATTRIBUTE_DODGE_ATTACK_ROUNDS","CROWN_ATTRIBUTE_FIRST_MELEE_COUNTER_DAMAGE","CROWN_ATTRIBUTE_FIRST_MELEE_ADVANTAGE","CROWN_ATTRIBUTE_FIRST_RANGED_ADVANTAGE"};
        public static string AttributeName(ECrownAttribute key)
        {
            if (!Enum.IsDefined(typeof(ECrownAttribute), key) || key == ECrownAttribute.Count)
                throw new ArgumentOutOfRangeException(nameof(key));
            if(key==ECrownAttribute.ForestPassage)return LocApi.GetLocText("CROWN_TECH_GOBLIN_FOREST_PASSAGE_NAME");
            if(key==ECrownAttribute.AntiInfantry)return LocApi.GetLocText("CROWN_ATTRIBUTE_ANTI_INFANTRY");
            if(key==ECrownAttribute.AntiRanged)return LocApi.GetLocText("CROWN_ATTRIBUTE_ANTI_RANGED");
            if(key==ECrownAttribute.AntiCavalryOrGiant)return LocApi.GetLocText("CROWN_ATTRIBUTE_ANTI_CAVALRY_OR_GIANT");
            if(key==ECrownAttribute.ArmorPenetration)return LocApi.GetLocText("CROWN_WILL_ARMOR_PIERCING_NAME");
            if(key==ECrownAttribute.PoisonDamage)return LocApi.GetLocText("CROWN_ATTRIBUTE_POISON_DAMAGE");
            return LocApi.GetLocText(AttributeNames[(int)key]);
        }

        private static string Duration(CrownAttributeModifier modifier)
            => string.IsNullOrEmpty(modifier.Duration) ? "" : "（" + modifier.Duration + "）";

        public static string Tags(ICrownUnitStats stats)
            =>Tags(stats.Tags);
        public static string AttackTags(ECrownAttackTag tags)
        {
            var text=new StringBuilder();
            Add(ECrownAttackTag.Melee,"CROWN_TEXT_0095"); Add(ECrownAttackTag.Ranged,"CROWN_TEXT_0096");
            Add(ECrownAttackTag.Physical,"CROWN_TEXT_0097"); Add(ECrownAttackTag.Magical,"CROWN_TEXT_0098");
            Add(ECrownAttackTag.Healing,"CROWN_TEXT_0061"); Add(ECrownAttackTag.Scimitar,"CROWN_ATTACK_TAG_SCIMITAR");
            return text.ToString();
            void Add(ECrownAttackTag tag,string key)
            {if((tags&tag)!=0){if(text.Length>0)text.Append(" / ");text.Append(LocApi.GetLocText(key));}}
        }
        public static string Tags(ECrownUnitTag tags)
        {
            var text = new StringBuilder();
            Add(ECrownUnitTag.Ranged,LocApi.GetLocText("CROWN_TAG_RANGED"));
            Add(ECrownUnitTag.Mage,LocApi.GetLocText("CROWN_TAG_MAGE")); Add(ECrownUnitTag.Firearm,LocApi.GetLocText("CROWN_TAG_FIREARM"));
            Add(ECrownUnitTag.Infantry, BbxCommon.LocApi.GetLocText("CROWN_TEXT_0099")); Add(ECrownUnitTag.Polearm, BbxCommon.LocApi.GetLocText("CROWN_TEXT_0100"));
            Add(ECrownUnitTag.ShieldBearer, BbxCommon.LocApi.GetLocText("CROWN_TEXT_0101"));
            Add(ECrownUnitTag.Orthodox, LocApi.GetLocText("CROWN_TAG_ORTHODOX"));
            Add(ECrownUnitTag.Giant, BbxCommon.LocApi.GetLocText("CROWN_TAG_GIANT"));
            Add(ECrownUnitTag.Cavalry, BbxCommon.LocApi.GetLocText("CROWN_TAG_CAVALRY"));
            Add(ECrownUnitTag.Camel,LocApi.GetLocText("CROWN_TAG_CAMEL"));
            Add(ECrownUnitTag.Flying,BbxCommon.LocApi.GetLocText("CROWN_TEXT_0105"));
            Add(ECrownUnitTag.Beast,BbxCommon.LocApi.GetLocText("CROWN_UNIT_TAG_BEAST"));
            Add(ECrownUnitTag.Archer, BbxCommon.LocApi.GetLocText("CROWN_TEXT_0107")); Add(ECrownUnitTag.Crossbow, BbxCommon.LocApi.GetLocText("CROWN_TEXT_0108"));
            Add(ECrownUnitTag.Militia, BbxCommon.LocApi.GetLocText("CROWN_TEXT_0109")); Add(ECrownUnitTag.Siege, BbxCommon.LocApi.GetLocText("CROWN_TEXT_0110")); Add(ECrownUnitTag.Hero, BbxCommon.LocApi.GetLocText("CROWN_TEXT_0111")); Add(ECrownUnitTag.Summon,LocApi.GetLocText("CROWN_TAG_SUMMON")); Add(ECrownUnitTag.Building,LocApi.GetLocText("CROWN_TAG_BUILDING"));
            return text.ToString();
            void Add(ECrownUnitTag tag, string name)
            { if ((tags & tag) != 0) { if (text.Length > 0) text.Append("、"); text.Append(name); } }
        }
    }
    // Serialized identities are upgraded before attributes are projected or passive listeners attached.
    internal static class CrownBattleMigration
    {
        internal const string LegacyMarkSkill="blake-whistle";

        internal static void RestoreSources(CrownBattleState state,CrownUnitState unit)
        {
            // Older battle states serialized the former incoming advantage on the frozen source.
            foreach(var source in unit.AttributeSources)
            {
                if(source.Id==CrownBuffRules.FrozenSourceId && source.IncomingRollRules?.Length>0)
                    source.IncomingRollRules=Array.Empty<CrownAttackRollModifier>();
                // Legacy saves only stored the weapon source. The original caster was not recorded.
                if(source.Id=="weapon:werewolf-fine-weapons" && unit.Owner>=0 &&
                    !unit.Buffs.Exists(b=>b.SourceId==source.Id && b.Kind==CrownBuffKind.TimedAttributes))
                {
                    var skill=DataApi.GetData<CrownSkillCsvData>("werewolf-fine-weapons");
                    int turns=checked((int)skill.EffectBlackboard.GetLong("DurationOwnTurns"));
                    if(CrownTechnologyRules.Completed(state.Armies[unit.Owner],"werewolf-refine"))
                        turns+=DataApi.GetData<CrownTechnologyCsvData>("werewolf-refine").Modifier("LoadoutDuration",
                            DataApi.GetData<CrownUnitCsvData>("Werewolf_Blacksmith"))?.EffectTurns??0;
                    unit.Buffs.Add(new CrownUnitBuff{Kind=CrownBuffKind.TimedAttributes,SourceId=source.Id,
                        SourcePlayer=unit.Owner,ExpiresAtSourceTurnStart=true,ExpiresOnOwnTurn=CrownBuffRules.OwnTurn(state,unit.Owner)+turns});
                }
                // Saved weapon changes used to include the model's skill-only payloads.
                if(source.AttackIdsOverride is { Length: >0 } ids && source.Id?.StartsWith("weapon:",StringComparison.Ordinal)==true &&
                    Array.Exists(ids,IsSkillPayload))
                    source.AttackIdsOverride=Array.FindAll(ids,id=>!IsSkillPayload(id));
            }
            static bool IsSkillPayload(string id)=>DataApi.GetData<CrownAttackCsvData>(id)?.SkillOnly==true;
        }

        internal static void RestorePassiveLoadout(CrownUnitState unit,CrownUnitCsvData definition)
        {
            const string legacySplash="mammoth-splash", meleeBlast="grizzik-chain-blast", rangedBlast="grizzik-ranged-splash";
            if(definition?.IsSummon==true)
            {
                RemoveRetiredSummonBlast(unit,definition.SkillIds,meleeBlast);
                RemoveRetiredSummonBlast(unit,definition.SkillIds,rangedBlast);
            }
            int legacy=unit.Skills.FindIndex(owned=>owned.Id==legacySplash);
            bool ownsMelee=unit.Skills.Exists(owned=>owned.Id==meleeBlast);
            bool restoresMelee=(legacy>=0 || ownsMelee) && definition!=null &&
                Array.IndexOf(definition.SkillIds,meleeBlast)>=0;
            if(restoresMelee && legacy>=0)
            {
                int mounted=unit.PassiveSkills.FindIndex(passive=>passive.Skill.Id==legacySplash);
                if(mounted>=0)
                {
                    var passive=unit.PassiveSkills[mounted];
                    unit.PassiveSkills.RemoveAt(mounted);passive.CollectToPool();
                }
                CrownUnitChanges.Detail(unit,CrownUnitChangeKind.SkillSet);
                if(ownsMelee)unit.Skills.RemoveAt(legacy);
                else
                {
                    var owned=unit.Skills[legacy];
                    owned.Id=meleeBlast;unit.Skills[legacy]=owned;
                }
            }
            // Restored summons can predate passive abilities now innate to their recipe.
            if(definition?.IsSummon==true)
            {
                foreach(string id in definition.SkillIds)
                    if(!unit.Skills.Exists(owned=>owned.Id==id) && DataApi.GetData<CrownSkillCsvData>(id)?.IsPassive==true)
                        CrownSkillRules.Grant(unit,id);
            }
            else if(restoresMelee && Array.IndexOf(definition.SkillIds,rangedBlast)>=0 && !unit.Skills.Exists(owned=>owned.Id==rangedBlast))
                CrownSkillRules.Grant(unit,rangedBlast);
        }
        private static void RemoveRetiredSummonBlast(CrownUnitState unit,string[] innateSkills,string skillId)
        {
            if(Array.IndexOf(innateSkills,skillId)>=0)return;
            int owned=unit.Skills.FindIndex(s=>s.Id==skillId);
            if(owned<0)return;
            int mounted=unit.PassiveSkills.FindIndex(passive=>passive.Skill.Id==skillId);
            if(mounted>=0)
            {
                var passive=unit.PassiveSkills[mounted];
                unit.PassiveSkills.RemoveAt(mounted);passive.CollectToPool();
            }
            if(unit.Skills.RemoveAll(s=>s.Id==skillId)>0)CrownUnitChanges.Detail(unit,CrownUnitChangeKind.SkillSet);
        }
    }
}
