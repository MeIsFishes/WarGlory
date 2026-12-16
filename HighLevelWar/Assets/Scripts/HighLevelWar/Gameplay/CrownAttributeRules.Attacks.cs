using System;
using System.Collections.Generic;
using System.Text;
using BbxCommon;

namespace HighLevelWar
{
    public readonly struct CrownAttackDescription
    {
        public readonly string Name, Basic, Sources;
        internal readonly string Rolls;
        public CrownAttackDescription(string name,string basic,string sources):this(name,basic,sources,string.Empty){}
        internal CrownAttackDescription(string name,string basic,string sources,string rolls)
        {Name=name;Basic=basic;Sources=sources;Rolls=rolls;}
    }

    public static partial class CrownAttributeRules
    {
        private static string FinalNumber(string value)=>"<size=+4><b>"+value+"</b></size>";
        public static string DescribeAttacks(ICrownUnitStats unit)
        {
            var text=new StringBuilder();
            foreach(var id in unit.AttackIds)
            {
                var entry=DescribeAttack(unit,id);
                if(text.Length>0)text.Append("\n\n");
                text.Append("<b>").Append(entry.Name).Append("</b>\n").Append(entry.Basic);
                if(entry.Sources.Length>0)text.Append("\n\n").Append(entry.Sources);
            }
            return text.ToString();
        }

        public static CrownAttackDescription DescribeAttack(ICrownUnitStats unit,string id) => DescribeAttack(unit,id,null);

        internal static CrownAttackDescription DescribeAttack(ICrownUnitStats unit,string id,Func<string,string,bool,string> formatRow,
            Func<bool,string,string,int,string> formatRoll=null,Func<string,string> formatDetails=null,bool skill=false)
        {
            var attack=new CrownAttackProfile(unit,id);var definition=attack.Definition;
            string damageLabel=LocApi.GetLocText(definition.IsHealing?"CROWN_TEXT_0061":"CROWN_ATTACK_TOOLTIP_DAMAGE");
            string amount=AttackInterval(attack.Minimum,attack.Maximum);
            string Row(string key,string value)
            {
                if(formatRow==null)return LocApi.GetLocText(key,value);
                const string placeholder="\u001f";
                string localized=LocApi.GetLocText(key,placeholder);
                int split=localized.IndexOf(placeholder,StringComparison.Ordinal);
                return split<0?localized:formatRow(localized.Substring(0,split).TrimEnd(),value+localized.Substring(split+1),false);
            }
            var basic=new StringBuilder();
            var sources=new StringBuilder();
            var rolls=formatRoll==null?sources:new StringBuilder();
            bool inlineDetails=formatDetails!=null;
            var details=inlineDetails?new StringBuilder():sources;
            string prefix=inlineDetails?"- ":null;
            var basis=attack.DamageBasis;
            var stats=unit as CrownUnitStats;
            void AddBasic(string text){AttackSourceLine(basic);basic.Append(text);}
            void AddModifiers(ECrownAttribute low,ECrownAttribute high,string label,int baseLow,int baseHigh,
                ECrownAttackTag tags,bool damage=false,bool ignoreLow=false)
            {
                if(stats!=null)AppendAttackModifierPair(details,stats,low,high,label,baseLow,baseHigh,tags,damage,ignoreLow,prefix);
            }
            void FlushDetails()
            {
                if(!inlineDetails || details.Length==0)return;
                AddBasic(formatDetails(details.ToString()));
                details.Clear();
            }
            void AddConditionalBonuses()
            {
                if(definition.IsHealing)return;
                if(stats!=null)foreach(var pair in AttackBonusAttributes)
                {
                    int index=Array.IndexOf(basis.BonusTags,pair.Item1),value=index<0?0:basis.BonusValues[index];
                    AddModifiers(pair.Item2,pair.Item2,AttributeName(pair.Item2),value,value,attack.DamageTags);
                }
                foreach(var tag in attack.BonusKinds)
                {
                    int bonus=attack.BonusForTag(tag);
                    if(bonus==0)continue;
                    AttackSourceLine(details);
                    details.Append(prefix).Append(LocApi.GetLocText(
                        inlineDetails?"CROWN_ATTACK_TOOLTIP_TARGET_BONUS":"CROWN_ATTACK_ATTRIBUTE_BONUS",
                        BonusTargetTags(tag),bonus.ToString("+0;-0;0")));
                }
            }

            string attackTags=Row("CROWN_ATTACK_TOOLTIP_TAGS",AttackTags(definition.Tags));
            if(formatRow==null)AddBasic(attackTags);
            AddBasic(formatRow==null?LocApi.GetLocText("CROWN_ATTACK_TOOLTIP_VALUE",damageLabel,amount):formatRow(damageLabel,amount,true));
            if(!string.IsNullOrEmpty(definition.DamageSourceAttackId) || definition.DamageMultiplier!=1)
                details.Append(LocApi.GetLocText("CROWN_ATTACK_TOOLTIP_DAMAGE_SOURCE",basis.DisplayName,
                    (definition.DamageMultiplier*100).ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)));
            AddModifiers(definition.IsHealing?ECrownAttribute.HealMin:ECrownAttribute.DamageMin,
                definition.IsHealing?ECrownAttribute.HealMax:ECrownAttribute.DamageMax,damageLabel,basis.DamageMin,basis.DamageMax,
                attack.DamageTags,damage:true);
            if(inlineDetails)AddConditionalBonuses();
            FlushDetails();
            if(formatRow!=null)AddBasic(attackTags);

            // Skill range comes from its casting graph.
            if(!skill)
            {
                AddBasic(Row("CROWN_ATTACK_ATTRIBUTE_RANGE",AttackInterval(attack.MinRange,attack.MaxRange)));
                AddModifiers(ECrownAttribute.MinRange,definition.IsHealing?ECrownAttribute.HealRange:ECrownAttribute.MaxRange,
                    LocApi.GetLocText("CROWN_TEXT_0857"),definition.MinRange,definition.MaxRange,attack.EffectiveTags,ignoreLow:definition.IsHealing);
                FlushDetails();
            }

            AddModifiers(ECrownAttribute.Strikes,ECrownAttribute.Strikes,AttributeName(ECrownAttribute.Strikes),
                definition.Strikes,definition.Strikes,attack.EffectiveTags);
            if(attack.Strikes!=1 || (inlineDetails && details.Length>0))
                AddBasic(Row("CROWN_ATTACK_ATTRIBUTE_STRIKES",attack.Strikes.ToString()));
            FlushDetails();
            // Skill target tasks select the landing cells, independent of the ordinary scatter count.
            if(!skill && definition.Scatter)
            {
                AddBasic(Row("CROWN_ATTACK_ATTRIBUTE_SCATTER",attack.ScatterCount.ToString()));
                AddModifiers(ECrownAttribute.ScatterCount,ECrownAttribute.ScatterCount,
                    LocApi.GetLocText("CROWN_ATTACK_TOOLTIP_SCATTER"),definition.ScatterCount,definition.ScatterCount,attack.EffectiveTags);
                FlushDetails();
            }
            if(!skill && definition.SkillOnly)AddBasic(LocApi.GetLocText("CROWN_ATTACK_ATTRIBUTE_SKILL"));
            if(definition.Reload)AddBasic(Row("CROWN_ATTACK_TOOLTIP_RELOAD",attack.ReloadTurns.ToString()));
            if(!inlineDetails)AddConditionalBonuses();
            if(!definition.IsHealing)
            {
                var payload=CrownAttackData.Create(attack);
                try
                {
                    foreach(var explanation in payload.Explanations)
                    {AttackSourceLine(sources);sources.Append("<color=").Append(explanation.Color).Append(">").Append(explanation.Text).Append("</color>");}
                    foreach(var factor in payload.Factors)
                    {
                        if(factor.Kind is not (ECrownAttackFactorKind.Advantage or ECrownAttackFactorKind.Disadvantage))continue;
                        string target="";
                        if(factor.TargetAnyTags!=0)target=JoinTargetTags(factor.TargetAnyTags,"CROWN_ATTACK_TARGET_OR");
                        if(factor.TargetAllTags!=0){if(target.Length>0)target+=" "+LocApi.GetLocText("CROWN_ATTACK_TARGET_AND").Trim()+" ";target+=JoinTargetTags(factor.TargetAllTags,"CROWN_ATTACK_TARGET_AND");}
                        if(target.Length==0)target=LocApi.GetLocText("CROWN_ATTACK_TARGET_UNRESTRICTED");
                        if(factor.TargetExcludedTags!=0)target=LocApi.GetLocText("CROWN_ATTACK_TARGET_EXCLUDE_SUFFIX",target,JoinTargetTags(factor.TargetExcludedTags,"CROWN_ATTACK_TARGET_OR"));
                        if(factor.TargetMinBaseArmor>0)target=LocApi.GetLocText("CROWN_ATTACK_TARGET_MIN_BASE_ARMOR",target,factor.TargetMinBaseArmor);
                        if(factor.TargetHpBelowPercent>0)target=LocApi.GetLocText("CROWN_ATTACK_TARGET_HP_BELOW",target,factor.TargetHpBelowPercent);
                        AppendRollLine(rolls,factor.Kind==ECrownAttackFactorKind.Advantage,target,factor.Text,factor.Amount,formatRoll);
                    }
                }
                finally{payload.CollectToPool();}
            }
            return new CrownAttackDescription(definition.DisplayName,basic.ToString(),sources.ToString().TrimStart('\n'),
                formatRoll==null?string.Empty:rolls.ToString());
        }

        private static readonly (ECrownUnitTag,ECrownAttribute)[] AttackBonusAttributes={
            (ECrownUnitTag.Infantry,ECrownAttribute.AntiInfantry),
            (ECrownUnitTag.CavalryOrFlying,ECrownAttribute.AntiCavalryOrFlying),(ECrownUnitTag.Archer,ECrownAttribute.AntiArcher),
            (ECrownUnitTag.Mage,ECrownAttribute.AntiMage),(ECrownUnitTag.ArchersOrMages,ECrownAttribute.AntiArcherOrMage),
            (ECrownUnitTag.Ranged,ECrownAttribute.AntiRanged),(ECrownUnitTag.CavalryOrGiant,ECrownAttribute.AntiCavalryOrGiant)};
        private static string AttackInterval(int minimum,int maximum)=>minimum==maximum?minimum.ToString():minimum+" ~ "+maximum;
        private static void AttackSourceLine(StringBuilder text){if(text.Length>0)text.Append('\n');}
        private static bool AttackModifierVisible(CrownAttributeModifier modifier,ECrownAttackTag tags)
            =>modifier.AppliesTo(tags) && (modifier.Flat!=0 || modifier.Multiplier!=1);
        private static bool SameAttackModifierSource(CrownAttributeModifier a,CrownAttributeModifier b)
            =>a.SourceId==b.SourceId && a.Source==b.Source && a.Layer==b.Layer && a.Duration==b.Duration &&
                a.AttackAllTags==b.AttackAllTags && a.AttackAnyTags==b.AttackAnyTags && a.AttackExcludedTags==b.AttackExcludedTags;
        private static void AppendAttackModifierPair(StringBuilder text,CrownUnitStats stats,ECrownAttribute low,ECrownAttribute high,
            string label,int baseLow,int baseHigh,ECrownAttackTag tags,bool damage,bool ignoreLow,string prefix)
        {
            var lows=stats.Attribute(low).Modifiers;var highs=stats.Attribute(high).Modifiers;bool any=false;
            if(!ignoreLow)foreach(var m in lows)if(AttackModifierVisible(m,tags)){any=true;break;}
            if(!any)foreach(var m in highs)if(AttackModifierVisible(m,tags)){any=true;break;}
            if(!any)return;
            AttackSourceLine(text);
            string baseValue=AttackInterval(baseLow,baseHigh);
            if(prefix==null)text.Append(LocApi.GetLocText("CROWN_ATTACK_TOOLTIP_BASE",label,baseValue));
            else text.Append(prefix).Append(LocApi.GetLocText("CROWN_ATTACK_TOOLTIP_INLINE_BASE",baseValue));
            if(!ignoreLow)foreach(var m in lows)
            {
                if(!AttackModifierVisible(m,tags))continue;
                CrownAttributeModifier? other=null;
                if(low!=high)foreach(var n in highs)if(AttackModifierVisible(n,tags) && SameAttackModifierSource(m,n)){other=n;break;}
                AppendAttackModifier(text,label,m,other,low!=high,damage,prefix);
            }
            if(low==high)return;
            foreach(var m in highs)
            {
                if(!AttackModifierVisible(m,tags))continue;
                bool found=false;
                if(!ignoreLow)foreach(var n in lows)if(AttackModifierVisible(n,tags) && SameAttackModifierSource(m,n)){found=true;break;}
                if(!found)AppendAttackModifier(text,label,null,m,true,damage,prefix);
            }
        }
        private static void AppendAttackModifier(StringBuilder text,string label,CrownAttributeModifier? low,CrownAttributeModifier? high,bool pair,bool damage,string prefix)
        {
            var source=low??high.Value;int a=low?.Flat??0,b=pair?high?.Flat??0:a;
            AttackSourceLine(text);text.Append(prefix).Append(string.IsNullOrEmpty(source.Source)?source.SourceId:source.Source).Append(": ");
            if(a!=0 || b!=0)
                text.Append(damage?LocApi.GetLocText("CROWN_ATTACK_TOOLTIP_DAMAGE_ADD",label,a,b):
                    LocApi.GetLocText("CROWN_ATTACK_TOOLTIP_VALUE",label,pair?a.ToString("+0;-0;0")+" ~ "+b.ToString("+0;-0;0"):a.ToString("+0;-0;0")));
            double x=low?.Multiplier??1,y=pair?high?.Multiplier??1:x;
            if(x!=1 || y!=1)
            {
                if(a!=0 || b!=0)text.Append(" · ");
                text.Append(label).Append(' ');
                string Factor(double value)=>source.Layer==ECrownAttributeLayer.Legacy?"×"+value.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture):
                    ((value-1)*100).ToString("+0.###;-0.###;0",System.Globalization.CultureInfo.InvariantCulture)+"%";
                text.Append(Factor(x));if(pair && x!=y)text.Append(" ~ ").Append(Factor(y));
            }
            text.Append(Duration(source));
        }
        private static string AttackTargetTagName(ECrownUnitTag tag)=>tag==ECrownUnitTag.Archer?LocApi.GetLocText("CROWN_ATTACK_TARGET_ARCHER"):Tags(tag);
        public static string BonusTargetTags(ECrownUnitTag tags)
            =>JoinTargetTags((tags&ECrownUnitTag.Archer)!=0?tags|ECrownUnitTag.Crossbow:tags,"CROWN_ATTACK_TARGET_OR");
        private static string JoinTargetTags(ECrownUnitTag tags,string separatorKey)
        {
            var names=SimplePool<List<string>>.Alloc();names.Clear();
            try
            {
                foreach(var tag in CrownAttackRules.BonusTagKinds)
                {int flag=(int)tag;if(flag!=0 && (flag&(flag-1))==0 && (tags&tag)!=0)names.Add(AttackTargetTagName(tag));}
                return string.Join(" "+LocApi.GetLocText(separatorKey).Trim()+" ",names);
            }
            finally{names.Clear();names.CollectToPool();}
        }
        private static void AppendRollLine(StringBuilder text,bool advantage,string target,string source,int layers,Func<bool,string,string,int,string> formatRoll)
        {
            string line=LocApi.GetLocText(advantage?"CROWN_ATTACK_ROLL_ADVANTAGE":"CROWN_ATTACK_ROLL_DISADVANTAGE",target);
            if(formatRoll!=null)
            {
                AttackSourceLine(text);
                text.Append(formatRoll(advantage,line,source,layers));
                return;
            }
            if(!string.IsNullOrEmpty(source) || layers>1)
                line+=LocApi.GetLocText("CROWN_ATTACK_ROLL_REASON",(source??"")+(layers>1?LocApi.GetLocText("CROWN_ATTACK_ROLL_LAYERS",layers):""));
            text.Append("\n<color=").Append(advantage?"#80C884":"#E8877E").Append('>').Append(line).Append("</color>");
        }
    }
}
