using System;
using System.Globalization;
using System.Text.RegularExpressions;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Resolves technology, skill and upgrade descriptions from their CSV effect inputs, preserving TMP markup.</summary>
    public static class CrownTechnologyText
    {
        private static readonly Regex Placeholder=new Regex(@"\{([^{}:]+)(?::([^{}]+))?\}",RegexOptions.CultureInvariant);
        public static string Get(string key,TaskBlackboardInjection blackboard)=>Get(key,blackboard,null);
        public static string Get(string key,TaskBlackboardInjection blackboard,CrownSkillCsvData skill,CrownUnitCsvData unit=null)
            =>Format(LocApi.GetLocText(key),blackboard,skill,unit);
        public static string Format(string template,TaskBlackboardInjection blackboard)=>Format(template,blackboard,null);
        public static string Format(string template,TaskBlackboardInjection blackboard,CrownSkillCsvData skill,CrownUnitCsvData unit=null)
        {
            if(string.IsNullOrEmpty(template))return template;
            return Placeholder.Replace(template,match=>
            {
                string key=match.Groups[1].Value,format=match.Groups[2].Success?match.Groups[2].Value:null;
                object value=Read(blackboard,key,skill,unit);
                return value is IFormattable number?number.ToString(format,CultureInfo.InvariantCulture):value.ToString();
            });
        }
        private static object Read(TaskBlackboardInjection data,string key,CrownSkillCsvData skill=null,CrownUnitCsvData unit=null)
        {
            if(key=="Unit.GoldUpkeep")return unit==null?(object)LocApi.GetLocText("CROWN_UPKEEP_UNIT_RATE"):unit.GoldUpkeep;
            if(key=="Rules.UpkeepHpLossPercent")return DataApi.GetData<CrownRulesData>().UpkeepHpLossPercent;
            if(key.StartsWith("Skill.",StringComparison.Ordinal))
            {
                var reference=key.Split(new[]{'.'},3);
                if(reference.Length!=3)throw new FormatException("Invalid description skill reference: "+key);
                var target=DataApi.GetData<CrownSkillCsvData>(reference[1])
                    ??throw new FormatException("Missing description skill: "+reference[1]);
                return Read(target.IsPassive?target.PassiveBlackboard:target.EffectBlackboard,reference[2],target);
            }
            if (skill == null && key.StartsWith("Attack.", StringComparison.Ordinal))
            {
                var attack = DataApi.GetData<CrownAttackCsvData>(data.GetString("AttackId"))
                    ?? throw new FormatException("Missing technology attack for " + key);
                return key switch { "Attack.MaxRange" => attack.MaxRange, "Attack.DamageMin" => attack.DamageMin,
                    "Attack.DamageMax" => attack.DamageMax, _ => throw new FormatException("Unknown attack field: " + key) };
            }
            if(skill!=null)
            {
                if(key.StartsWith("Attack.Build.",StringComparison.Ordinal))
                    return Read(DataApi.GetData<CrownAttackCsvData>(skill.AttackId)?.BuildBlackboard,key.Substring(13));
                if(key==nameof(skill.SpCost))return skill.SpCost;
                if(key==nameof(skill.GoldCost))return skill.GoldCost;
                if(key==nameof(skill.FoodCost))return skill.FoodCost;
                if(key==nameof(skill.Cooldown))return skill.Cooldown;
                if(key=="Attack.DamageMultiplier")
                    return (DataApi.GetData<CrownAttackCsvData>(skill.AttackId)
                        ??throw new FormatException("Missing skill attack: "+skill.AttackId)).DamageMultiplier;
                if(key=="Attack.DamageMin" || key=="Attack.DamageMax")
                {
                    string attackId=string.IsNullOrEmpty(skill.AttackId)?skill.EffectBlackboard.GetString("AttackId"):skill.AttackId;
                    var attack=DataApi.GetData<CrownAttackCsvData>(attackId)
                        ??throw new FormatException("Missing skill attack: "+skill.AttackId);
                    return key=="Attack.DamageMin"?attack.DamageMin:attack.DamageMax;
                }
                if(key.StartsWith("Cast.",StringComparison.Ordinal))return Read(skill.CastCellBlackboard,key.Substring(5));
                if(key.StartsWith("Target.",StringComparison.Ordinal))return Read(skill.TargetBlackboard,key.Substring(7));
                if(key.StartsWith("Effect.",StringComparison.Ordinal))return Read(skill.EffectBlackboard,key.Substring(7));
                if(key.StartsWith("Summon.",StringComparison.Ordinal))
                {
                    var summon=DataApi.GetData<CrownSummonCsvData>(skill.SummonId)
                        ??throw new FormatException("Missing description summon: "+skill.SummonId);
                    if(key=="Summon.ConstructionTurns")return summon.ConstructionTurns;
                    if(key=="Summon.Lifetime")return summon.Lifetime;
                    var summoned=DataApi.GetData<CrownUnitCsvData>(summon.UnitId)
                        ??throw new FormatException("Missing description summon unit: "+summon.UnitId);
                    if(key=="Summon.Hp")return CrownAttributeRules.InnateStats(summoned).Hp;
                    if(key=="Summon.Armor")return summoned.Armor;
                    if(key=="Summon.Move")return summoned.Move;
                    if(key=="Summon.FootprintWidth")return summoned.FootprintWidth;
                    if(key=="Summon.FootprintHeight")return summoned.FootprintHeight;
                }
            }
            if(data!=null)foreach(var entry in data.Entries)if(entry.Key==key)
            {
                switch(entry.ValueType)
                {
                    case ETaskBlackboardInjectionValueType.Bool:return entry.LongValue!=0;
                    case ETaskBlackboardInjectionValueType.Int:
                    case ETaskBlackboardInjectionValueType.Long:return entry.LongValue;
                    case ETaskBlackboardInjectionValueType.Float:
                    case ETaskBlackboardInjectionValueType.Double:return entry.DoubleValue;
                    case ETaskBlackboardInjectionValueType.String:return entry.StringValue??string.Empty;
                }
            }
            // Attribute modifiers are authored in the Changes blackboard value as Attribute:Flat:Multiplier.
            // Read the original value, never a second display-only copy of the effect.
            var path=key.Split('.');
            if(data!=null && path.Length==3 && path[0]=="RollRules" && (path[2]=="Advantage" || path[2]=="Disadvantage" || path[2]=="TargetHpBelowPercent"))
                foreach(var rule in CrownAttackRollRules.Parse(data.GetString("RollRules")))
                    if(Array.IndexOf(rule.AttackIds,path[1])>=0)
                        return RollValue(rule,path[2]);
            if(data!=null && path.Length==2 && (path[0]=="RollRules" || path[0]=="IncomingRollRules"))
            {
                var rules=CrownAttackRollRules.Parse(data.GetString(path[0]));
                if(rules.Length==1 && path[1]=="Advantage")return rules[0].Advantage;
                if(rules.Length==1 && path[1]=="Disadvantage")return rules[0].Disadvantage;
                if(rules.Length==1 && path[1]=="TargetHpBelowPercent")return rules[0].TargetHpBelowPercent;
            }
            if(data!=null && path.Length==3 && path[0].EndsWith("Changes",StringComparison.Ordinal) && (path[2]=="Flat" || path[2]=="Multiplier" || path[2]=="Percent"))
                foreach(var change in data.GetString(path[0]).Split('|'))
                {
                    var parts=change.Split(':');
                    if(parts.Length==3 && parts[0]==path[1])
                    {
                        double value=double.Parse(parts[path[2]=="Flat"?1:2],CultureInfo.InvariantCulture);
                        return path[2]=="Percent"?value-1:value;
                    }
                }
            if(data!=null && path.Length>1)
                foreach(var entry in data.Entries)
                    if(entry.Key==path[0] && entry.ValueType==ETaskBlackboardInjectionValueType.String &&
                        TaskBlackboardInjection.TryParse(entry.StringValue,out var nested,out _))
                        return Read(nested,key.Substring(path[0].Length+1));
            throw new FormatException("Unknown combat description configuration key: "+key);
        }
        private static int RollValue(CrownAttackRollModifier rule,string field)
            =>field=="Advantage"?rule.Advantage:field=="Disadvantage"?rule.Disadvantage:rule.TargetHpBelowPercent;
    }
}
