using System;
using System.Collections.Generic;
using System.Text;
using BbxCommon;

namespace HighLevelWar
{
    public readonly struct CrownAttackDescription
    {
        public readonly string Name, Basic, Sources;
        public CrownAttackDescription(string name,string basic,string sources){Name=name;Basic=basic;Sources=sources;}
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

        public static CrownAttackDescription DescribeAttack(ICrownUnitStats unit,string id)
        {
            var attack=new CrownAttackProfile(unit,id);var definition=attack.Definition;
            string damageLabel=LocApi.GetLocText(definition.IsHealing?"CROWN_TEXT_0061":"CROWN_ATTACK_TOOLTIP_DAMAGE");
            var basic=new StringBuilder(LocApi.GetLocText("CROWN_ATTACK_TOOLTIP_TAGS",AttackTags(definition.Tags)));
            basic.Append('\n').Append(LocApi.GetLocText("CROWN_ATTACK_TOOLTIP_VALUE",damageLabel,AttackInterval(attack.Minimum,attack.Maximum)));
            basic.Append('\n').Append(LocApi.GetLocText("CROWN_ATTACK_ATTRIBUTE_RANGE",AttackInterval(attack.MinRange,attack.MaxRange)));
            if(attack.Strikes!=1)basic.Append('\n').Append(LocApi.GetLocText("CROWN_ATTACK_ATTRIBUTE_STRIKES",attack.Strikes));
            if(definition.Scatter)basic.Append('\n').Append(LocApi.GetLocText("CROWN_ATTACK_ATTRIBUTE_SCATTER",attack.ScatterCount));
            if(definition.SkillOnly)basic.Append('\n').Append(LocApi.GetLocText("CROWN_ATTACK_ATTRIBUTE_SKILL"));
            if(definition.Reload)basic.Append('\n').Append(LocApi.GetLocText("CROWN_ATTACK_TOOLTIP_RELOAD",definition.ReloadTurns));
            var sources=new StringBuilder();
            var basis=definition.DamageBasis;
            if(!string.IsNullOrEmpty(definition.DamageSourceAttackId) || definition.DamageMultiplier!=1)
                sources.Append(LocApi.GetLocText("CROWN_ATTACK_TOOLTIP_DAMAGE_SOURCE",basis.DisplayName,
                    (definition.DamageMultiplier*100).ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)));
            if(unit is CrownUnitStats stats)
            {
                AppendAttackModifierPair(sources,stats,definition.IsHealing?ECrownAttribute.HealMin:ECrownAttribute.DamageMin,
                    definition.IsHealing?ECrownAttribute.HealMax:ECrownAttribute.DamageMax,damageLabel,basis.DamageMin,basis.DamageMax,basis.EffectiveTags | (definition.SkillOnly ? ECrownAttackTag.Skill : 0),true);
                AppendAttackModifierPair(sources,stats,ECrownAttribute.MinRange,definition.IsHealing?ECrownAttribute.HealRange:ECrownAttribute.MaxRange,
                    LocApi.GetLocText("CROWN_TEXT_0857"),definition.MinRange,definition.MaxRange,definition.Tags,false,definition.IsHealing);
                AppendAttackModifierPair(sources,stats,ECrownAttribute.Strikes,ECrownAttribute.Strikes,AttributeName(ECrownAttribute.Strikes),
                    definition.Strikes,definition.Strikes,definition.Tags,false);
                if(definition.Scatter)AppendAttackModifierPair(sources,stats,ECrownAttribute.ScatterCount,ECrownAttribute.ScatterCount,
                    LocApi.GetLocText("CROWN_ATTACK_TOOLTIP_SCATTER"),definition.ScatterCount,definition.ScatterCount,definition.Tags,false);
                if(!definition.IsHealing)foreach(var pair in AttackBonusAttributes)
                {
                    int index=Array.IndexOf(basis.BonusTags,pair.Item1),value=index<0?0:basis.BonusValues[index];
                    AppendAttackModifierPair(sources,stats,pair.Item2,pair.Item2,AttributeName(pair.Item2),value,value,basis.Tags,false);
                }
            }
            if(!definition.IsHealing)
            {
                foreach(var tag in attack.BonusKinds)
                {
                    int bonus=attack.BonusForTag(tag);
                    if(bonus!=0){AttackSourceLine(sources);sources.Append(LocApi.GetLocText("CROWN_ATTACK_ATTRIBUTE_BONUS",BonusTargetTags(tag),bonus.ToString("+0;-0;0")));}
                }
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
                        if(factor.TargetHpBelowPercent>0)target=LocApi.GetLocText("CROWN_ATTACK_TARGET_HP_BELOW",target,factor.TargetHpBelowPercent);
                        AppendRollLine(sources,factor.Kind==ECrownAttackFactorKind.Advantage,target,factor.Text,factor.Amount);
                    }
                }
                finally{payload.CollectToPool();}
            }
            return new CrownAttackDescription(definition.DisplayName,basic.ToString(),sources.ToString().TrimStart('\n'));
        }

        private static readonly (ECrownUnitTag,ECrownAttribute)[] AttackBonusAttributes={
            (ECrownUnitTag.Large,ECrownAttribute.AntiLarge),(ECrownUnitTag.Armored,ECrownAttribute.AntiArmor),
            (ECrownUnitTag.Flying,ECrownAttribute.AntiFlying),(ECrownUnitTag.Archer,ECrownAttribute.AntiArcher),
            (ECrownUnitTag.Mage,ECrownAttribute.AntiMage),(ECrownUnitTag.ArchersOrMages,ECrownAttribute.AntiArcherOrMage)};
        private static string AttackInterval(int minimum,int maximum)=>minimum==maximum?minimum.ToString():minimum+" ~ "+maximum;
        private static void AttackSourceLine(StringBuilder text){if(text.Length>0)text.Append('\n');}
        private static bool AttackModifierVisible(CrownAttributeModifier modifier,ECrownAttackTag tags)
            =>modifier.AppliesTo(tags) && (modifier.Flat!=0 || modifier.Multiplier!=1);
        private static bool SameAttackModifierSource(CrownAttributeModifier a,CrownAttributeModifier b)
            =>a.SourceId==b.SourceId && a.Source==b.Source && a.Layer==b.Layer && a.Duration==b.Duration &&
                a.AttackAllTags==b.AttackAllTags && a.AttackAnyTags==b.AttackAnyTags && a.AttackExcludedTags==b.AttackExcludedTags;
        private static void AppendAttackModifierPair(StringBuilder text,CrownUnitStats stats,ECrownAttribute low,ECrownAttribute high,
            string label,int baseLow,int baseHigh,ECrownAttackTag tags,bool damage,bool ignoreLow=false)
        {
            var lows=stats.Attribute(low).Modifiers;var highs=stats.Attribute(high).Modifiers;bool any=false;
            if(!ignoreLow)foreach(var m in lows)if(AttackModifierVisible(m,tags)){any=true;break;}
            if(!any)foreach(var m in highs)if(AttackModifierVisible(m,tags)){any=true;break;}
            if(!any)return;
            AttackSourceLine(text);text.Append(LocApi.GetLocText("CROWN_ATTACK_TOOLTIP_BASE",label,AttackInterval(baseLow,baseHigh)));
            if(!ignoreLow)foreach(var m in lows)
            {
                if(!AttackModifierVisible(m,tags))continue;
                CrownAttributeModifier? other=null;
                if(low!=high)foreach(var n in highs)if(AttackModifierVisible(n,tags) && SameAttackModifierSource(m,n)){other=n;break;}
                AppendAttackModifier(text,label,m,other,low!=high,damage);
            }
            if(low==high)return;
            foreach(var m in highs)
            {
                if(!AttackModifierVisible(m,tags))continue;
                bool found=false;
                if(!ignoreLow)foreach(var n in lows)if(AttackModifierVisible(n,tags) && SameAttackModifierSource(m,n)){found=true;break;}
                if(!found)AppendAttackModifier(text,label,null,m,true,damage);
            }
        }
        private static void AppendAttackModifier(StringBuilder text,string label,CrownAttributeModifier? low,CrownAttributeModifier? high,bool pair,bool damage)
        {
            var source=low??high.Value;int a=low?.Flat??0,b=pair?high?.Flat??0:a;
            AttackSourceLine(text);text.Append(string.IsNullOrEmpty(source.Source)?source.SourceId:source.Source).Append(": ");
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
        private static void AppendRollLine(StringBuilder text,bool advantage,string target,string source,int layers)
        {
            text.Append("\n<color=").Append(advantage?"#80C884":"#E8877E").Append('>');
            text.Append(LocApi.GetLocText(advantage?"CROWN_ATTACK_ROLL_ADVANTAGE":"CROWN_ATTACK_ROLL_DISADVANTAGE",target));
            if(!string.IsNullOrEmpty(source) || layers>1)
                text.Append(LocApi.GetLocText("CROWN_ATTACK_ROLL_REASON",(source??"")+(layers>1?LocApi.GetLocText("CROWN_ATTACK_ROLL_LAYERS",layers):"")));
            text.Append("</color>");
        }
    }
}
