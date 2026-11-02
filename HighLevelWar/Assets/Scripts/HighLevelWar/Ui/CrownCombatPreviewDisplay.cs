using System;
using System.Text;
using BbxCommon;
namespace HighLevelWar
{
    public readonly struct CrownCombatPreviewDisplay
    {
        public readonly string Text;
        public readonly int HpMinimum,HpMaximum,ShieldMinimum,ShieldMaximum;
        public readonly bool MinimumLethal,MaximumLethal;
        private CrownCombatPreviewDisplay(string text,CrownUnitState target,long minimum,long maximum)
        {
            Text=text;minimum=Math.Max(0,minimum-target.TemporaryShield);maximum=Math.Max(0,maximum-target.TemporaryShield);
            ShieldMinimum=(int)Math.Min(target.Shield,minimum);ShieldMaximum=(int)Math.Min(target.Shield,maximum);
            HpMinimum=(int)Math.Min(target.Hp,Math.Max(0,minimum-target.Shield));HpMaximum=(int)Math.Min(target.Hp,Math.Max(0,maximum-target.Shield));
            MinimumLethal=target.Hp>0 && HpMinimum==target.Hp;MaximumLethal=target.Hp>0 && HpMaximum==target.Hp;
        }
        public static string Range(long minimum,long maximum)=>minimum==maximum?minimum.ToString():minimum+"~"+maximum;
        public static CrownCombatPreviewDisplay Build(CrownBattleState state,CrownUnitState actor,CrownUnitState target,CrownAttackProfile attack)
        {
            var data=CrownAttackData.Acquire(state,actor,target,attack.Definition.Id,false);
            try{return Build(data,target);}finally{data.Release();}
        }
        public static CrownCombatPreviewDisplay Build(CrownAttackData data,CrownUnitState target)
        {
            if(data.Healing)
            {
                int missing=Math.Max(0,data.TargetMaxHp-target.Hp);
                string healing=data.Profile.Definition.DisplayName+"\n"+LocApi.GetLocText("CROWN_COMBAT_HEAL",Range(Math.Min(missing,CrownHealingRules.ReceivedHealing(target,data.Minimum)),Math.Min(missing,CrownHealingRules.ReceivedHealing(target,data.Maximum))));
                return new CrownCombatPreviewDisplay(healing,target,0,0);
            }
            var text=new StringBuilder(LocApi.GetLocText("CROWN_COMBAT_RAW",Range(data.Minimum,data.Maximum)));
            foreach(var factor in data.Factors)
            {
                if(!data.FactorApplies(factor))continue;
                if(factor.Kind is ECrownAttackFactorKind.Advantage or ECrownAttackFactorKind.Disadvantage)continue;
                bool negative=factor.Kind is ECrownAttackFactorKind.Armor or ECrownAttackFactorKind.Reduction;
                text.Append(negative?"\n<color=#E8877E>":"\n<color=#80C884>").Append(factor.Text).Append("</color>");
            }
            foreach(var explanation in data.Explanations)
                text.Append("\n<color=").Append(explanation.Color).Append(">").Append(explanation.Text).Append("</color>");
            if((long)data.Minimum+data.Bonus-data.Armor<=0 || data.Reduction>=100)
                text.Append("\n<color=#80C884>").Append(LocApi.GetLocText("CROWN_COMBAT_DAMAGE_FLOOR")).Append("</color>");
            if(data.Strikes>1)text.Append('\n').Append(LocApi.GetLocText("CROWN_COMBAT_STRIKES",data.Strikes));
            long minimum=(long)data.DamageMinimum*data.Strikes,maximum=(long)data.DamageMaximum*data.Strikes;
            text.Append("\n<b>").Append(LocApi.GetLocText("CROWN_COMBAT_FINAL",Range(minimum,maximum))).Append("</b>\n\n");
            var mode=data.RollInfo.Mode;
            string key=mode==CrownAttackRollMode.Advantage?"CROWN_COMBAT_ADVANTAGE":mode==CrownAttackRollMode.Disadvantage?"CROWN_COMBAT_DISADVANTAGE":"CROWN_COMBAT_NORMAL";
            string color=mode==CrownAttackRollMode.Advantage?"#80C884":mode==CrownAttackRollMode.Disadvantage?"#E8877E":"#FFFFFF";
            text.Append("<color=").Append(color).Append("><b>").Append(LocApi.GetLocText(key)).Append("</b></color>");
            foreach(var factor in data.Factors)
            {
                if(!data.FactorApplies(factor))continue;
                if(factor.Kind is not (ECrownAttackFactorKind.Advantage or ECrownAttackFactorKind.Disadvantage))continue;
                bool advantage=factor.Kind==ECrownAttackFactorKind.Advantage;
                text.Append(advantage?"\n<color=#80C884>+ ":"\n<color=#E8877E>- ").Append(factor.Text);
                if(factor.Amount>1)text.Append(" ×").Append(factor.Amount);
                text.Append("</color>");
            }
            return new CrownCombatPreviewDisplay(text.ToString(),target,minimum,maximum);
        }
    }
}
