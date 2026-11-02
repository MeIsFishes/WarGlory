using System;
using BbxCommon;

namespace HighLevelWar
{
    public static partial class CrownCombatRules
    {
        /// <summary>A fixed magical effect keeps attribution after its creator dies; it is not an attack or counter.</summary>
        public static void ApplyAreaDamage(CrownBattleState state,int creatorId,int owner,CrownUnitState target,int amount,string skillId)
        {
            using var resources=CrownResourceRules.Batch(state);
            if(amount<=0 || target==null || target.Hp<=0)return;
            var actor=state.Units.Find(x=>x.Id==creatorId && x.Hp>0);
            var damage=ObjectPool<CrownDamageEvent>.Alloc();
            try
            {
                damage.Actor=actor;damage.Target=target;
                damage.Amount=DamageFromStats(amount,0,false,0,sourceReduction:CrownIncomingDamageListeners.Reduction(ECrownAttackTag.Magical,CrownBoardRules.UnitData(target)));
                CrownBuffRules.Dispatch(state,CrownCombatEventKind.DamagePreparing,actor,player:owner,target:target,skillId:skillId,damage:damage);
                int final=(int)Math.Min(int.MaxValue,Math.Max(0,decimal.Floor(damage.Amount)));
                var hit=CrownTemporaryShieldRules.Absorb(target,final);hit.Kind="区域伤害";hit.Actor=creatorId;hit.Target=target.Id;hit.Cell=target.Cell;
                hit.Player=owner;hit.StrikeIndex=hit.StrikeCount=1;hit.DamageRoll=final;hit.DamageMinimum=hit.DamageMaximum=final;
                damage.Loss=hit;CrownBattleLog.Add(state,hit);
                if(target.Hp<=0)
                {
                    if(target.Owner>=0)state.Armies[target.Owner].Info.Lost++;
                    state.PendingAttackDeaths.Add(new CrownAttackDeath{ActorId=creatorId,ActorOwner=owner,TargetId=target.Id,TargetOwner=target.Owner,Tags=CrownBoardRules.UnitData(target).Tags});
                    CrownBattleLog.Add(state,new CrownBattleEvent{Kind="死亡",Actor=creatorId,Target=target.Id,Cell=target.Cell});
                    CrownFormationRules.Refresh(state);
                }
                CrownBuffRules.Dispatch(state,CrownCombatEventKind.DamageCompleted,actor,player:owner,target:target,skillId:skillId,damage:damage);
            }
            finally{damage.CollectToPool();CrownResourceRules.Changed(state);}
        }
    }
    public static partial class CrownHealingRules
    {
        public static int ApplyArea(CrownBattleState state,int creatorId,CrownUnitState target,int amount)
        {
            if(amount<=0 || target==null || target.Hp<=0)return 0;
            int healed=Math.Min(ReceivedHealing(target,amount),Math.Max(0,CrownBoardRules.UnitData(target).Hp-target.Hp));
            if(healed<=0)return 0;
            target.Hp+=healed;target.Healed=true;
            CrownBattleLog.Add(state,new CrownBattleEvent{Kind="区域治疗",Player=target.Owner,Actor=creatorId,Target=target.Id,Cell=target.Cell,HpLoss=-healed,HpAfter=target.Hp,ShieldAfter=target.Shield});
            CrownResourceRules.Changed(state);
            return healed;
        }
    }
}
