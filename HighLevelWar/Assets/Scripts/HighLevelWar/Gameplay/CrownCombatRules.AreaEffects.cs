using System;
using BbxCommon;

namespace HighLevelWar
{
    public static partial class CrownCombatRules
    {
        internal static decimal MitigatedAmount(decimal amount,int armor,int reduction)
            =>reduction>=100?0m:Math.Max(1m,Math.Max(0m,amount-Math.Max(0,armor))*(100-Math.Clamp(reduction,0,100))/100m);
        /// <summary>Commit resolved damage through the same shield/HP primitive and carry its presentation choice.</summary>
        public static CrownBattleEvent ApplyDamage(CrownDamageEvent damage,bool bypassShields=false)
        {
            int amount=(int)Math.Min(int.MaxValue,Math.Max(0,decimal.Floor(damage.Amount)));
            var hit=CrownTemporaryShieldRules.Absorb(damage.Target,amount,bypassShields,damage.DamageTags);
            hit.DamageRoll=amount;hit.EmpoweredDamage=damage.Empowered;
            if(amount==0 && (damage.DamageTags&ECrownAttackTag.Magical)!=0)
                hit.HitPresentation|=CrownHeroRules.HitVisual(damage.Target,null,blockedMagic:true);
            hit.SuppressHitReaction=!damage.PlayHitReaction;
            hit.HitType=damage.HitType;
            return damage.Loss=hit;
        }

        /// <summary>Fixed environmental life loss uses the shared damage object and commit entry.</summary>
        public static void ApplyLifeLoss(CrownBattleState state,CrownUnitState target,int amount,string sourceNameKey)
        {
            if(amount<=0 || target==null || target.Hp<=0)return;
            using var resources=CrownResourceRules.Batch(state);
            var damage=ObjectPool<CrownDamageEvent>.Alloc();
            try
            {
                damage.Target=target;damage.Amount=amount;damage.PlayHitReaction=false;
                var hit=ApplyDamage(damage,bypassShields:true);
                hit.Kind=CrownEventKind.TerritoryDamage;hit.Actor=-1;hit.Target=target.Id;hit.Cell=target.Cell;hit.SubjectId=sourceNameKey;
                damage.Loss=hit;CrownBattleLog.Add(state,hit);
                if(target.Hp<=0)
                {
                    if(target.Owner>=0)state.Armies[target.Owner].Info.Lost++;
                    CrownBattleLog.Add(state,new CrownBattleEvent{Kind=CrownEventKind.Death,Actor=-1,Target=target.Id,Cell=target.Cell});
                }
            }
            finally{damage.CollectToPool();CrownResourceRules.RepairsChanged(state);}
        }

        /// <summary>A fixed magical effect keeps attribution after its creator dies; it is not an attack or counter.</summary>
        public static void ApplyAreaDamage(CrownBattleState state,int creatorId,int owner,CrownUnitState target,int amount,string skillId,
            CrownHitType hitType=CrownHitType.Physical,CrownHitPresentationOptions presentation=CrownHitPresentationOptions.None)
            =>ApplyEffectDamage(state,creatorId,owner,target,amount,skillId,ECrownAttackTag.Magical,hitType,presentation);

        /// <summary>Fixed effect damage shares callbacks, shields, attribution and death settlement.</summary>
        public static void ApplyEffectDamage(CrownBattleState state,int creatorId,int owner,CrownUnitState target,int amount,string skillId,ECrownAttackTag tags,
            CrownHitType hitType=CrownHitType.Physical,CrownHitPresentationOptions presentation=CrownHitPresentationOptions.None)
        {
            if(amount<=0 || target==null || target.Hp<=0)return;
            if(InterceptEffect(state,creatorId,owner,target,amount,hitType))return;
            // Existing fixed effects retain their integer rounding before preparation callbacks.
            int resolved=DamageFromStats(amount,0,sourceReduction:CrownIncomingDamageListeners.Reduction(tags,CrownBoardRules.UnitData(target)));
            ApplyMitigatedEffectDamage(state,creatorId,owner,target,resolved,skillId,true,hitType:hitType,presentation:presentation,tags:tags);
        }

        internal static void ApplyEffectDamage(CrownBattleState state,int creatorId,int owner,CrownUnitState target,decimal amount,string skillId,ECrownAttackTag tags,int armor,bool prepareDamage=true,CrownHitType hitType=CrownHitType.Physical,
            CrownHitPresentationOptions presentation=CrownHitPresentationOptions.None,bool respectMeleeGuard=false)
        {
            if(amount<=0 || target==null || target.Hp<=0)return;
            if(InterceptEffect(state,creatorId,owner,target,amount,hitType))return;
            decimal resolved=MitigatedAmount(amount,armor,CrownIncomingDamageListeners.Reduction(tags,CrownBoardRules.UnitData(target)));
            bool guarded=respectMeleeGuard && CrownBuffRules.TrySpendMeleeGuard(state,target,tags,resolved);
            ApplyMitigatedEffectDamage(state,creatorId,owner,target,guarded?0:resolved,skillId,prepareDamage,hitType:hitType,
                presentation:presentation,guarded:guarded,tags:tags);
        }

        internal static int ApplyEffectLifeLoss(CrownBattleState state,CrownUnitState source,CrownUnitState target,int amount,string skillId)
            =>ApplyEffectLifeLoss(state,source.Id,source.Owner,target,amount,skillId);

        internal static int ApplyEffectLifeLoss(CrownBattleState state,int sourceId,int sourceOwner,CrownUnitState target,int amount,string skillId)
            =>amount>0 && InterceptEffect(state,sourceId,sourceOwner,target,amount,CrownHitType.Physical)?0:
                ApplyMitigatedEffectDamage(state,sourceId,sourceOwner,target,amount,skillId,false,true,
                presentation:CrownHitPresentationOptions.KeepPosition|CrownHitPresentationOptions.KeepFacing);

        private static bool InterceptEffect(CrownBattleState state,int creatorId,int owner,CrownUnitState target,decimal amount,CrownHitType hitType)
        {
            var site=CrownSettlementDefenseRules.ProtectingSite(state,owner,target);
            if(site==null)return false;
            CrownSettlementDefenseRules.Absorb(state,CrownBoardRules.Building(state,site.Id),new CrownBattleEvent
            {
                Kind=CrownEventKind.AreaDamage,Actor=creatorId,Cell=target.Cell,HitType=hitType,StrikeIndex=1,StrikeCount=1,
                DamageRoll=(int)Math.Min(int.MaxValue,Math.Max(1,amount))
            });
            return true;
        }

        internal static void ApplyBuildingAttack(CrownBattleState state, CrownBuildingDefinition site, int owner,
            CrownUnitState target, CrownAttackProfile attack)
        {
            var fortification=CrownSettlementDefenseRules.ProtectingSite(state,owner,target);
            if(fortification!=null)
            {
                var defense=CrownBoardRules.Building(state,fortification.Id);
                var payload=ObjectPool<CrownAttackData>.Alloc();
                try
                {
                    for(int strike=1;strike<=attack.Strikes && defense.Defense>0;strike++)
                    {
                        payload.BuildForSettlementDefense(attack,defense.Defense,defense.MaxDefense);
                        int roll=RollDamage(state,payload.Minimum,payload.Maximum,payload.RollInfo.Mode);
                        CrownSettlementDefenseRules.Absorb(state,defense,new CrownBattleEvent
                        {
                            Kind=CrownEventKind.Attack,Actor=-1,Cell=target.Cell,AttackId=attack.Definition.Id,HitType=attack.Definition.HitType,
                            HasDamageRoll=true,StrikeIndex=strike,StrikeCount=attack.Strikes,
                            DamageRoll=CrownSettlementDefenseRules.StrikeDamage(payload,roll),
                            DamageMinimum=payload.DamageMinimum,DamageMaximum=payload.DamageMaximum
                        });
                    }
                }
                finally{payload.CollectToPool();}
                return;
            }
            var data = CrownAttackData.Create(attack, CrownBoardRules.UnitData(target), Armor(state, target),
                CrownAttackData.TerrainMask(state, target), target.Hp);
            try
            {
                for (int i = 1; i <= data.Strikes && target.Hp > 0; i++)
                {
                    var rollInfo = data.RollAgainst(data.TargetTags, data.TargetTerrainMask, target.Hp, data.TargetMaxHp);
                    int roll = RollDamage(state, data.Minimum, data.Maximum, rollInfo.Mode);
                    var amount = MitigatedAmount((decimal)roll + data.Bonus, data.Armor, data.Reduction);
                    ApplyMitigatedEffectDamage(state, -1, owner, target, amount, null, true,
                        hitType: attack.Definition.HitType, tags: attack.EffectiveTags, building: site, attack: data, strike: i);
                }
            }
            finally { data.CollectToPool(); }
        }

        private static int ApplyMitigatedEffectDamage(CrownBattleState state,int creatorId,int owner,CrownUnitState target,decimal amount,string skillId,
            bool prepareDamage,bool lifeLoss=false,CrownHitType hitType=CrownHitType.Physical,CrownHitPresentationOptions presentation=CrownHitPresentationOptions.None,bool guarded=false,ECrownAttackTag tags=ECrownAttackTag.None,
            CrownBuildingDefinition building=null,CrownAttackData attack=null,int strike=1)
        {
            using var resources=CrownResourceRules.Batch(state);
            if(amount<=0 && !guarded || target==null || target.Hp<=0)return 0;
            var actor=state.Units.Find(x=>x.Id==creatorId && x.Hp>0);
            var damage=ObjectPool<CrownDamageEvent>.Alloc();
            try
            {
                damage.AttackId=attack?.Profile.Definition.Id;damage.DamageTags=tags;damage.Actor=actor;damage.Target=target;
                damage.Amount=amount;damage.HitType=hitType;
                if(lifeLoss || guarded)damage.PlayHitReaction=false;
                if(prepareDamage)CrownBuffRules.Dispatch(state,CrownCombatEventKind.DamagePreparing,actor,player:owner,target:target,skillId:skillId,attackId:damage.AttackId,damage:damage);
                if((presentation&CrownHitPresentationOptions.BurningTick)!=0)damage.PlayHitReaction=false;
                var hit=ApplyDamage(damage,bypassShields:lifeLoss);int final=hit.DamageRoll;
                hit.Kind=CrownEventKind.AreaDamage;hit.Actor=creatorId;hit.Target=target.Id;hit.Cell=target.Cell;
                hit.HitPresentation|=presentation;
                hit.Player=owner;hit.StrikeIndex=hit.StrikeCount=1;hit.DamageRoll=final;hit.DamageMinimum=hit.DamageMaximum=final;
                if (building != null)
                {
                    hit.Kind = CrownEventKind.Attack; hit.SubjectId = building.Id; hit.AttackId = damage.AttackId;
                    hit.HasEffectOrigin = hit.HasDamageRoll = true;
                    var center = building.Centroid;
                    hit.EffectOrigin = new UnityEngine.Vector2(center.x, -center.y);
                    hit.StrikeIndex = strike; hit.StrikeCount = attack.Strikes;
                    hit.DamageMinimum = attack.DamageMinimum; hit.DamageMaximum = attack.DamageMaximum;
                }
                damage.Loss=hit;CrownBattleLog.Add(state,hit);
                if(target.Hp<=0)
                {
                    if(target.Owner>=0)state.Armies[target.Owner].Info.Lost++;
                    state.PendingAttackDeaths.Add(new CrownAttackDeath{ActorId=creatorId,ActorOwner=owner,TargetId=target.Id,
                        TargetOwner=target.Owner,Tags=CrownBoardRules.UnitData(target).Tags,TargetCell=target.Cell,
                        TargetMaxHp=CrownBoardRules.UnitData(target).Hp});
                    CrownBattleLog.Add(state,new CrownBattleEvent{Kind=CrownEventKind.Death,Actor=creatorId,Target=target.Id,Cell=target.Cell});
                }
                CrownBuffRules.Dispatch(state,CrownCombatEventKind.DamageCompleted,actor,player:owner,target:target,skillId:skillId,attackId:damage.AttackId,damage:damage);
                return hit.HpLoss;
            }
            finally{damage.CollectToPool();CrownResourceRules.RepairsChanged(state);}
        }
    }
    public static partial class CrownHealingRules
    {
        public static int ApplyArea(CrownBattleState state,int creatorId,CrownUnitState target,int amount)
        {
            if(amount<=0 || target==null || target.Hp<=0)return 0;
            bool burning=CrownBuffRules.IsBurning(target);
            CrownBuffRules.DispelBurning(target);
            amount=ReceivedHealing(target,amount);
            if(amount<=0)return 0;
            int missing=Math.Max(0,CrownBoardRules.UnitData(target).Hp-target.Hp);
            target.Hp+=Math.Min(amount,missing);
            if(missing>0)target.Healed=true;
            CrownBattleLog.Add(state,new CrownBattleEvent{Kind=CrownEventKind.AreaHeal,Player=target.Owner,Actor=creatorId,Target=target.Id,Cell=target.Cell,HpLoss=-amount,HpAfter=target.Hp,ShieldAfter=target.Shield,
                HitPresentation=burning?CrownHitPresentationOptions.DispelBurning:CrownHitPresentationOptions.None});
            CrownResourceRules.RepairsChanged(state);
            return amount;
        }
    }
}
