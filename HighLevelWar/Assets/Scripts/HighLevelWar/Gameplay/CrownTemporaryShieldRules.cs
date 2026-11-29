using System;
namespace HighLevelWar
{
    /// <summary>Expiring protection is separate from regenerating and formation shields.</summary>
    public static class CrownTemporaryShieldRules
    {
        public static void Add(CrownBattleState state,CrownUnitState unit,int amount,string source=null,CrownDamageType type=CrownDamageType.Other)
        {
            if(amount<0)throw new ArgumentOutOfRangeException(nameof(amount));
            if(unit==null || unit.Hp<=0 || amount==0)return;
            int expiry=checked(CrownBuffRules.OwnTurn(state,unit.Owner)+1);
            unit.TemporaryShield=checked(unit.TemporaryShield+amount);
            if(type==CrownDamageType.Physical)unit.PhysicalBarrier+=amount;
            if(type==CrownDamageType.Magical)unit.MagicalBarrier+=amount;
            unit.TemporaryShieldExpiresOnOwnTurn=expiry;
            CrownBattleLog.Add(state,new CrownBattleEvent{Kind="临时护盾",Actor=unit.Id,Target=unit.Id,Cell=unit.Cell,
                SubjectId=source,TemporaryShieldAfter=unit.TemporaryShield,PhysicalBarrierAfter=unit.PhysicalBarrier,MagicalBarrierAfter=unit.MagicalBarrier});
        }
        public static void Expire(CrownBattleState state,CrownUnitState unit)
        {
            if(unit.TemporaryShield<=0 || CrownBuffRules.OwnTurn(state,unit.Owner)<unit.TemporaryShieldExpiresOnOwnTurn)return;
            Clear(unit);
            CrownBattleLog.Add(state,new CrownBattleEvent{Kind="临时护盾到期",Actor=unit.Id,Target=unit.Id,Cell=unit.Cell});
        }
        public static void Clear(CrownUnitState unit)
        {unit.TemporaryShield=unit.TemporaryShieldExpiresOnOwnTurn=unit.PhysicalBarrier=unit.MagicalBarrier=0;}
        public static int Available(CrownUnitState unit,ECrownAttackTag tags)
        {
            int amount=unit.TemporaryShield-unit.MagicalBarrier-unit.PhysicalBarrier;
            if((tags&ECrownAttackTag.Magical)!=0)return amount+unit.MagicalBarrier;
            if((tags&ECrownAttackTag.Physical)!=0)return amount+unit.PhysicalBarrier;
            return amount;
        }
        // This is shared by authoritative hits and isolated previews, after armor exactly once.
        public static CrownBattleEvent Absorb(CrownUnitState target,int damage,bool bypassShields=false,ECrownAttackTag tags=ECrownAttackTag.None)
        {
            if(damage<0)throw new ArgumentOutOfRangeException(nameof(damage));
            int temporary=bypassShields?0:Math.Min(Available(target,tags),damage);
            if((tags&ECrownAttackTag.Magical)!=0)target.MagicalBarrier-=Math.Min(temporary,target.MagicalBarrier);
            else if((tags&ECrownAttackTag.Physical)!=0)target.PhysicalBarrier-=Math.Min(temporary,target.PhysicalBarrier);
            int shield=bypassShields?0:Math.Min(target.Shield,damage-temporary);
            // Record the whole hit for feedback and lifesteal. Only the target's HP is bounded.
            int hp=damage-temporary-shield;
            bool wasAlive=target.Hp>0;
            target.TemporaryShield-=temporary;target.Shield-=shield;target.Hp=Math.Max(0,target.Hp-hp);
            target.GrantedShieldRemaining=Math.Max(0,target.GrantedShieldRemaining-shield);
            CrownFormationRules.ShieldDamaged(target,shield);
            if(target.Hp<=0){if(!bypassShields)Clear(target);if(wasAlive)CrownUnitChanges.Notify(target.ResourceState,CrownUnitChangeKind.Died,target);}
            return new CrownBattleEvent{TemporaryShieldLoss=temporary,ShieldLoss=shield,HpLoss=hp,
                PhysicalBarrierAfter=target.PhysicalBarrier,MagicalBarrierAfter=target.MagicalBarrier,TemporaryShieldAfter=target.TemporaryShield,ShieldAfter=target.Shield,HpAfter=target.Hp};
        }
    }
}
