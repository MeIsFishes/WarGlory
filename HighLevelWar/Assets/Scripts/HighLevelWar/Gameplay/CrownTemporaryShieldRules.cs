using System;
using System.Collections.Generic;
using BbxCommon;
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
            CrownBattleLog.Add(state,new CrownBattleEvent{Kind=CrownEventKind.TemporaryShield,Actor=unit.Id,Target=unit.Id,Cell=unit.Cell,
                SubjectId=source,TemporaryShieldAfter=unit.TemporaryShield,PhysicalBarrierAfter=unit.PhysicalBarrier,MagicalBarrierAfter=unit.MagicalBarrier});
        }
        public static void Expire(CrownBattleState state,CrownUnitState unit)
        {
            if(unit.TemporaryShield<=0 || CrownBuffRules.OwnTurn(state,unit.Owner)<unit.TemporaryShieldExpiresOnOwnTurn)return;
            Clear(unit);
            CrownBattleLog.Add(state,new CrownBattleEvent{Kind=CrownEventKind.ShieldExpired,Actor=unit.Id,Target=unit.Id,Cell=unit.Cell});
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
        // The target's listener gets the final unshielded loss before death or kill rewards.
        internal static int ResolveHpLoss(CrownUnitState target,int hpBefore,int pending,
            List<CrownUnitSkillState> forecastSkills,out string impactTask,out bool ward)
        {
            impactTask=null;
            ward=false;
            if (hpBefore <= 0 || pending < hpBefore) return pending;
            ward=target.Buffs.Exists(buff => buff.Kind == CrownBuffKind.DeathWard);
            if (ward) return hpBefore - 1;
            if (target.ResourceState == null || target.Skills.Count == 0) return pending;
            var hit=ObjectPool<CrownDamageEvent>.Alloc();
            var context=TaskApi.CreateContext<TaskContextCrownBuff>();
            try
            {
                hit.Target=target;hit.HpBefore=hpBefore;hit.PendingHpLoss=pending;hit.ForecastSkills=forecastSkills;
                context.State=target.ResourceState;context.Unit=context.Target=target;context.Player=target.Owner;
                context.Event=CrownCombatEventKind.LethalDamagePending;context.Damage=hit;
                CrownSkillRules.DispatchIncomingHit(context);
                impactTask=hit.Loss.ImpactTask;
                return hit.PendingHpLoss;
            }
            finally { context.CollectToPool();hit.CollectToPool(); }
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
            hp=ResolveHpLoss(target,target.Hp,hp,null,out var impactTask,out bool ward);
            target.TemporaryShield-=temporary;target.Shield-=shield;target.Hp=Math.Max(0,target.Hp-hp);
            target.GrantedShieldRemaining=Math.Max(0,target.GrantedShieldRemaining-shield);
            CrownFormationRules.ShieldDamaged(target,shield);
            if(target.Hp<=0){if(!bypassShields)Clear(target);if(wasAlive)CrownUnitChanges.Notify(target.ResourceState,CrownUnitChangeKind.Died,target);}
            return new CrownBattleEvent{HitPresentation=ward?CrownHitPresentationOptions.WardSaved:0,
                ImpactTask=impactTask,TemporaryShieldLoss=temporary,ShieldLoss=shield,HpLoss=hp,
                PhysicalBarrierAfter=target.PhysicalBarrier,MagicalBarrierAfter=target.MagicalBarrier,TemporaryShieldAfter=target.TemporaryShield,ShieldAfter=target.Shield,HpAfter=target.Hp};
        }
    }
}
