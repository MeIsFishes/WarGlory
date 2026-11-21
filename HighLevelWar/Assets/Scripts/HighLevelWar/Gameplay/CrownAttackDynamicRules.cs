using System;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Pure target-dependent modifiers; the ordinary payload remains the damage authority.</summary>
    public static class CrownAttackDynamicRules
    {
        public static int HealthBonus(int currentHp,int percent)
            =>(int)Math.Min(int.MaxValue,(long)Math.Max(0,currentHp)*percent/100);
        public static double MissingHealthMultiplier(int hp,int maximum,int stepPercent,int damagePercent)
        {
            if(maximum<=0 || hp<0 || stepPercent<=0 || damagePercent<=0)return 1;
            long missing=Math.Max(0,(long)maximum-Math.Min(hp,maximum));
            return 1+missing*100/((long)maximum*stepPercent)*damagePercent/100d;
        }
        public static int Scale(int value,double multiplier)
            =>(int)Math.Min(int.MaxValue,decimal.Round(value*(decimal)multiplier,0,MidpointRounding.AwayFromZero));
    }

    [TaskComment("纯声明逐击目标生命比例、最终优势及首次近战反击加伤；不消费计数或随机数")]
    public sealed class TaskOnceCrownAttackDynamicDamage : TaskOnceBase
    {
        public CrownAttackData Data;
        public int MissingHealthStepPercent,MissingHealthDamagePercent;
        public enum EField { Data,MissingHealthStepPercent,MissingHealthDamagePercent }
        protected override void RegisterFields()
        {
            RegisterField(EField.Data,Data,(f,c)=>Data=ReadValue<CrownAttackData>(f,c));
            RegisterField(EField.MissingHealthStepPercent,MissingHealthStepPercent,(f,c)=>MissingHealthStepPercent=ReadInt(f,c));
            RegisterField(EField.MissingHealthDamagePercent,MissingHealthDamagePercent,(f,c)=>MissingHealthDamagePercent=ReadInt(f,c));
        }
        protected override EOnceState OnExecute()
        {
            if(Data==null || !Data.Initialized || Data.Healing || MissingHealthStepPercent<0 || MissingHealthStepPercent>100 || MissingHealthDamagePercent<0 ||
                (MissingHealthStepPercent==0)!=(MissingHealthDamagePercent==0))return EOnceState.Failed;
            double multiplier=CrownAttackDynamicRules.MissingHealthMultiplier(Data.TargetCurrentHp,Data.TargetMaxHp,MissingHealthStepPercent,MissingHealthDamagePercent);
            Data.DependsOnTargetHealth=MissingHealthStepPercent>0;
            Data.Minimum=CrownAttackDynamicRules.Scale(Data.Minimum,multiplier);
            Data.Maximum=CrownAttackDynamicRules.Scale(Data.Maximum,multiplier);
            if(Data.Profile.Unit is CrownUnitStats stats)
            {
                var tags=Data.Profile.EffectiveTags;
                Data.DependsOnTargetHealth|=stats.CombatAttribute(ECrownAttribute.TargetHealthDamagePercent,tags)>0;
                Add(CrownAttackDynamicRules.HealthBonus(Data.TargetCurrentHp,stats.CombatAttribute(ECrownAttribute.TargetHealthDamagePercent,tags)),"CROWN_ATTRIBUTE_TARGET_HEALTH_DAMAGE_PERCENT");
                if(Data.RollInfo.Mode==CrownAttackRollMode.Advantage)Add(stats.CombatAttribute(ECrownAttribute.AdvantageDamage,tags),"CROWN_ATTRIBUTE_ADVANTAGE_DAMAGE");
                if(Data.Counter && (tags&ECrownAttackTag.Melee)!=0 && stats.MeleeCounterRounds==0)
                    Add(stats.CombatAttribute(ECrownAttribute.FirstMeleeCounterDamage,tags),"CROWN_ATTRIBUTE_FIRST_MELEE_COUNTER_DAMAGE");
            }
            return EOnceState.Succeeded;
        }
        private void Add(int amount,string label)
        {
            if(amount<=0)return;
            Data.Bonus=(int)Math.Min(int.MaxValue,(long)Data.Bonus+amount);
            Data.AddFactor(new CrownAttackFactor{Kind=ECrownAttackFactorKind.DamageBonus,Amount=amount,
                LocKey="CROWN_COMBAT_DYNAMIC_BONUS",SourceLocKey=label});
        }
        protected override void OnTaskCollect(){Data=null;MissingHealthStepPercent=MissingHealthDamagePercent=0;}
    }
}
