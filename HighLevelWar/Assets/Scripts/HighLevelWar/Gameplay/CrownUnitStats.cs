using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    [Flags] public enum ECrownUnitTag { None=0, Orthodox=1, Traverser=2, Ranged=4, Camel=8, Infantry=16, Polearm=32, ShieldBearer=64, Archer=1024, Crossbow=2048, Militia=4096, Siege=8192, Hero=16384, Flying=32768, Beast=131072, Cavalry=262144, Mage=524288, Firearm=1048576, HeroKillRecovery=2097152, HeroBattleExample=4194304, HeroInspire=8388608, HeroBanner=16777216, HeroUnyielding=33554432, HeroHammerKillSp=67108864, Summon=134217728, Building=268435456, Construct=536870912, Giant=1073741824, CavalryOrFlying=Cavalry|Flying, ArchersOrMages=Archer|Crossbow|Mage, RangedOrFlying=Ranged|Flying, CavalryOrGiant=Cavalry|Giant }
    [Flags] public enum ECrownAttackTag { None=0, Melee=1, Ranged=2, Physical=4, Magical=8, Healing=16, Skill=32, Fire=64, Lightning=128, SingleTargetSpell=256, AreaSpell=512, Scimitar=1024, WeaponUpgrade=2048 }
    public enum ECrownAttribute { Hp, Shield, DamageMin, DamageMax, Strikes, Armor, Move, MinRange, MaxRange, Food=10, Gold, HealMin=14, HealMax, HealRange, ScatterCount=19, AntiCavalryOrFlying, AntiArcher, AntiMage, Regeneration=24, ProductionCount, AntiArcherOrMage, SpMax, SpRecovery, Supply, CounterDamageReduction, TargetHealthDamagePercent, AdvantageDamage, DodgeAttackRounds, FirstMeleeCounterDamage, FirstMeleeAdvantage, FirstRangedAdvantage, MagicalDamageReduction, ReloadTurns, AntiInfantry, ForestPassage, AntiRanged, AntiCavalryOrGiant, PoisonDamage, ArmorPenetration, Count }
    public interface ICrownUnitStats
    {
        string Id { get; }
        int FootprintWidth { get; }
        int FootprintHeight { get; }
        string DisplayName { get; }
        string PortraitKey { get; }
        string VisualId { get; }
        CrownMovement Movement { get; }
        int Tier { get; }
        bool Indirect { get; }
        bool Healer { get; }
        bool Scatter { get; }
        bool Reload { get; }
        ECrownUnitTag Tags { get; }
        CrownUnitFlags TagFlags { get; }
        string[] AttackIds { get; }
        int AntiCavalryOrFlying { get; }
        int AntiArcher { get; }
        int AntiArcherOrMage { get; }
        int AntiMage { get; }
        int Regeneration { get; }
        int CounterDamageReduction { get; }
        int ProductionCount { get; }

        int Hp { get; }
        int Shield { get; }
        int DamageMin { get; }
        int DamageMax { get; }
        int Strikes { get; }
        int Armor { get; }
        int Move { get; }
        int MinRange { get; }
        int MaxRange { get; }
        int Food { get; }
        int Gold { get; }
        int Supply { get; }
        int HealMin { get; }
        int HealMax { get; }
        int HealRange { get; }
        int ScatterCount { get; }
        int Attack { get; }
    }
    public enum ECrownAttributeLayer { Legacy, Settlement, Growth }

    [Serializable] public struct CrownAttributeModifier
    {
        public string Source, SourceId;
        public ECrownAttributeLayer Layer;
        public int Flat;
        public int Minimum;
        public double Multiplier;
        public string Duration;
        public ECrownAttackTag AttackAllTags, AttackAnyTags, AttackExcludedTags;
        public bool AppliesTo(ECrownAttackTag? tags)
            => (AttackAllTags|AttackAnyTags|AttackExcludedTags)==0 || tags.HasValue &&
                CrownTaskInputs.MatchesAttack(tags.Value,AttackAllTags,AttackAnyTags,AttackExcludedTags);
    }

    public sealed class CrownAttribute
    {
        private int m_BaseValue;
        public int BaseValue
        {
            get=>m_BaseValue;
            internal set { if(m_BaseValue==value)return;m_BaseValue=value;InvalidateValues(); }
        }
        private readonly List<CrownAttributeModifier> Entries = new();
        private bool m_HasCachedValue;
        private (int minimum,double multiplier,int basis,ECrownAttackTag? tags,bool floor) m_CachedQuery;
        private int m_CachedValue;
        private Dictionary<(int minimum,double multiplier,int basis,ECrownAttackTag? tags,bool floor),int> m_OtherValues;
        public System.Collections.ObjectModel.ReadOnlyCollection<CrownAttributeModifier> Modifiers { get; }
        public CrownAttribute() { Modifiers = Entries.AsReadOnly(); }
        private void InvalidateValues()
        { m_HasCachedValue=false;m_OtherValues?.Clear(); }
        internal void AddModifier(CrownAttributeModifier modifier)
        { Entries.Add(modifier);InvalidateValues(); }
        internal void ClearModifiers()
        { if(Entries.Count==0)return;Entries.Clear();InvalidateValues(); }
        internal void CopyFrom(CrownAttribute source)
        {
            if(ReferenceEquals(this,source))return;
            m_BaseValue=source.BaseValue;Entries.Clear();Entries.AddRange(source.Entries);InvalidateValues();
        }
        public int Value(int minimum = 0, double extraMultiplier = 1, int? baseValue = null, ECrownAttackTag? attackTags = null, bool floorOnly = false)
        {
            var query=(minimum,extraMultiplier,baseValue??BaseValue,attackTags,floorOnly);
            if(m_HasCachedValue)
            {
                if(m_CachedQuery.Equals(query))return m_CachedValue;
                if(m_OtherValues!=null && m_OtherValues.TryGetValue(query,out int cached))return cached;
            }
            int value=CalculateValue(minimum,extraMultiplier,baseValue,attackTags,floorOnly);
            // Most attributes have one query shape; allocate a lookup only for additional shapes.
            if(!m_HasCachedValue){m_CachedQuery=query;m_CachedValue=value;m_HasCachedValue=true;}
            else
            {
                m_OtherValues??=new Dictionary<(int,double,int,ECrownAttackTag?,bool),int>();
                m_OtherValues.Add(query,value);
            }
            return value;
        }
        private decimal AdditiveBasis(int basis,ECrownAttackTag? tags,out decimal growth,out decimal settlement)
        {
            decimal fixedValue=basis;growth=settlement=1;
            foreach(var modifier in Modifiers)
            {
                if(!modifier.AppliesTo(tags))continue;
                fixedValue+=modifier.Flat;
                if(modifier.Layer==ECrownAttributeLayer.Growth)growth+=(decimal)modifier.Multiplier-1m;
                else if(modifier.Layer==ECrownAttributeLayer.Settlement)settlement+=(decimal)modifier.Multiplier-1m;
            }
            return fixedValue;
        }
        // Publication uses the same unrounded basis and factors to bound cross-building interactions.
        internal (decimal Fixed,decimal Scale,decimal Legacy) CombinationTerms(int basis,ECrownAttackTag? tags)
        {
            decimal fixedValue=AdditiveBasis(basis,tags,out decimal growth,out decimal settlement),legacy=1;
            foreach(var modifier in Modifiers)
                if(modifier.Layer==ECrownAttributeLayer.Legacy && modifier.AppliesTo(tags))legacy*=(decimal)modifier.Multiplier;
            return (fixedValue,growth*settlement*legacy,legacy);
        }
        private int CalculateValue(int minimum,double extraMultiplier,int? baseValue,ECrownAttackTag? attackTags,bool floorOnly)
        {
            foreach(var modifier in Modifiers)
                if(modifier.Minimum>0 && modifier.Minimum>minimum && modifier.AppliesTo(attackTags))
                    minimum=modifier.Minimum;
            decimal fixedValue=AdditiveBasis(baseValue??BaseValue,attackTags,out decimal growth,out decimal settlement);
            if(floorOnly)
            {
                decimal multiplier=(decimal)extraMultiplier;
                foreach(var entry in Modifiers)
                    if(entry.Layer==ECrownAttributeLayer.Legacy && entry.AppliesTo(attackTags))multiplier*=(decimal)entry.Multiplier;
                return (int)Math.Clamp(decimal.Floor(fixedValue*growth*settlement*multiplier),minimum,int.MaxValue);
            }
            fixedValue*=growth*settlement;
            bool zero=extraMultiplier==0;
            foreach (var modifier in Modifiers)
            {
                if (modifier.Layer != ECrownAttributeLayer.Legacy || !modifier.AppliesTo(attackTags)) continue;
                zero |= modifier.Multiplier==0;
            }
            if(zero || fixedValue==0)return minimum;
            try
            {
                decimal product=(decimal)extraMultiplier;
                foreach(var modifier in Modifiers)
                {
                    if (modifier.Layer != ECrownAttributeLayer.Legacy || !modifier.AppliesTo(attackTags)) continue;
                    product *= (decimal)modifier.Multiplier;
                    if(product<.000000000001m || product>1000000000000m)return ExactValue(fixedValue,minimum,extraMultiplier,attackTags);
                }
                decimal rounded=decimal.Round(fixedValue*product,0,MidpointRounding.AwayFromZero);
                if(fixedValue>0 && product!=1m && rounded==fixedValue)rounded+=product>1m?1:-1;
                return (int)Math.Max(minimum,Math.Min(int.MaxValue,rounded));
            }
            catch(OverflowException) { return ExactValue(fixedValue,minimum,extraMultiplier,attackTags); }
        }
        // Exceptional extreme combinations retain multiplication order independence without
        // saturating intermediate products. Ordinary gameplay stays on allocation-free decimal arithmetic.
        private int ExactValue(decimal fixedValue,int minimum,double extraMultiplier,ECrownAttackTag? attackTags)
        {
            System.Numerics.BigInteger numerator=1,denominator=1;
            for(int i=0;i<=Modifiers.Count;i++)
            {
                if (i < Modifiers.Count && (Modifiers[i].Layer != ECrownAttributeLayer.Legacy || !Modifiers[i].AppliesTo(attackTags))) continue;
                var bits=decimal.GetBits((decimal)(i==Modifiers.Count?extraMultiplier:Modifiers[i].Multiplier));
                var coefficient=(System.Numerics.BigInteger)(uint)bits[0] |
                    ((System.Numerics.BigInteger)(uint)bits[1]<<32) | ((System.Numerics.BigInteger)(uint)bits[2]<<64);
                numerator*=coefficient;denominator*=System.Numerics.BigInteger.Pow(10,(bits[3]>>16)&255);
            }
            var fixedBits=decimal.GetBits(fixedValue);
            var fixedNumerator=(System.Numerics.BigInteger)(uint)fixedBits[0] |
                ((System.Numerics.BigInteger)(uint)fixedBits[1]<<32) | ((System.Numerics.BigInteger)(uint)fixedBits[2]<<64);
            if((fixedBits[3]&int.MinValue)!=0)fixedNumerator=-fixedNumerator;
            var fixedDenominator=System.Numerics.BigInteger.Pow(10,(fixedBits[3]>>16)&255);
            var raw=numerator*fixedNumerator;
            var fullDenominator=denominator*fixedDenominator;
            var rounded=System.Numerics.BigInteger.DivRem(raw,fullDenominator,out var remainder);
            if(System.Numerics.BigInteger.Abs(remainder)*2>=fullDenominator)rounded+=raw.Sign;
            if(fixedValue>0 && numerator!=denominator && rounded*fixedDenominator==fixedNumerator)rounded+=numerator>denominator?1:-1;
            if(rounded<minimum)return minimum;
            return rounded>int.MaxValue?int.MaxValue:(int)rounded;
        }
    }

    [Serializable] public struct CrownAttributeChange
    {
        public ECrownAttribute Attribute;
        public int Flat;
        public int Minimum;
        public double Multiplier;
    }

    [Serializable] public sealed class CrownAttributeSource
    {
        public string Id, Description, UnitId, ExcludedUnitId, Duration;
        public int MinimumBaseMove, MinimumBaseArmor;
        public string[] AnyUnitIds=Array.Empty<string>();
        public string[] IncludedUnitIds=Array.Empty<string>(), ExcludedUnitIds=Array.Empty<string>();
        public string[] IncludedModelIds=Array.Empty<string>(),ExcludedModelIds=Array.Empty<string>();
        public string[] AttackIdsOverride;
        public ECrownAttributeLayer Layer;
        public ECrownUnitTag AllTags, AnyTags, ExcludedTags, AddedTags;
        public ECrownAttackTag AttackAllTags, AttackAnyTags, AttackExcludedTags;
        public List<CrownAttributeChange> Changes = new();
        public CrownAttackRollModifier[] RollRules=Array.Empty<CrownAttackRollModifier>();
        public CrownAttackRollModifier[] IncomingRollRules=Array.Empty<CrownAttackRollModifier>();
        internal bool MatchesIdentity(ICrownUnitStats unit)
        {
            var stats=unit as CrownUnitStats;
            int baseMove=MinimumBaseMove==0?0:stats?.Attribute(ECrownAttribute.Move).BaseValue??unit.Move;
            int baseArmor=MinimumBaseArmor==0?0:CrownUnitStats.BaseArmorOf(unit);
            return MatchesIdentity(unit.Id,unit.Tags,baseMove,baseArmor);
        }
        public bool Applies(ICrownUnitStats unit,bool incoming=false)
            => MatchesIdentity(unit) && (incoming || CrownTaskInputs.HasMatchingAttack(unit,AttackAllTags,AttackAnyTags,AttackExcludedTags));
        internal bool AppliesToModel(CrownUnitModelCsvData model)
            =>(IncludedModelIds==null || IncludedModelIds.Length==0 || Array.IndexOf(IncludedModelIds,model?.Id)>=0) &&
              (ExcludedModelIds==null || Array.IndexOf(ExcludedModelIds,model?.Id)<0);

        internal CrownAttributeModifier Modifier(CrownAttributeChange change) => new CrownAttributeModifier
                { Source = string.IsNullOrEmpty(this.Description) ? this.Id : this.Description,
                  SourceId = this.Id, Layer = this.Layer,
                  AttackAllTags=this.AttackAllTags,AttackAnyTags=this.AttackAnyTags,AttackExcludedTags=this.AttackExcludedTags,
                  Flat = change.Flat, Minimum = change.Minimum, Multiplier = change.Multiplier, Duration = this.Duration };

        internal bool MatchesIdentity(string id, ECrownUnitTag tags, int baseMove, int baseArmor)
            => (string.IsNullOrEmpty(UnitId) || UnitId == id) &&
               (string.IsNullOrEmpty(ExcludedUnitId) || ExcludedUnitId != id) &&
               (tags & AllTags) == AllTags && ((AnyTags==0 && (AnyUnitIds==null || AnyUnitIds.Length==0)) || (tags & AnyTags)!=0 || AnyUnitIds!=null && Array.IndexOf(AnyUnitIds,id)>=0) &&
               (tags & ExcludedTags) == 0 &&
               (MinimumBaseMove == 0 || baseMove >= MinimumBaseMove) &&
               (MinimumBaseArmor == 0 || baseArmor >= MinimumBaseArmor) &&
               (IncludedUnitIds == null || IncludedUnitIds.Length == 0 || Array.IndexOf(IncludedUnitIds, id) >= 0) &&
               (ExcludedUnitIds == null || Array.IndexOf(ExcludedUnitIds, id) < 0);
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Id) || Changes == null || MinimumBaseMove < 0 || MinimumBaseArmor < 0) throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0436"));
            if (!Enum.IsDefined(typeof(ECrownAttributeLayer), Layer)) throw new ArgumentException("Invalid attribute layer: " + Id);
            CrownTaskInputs.ValidateAttackTags(AttackAllTags|AttackAnyTags|AttackExcludedTags);
            CrownTaskInputs.ValidateUnitTags(AllTags|AnyTags|ExcludedTags|AddedTags);
            if((AttackAllTags&AttackExcludedTags)!=0)throw new ArgumentException("Conflicting attack tags: "+Id);
            ValidateUnitIds(IncludedUnitIds); ValidateUnitIds(ExcludedUnitIds);
            ValidateUnitIds(IncludedModelIds); ValidateUnitIds(ExcludedModelIds);
            ValidateUnitIds(AttackIdsOverride);
            if(RollRules!=null)for(int i=0;i<RollRules.Length;i++)
            {
                RollRules[i].Validate();
                if(RollRules[i].IncomingAlternativeTags!=0)throw new ArgumentException("Outgoing roll rule has an incoming selector: "+Id);
                for(int j=0;j<i;j++)if(RollRules[i].SameAs(RollRules[j]))throw new ArgumentException("Duplicate roll rule: "+Id);
            }
            if(IncomingRollRules!=null)for(int i=0;i<IncomingRollRules.Length;i++)
            {
                IncomingRollRules[i].Validate();
                if(IncomingRollRules[i].TargetMinBaseArmor>0)throw new ArgumentException("Target base armor is an outgoing roll condition: "+Id);
                if(IncomingRollRules[i].TargetFromBehind)throw new ArgumentException("Rear condition is an outgoing roll rule: "+Id);
                if((IncomingRollRules[i].AttackIds?.Length??0)>0)
                    throw new ArgumentException("Incoming roll rules select observable attack tags, not definition IDs: "+Id);
                for(int j=0;j<i;j++)if(IncomingRollRules[i].SameAs(IncomingRollRules[j]))
                    throw new ArgumentException("Duplicate incoming roll rule: "+Id);
            }
            var units=new HashSet<string>(StringComparer.Ordinal);
            if(AnyUnitIds!=null)foreach(var unit in AnyUnitIds)if(string.IsNullOrWhiteSpace(unit) || !units.Add(unit))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0437")+Id);
            var seen = new HashSet<ECrownAttribute>();
            foreach (var change in Changes)
                if ((AttackAllTags|AttackAnyTags|AttackExcludedTags)!=0 && !CrownTaskInputs.IsAttackAttribute(change.Attribute) || change.Attribute < 0 || change.Attribute >= ECrownAttribute.Count || !Enum.IsDefined(typeof(ECrownAttribute),change.Attribute) || !seen.Add(change.Attribute) ||
                    double.IsNaN(change.Multiplier) || double.IsInfinity(change.Multiplier) || change.Multiplier < 0 || change.Multiplier > 100 ||
                    change.Multiplier>0 && change.Multiplier<.000001 ||
                    Layer == ECrownAttributeLayer.Settlement && change.Flat < 0 ||
                    Layer == ECrownAttributeLayer.Growth && (change.Flat < 0 || change.Multiplier < 1 ||
                        change.Multiplier != 1 && change.Attribute != ECrownAttribute.Hp && change.Attribute != ECrownAttribute.Shield &&
                        change.Attribute != ECrownAttribute.DamageMin && change.Attribute != ECrownAttribute.DamageMax))
                    throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0439") + Id);
        }
        private void ValidateUnitIds(string[] values)
        {
            if (values == null) return;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var value in values)
                if (string.IsNullOrWhiteSpace(value) || !seen.Add(value))
                    throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0437") + Id);
        }
        public CrownAttributeSource Copy()
            => new CrownAttributeSource { Id=Id, Description=Description, UnitId=UnitId, ExcludedUnitId=ExcludedUnitId,
                Duration=Duration, Layer=Layer, MinimumBaseMove=MinimumBaseMove, MinimumBaseArmor=MinimumBaseArmor,
                IncludedUnitIds=IncludedUnitIds==null?Array.Empty<string>():(string[])IncludedUnitIds.Clone(),
                ExcludedModelIds=ExcludedModelIds==null?Array.Empty<string>():(string[])ExcludedModelIds.Clone(),
                IncludedModelIds=IncludedModelIds==null?Array.Empty<string>():(string[])IncludedModelIds.Clone(),
                AttackIdsOverride=AttackIdsOverride==null?null:(string[])AttackIdsOverride.Clone(),
                ExcludedUnitIds=ExcludedUnitIds==null?Array.Empty<string>():(string[])ExcludedUnitIds.Clone(),
                AllTags=AllTags, AnyTags=AnyTags, ExcludedTags=ExcludedTags, AddedTags=AddedTags,
                AttackAllTags=AttackAllTags,AttackAnyTags=AttackAnyTags,AttackExcludedTags=AttackExcludedTags,
                AnyUnitIds=AnyUnitIds==null?Array.Empty<string>():(string[])AnyUnitIds.Clone(),
                Changes=new List<CrownAttributeChange>(Changes), RollRules=CopyRollRules(RollRules), IncomingRollRules=CopyRollRules(IncomingRollRules) };
        private static CrownAttackRollModifier[] CopyRollRules(CrownAttackRollModifier[] rules)
        {
            if(rules==null)return Array.Empty<CrownAttackRollModifier>();
            var result=new CrownAttackRollModifier[rules.Length];
            for(int i=0;i<result.Length;i++)result[i]=rules[i].Copy();
            return result;
        }
    }

    public sealed class CrownUnitStats : ICrownUnitStats
    {
        // Only the cached recruitment projection carries this list. Live units own their skills.
        internal string[] SpawnSkillIds;
        internal int HeroRecruitmentGold=CrownHeroRules.RecruitmentGold;
        internal int ReceivedAttackRounds, MeleeCounterRounds, UsedFirstAttackModes;
        internal bool NextAttackMagical;
        public int CombatAttribute(ECrownAttribute key,ECrownAttackTag tags=0)=>Attribute(key).Value(0,attackTags:tags);
        internal bool HasDodge=>ReceivedAttackRounds<CombatAttribute(ECrownAttribute.DodgeAttackRounds);
        private ICrownUnitStats m_Base;
        internal CrownIncomingDamageListeners IncomingDamageListeners;
        internal readonly List<CrownAttackRollEntry> RollEntries=new();
        internal readonly List<CrownAttackRollEntry> IncomingRollEntries=new();
        private readonly CrownAttribute[] m_Attributes = new CrownAttribute[(int)ECrownAttribute.Count];
        public CrownUnitStats() { for (int i = 0; i < m_Attributes.Length; i++) m_Attributes[i] = new CrownAttribute(); }
        public CrownAttribute Attribute(ECrownAttribute key) => m_Attributes[(int)key];
        internal void Reset(ICrownUnitStats data)
        {
            SpawnSkillIds=null;
            HeroRecruitmentGold=CrownHeroRules.RecruitmentGold;
            ReceivedAttackRounds=MeleeCounterRounds=UsedFirstAttackModes=0;NextAttackMagical=false;
            m_SelectedAttack[0]=null;
            m_WeaponAttackIds=null;
            IncomingDamageListeners=null;
            RollEntries.Clear();
            IncomingRollEntries.Clear();
            Tags=data.Tags;
            var tagFlags=CrownTagEffectRules.Resolve(Tags);
            m_Base = data;m_VisualId=data.VisualId;m_PortraitKey=data.PortraitKey;m_DisplayNameKey=null;
            TagFlags=tagFlags;
            m_Attributes[(int)ECrownAttribute.Hp].BaseValue = data.Hp;
            m_Attributes[(int)ECrownAttribute.Shield].BaseValue = data.Shield;
            m_Attributes[(int)ECrownAttribute.DamageMin].BaseValue = data.DamageMin;
            m_Attributes[(int)ECrownAttribute.DamageMax].BaseValue = data.DamageMax;
            m_Attributes[(int)ECrownAttribute.Strikes].BaseValue = data.Strikes;
            m_Attributes[(int)ECrownAttribute.Armor].BaseValue = data.Armor;
            m_Attributes[(int)ECrownAttribute.Move].BaseValue = data.Move;
            m_Attributes[(int)ECrownAttribute.MinRange].BaseValue = data.MinRange;
            m_Attributes[(int)ECrownAttribute.MaxRange].BaseValue = data.MaxRange;
            m_Attributes[(int)ECrownAttribute.Food].BaseValue = data.Food;
            m_Attributes[(int)ECrownAttribute.Gold].BaseValue = data.Gold;
            m_Attributes[(int)ECrownAttribute.Supply].BaseValue = data.Supply;
            m_Attributes[(int)ECrownAttribute.HealMin].BaseValue = data.HealMin;
            m_Attributes[(int)ECrownAttribute.HealMax].BaseValue = data.HealMax;
            m_Attributes[(int)ECrownAttribute.HealRange].BaseValue = data.HealRange;
            m_Attributes[(int)ECrownAttribute.ScatterCount].BaseValue = data.ScatterCount;
            m_Attributes[(int)ECrownAttribute.AntiCavalryOrFlying].BaseValue = data.AntiCavalryOrFlying;
            m_Attributes[(int)ECrownAttribute.AntiArcher].BaseValue=data.AntiArcher;
            m_Attributes[(int)ECrownAttribute.AntiArcherOrMage].BaseValue=data.AntiArcherOrMage;
            m_Attributes[(int)ECrownAttribute.AntiMage].BaseValue=data.AntiMage;
            m_Attributes[(int)ECrownAttribute.Regeneration].BaseValue=data.Regeneration;
            m_Attributes[(int)ECrownAttribute.CounterDamageReduction].BaseValue=data.CounterDamageReduction;
            m_Attributes[(int)ECrownAttribute.ProductionCount].BaseValue=data.ProductionCount;
            m_Attributes[(int)ECrownAttribute.SpMax].BaseValue=data is CrownUnitStats runtime?runtime.SpMax:(data as CrownUnitCsvData)?.SpMax??20;
            m_Attributes[(int)ECrownAttribute.SpRecovery].BaseValue=data is CrownUnitStats current?current.SpRecovery:(data as CrownUnitCsvData)?.SpRecovery??5;

            foreach (var attribute in m_Attributes) attribute.ClearModifiers();
        }
        private string m_VisualId,m_PortraitKey,m_DisplayNameKey;
        private CrownAttackCsvData m_ModelAttack,m_ModelHealing;
        internal CrownUnitModelCsvData Model { get; private set; }
        internal void SetModel(CrownUnitModelCsvData model)
        {
            Model=model;
            Tags|=model.AddedTags;
            ResolveTagFlags();
            m_VisualId=model.Id;
            m_PortraitKey=model.PortraitKey; m_DisplayNameKey=model.DisplayNameKey;
            m_ModelAttack=null;
            m_ModelHealing=null;
            if(model.HpOverride>=0)Attribute(ECrownAttribute.Hp).BaseValue=model.HpOverride;
            if(model.ArmorOverride>=0)Attribute(ECrownAttribute.Armor).BaseValue=model.ArmorOverride;
            if(model.MoveOverride>=0)Attribute(ECrownAttribute.Move).BaseValue=model.MoveOverride;
            if(model.AttackIdsOverride!=null)SetAttackOverrides(model.AttackIdsOverride);
        }
        internal void SetAttackOverrides(string[] ids)
        {
            m_WeaponAttackIds=ids;
            m_ModelAttack=m_ModelHealing=null;
            foreach(string id in ids)
            {
                var attack=DataApi.GetData<CrownAttackCsvData>(id) ??
                    throw new InvalidOperationException("Missing loadout attack: "+Id+" / "+id);
                if(attack.SkillOnly)throw new InvalidOperationException("Skill attack in unit loadout: "+Id+" / "+id);
                if(attack.IsHealing)m_ModelHealing??=attack;
                else m_ModelAttack??=attack;
            }
            SetAttackBasis(m_ModelAttack);
            Attribute(ECrownAttribute.HealMin).BaseValue=m_ModelHealing?.DamageMin??0;
            Attribute(ECrownAttribute.HealMax).BaseValue=m_ModelHealing?.DamageMax??0;
            Attribute(ECrownAttribute.HealRange).BaseValue=m_ModelHealing?.MaxRange??0;
        }
        internal void AddTags(CrownAttributeSource source)
        {
            // Tag grants select against the immutable identity, before ordinary modifiers.
            if(source.AddedTags!=0 && source.AppliesToModel(Model) && source.MatchesIdentity(m_Base))Tags|=source.AddedTags;
        }
        internal void ResolveTagFlags()=>TagFlags=CrownTagEffectRules.Resolve(Tags);
        internal void Add(CrownAttributeSource source)
        {
            // Attack tag filters are evaluated against the actual payload by the modifier and roll rules.
            // A spell may match even when none of the ordinary attacks do.
            if(!source.AppliesToModel(Model) || !source.MatchesIdentity(this))return;
            if(source.IncomingRollRules!=null)
                foreach(var rule in source.IncomingRollRules)
                    IncomingRollEntries.Add(new CrownAttackRollEntry(source.Id,rule,source.AttackAllTags,source.AttackAnyTags,source.AttackExcludedTags));
            if(source.RollRules!=null)foreach(var rule in source.RollRules)RollEntries.Add(new CrownAttackRollEntry(source.Id,rule,source.AttackAllTags,source.AttackAnyTags,source.AttackExcludedTags));
            foreach (var change in source.Changes)
                Attribute(change.Attribute).AddModifier(source.Modifier(change));
        }
        internal void CopyFrom(CrownUnitStats source)
        {
            SpawnSkillIds=null;
            HeroRecruitmentGold=source.HeroRecruitmentGold;
            ReceivedAttackRounds=source.ReceivedAttackRounds;MeleeCounterRounds=source.MeleeCounterRounds;UsedFirstAttackModes=source.UsedFirstAttackModes;NextAttackMagical=source.NextAttackMagical;
            m_SelectedAttack[0]=source.m_SelectedAttack[0];
            m_WeaponAttackIds=source.m_WeaponAttackIds;
            IncomingDamageListeners=source.IncomingDamageListeners;
            RollEntries.Clear();RollEntries.AddRange(source.RollEntries);
            IncomingRollEntries.Clear();IncomingRollEntries.AddRange(source.IncomingRollEntries);
            Tags=source.Tags;TagFlags=source.TagFlags;
            m_Base = source.m_Base;m_VisualId=source.m_VisualId;m_PortraitKey=source.m_PortraitKey;m_DisplayNameKey=source.m_DisplayNameKey;
            Model=source.Model;
            m_ModelAttack=source.m_ModelAttack;m_ModelHealing=source.m_ModelHealing;
            for (int i = 0; i < m_Attributes.Length; i++)
            {
                m_Attributes[i].CopyFrom(source.m_Attributes[i]);
            }
        }
        internal void Clear()
        {
            SpawnSkillIds=null;
            HeroRecruitmentGold=CrownHeroRules.RecruitmentGold;
            ReceivedAttackRounds=MeleeCounterRounds=UsedFirstAttackModes=0;NextAttackMagical=false;
            m_SelectedAttack[0]=null;
            m_WeaponAttackIds=null;
            IncomingDamageListeners=null;
            Tags=ECrownUnitTag.None;TagFlags=CrownUnitFlags.None;
            RollEntries.Clear();
            IncomingRollEntries.Clear();
            m_Base = null;m_VisualId=m_PortraitKey=m_DisplayNameKey=null;
            Model=null;m_ModelAttack=m_ModelHealing=null;
            foreach (var attribute in m_Attributes) { attribute.BaseValue = 0; attribute.ClearModifiers(); }
        }
        public string Id => m_Base.Id;
        public int FootprintWidth => m_Base.FootprintWidth;
        public int FootprintHeight => m_Base.FootprintHeight;
        internal string ModelDisplayNameKey => string.IsNullOrEmpty(m_DisplayNameKey)?null:m_DisplayNameKey;
        public string DisplayName => ModelDisplayNameKey is string key?BbxCommon.LocApi.GetLocText(key):m_Base.DisplayName;
        public string PortraitKey => m_PortraitKey;
        public string VisualId => m_VisualId;
        public CrownMovement Movement => string.IsNullOrEmpty(Model?.MovementOverride)?m_Base.Movement:Enum.Parse<CrownMovement>(Model.MovementOverride);
        public int Tier => m_Base.Tier;
        private string[] m_WeaponAttackIds;
        private string[] ModelAttackIds=>m_WeaponAttackIds;
        private bool HasAttack=>m_SelectedAttack[0]!=null || (ModelAttackIds==null?m_Base.Strikes>0:m_ModelAttack!=null);
        public bool Indirect => ModelAttackIds==null?m_Base.Indirect:m_ModelAttack?.Indirect==true;
        public bool Healer => ModelAttackIds==null?m_Base.Healer:m_ModelHealing!=null;
        public bool Scatter => ModelAttackIds==null?m_Base.Scatter:m_ModelAttack?.Scatter==true;
        public bool Reload => ModelAttackIds==null?m_Base.Reload:m_ModelAttack?.Reload==true;
        public ECrownUnitTag Tags { get; private set; }
        public CrownUnitFlags TagFlags { get; private set; }
        private readonly string[] m_SelectedAttack=new string[1];
        public string[] AttackIds=>m_SelectedAttack[0]==null?ModelAttackIds??m_Base.AttackIds:m_SelectedAttack;
        internal void SelectSummonAttack(CrownSummonState summon)
        {
            string id=summon?.AttackId;
            if(id!=null)
            {
                var definition=DataApi.GetData<CrownSummonCsvData>(summon.DefinitionId);
                if(definition==null || definition.UnitId!=Id || id!=definition.AttackId && Array.IndexOf(definition.AlternateAttackIds,id)<0)
                    throw new ArgumentException("Invalid summon attack: "+id);
            }
            m_SelectedAttack[0]=id;
            if(id!=null)SetAttackBasis(DataApi.GetData<CrownAttackCsvData>(id)??throw new ArgumentException("Missing selected attack: "+id));
        }
        private void SetAttackBasis(CrownAttackCsvData attack)
        {
            Attribute(ECrownAttribute.DamageMin).BaseValue=attack?.DamageMin??0;
            Attribute(ECrownAttribute.DamageMax).BaseValue=attack?.DamageMax??0;
            Attribute(ECrownAttribute.Strikes).BaseValue=attack?.Strikes??0;
            Attribute(ECrownAttribute.MinRange).BaseValue=attack?.MinRange??0;
            Attribute(ECrownAttribute.MaxRange).BaseValue=attack?.MaxRange??0;
            Attribute(ECrownAttribute.ScatterCount).BaseValue=attack?.ScatterCount??1;
        }
        internal ECrownAttackTag? DefaultAttackTags(ECrownAttribute key)
        {
            if(!CrownTaskInputs.IsAttackAttribute(key))return null;
            bool heal=key is ECrownAttribute.HealMin or ECrownAttribute.HealMax or ECrownAttribute.HealRange;
            foreach(var id in AttackIds)
            {
                var attack=DataApi.GetData<CrownAttackCsvData>(id);
                if(attack!=null && attack.IsHealing==heal)return attack.EffectiveTags;
            }
            return null;
        }
        public int AntiCavalryOrFlying=>Attribute(ECrownAttribute.AntiCavalryOrFlying).Value(0,attackTags:DefaultAttackTags(ECrownAttribute.AntiCavalryOrFlying));
        public int AntiArcher=>Attribute(ECrownAttribute.AntiArcher).Value(0,attackTags:DefaultAttackTags(ECrownAttribute.AntiArcher));
        public int AntiArcherOrMage=>Attribute(ECrownAttribute.AntiArcherOrMage).Value(0,attackTags:DefaultAttackTags(ECrownAttribute.AntiArcherOrMage));
        public int AntiMage=>Attribute(ECrownAttribute.AntiMage).Value(0,attackTags:DefaultAttackTags(ECrownAttribute.AntiMage));
        public int ProductionCount=>HasFixedHeroCosts || m_Base is CrownUnitCsvData {Unique:true}
            ?1:Attribute(ECrownAttribute.ProductionCount).Value(1);
        public int Regeneration=>Attribute(ECrownAttribute.Regeneration).Value(0);
        public int CounterDamageReduction=>Math.Clamp(Attribute(ECrownAttribute.CounterDamageReduction).Value(0),0,100);
        public int SpMax=>Attribute(ECrownAttribute.SpMax).Value(0);
        public int SpRecovery=>Attribute(ECrownAttribute.SpRecovery).Value(0);

        public int Hp => Attribute(ECrownAttribute.Hp).Value(1);
        public int Shield => Attribute(ECrownAttribute.Shield).Value(0);
        public int DamageMin => !HasAttack ? 0 : Attribute(ECrownAttribute.DamageMin).Value(0,attackTags:DefaultAttackTags(ECrownAttribute.DamageMin));
        public int DamageMax => !HasAttack ? 0 : Math.Max(DamageMin, Attribute(ECrownAttribute.DamageMax).Value(0,attackTags:DefaultAttackTags(ECrownAttribute.DamageMax)));
        public int Strikes => !HasAttack ? 0 : Attribute(ECrownAttribute.Strikes).Value(1,attackTags:DefaultAttackTags(ECrownAttribute.Strikes));
        public int Armor => Attribute(ECrownAttribute.Armor).Value(0);
        internal static int BaseArmorOf(ICrownUnitStats unit)
            => unit is CrownUnitStats stats ? stats.Attribute(ECrownAttribute.Armor).BaseValue : unit?.Armor ?? 0;
        public int Move => Attribute(ECrownAttribute.Move).Value(0);
        public int MinRange => !HasAttack ? 0 : Attribute(ECrownAttribute.MinRange).Value(0,attackTags:DefaultAttackTags(ECrownAttribute.MinRange));
        public int MaxRange => !HasAttack ? 0 : Math.Max(MinRange, Attribute(ECrownAttribute.MaxRange).Value(0,attackTags:DefaultAttackTags(ECrownAttribute.MaxRange)));
        internal bool HasFixedHeroCosts => m_Base != null && (m_Base.Tags & ECrownUnitTag.Hero) != 0;
        public int Food => HasFixedHeroCosts?0:Attribute(ECrownAttribute.Food).Value(0);
        public int Gold => HasFixedHeroCosts?HeroRecruitmentGold:Attribute(ECrownAttribute.Gold).Value(0);
        public int Supply => HasFixedHeroCosts?CrownHeroRules.Supply:Attribute(ECrownAttribute.Supply).Value(0, floorOnly:true);
        public int HealMin => !Healer ? 0 : Attribute(ECrownAttribute.HealMin).Value(0,attackTags:DefaultAttackTags(ECrownAttribute.HealMin));
        public int HealMax => !Healer ? 0 : Math.Max(HealMin, Attribute(ECrownAttribute.HealMax).Value(0,attackTags:DefaultAttackTags(ECrownAttribute.HealMax)));
        public int HealRange => !Healer ? 0 : Attribute(ECrownAttribute.HealRange).Value(0,attackTags:DefaultAttackTags(ECrownAttribute.HealRange));
        public int ScatterCount => Attribute(ECrownAttribute.ScatterCount).Value(1,attackTags:DefaultAttackTags(ECrownAttribute.ScatterCount));
        public int Attack => (int)(((long)DamageMin + DamageMax) / 2);
    }
}
