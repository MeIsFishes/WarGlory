using System;
using System.Text;
using BbxCommon;
namespace HighLevelWar
{
    public readonly struct CrownCombatPreviewDisplay
    {
        public readonly string Amount,Calculation,Factors;
        public readonly long Minimum,Maximum;
        public readonly int HpMinimum,HpMaximum,ShieldMinimum,ShieldMaximum,TemporaryMinimum,TemporaryMaximum;
        public readonly int HealMinimum,HealMaximum;
        public readonly bool Healing,MinimumLethal,MaximumLethal;
        public readonly CrownAttackRollMode RollMode;
        private CrownCombatPreviewDisplay(CrownAttackData data,CrownUnitState target,string calculation,string factors)
        {
            Calculation=calculation;Factors=factors;Healing=data.Healing;RollMode=data.RollInfo.Mode;
            HealMinimum=HealMaximum=0;
            if(Healing)
            {
                int missing=Math.Max(0,data.TargetMaxHp-target.Hp);
                HealMinimum=Math.Min(missing,CrownHealingRules.ReceivedHealing(target,data.Minimum));
                HealMaximum=Math.Min(missing,CrownHealingRules.ReceivedHealing(target,data.Maximum));
                Minimum=HealMinimum;Maximum=HealMaximum;
            }
            else {Minimum=(long)data.DamageMinimum*data.Strikes;Maximum=(long)data.DamageMaximum*data.Strikes;}
            Amount=Healing?Range(Minimum,Maximum):Range(data.DamageMinimum,data.DamageMaximum)+(data.Strikes>1?" × "+data.Strikes:"");
            TemporaryMinimum=Healing?0:(int)Math.Min(target.TemporaryShield,Minimum);
            TemporaryMaximum=Healing?0:(int)Math.Min(target.TemporaryShield,Maximum);
            long lower=Healing?0:Math.Max(0,Minimum-target.TemporaryShield),upper=Healing?0:Math.Max(0,Maximum-target.TemporaryShield);
            ShieldMinimum=(int)Math.Min(target.Shield,lower);ShieldMaximum=(int)Math.Min(target.Shield,upper);
            HpMinimum=(int)Math.Min(target.Hp,Math.Max(0,lower-target.Shield));HpMaximum=(int)Math.Min(target.Hp,Math.Max(0,upper-target.Shield));
            MinimumLethal=!Healing && target.Hp>0 && HpMinimum==target.Hp;MaximumLethal=!Healing && target.Hp>0 && HpMaximum==target.Hp;
        }
        public static string Range(long minimum,long maximum)=>minimum==maximum?minimum.ToString():minimum+" ~ "+maximum;
        public static CrownCombatPreviewDisplay Build(CrownBattleState state,CrownUnitState actor,CrownUnitState target,CrownAttackProfile attack)
        {
            var data=CrownAttackData.Acquire(state,actor,target,attack.Definition.Id,false);
            try{return Build(data,target);}finally{data.Release();}
        }
        public static CrownCombatPreviewDisplay Build(CrownAttackData data,CrownUnitState target)
        {
            var calculation=new StringBuilder();var factors=new StringBuilder();
            calculation.Append(LocApi.GetLocText(data.Healing?"CROWN_COMBAT_RAW_HEAL":"CROWN_COMBAT_RAW",Range(data.Minimum,data.Maximum)));
            if(!data.Healing)
            {
                foreach(var factor in data.Factors)
                {
                    if(!data.FactorApplies(factor))continue;
                    bool roll=factor.Kind is ECrownAttackFactorKind.Advantage or ECrownAttackFactorKind.Disadvantage;
                    if(roll)
                    {
                        if(factors.Length>0)factors.Append('\n');
                        bool advantage=factor.Kind==ECrownAttackFactorKind.Advantage;
                        factors.Append(advantage?"<color=#567B34>＋ ":"<color=#A14C37>− ").Append(factor.Text);
                        if(factor.Amount>1)factors.Append(" ×").Append(factor.Amount);
                        factors.Append("</color>");
                    }
                    else
                    {
                        bool negative=factor.Kind is ECrownAttackFactorKind.Armor or ECrownAttackFactorKind.Reduction;
                        calculation.Append(negative?"\n<color=#984D35>":"\n<color=#567B34>").Append(factor.Text).Append("</color>");
                    }
                }
                foreach(var explanation in data.Explanations)
                    calculation.Append("\n<color=").Append(explanation.Tone==ECrownAttackExplanationTone.Bonus?"#567B34":explanation.Tone==ECrownAttackExplanationTone.Penalty?"#984D35":"#68563E").Append('>').Append(explanation.Text).Append("</color>");
                if(data.Strikes>1)calculation.Append('\n').Append(LocApi.GetLocText("CROWN_COMBAT_STRIKES",data.Strikes));
            }
            return new CrownCombatPreviewDisplay(data,target,calculation.ToString(),factors.ToString());
        }
    }
}
