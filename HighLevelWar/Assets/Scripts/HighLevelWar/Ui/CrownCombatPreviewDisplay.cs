using System;
using System.Text;
using BbxCommon;
namespace HighLevelWar
{
    public readonly struct CrownCombatPreviewDisplay
    {
        public readonly string Amount,Calculation,Factors;
        public readonly CrownAttackForecast Forecast;
        public long Minimum=>Forecast.Minimum;
        public long Maximum=>Forecast.Maximum;
        public int HpMinimum=>Forecast.HpMinimum;
        public int HpMaximum=>Forecast.HpMaximum;
        public int ShieldMinimum=>Forecast.ShieldMinimum;
        public int ShieldMaximum=>Forecast.ShieldMaximum;
        public int TemporaryMinimum=>Forecast.TemporaryMinimum;
        public int TemporaryMaximum=>Forecast.TemporaryMaximum;
        public int HealMinimum=>Forecast.HealMinimum;
        public int HealMaximum=>Forecast.HealMaximum;
        public readonly bool Healing,MinimumLethal,MaximumLethal;
        public CrownAttackRollMode RollMode=>Forecast.RollMode;
        private CrownCombatPreviewDisplay(CrownAttackData data,CrownUnitState target,string calculation,string factors)
        {
            Calculation=calculation;Factors=factors;Healing=data.Healing;
            Forecast=new CrownAttackForecast(data,target,data.Strikes);
            Amount=Healing?Range(Forecast.Minimum,Forecast.Maximum):Range(data.DamageMinimum,data.DamageMaximum)+(data.Strikes>1?" × "+data.Strikes:"");
            int hp=target?.Hp??data.TargetCurrentHp;
            MinimumLethal=!Healing && hp>0 && Forecast.HpMinimum==hp;MaximumLethal=!Healing && hp>0 && Forecast.HpMaximum==hp;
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
