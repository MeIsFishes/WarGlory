using System;
namespace HighLevelWar
{
    /// <summary>Expiring protection is separate from regenerating and formation shields.</summary>
    public static class CrownTemporaryShieldRules
    {
        public static void Add(CrownBattleState state,CrownUnitState unit,int amount,string source=null)
        {
            if(amount<0)throw new ArgumentOutOfRangeException(nameof(amount));
            if(unit==null || unit.Hp<=0 || amount==0)return;
            int expiry=checked(CrownBuffRules.OwnTurn(state,unit.Owner)+1);
            unit.TemporaryShield=checked(unit.TemporaryShield+amount);
            unit.TemporaryShieldExpiresOnOwnTurn=expiry;
            CrownBattleLog.Add(state,new CrownBattleEvent{Kind="临时护盾",Actor=unit.Id,Target=unit.Id,Cell=unit.Cell,
                SubjectId=source,TemporaryShieldAfter=unit.TemporaryShield});
        }
        public static void Expire(CrownBattleState state,CrownUnitState unit)
        {
            if(unit.TemporaryShield<=0 || CrownBuffRules.OwnTurn(state,unit.Owner)<unit.TemporaryShieldExpiresOnOwnTurn)return;
            Clear(unit);
            CrownBattleLog.Add(state,new CrownBattleEvent{Kind="临时护盾到期",Actor=unit.Id,Target=unit.Id,Cell=unit.Cell});
        }
        public static void Clear(CrownUnitState unit)
        {unit.TemporaryShield=unit.TemporaryShieldExpiresOnOwnTurn=0;}
        // This is shared by authoritative hits and isolated previews, after armor exactly once.
        public static CrownBattleEvent Absorb(CrownUnitState target,int damage,bool bypassShields=false)
        {
            if(damage<0)throw new ArgumentOutOfRangeException(nameof(damage));
            int temporary=bypassShields?0:Math.Min(target.TemporaryShield,damage);
            int shield=bypassShields?0:Math.Min(target.Shield,damage-temporary);
            int hp=Math.Min(target.Hp,damage-temporary-shield);
            target.TemporaryShield-=temporary;target.Shield-=shield;target.Hp-=hp;
            target.GrantedShieldRemaining=Math.Max(0,target.GrantedShieldRemaining-shield);
            CrownFormationRules.ShieldDamaged(target,shield);
            if(target.Hp<=0){if(!bypassShields)Clear(target);if(hp>0)CrownUnitChanges.Notify(target.ResourceState,CrownUnitChangeKind.Died,target);}
            return new CrownBattleEvent{TemporaryShieldLoss=temporary,ShieldLoss=shield,HpLoss=hp,
                TemporaryShieldAfter=target.TemporaryShield,ShieldAfter=target.Shield,HpAfter=target.Hp};
        }
    }
}
