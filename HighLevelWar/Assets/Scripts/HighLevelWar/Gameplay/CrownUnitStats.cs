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
        private int[] m_Values;
        private int m_Index;
        internal void Bind(int[] values,int index){m_Values=values;m_Index=index;}
        public int BaseValue
        {
            get=>m_Values[m_Index];
            internal set { if(m_Values[m_Index]==value)return;m_Values[m_Index]=value;InvalidateValues(); }
        }
        private readonly List<CrownAttributeModifier> Entries = new();
        private bool m_HasCachedValue;
        private (int minimum,double multiplier,int basis,long tags,bool floor) m_CachedQuery;
        private int m_CachedValue;
        private struct CachedValue
        {
            internal (int minimum,double multiplier,int basis,long tags,bool floor) Query;
            internal int Value;
        }
        private CachedValue[] m_OtherValues;
        private int m_OtherCount;
        public System.Collections.ObjectModel.ReadOnlyCollection<CrownAttributeModifier> Modifiers { get; }
        public CrownAttribute() : this(new int[1],0) { }
        internal CrownAttribute(int[] values,int index)
        { m_Values=values;m_Index=index;Modifiers=Entries.AsReadOnly(); }
        private void InvalidateValues()
        { m_HasCachedValue=false;m_OtherCount=0; }
        internal void AddModifier(CrownAttributeModifier modifier)
        { Entries.Add(modifier);InvalidateValues(); }
        internal void ClearModifiers()
        { if(Entries.Count==0)return;Entries.Clear();InvalidateValues(); }
        internal void CopyFrom(CrownAttribute source)
        {
            if(ReferenceEquals(this,source))return;
            if(Entries.Count==0 && source.Entries.Count==0)
            {
                BaseValue=source.BaseValue;
                return;
            }
            m_Values[m_Index]=source.BaseValue;Entries.Clear();Entries.AddRange(source.Entries);InvalidateValues();
        }
        internal static int Unmodified(int basis,int minimum,bool floorOnly)
            =>basis==0 && !floorOnly ? minimum : Math.Max(minimum,basis);
        public int Value(int minimum = 0, double extraMultiplier = 1, int? baseValue = null, ECrownAttackTag? attackTags = null, bool floorOnly = false)
        {
            int basis=baseValue??BaseValue;
            if(Entries.Count==0 && extraMultiplier==1)
            {
                // Normal rounding maps a zero basis to the minimum, even for negative minima.
                return Unmodified(basis,minimum,floorOnly);
            }
            // A null selector is distinct from None. A long sentinel lies outside the enum's int domain.
            long tagKey=attackTags.HasValue?(long)attackTags.Value:long.MinValue;
            var query=(minimum,extraMultiplier,basis,tagKey,floorOnly);
            if(m_HasCachedValue)
            {
                if(m_CachedQuery.Equals(query))return m_CachedValue;
                for(int i=0;i<m_OtherCount;i++)
                    if(m_OtherValues[i].Query.Equals(query))return m_OtherValues[i].Value;
            }
            int value=CalculateValue(minimum,extraMultiplier,baseValue,attackTags,floorOnly);
            // Most attributes have one query shape; allocate a lookup only for additional shapes.
            if(!m_HasCachedValue){m_CachedQuery=query;m_CachedValue=value;m_HasCachedValue=true;}
            else
            {
                // Bounded secondary shapes. Misses always use the authoritative calculation.
                m_OtherValues??=new CachedValue[2];
                if(m_OtherCount==m_OtherValues.Length && m_OtherCount<16)
                    Array.Resize(ref m_OtherValues,m_OtherCount*2);
                if(m_OtherCount<m_OtherValues.Length)
                    m_OtherValues[m_OtherCount++]=new CachedValue{Query=query,Value=value};
            }
            return value;
        }
        private decimal AdditiveBasis(int basis,ECrownAttackTag? tags,out decimal growth,out decimal settlement)
        {
            decimal fixedValue=basis;growth=settlement=1;
            foreach(var modifier in Entries)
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
            foreach(var modifier in Entries)
                if(modifier.Layer==ECrownAttributeLayer.Legacy && modifier.AppliesTo(tags))legacy*=(decimal)modifier.Multiplier;
            return (fixedValue,growth*settlement*legacy,legacy);
        }
        private int CalculateValue(int minimum,double extraMultiplier,int? baseValue,ECrownAttackTag? attackTags,bool floorOnly)
        {
            foreach(var modifier in Entries)
                if(modifier.Minimum>0 && modifier.Minimum>minimum && modifier.AppliesTo(attackTags))
                    minimum=modifier.Minimum;
            decimal fixedValue=AdditiveBasis(baseValue??BaseValue,attackTags,out decimal growth,out decimal settlement);
            if(floorOnly)
            {
                decimal multiplier=(decimal)extraMultiplier;
                foreach(var entry in Entries)
                    if(entry.Layer==ECrownAttributeLayer.Legacy && entry.AppliesTo(attackTags))multiplier*=(decimal)entry.Multiplier;
                return (int)Math.Clamp(decimal.Floor(fixedValue*growth*settlement*multiplier),minimum,int.MaxValue);
            }
            fixedValue*=growth*settlement;
            bool zero=extraMultiplier==0;
            foreach (var modifier in Entries)
            {
                if (modifier.Layer != ECrownAttributeLayer.Legacy || !modifier.AppliesTo(attackTags)) continue;
                zero |= modifier.Multiplier==0;
            }
            if(zero || fixedValue==0)return minimum;
            try
            {
                decimal product=(decimal)extraMultiplier;
                foreach(var modifier in Entries)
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
        // Only live projections observed by AI acquire a buffer. No battle or unit references.
        internal CrownAiAttackBuffer ObservedAttacks;
        private void InvalidateObservedAttacks()
        {
            if(ObservedAttacks==null)return;
            ObservedAttacks.Clear();
            SimplePool<CrownAiAttackBuffer>.Collect(ObservedAttacks);
            ObservedAttacks=null;
        }
        public int CombatAttribute(ECrownAttribute key,ECrownAttackTag tags=0)=>ValueOf(key,tags:tags);
        internal bool HasDodge=>ReceivedAttackRounds<CombatAttribute(ECrownAttribute.DodgeAttackRounds);
        private ICrownUnitStats m_Base;
        internal CrownTechnologyIndex.UnitEffects Technology;
        internal CrownIncomingDamageListeners IncomingDamageListeners=>Technology?.Incoming;
        internal readonly List<CrownAttackRollEntry> RollEntries=new();
        internal readonly List<CrownAttackRollEntry> IncomingRollEntries=new();
        private const int RowSize=(int)ECrownAttribute.Count;
        private int m_Offset=0;
        // Detached projections and reserves own one row. Return its storage when a unit joins.
        private sealed class LocalRow
        {
            internal readonly int[] Values=new int[RowSize];
            internal readonly CrownAttribute[] Modifiers=new CrownAttribute[RowSize];
        }
        private LocalRow local;
        private int[] m_BaseValues;
        private CrownAttribute[] m_Attributes;
        internal CrownUnitTable Table {get;private set;}
        public CrownUnitStats()
        {
            local=SimplePool<LocalRow>.Alloc();m_BaseValues=local.Values;m_Attributes=local.Modifiers;
        }
        internal CrownUnitStats(CrownUnitTable table,int row)
        {
            Table=table;m_BaseValues=table.Values;m_Attributes=table.Modifiers;m_Offset=row*RowSize;
            Array.Clear(m_BaseValues,m_Offset,RowSize);
        }
        // Rebind existing modifier objects in place, including after table growth or ordered removal.
        internal void BindRow(CrownUnitTable table,int row)
        {
            var next=table==null?SimplePool<LocalRow>.Alloc():null;
            int[] values=table?.Values??next.Values;
            var modifiers=table?.Modifiers??next.Modifiers;
            int offset=row*RowSize;
            Array.Copy(m_BaseValues,m_Offset,values,offset,RowSize);
            Array.Copy(m_Attributes,m_Offset,modifiers,offset,RowSize);
            Array.Clear(m_Attributes,m_Offset,RowSize);
            if(local!=null)
            {
                Array.Clear(local.Values,0,RowSize);
                SimplePool<LocalRow>.Collect(local);
            }
            Table=table;local=next;
            m_BaseValues=values;m_Attributes=modifiers;m_Offset=offset;
            for(int i=offset;i<offset+RowSize;i++)modifiers[i]?.Bind(values,i);
        }
        public CrownAttribute Attribute(ECrownAttribute key)
            => m_Attributes[m_Offset+(int)key]??=new CrownAttribute(m_BaseValues,m_Offset+(int)key);
        internal bool HasModifiers(ECrownAttribute key)=>m_Attributes[m_Offset+(int)key]?.Modifiers.Count>0;
        internal int ValueOf(ECrownAttribute key,int minimum=0,int? basis=null,ECrownAttackTag? tags=null,bool floorOnly=false)
        {
            if(HasModifiers(key))return m_Attributes[m_Offset+(int)key].Value(minimum,1,basis,tags,floorOnly);
            return CrownAttribute.Unmodified(basis??m_BaseValues[m_Offset+(int)key],minimum,floorOnly);
        }
        internal int AttackValue(ECrownAttribute key,int minimum=0)
            => HasModifiers(key)?m_Attributes[m_Offset+(int)key].Value(minimum,attackTags:DefaultAttackTags(key))
                :CrownAttribute.Unmodified(m_BaseValues[m_Offset+(int)key],minimum,false);

        internal void Reset(ICrownUnitStats data)
        {
            InvalidateObservedAttacks();
            SpawnSkillIds=null;
            HeroRecruitmentGold=CrownHeroRules.RecruitmentGold;
            ReceivedAttackRounds=MeleeCounterRounds=UsedFirstAttackModes=0;NextAttackMagical=false;
            m_SelectedAttack[0]=null;
            m_WeaponAttackIds=null;
            Technology=null;
            RollEntries.Clear();
            IncomingRollEntries.Clear();
            Tags=data.Tags;
            var tagFlags=CrownTagEffectRules.Resolve(Tags);
            m_Base = data;m_VisualId=data.VisualId;m_PortraitKey=data.PortraitKey;m_DisplayNameKey=null;
            TagFlags=tagFlags;
            m_BaseValues[m_Offset+(int)ECrownAttribute.Hp] = data.Hp;
            m_BaseValues[m_Offset+(int)ECrownAttribute.Shield] = data.Shield;
            m_BaseValues[m_Offset+(int)ECrownAttribute.DamageMin] = data.DamageMin;
            m_BaseValues[m_Offset+(int)ECrownAttribute.DamageMax] = data.DamageMax;
            m_BaseValues[m_Offset+(int)ECrownAttribute.Strikes] = data.Strikes;
            m_BaseValues[m_Offset+(int)ECrownAttribute.Armor] = data.Armor;
            m_BaseValues[m_Offset+(int)ECrownAttribute.Move] = data.Move;
            m_BaseValues[m_Offset+(int)ECrownAttribute.MinRange] = data.MinRange;
            m_BaseValues[m_Offset+(int)ECrownAttribute.MaxRange] = data.MaxRange;
            m_BaseValues[m_Offset+(int)ECrownAttribute.Food] = data.Food;
            m_BaseValues[m_Offset+(int)ECrownAttribute.Gold] = data.Gold;
            m_BaseValues[m_Offset+(int)ECrownAttribute.Supply] = data.Supply;
            m_BaseValues[m_Offset+(int)ECrownAttribute.HealMin] = data.HealMin;
            m_BaseValues[m_Offset+(int)ECrownAttribute.HealMax] = data.HealMax;
            m_BaseValues[m_Offset+(int)ECrownAttribute.HealRange] = data.HealRange;
            m_BaseValues[m_Offset+(int)ECrownAttribute.ScatterCount] = data.ScatterCount;
            m_BaseValues[m_Offset+(int)ECrownAttribute.AntiCavalryOrFlying] = data.AntiCavalryOrFlying;
            m_BaseValues[m_Offset+(int)ECrownAttribute.AntiArcher]=data.AntiArcher;
            m_BaseValues[m_Offset+(int)ECrownAttribute.AntiArcherOrMage]=data.AntiArcherOrMage;
            m_BaseValues[m_Offset+(int)ECrownAttribute.AntiMage]=data.AntiMage;
            m_BaseValues[m_Offset+(int)ECrownAttribute.Regeneration]=data.Regeneration;
            m_BaseValues[m_Offset+(int)ECrownAttribute.CounterDamageReduction]=data.CounterDamageReduction;
            m_BaseValues[m_Offset+(int)ECrownAttribute.ProductionCount]=data.ProductionCount;
            m_BaseValues[m_Offset+(int)ECrownAttribute.SpMax]=data is CrownUnitStats runtime?runtime.SpMax:(data as CrownUnitCsvData)?.SpMax??20;
            m_BaseValues[m_Offset+(int)ECrownAttribute.SpRecovery]=data is CrownUnitStats current?current.SpRecovery:(data as CrownUnitCsvData)?.SpRecovery??5;

            for(int i=m_Offset;i<m_Offset+RowSize;i++)m_Attributes[i]?.ClearModifiers();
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
            if(model.HpOverride>=0)m_BaseValues[m_Offset+(int)ECrownAttribute.Hp]=model.HpOverride;
            if(model.ArmorOverride>=0)m_BaseValues[m_Offset+(int)ECrownAttribute.Armor]=model.ArmorOverride;
            if(model.MoveOverride>=0)m_BaseValues[m_Offset+(int)ECrownAttribute.Move]=model.MoveOverride;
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
            m_BaseValues[m_Offset+(int)ECrownAttribute.HealMin]=m_ModelHealing?.DamageMin??0;
            m_BaseValues[m_Offset+(int)ECrownAttribute.HealMax]=m_ModelHealing?.DamageMax??0;
            m_BaseValues[m_Offset+(int)ECrownAttribute.HealRange]=m_ModelHealing?.MaxRange??0;
        }
        internal void AddTags(CrownAttributeSource source)
        {
            // Tag grants select against the immutable identity, before ordinary modifiers.
            if(source.AddedTags!=0 && source.AppliesToModel(Model) && source.MatchesIdentity(m_Base))Tags|=source.AddedTags;
        }
        internal void ResolveTagFlags()=>TagFlags=CrownTagEffectRules.Resolve(Tags);
        internal void RemoveFatigueRoll()
        {
            if(IncomingRollEntries.RemoveAll(entry=>entry.SourceId==CrownBuffRules.FatigueSourceId)>0)
                InvalidateObservedAttacks();
        }
        internal void Add(CrownAttributeSource source)
        {
            InvalidateObservedAttacks();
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
            if(ReferenceEquals(this,source))return;
            InvalidateObservedAttacks();
            SpawnSkillIds=null;
            HeroRecruitmentGold=source.HeroRecruitmentGold;
            ReceivedAttackRounds=source.ReceivedAttackRounds;MeleeCounterRounds=source.MeleeCounterRounds;UsedFirstAttackModes=source.UsedFirstAttackModes;NextAttackMagical=source.NextAttackMagical;
            m_SelectedAttack[0]=source.m_SelectedAttack[0];
            m_WeaponAttackIds=source.m_WeaponAttackIds;
            Technology=source.Technology;
            RollEntries.Clear();RollEntries.AddRange(source.RollEntries);
            IncomingRollEntries.Clear();IncomingRollEntries.AddRange(source.IncomingRollEntries);
            Tags=source.Tags;TagFlags=source.TagFlags;
            m_Base = source.m_Base;m_VisualId=source.m_VisualId;m_PortraitKey=source.m_PortraitKey;m_DisplayNameKey=source.m_DisplayNameKey;
            Model=source.Model;
            m_ModelAttack=source.m_ModelAttack;m_ModelHealing=source.m_ModelHealing;
            Array.Copy(source.m_BaseValues,source.m_Offset,m_BaseValues,m_Offset,RowSize);
            for (int i = 0; i < RowSize; i++)
            {
                if(source.HasModifiers((ECrownAttribute)i))Attribute((ECrownAttribute)i).CopyFrom(source.m_Attributes[source.m_Offset+i]);
                else m_Attributes[m_Offset+i]?.ClearModifiers();
            }
        }
        internal void Clear()
        {
            InvalidateObservedAttacks();
            SpawnSkillIds=null;
            HeroRecruitmentGold=CrownHeroRules.RecruitmentGold;
            ReceivedAttackRounds=MeleeCounterRounds=UsedFirstAttackModes=0;NextAttackMagical=false;
            m_SelectedAttack[0]=null;
            m_WeaponAttackIds=null;
            Technology=null;
            Tags=ECrownUnitTag.None;TagFlags=CrownUnitFlags.None;
            RollEntries.Clear();
            IncomingRollEntries.Clear();
            m_Base = null;m_VisualId=m_PortraitKey=m_DisplayNameKey=null;
            Model=null;m_ModelAttack=m_ModelHealing=null;
            Array.Clear(m_BaseValues,m_Offset,RowSize);
            for(int i=m_Offset;i<m_Offset+RowSize;i++)m_Attributes[i]?.ClearModifiers();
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
            InvalidateObservedAttacks();
            m_BaseValues[m_Offset+(int)ECrownAttribute.DamageMin]=attack?.DamageMin??0;
            m_BaseValues[m_Offset+(int)ECrownAttribute.DamageMax]=attack?.DamageMax??0;
            m_BaseValues[m_Offset+(int)ECrownAttribute.Strikes]=attack?.Strikes??0;
            m_BaseValues[m_Offset+(int)ECrownAttribute.MinRange]=attack?.MinRange??0;
            m_BaseValues[m_Offset+(int)ECrownAttribute.MaxRange]=attack?.MaxRange??0;
            m_BaseValues[m_Offset+(int)ECrownAttribute.ScatterCount]=attack?.ScatterCount??1;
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
        public int AntiCavalryOrFlying=>AttackValue(ECrownAttribute.AntiCavalryOrFlying,0);
        public int AntiArcher=>AttackValue(ECrownAttribute.AntiArcher,0);
        public int AntiArcherOrMage=>AttackValue(ECrownAttribute.AntiArcherOrMage,0);
        public int AntiMage=>AttackValue(ECrownAttribute.AntiMage,0);
        public int ProductionCount=>HasFixedHeroCosts || m_Base is CrownUnitCsvData {Unique:true}
            ?1:ValueOf(ECrownAttribute.ProductionCount,1);
        public int Regeneration=>ValueOf(ECrownAttribute.Regeneration,0);
        public int CounterDamageReduction=>Math.Clamp(ValueOf(ECrownAttribute.CounterDamageReduction,0),0,100);
        public int SpMax=>ValueOf(ECrownAttribute.SpMax,0);
        public int SpRecovery=>ValueOf(ECrownAttribute.SpRecovery,0);

        public int Hp => ValueOf(ECrownAttribute.Hp,1);
        public int Shield => ValueOf(ECrownAttribute.Shield,0);
        public int DamageMin => !HasAttack ? 0 : AttackValue(ECrownAttribute.DamageMin,0);
        public int DamageMax => !HasAttack ? 0 : Math.Max(DamageMin, AttackValue(ECrownAttribute.DamageMax,0));
        public int Strikes => !HasAttack ? 0 : AttackValue(ECrownAttribute.Strikes,1);
        public int Armor => ValueOf(ECrownAttribute.Armor,0);
        internal static int BaseArmorOf(ICrownUnitStats unit)
            => unit is CrownUnitStats stats ? stats.m_BaseValues[stats.m_Offset+(int)ECrownAttribute.Armor] : unit?.Armor ?? 0;
        public int Move => ValueOf(ECrownAttribute.Move,0);
        public int MinRange => !HasAttack ? 0 : AttackValue(ECrownAttribute.MinRange,0);
        public int MaxRange => !HasAttack ? 0 : Math.Max(MinRange, AttackValue(ECrownAttribute.MaxRange,0));
        internal bool HasFixedHeroCosts => m_Base != null && (m_Base.Tags & ECrownUnitTag.Hero) != 0;
        public int Food => HasFixedHeroCosts?0:ValueOf(ECrownAttribute.Food,0);
        public int Gold => HasFixedHeroCosts?HeroRecruitmentGold:ValueOf(ECrownAttribute.Gold,0);
        public int Supply => HasFixedHeroCosts?CrownHeroRules.Supply:ValueOf(ECrownAttribute.Supply,0, floorOnly:true);
        public int HealMin => !Healer ? 0 : AttackValue(ECrownAttribute.HealMin,0);
        public int HealMax => !Healer ? 0 : Math.Max(HealMin, AttackValue(ECrownAttribute.HealMax,0));
        public int HealRange => !Healer ? 0 : AttackValue(ECrownAttribute.HealRange,0);
        public int ScatterCount => AttackValue(ECrownAttribute.ScatterCount,1);
        public int Attack => (int)(((long)DamageMin + DamageMax) / 2);
    }
}
