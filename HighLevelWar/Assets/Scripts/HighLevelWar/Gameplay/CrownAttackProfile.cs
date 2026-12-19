using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>A selected attack with the owning unit's current attribute modifiers.</summary>
    public readonly struct CrownAttackProfile
    {
        public readonly ICrownUnitStats Unit;
        public readonly CrownAttackCsvData Definition;
        // A scaled skill borrows the weapon values but keeps its own skill and upgrade flags.
        private readonly ECrownAttackTag m_ContextTags;
        private readonly CrownArmyState buildingOwner;
        internal readonly bool ConvertedToMagic;
        public ECrownAttackTag Tags=>ConvertedToMagic?(Definition.Tags&~ECrownAttackTag.Physical)|ECrownAttackTag.Magical:Definition.Tags;
        public ECrownAttackTag EffectiveTags=>Tags|m_ContextTags;
        public CrownDamageType DamageType=>ConvertedToMagic?CrownDamageType.Magical:Definition.DamageType;
        public CrownAttackProfile(ICrownUnitStats unit,string attackId) : this(unit,attackId,null) { }
        private CrownAttackProfile(ICrownUnitStats unit,string attackId,ECrownAttackTag? contextTags)
        {
            buildingOwner=null;
            Unit=unit;
            Definition=DataApi.GetData<CrownAttackCsvData>(attackId)
                ??throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0063")+attackId);
            // This is a value projection, not permission to cast. Skills supply their payload
            // explicitly. A weapon used as the damage basis still has to belong to the unit.
            if(unit==null || !Definition.SkillOnly && Array.IndexOf(unit.AttackIds,attackId)<0)
                throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0062")+attackId);
            m_ContextTags=contextTags??Definition.ContextTags;
            ConvertedToMagic=!Definition.IsHealing && unit is CrownUnitStats stats && stats.NextAttackMagical &&
                (Definition.Tags&ECrownAttackTag.Magical)==0;
        }
        internal CrownAttackProfile(CrownArmyState buildingOwner, string attackId)
        {
            this.buildingOwner = buildingOwner;
            Unit = null;
            Definition = DataApi.GetData<CrownAttackCsvData>(attackId)
                ?? throw new ArgumentException("Unknown building attack: " + attackId);
            m_ContextTags=Definition.ContextTags;
            ConvertedToMagic=false;
        }
        private int Value(ECrownAttribute attribute,int value,int minimum=0)
        {
            if (Unit is CrownUnitStats stats) return stats.ValueOf(attribute,minimum,value,EffectiveTags);
            if (buildingOwner == null) return Math.Max(minimum,value);
            CrownAttribute projected = null;
            try
            {
                foreach (var source in buildingOwner.Progression.AttributeSources)
                {
                    if (!source.Id.StartsWith(CrownTechnologyRules.SourcePrefix, StringComparison.Ordinal) ||
                        !source.MatchesIdentity(null, ECrownUnitTag.Building, 0, 0)) continue;
                    foreach (var change in source.Changes)
                    {
                        if (change.Attribute != attribute) continue;
                        var modifier = source.Modifier(change);
                        if (!modifier.AppliesTo(EffectiveTags)) continue;
                        projected ??= SimplePool<CrownAttribute>.Alloc();
                        projected.AddModifier(modifier);
                    }
                }
                return projected?.Value(minimum, 1, value, EffectiveTags) ?? Math.Max(minimum,value);
            }
            finally
            {
                if (projected != null) { projected.ClearModifiers(); SimplePool<CrownAttribute>.Collect(projected); }
            }
        }
        private CrownAttackProfile DamageSource
        {
            get
            {
                if(Definition.DamageSourceAttackId is not (CrownAttackCsvData.OwnMeleeDamageSource or CrownAttackCsvData.OwnRangedDamageSource))
                    return new CrownAttackProfile(Unit,Definition.DamageBasis.Id,m_ContextTags);
                return new CrownAttackProfile(Unit,ResolveAttackId(Unit,Definition.DamageSourceAttackId),m_ContextTags);
            }
        }
        internal static string ResolveAttackId(ICrownUnitStats unit,string attackId)
        {
            if(attackId is not (CrownAttackCsvData.OwnMeleeDamageSource or CrownAttackCsvData.OwnRangedDamageSource))return attackId;
            var tag=attackId==CrownAttackCsvData.OwnRangedDamageSource?ECrownAttackTag.Ranged:ECrownAttackTag.Melee;
            foreach(var id in unit.AttackIds)
            {
                var attack=DataApi.GetData<CrownAttackCsvData>(id);
                if(attack!=null && !attack.SkillOnly && !attack.IsHealing && (attack.Tags&tag)!=0)return id;
            }
            throw new ArgumentException("No "+tag+" weapon for skill attack: "+unit.Id);
        }
        private int ScaleDamage(int value)
        {
            if(value<=0)return 0;
            if(Definition.DamageMultiplier>=int.MaxValue/(double)value)return int.MaxValue;
            return (int)decimal.Round(value*(decimal)Definition.DamageMultiplier,0,MidpointRounding.AwayFromZero);
        }
        public int Minimum=>ScaleDamage(string.IsNullOrEmpty(Definition.DamageSourceAttackId)?
            Value(Definition.IsHealing?ECrownAttribute.HealMin:ECrownAttribute.DamageMin,Definition.DamageMin):DamageSource.Minimum);
        public int Maximum=>Math.Max(Minimum,ScaleDamage(string.IsNullOrEmpty(Definition.DamageSourceAttackId)?
            Value(Definition.IsHealing?ECrownAttribute.HealMax:ECrownAttribute.DamageMax,Definition.DamageMax):DamageSource.Maximum));
        public int Strikes=>Value(ECrownAttribute.Strikes,Definition.Strikes,1);
        public int MinRange=>Definition.IsHealing?Definition.MinRange:Value(ECrownAttribute.MinRange,Definition.MinRange,Math.Min(1,Definition.MinRange));
        public int MaxRange=>Math.Max(MinRange,Value(Definition.IsHealing?ECrownAttribute.HealRange:ECrownAttribute.MaxRange,Definition.MaxRange,1));
        public int ArmorPenetration=>Math.Min(100,Value(ECrownAttribute.ArmorPenetration,0));
        public int ReloadTurns=>Definition.Reload?Value(ECrownAttribute.ReloadTurns,Definition.ReloadTurns):0;
        public int ScatterCount=>ScatterCountFrom(Definition.ScatterCount);
        internal int ScatterCountFrom(int count)=>Value(ECrownAttribute.ScatterCount,count,1);
        internal ECrownAttackTag DamageTags=>string.IsNullOrEmpty(Definition.DamageSourceAttackId)?EffectiveTags:DamageSource.EffectiveTags;
        internal CrownAttackCsvData DamageBasis=>string.IsNullOrEmpty(Definition.DamageSourceAttackId)?Definition:DamageSource.Definition;
        internal string AnimationGroup=>Definition.AnimationGroupId==CrownAttackCsvData.OwnMeleeDamageSource
            ?DamageBasis.AnimationGroupId:Definition.AnimationGroupId;
        public ECrownUnitTag[] BonusKinds=>DamageBasis.BonusKinds;
        public int BonusForTag(ECrownUnitTag tag)
        {
            if(Definition.IsHealing || tag==ECrownUnitTag.None)return 0;
            if(!string.IsNullOrEmpty(Definition.DamageSourceAttackId))return ScaleDamage(DamageSource.BonusForTag(tag));
            int index=Array.IndexOf(Definition.BonusTags,tag),value=index<0?0:Definition.BonusValues[index];
            // Existing technology modifiers apply to each attack's own base value.
            var attribute=tag switch
            {
                ECrownUnitTag.Infantry=>ECrownAttribute.AntiInfantry,
                ECrownUnitTag.CavalryOrFlying=>ECrownAttribute.AntiCavalryOrFlying, ECrownUnitTag.Archer=>ECrownAttribute.AntiArcher,
                ECrownUnitTag.ArchersOrMages=>ECrownAttribute.AntiArcherOrMage, ECrownUnitTag.Mage=>ECrownAttribute.AntiMage,
                ECrownUnitTag.Ranged=>ECrownAttribute.AntiRanged, ECrownUnitTag.CavalryOrGiant=>ECrownAttribute.AntiCavalryOrGiant,
                _=>ECrownAttribute.Count
            };
            return ScaleDamage(attribute==ECrownAttribute.Count?value:Value(attribute,value));
        }
    }

    public static class CrownAttackRules
    {
        internal static readonly ECrownUnitTag[] BonusTagKinds=(ECrownUnitTag[])Enum.GetValues(typeof(ECrownUnitTag));
        public static CrownAttackProfile? Available(CrownBattleState state,CrownUnitState unit,int distance,bool healing=false,string requestedId=null,bool counter=false,bool? scatter=null,bool allowSkill=false)
            =>FindAvailable(state,unit,distance,healing,requestedId,counter,scatter,allowSkill,false,out _);

        internal static CrownAttackProfile? FindAvailable(CrownBattleState state,CrownUnitState unit,int distance,bool healing,string requestedId,
            bool counter,bool? scatter,bool allowSkill,bool explain,out bool reloading)
        {
            reloading=false;
            if(CrownBuffRules.IsFrozen(unit) || counter && CrownBuffRules.IsStunned(unit) || (counter ? unit.Channel!=null : CrownChannelRules.BlocksActions(unit)) ||
                unit.Summon?.Completed==false || CrownSummonRules.ActionBlocked(unit) && (counter || !allowSkill))
            {
                if(explain)
                {
                    var weapon=Select(CrownBoardRules.UnitData(unit),distance,healing,requestedId,counter,scatter);
                    reloading=weapon.HasValue && weapon.Value.Definition.Reload && CrownBuffRules.CannotAttack(state,unit);
                }
                return null;
            }
            var stats=CrownBoardRules.UnitData(unit);
            if(allowSkill && !string.IsNullOrEmpty(requestedId) && DataApi.GetData<CrownAttackCsvData>(requestedId)?.SkillOnly==true)
            {
                if(counter || !CrownSkillRules.OwnsPayload(unit,requestedId))return null;
                var payload=new CrownAttackProfile(stats,requestedId);
                if(payload.Definition.Reload && CrownBuffRules.CannotAttack(state,unit))return null;
                return Matches(payload,distance,healing,false,scatter,true)?payload:null;
            }
            foreach(var id in stats.AttackIds)
            {
                if(!string.IsNullOrEmpty(requestedId) && id!=requestedId)continue;
                var profile=new CrownAttackProfile(stats,id);
                if(!Matches(profile,distance,healing,counter,scatter,false))continue;
                if(profile.Definition.Reload && CrownBuffRules.CannotAttack(state,unit))
                {
                    reloading|=!profile.Definition.SkillOnly;
                    continue;
                }
                return profile;
            }
            return null;
        }
        public static void Grid(CrownBattleState state,CrownUnitState unit,IEnumerable<CrownCell> origins,Dictionary<CrownCell,CrownAttackCsvData> output,string requestedId=null)
            =>FillGrid(state,unit,origins,output,requestedId,true);

        internal static void FillGrid(CrownBattleState state,CrownUnitState unit,IEnumerable<CrownCell> origins,
            Dictionary<CrownCell,CrownAttackCsvData> output,string requestedId,bool checkOccupancy)
        {
            output.Clear();if(CrownBuffRules.IsFrozen(unit))return;var stats=CrownBoardRules.UnitData(unit);var map=CrownBoardRules.Map(state);
            var shape=new CrownNavigationQuery(stats);
            foreach(var id in stats.AttackIds)
            {
                if(!string.IsNullOrEmpty(requestedId) && id!=requestedId)continue;
                var attack=new CrownAttackProfile(stats,id);
                if(attack.Definition.SkillOnly || attack.Definition.Reload && CrownBuffRules.CannotAttack(state,unit))continue;
                int minRange=attack.MinRange,maxRange=attack.MaxRange;
                foreach(var origin in origins)
                {
                    if(checkOccupancy && CrownBoardRules.Occupant(state,unit,origin)!=null)continue;
                    var footprint=shape.At(origin);
                    for(int y=(int)Math.Max(0,(long)footprint.Top-maxRange);y<=Math.Min(map.Height-1,(long)footprint.Bottom+maxRange);y++)
                    for(int x=(int)Math.Max(0,(long)origin.X-maxRange);x<=Math.Min(map.Width-1,(long)footprint.Right+maxRange);x++)
                    {
                        var cell=new CrownCell(x,y);int distance=footprint.DistanceTo(cell);
                        if(distance>=minRange && distance<=maxRange && !output.ContainsKey(cell))output.Add(cell,attack.Definition);
                    }
                }
            }
        }
        public static CrownAttackProfile? Select(ICrownUnitStats unit,int distance,bool healing=false,string requestedId=null,bool counter=false,bool? scatter=null,bool allowSkill=false)
        {
            if(allowSkill && !counter && !string.IsNullOrEmpty(requestedId) && DataApi.GetData<CrownAttackCsvData>(requestedId)?.SkillOnly==true)
            {
                var payload=new CrownAttackProfile(unit,requestedId);
                return Matches(payload,distance,healing,false,scatter,true)?payload:null;
            }
            foreach(var id in unit.AttackIds)
            {
                if(!string.IsNullOrEmpty(requestedId) && id!=requestedId)continue;
                var attack=new CrownAttackProfile(unit,id);
                if(Matches(attack,distance,healing,counter,scatter,false))return attack;
            }
            return null;
        }
        private static bool Matches(CrownAttackProfile attack,int distance,bool healing,bool counter,bool? scatter,bool allowSkill)
            =>(!attack.Definition.SkillOnly || allowSkill && !counter) && attack.Definition.IsHealing==healing &&
                (!counter || distance==1 && !healing && !attack.Definition.Indirect && !attack.Definition.Scatter) &&
                (!scatter.HasValue || attack.Definition.Scatter==scatter.Value) &&
                InRange(distance,attack.MinRange,attack.MaxRange);
        internal static bool InRange(int distance,int minimum,int maximum)=>distance>=minimum && distance<=maximum;

        public static bool MatchesBonusTag(ECrownUnitTag bonusTag,ECrownUnitTag targetTags)
        {
            if(bonusTag==ECrownUnitTag.None)return false;
            if((bonusTag&ECrownUnitTag.Archer)!=0)bonusTag|=ECrownUnitTag.Crossbow;
            return (targetTags & bonusTag)!=0;
        }
        public static int Bonus(CrownAttackProfile attack,ICrownUnitStats target)=>Bonus(attack,target.Tags);
        public static int Bonus(CrownAttackProfile attack,ECrownUnitTag targetTags)
        {
            long result=0;
            foreach(var tag in attack.BonusKinds)if(MatchesBonusTag(tag,targetTags))result+=attack.BonusForTag(tag);
            return (int)Math.Min(int.MaxValue,result);
        }
    }
}
