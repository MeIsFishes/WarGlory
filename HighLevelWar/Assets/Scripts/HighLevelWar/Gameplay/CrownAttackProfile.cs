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
        private readonly bool m_SkillContext;
        internal readonly bool ConvertedToMagic;
        public ECrownAttackTag Tags=>ConvertedToMagic?(Definition.Tags&~ECrownAttackTag.Physical)|ECrownAttackTag.Magical:Definition.Tags;
        public ECrownAttackTag EffectiveTags=>Tags|(m_SkillContext?ECrownAttackTag.Skill:0);
        public CrownDamageType DamageType=>ConvertedToMagic?CrownDamageType.Magical:Definition.DamageType;
        public CrownAttackProfile(ICrownUnitStats unit,string attackId) : this(unit,attackId,false) { }
        private CrownAttackProfile(ICrownUnitStats unit,string attackId,bool skillContext)
        {
            if(unit==null || Array.IndexOf(unit.AttackIds,attackId)<0)
                throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0062")+attackId);
            Unit=unit;
            Definition=DataApi.GetData<CrownAttackCsvData>(attackId)
                ??throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0063")+attackId);
            m_SkillContext=skillContext || Definition.SkillOnly;
            ConvertedToMagic=!Definition.IsHealing && unit is CrownUnitStats stats && stats.NextAttackMagical &&
                (Definition.Tags&ECrownAttackTag.Magical)==0;
        }
        private int Value(ECrownAttribute attribute,int value,int minimum=0)
            =>Unit is CrownUnitStats stats?stats.Attribute(attribute).Value(minimum,1,value,EffectiveTags):Math.Max(minimum,value);
        private CrownAttackProfile DamageSource=>new CrownAttackProfile(Unit,Definition.DamageBasis.Id,m_SkillContext);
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
        public int MinRange=>Definition.IsHealing?Definition.MinRange:Value(ECrownAttribute.MinRange,Definition.MinRange,1);
        public int MaxRange=>Math.Max(MinRange,Value(Definition.IsHealing?ECrownAttribute.HealRange:ECrownAttribute.MaxRange,Definition.MaxRange,1));
        public int ScatterCount=>Value(ECrownAttribute.ScatterCount,Definition.ScatterCount,1);
        public ECrownUnitTag[] BonusKinds=>Definition.DamageBasis.BonusKinds;
        public int BonusForTag(ECrownUnitTag tag)
        {
            if(Definition.IsHealing || tag==ECrownUnitTag.None)return 0;
            if(!string.IsNullOrEmpty(Definition.DamageSourceAttackId))return ScaleDamage(DamageSource.BonusForTag(tag));
            int index=Array.IndexOf(Definition.BonusTags,tag),value=index<0?0:Definition.BonusValues[index];
            // Existing technology modifiers apply to each attack's own base value.
            var attribute=tag switch
            {
                ECrownUnitTag.Large=>ECrownAttribute.AntiLarge, ECrownUnitTag.Armored=>ECrownAttribute.AntiArmor,
                ECrownUnitTag.Flying=>ECrownAttribute.AntiFlying, ECrownUnitTag.Archer=>ECrownAttribute.AntiArcher,
                ECrownUnitTag.ArchersOrMages=>ECrownAttribute.AntiArcherOrMage, ECrownUnitTag.Mage=>ECrownAttribute.AntiMage,
                _=>ECrownAttribute.Count
            };
            return ScaleDamage(attribute==ECrownAttribute.Count?value:Value(attribute,value));
        }
    }

    public static class CrownAttackRules
    {
        internal static readonly ECrownUnitTag[] BonusTagKinds=(ECrownUnitTag[])Enum.GetValues(typeof(ECrownUnitTag));
        public static CrownAttackProfile? Available(CrownBattleState state,CrownUnitState unit,int distance,bool healing=false,string requestedId=null,bool counter=false,bool? scatter=null,bool allowSkill=false)
        {
            if(CrownBuffRules.IsFrozen(unit) || unit.Channel!=null || unit.Summon?.Completed==false || CrownSummonRules.ActionBlocked(unit) && (counter || !allowSkill))return null;
            var stats=CrownBoardRules.UnitData(unit);
            foreach(var id in stats.AttackIds)
            {
                if(!string.IsNullOrEmpty(requestedId) && id!=requestedId)continue;
                var profile=Select(stats,distance,healing,id,counter,scatter,allowSkill);
                if(!profile.HasValue || profile.Value.Definition.Reload && CrownBuffRules.CannotAttack(state,unit))continue;
                return profile;
            }
            return null;
        }
        public static void Grid(CrownBattleState state,CrownUnitState unit,IEnumerable<CrownCell> origins,Dictionary<CrownCell,CrownAttackCsvData> output,string requestedId=null)
        {
            output.Clear();if(CrownBuffRules.IsFrozen(unit))return;var stats=CrownBoardRules.UnitData(unit);var map=CrownBoardRules.Map(state);
            foreach(var id in stats.AttackIds)
            {
                if(!string.IsNullOrEmpty(requestedId) && id!=requestedId)continue;
                var attack=new CrownAttackProfile(stats,id);
                if(attack.Definition.SkillOnly || attack.Definition.Reload && CrownBuffRules.CannotAttack(state,unit))continue;
                foreach(var origin in origins)
                {
                    if(CrownBoardRules.Occupant(state,unit,origin,false,true)!=null)continue;
                    var footprint=CrownBoardRules.Footprint(unit,origin);
                    for(int y=(int)Math.Max(0,(long)footprint.Top-attack.MaxRange);y<=Math.Min(map.Height-1,(long)footprint.Bottom+attack.MaxRange);y++)
                    for(int x=(int)Math.Max(0,(long)origin.X-attack.MaxRange);x<=Math.Min(map.Width-1,(long)footprint.Right+attack.MaxRange);x++)
                    {
                        var cell=new CrownCell(x,y);int distance=footprint.DistanceTo(cell);
                        if(distance>=attack.MinRange && distance<=attack.MaxRange && !output.ContainsKey(cell))output.Add(cell,attack.Definition);
                    }
                }
            }
        }
        public static CrownAttackProfile? Select(ICrownUnitStats unit,int distance,bool healing=false,string requestedId=null,bool counter=false,bool? scatter=null,bool allowSkill=false)
        {
            foreach(var id in unit.AttackIds)
            {
                if(!string.IsNullOrEmpty(requestedId) && id!=requestedId)continue;
                var attack=new CrownAttackProfile(unit,id);
                // Direct ranged weapons are also forbidden as counterattacks, including at melee distance.
                if(attack.Definition.SkillOnly && !allowSkill || attack.Definition.IsHealing!=healing ||
                    counter && (attack.Definition.Indirect || (attack.Definition.Tags&ECrownAttackTag.Ranged)!=0) ||
                    scatter.HasValue && attack.Definition.Scatter!=scatter.Value ||
                    distance<attack.MinRange || distance>attack.MaxRange)continue;
                return attack;
            }
            return null;
        }

        public static bool MatchesBonusTag(ECrownUnitTag bonusTag,ECrownUnitTag targetTags,bool targetLarge)
        {
            if(bonusTag==ECrownUnitTag.None)return false;
            if((bonusTag&ECrownUnitTag.Large)!=0 && targetLarge)return true;
            if((bonusTag&ECrownUnitTag.Archer)!=0)bonusTag|=ECrownUnitTag.Crossbow;
            return (targetTags & bonusTag)!=0;
        }
        public static int Bonus(CrownAttackProfile attack,ICrownUnitStats target)=>Bonus(attack,target.Tags,target.Large);
        public static int Bonus(CrownAttackProfile attack,ECrownUnitTag targetTags,bool targetLarge)
        {
            long result=0;
            foreach(var tag in attack.BonusKinds)if(MatchesBonusTag(tag,targetTags,targetLarge))result+=attack.BonusForTag(tag);
            return (int)Math.Min(int.MaxValue,result);
        }
    }
}
