using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public struct CrownAiAttackInfo
    {
        public int Minimum,Maximum,Strikes,MinRange,MaxRange,ReloadTurns,ReloadRemaining;
        public int[] BonusValues;
        public ECrownUnitTag[] BonusTags;
        public bool Scatter,Reload;
        public int IgnoreArmorPercent;
        public ECrownAttackTag Tags;
        public CrownAttackRollTargetRules RollRules;
        public int TargetHealthDamagePercent,AdvantageDamage;
    }
    /// <summary>Id identifies a battlefield instance.</summary>
    public struct CrownAiUnitInfo
    {
        public int Id, Owner, Hp, MaxHp, Shield, Attack, Strikes, Armor, ScatterCount, Move, MinRange, MaxRange;
        public int BaseArmor, EffectiveArmor, Reduction;
        public bool Healer, Indirect, Reload, Scatter;
        public CrownUnitFootprint Footprint;
        public uint TerrainMask;
        // Optional presentation metadata. The decision code never reads this field.
        public string Label;
        public ECrownUnitTag Tags;
        public CrownIncomingDamageListeners IncomingDamageListeners;
        public CrownIncomingRollRules IncomingRollRules;
        public CrownAiAttackInfo[] Attacks;
        public double CombatPower;
    }

    /// <summary>Adapter between authoritative rules and the AI's label-free observation surface.</summary>
    public static class CrownAiObservation
    {
        /// <summary>Mobile opponents only. Future paths ignore unit occupancy;
        /// terrain costs remain authoritative, and neutral guards never advance.</summary>
        public static Dictionary<CrownCell,int> ReadConstructionApproach(CrownBattleState s,int enemyId,int turns)
        {
            var unit=s.Units.Find(u=>u.Id==enemyId && u.Owner>=0 && CrownTeamRules.IsEnemy(s,u.Owner,s.CurrentPlayer) && u.Hp>0);
            if(unit==null)return null;
            var data=CrownBoardRules.UnitData(unit);if(data.Move<=0)return null;
            int budget=(int)Math.Clamp((long)data.Move*turns,0,int.MaxValue);
            return CrownBoardRules.Reachable(s,unit,out _,budget,true);
        }
        /// <summary>Fill an empty per-decision dictionary. Caller returns its pooled cell sets in finally.</summary>
        public static void ReadNextTurnThreats(CrownBattleState s,List<CrownAiUnitInfo> enemies,Dictionary<int,HashSet<CrownCell>> result)
        {
            foreach(var enemy in enemies)
            {
                var unit=s.Units.Find(u=>u.Id==enemy.Id);
                var cells=SimplePool<HashSet<CrownCell>>.Alloc();
                result.Add(enemy.Id,cells);
                CrownThreatRules.FillUnit(s,s.CurrentPlayer,unit,true,true,cells);
                if(unit!=null && CrownBuffRules.IsFrozen(unit))cells.Clear();
            }
        }
        internal static void CollectThreats(Dictionary<int,HashSet<CrownCell>> threats)
        {
            foreach(var cells in threats.Values){cells.Clear();cells.CollectToPool();}
            threats.Clear();threats.CollectToPool();
        }
        public static void ReadEnemies(CrownBattleState s,List<CrownAiUnitInfo> output,Func<int,string> labelReader=null)
        {
            output.Clear();
            foreach(var unit in s.Units)
            {
                if(unit.Hp<=0 || !CrownTeamRules.IsEnemy(s,unit.Owner,s.CurrentPlayer))continue;
                var d=CrownBoardRules.UnitData(unit);
                var attacks=new List<CrownAiAttackInfo>();
                foreach(var id in d.AttackIds)
                {
                    var profile=new CrownAttackProfile(d,id);if(profile.Definition.IsHealing || profile.Definition.SkillOnly)continue;
                    var payload=CrownAttackData.Create(profile);
                    try
                    {
                    var bonusTags=profile.BonusKinds;
                    var bonuses=new int[bonusTags.Length];
                    for(int i=0;i<bonuses.Length;i++)bonuses[i]=profile.BonusForTag(bonusTags[i]);
                    attacks.Add(new CrownAiAttackInfo{Tags=profile.Tags,Minimum=payload.Minimum,Maximum=payload.Maximum,Strikes=payload.Strikes,
                        TargetHealthDamagePercent=d is CrownUnitStats dynamicStats?dynamicStats.CombatAttribute(ECrownAttribute.TargetHealthDamagePercent,profile.EffectiveTags):0,
                        AdvantageDamage=d is CrownUnitStats bonusStats?bonusStats.CombatAttribute(ECrownAttribute.AdvantageDamage,profile.EffectiveTags):0,
                        MinRange=profile.MinRange,MaxRange=profile.MaxRange,IgnoreArmorPercent=payload.IgnoreArmorPercent,
                        BonusTags=bonusTags,BonusValues=bonuses,Scatter=profile.Definition.Scatter,Reload=profile.Definition.Reload,
                        ReloadTurns=profile.ReloadTurns,ReloadRemaining=profile.Definition.Reload?Math.Max(0,unit.NextAttackTurn-CrownBuffRules.OwnTurn(s,unit.Owner)):0,
                        RollRules=new CrownAttackRollTargetRules(payload.RollSnapshot())});
                    }finally{payload.CollectToPool();}
                }
                output.Add(new CrownAiUnitInfo{
                    Tags=d.Tags,IncomingDamageListeners=(d as CrownUnitStats)?.IncomingDamageListeners,IncomingRollRules=CrownAttackRollRules.IncomingSnapshot(d),Attacks=attacks.ToArray(),CombatPower=CrownCombatPowerRules.Evaluate(d,unit.Hp,checked(unit.Shield+unit.TemporaryShield),CrownCombatRules.Armor(s,unit)),
                    Id=unit.Id,Owner=unit.Owner,Hp=unit.Hp,MaxHp=d.Hp,Shield=checked(unit.Shield+unit.TemporaryShield),Attack=d.Attack,Strikes=d.Strikes,
                    BaseArmor=CrownUnitStats.BaseArmorOf(d),Armor=d.Armor,ScatterCount=d.ScatterCount,Move=d.Move,MinRange=d.MinRange,MaxRange=d.MaxRange,
                    EffectiveArmor=CrownCombatRules.Armor(s,unit),Reduction=0,
                    Healer=d.Healer,Indirect=d.Indirect,Reload=d.Reload,Scatter=d.Scatter,
                    TerrainMask=CrownAttackData.TerrainMask(s,unit),Footprint=CrownBoardRules.Footprint(unit),Label=labelReader==null?null:labelReader(unit.Id)
                });
            }
        }

        public static int ExpectedGroupDamage(CrownAiUnitInfo attacker,ICrownUnitStats target,int armor,int reduction,int targetHp=-1)
        {
            long best=0;
            if(attacker.Attacks!=null)foreach(var attack in attacker.Attacks)
            {
                long bonus=0;
                if(attack.BonusValues!=null)for(int i=0;i<attack.BonusValues.Length;i++)
                    if(CrownAttackRules.MatchesBonusTag(attack.BonusTags[i],target.Tags))bonus+=attack.BonusValues[i];
                var mode=ObservedRoll(attack,attacker.Tags,target,targetHp).Mode;
                bonus+=CrownAttackDynamicRules.HealthBonus(targetHp,attack.TargetHealthDamagePercent)+(mode==CrownAttackRollMode.Advantage?attack.AdvantageDamage:0);
                best=Math.Max(best,(long)CrownCombatRules.ExpectedDamage(attack.Minimum,attack.Maximum,(int)Math.Min(int.MaxValue,bonus),CrownAttackData.EffectiveArmor(armor,attack.IgnoreArmorPercent),reduction,
                    CrownIncomingDamageListeners.Reduction(attack.Tags,target),mode)*attack.Strikes);
            }
            return (int)Math.Min(int.MaxValue,best);
        }
        /// <summary>Observed weapons share the real reload gate; a free melee attack can fill blocked turns.</summary>
        public static double ExpectedEngagementDamage(CrownAiUnitInfo attacker,ICrownUnitStats target,int armor,int turns,int turnsAhead=0,int targetHp=-1)
        {
            if(turns<=0 || attacker.Attacks==null || attacker.Attacks.Length==0)return 0;
            var current=SimplePool<List<double>>.Alloc();var next=SimplePool<List<double>>.Alloc();
            var damages=SimplePool<List<double>>.Alloc();
            current.Clear();next.Clear();damages.Clear();
            try
            {
                int remaining=0;
                foreach(var attack in attacker.Attacks)
                {
                    remaining=Math.Max(remaining,attack.ReloadRemaining);
                    long bonus=0;
                    if(attack.BonusValues!=null)for(int i=0;i<attack.BonusValues.Length;i++)
                        if(CrownAttackRules.MatchesBonusTag(attack.BonusTags[i],target.Tags))bonus+=attack.BonusValues[i];
                    var mode=ObservedRoll(attack,attacker.Tags,target,targetHp).Mode;
                    bonus+=CrownAttackDynamicRules.HealthBonus(targetHp,attack.TargetHealthDamagePercent)+(mode==CrownAttackRollMode.Advantage?attack.AdvantageDamage:0);
                    double damage=(double)CrownCombatRules.ExpectedDamage(attack.Minimum,attack.Maximum,(int)Math.Min(int.MaxValue,bonus),CrownAttackData.EffectiveArmor(armor,attack.IgnoreArmorPercent),0,
                        CrownIncomingDamageListeners.Reduction(attack.Tags,target),mode)*attack.Strikes;
                    if(attack.Scatter)damage*=Math.Min(9,attacker.ScatterCount)/9d;
                    damages.Add(damage);
                }
                // Cooldowns beyond this short horizon have the same observable effect.
                for(int i=0;i<=turns;i++){current.Add(double.NegativeInfinity);next.Add(double.NegativeInfinity);}
                current[Math.Min(turns,Math.Max(0,remaining-Math.Max(0,turnsAhead)))]=0;
                for(int t=0;t<turns;t++)
                {
                    for(int i=0;i<next.Count;i++)next[i]=double.NegativeInfinity;
                    for(int cooldown=0;cooldown<current.Count;cooldown++)
                    {
                        if(double.IsNegativeInfinity(current[cooldown]))continue;
                        int wait=Math.Max(0,cooldown-1);next[wait]=Math.Max(next[wait],current[cooldown]);
                        for(int i=0;i<attacker.Attacks.Length;i++)
                        {
                            var attack=attacker.Attacks[i];if(attack.Reload && cooldown>0)continue;
                            int after=attack.Reload?Math.Min(turns,attack.ReloadTurns):wait;
                            next[after]=Math.Max(next[after],current[cooldown]+damages[i]);
                        }
                    }
                    var swap=current;current=next;next=swap;
                }
                double best=0;foreach(double total in current)best=Math.Max(best,total);return best;
            }
            finally{current.Clear();next.Clear();damages.Clear();current.CollectToPool();next.CollectToPool();damages.CollectToPool();}
        }
        public static int ExpectedGroupDamage(ICrownUnitStats attacker,CrownAiUnitInfo target,string attackId=null)
        {
            long best=0;
            foreach(var id in attacker.AttackIds)
            {
                if(attackId!=null && id!=attackId)continue;
                var attack=new CrownAttackProfile(attacker,id);if(attack.Definition.IsHealing || attack.Definition.SkillOnly)continue;
                var payload=CrownAttackData.Create(attack);
                try
                {
                    var mode=CrownAttackRollRules.Combine(payload.RollAgainst(target.Tags,target.TerrainMask,target.Hp,target.MaxHp,targetBaseArmor:target.BaseArmor),target.IncomingRollRules?.Resolve(attack.Tags,attacker.Tags,target.Hp,target.MaxHp)??default).Mode;
                    long dynamicBonus=CrownAttackRules.Bonus(attack,target.Tags);
                    if(attacker is CrownUnitStats stats)dynamicBonus+=CrownAttackDynamicRules.HealthBonus(target.Hp,stats.CombatAttribute(ECrownAttribute.TargetHealthDamagePercent,attack.EffectiveTags))+
                        (mode==CrownAttackRollMode.Advantage?stats.CombatAttribute(ECrownAttribute.AdvantageDamage,attack.EffectiveTags):0);
                    int bonus=(int)Math.Min(int.MaxValue,dynamicBonus);
                    best=Math.Max(best,(long)CrownCombatRules.ExpectedDamage(payload.Minimum,payload.Maximum,bonus,payload.ArmorAgainst(target.EffectiveArmor),
                        target.Reduction,target.IncomingDamageListeners?.Reduction(attack.Tags)??0,
                        mode)*payload.Strikes);
                }
                finally{payload.CollectToPool();}

            }
            return (int)Math.Min(int.MaxValue,best);
        }

        private static CrownAttackRollInfo ObservedRoll(CrownAiAttackInfo attack,ECrownUnitTag attackerTags,ICrownUnitStats target,int targetHp)
            =>CrownAttackRollRules.Combine(attack.RollRules?.Resolve(target.Tags,targetHp:targetHp,targetMaxHp:target.Hp,targetBaseArmor:CrownUnitStats.BaseArmorOf(target))??default,
                CrownAttackRollRules.Incoming(attack.Tags,attackerTags,target,targetHp));

        public static CrownCombatPreview AttackPreview(CrownBattleState s,CrownUnitState attacker,CrownCell origin,int targetId,int vacatingBlockerId=-1,string attackId=null)
            =>AttackPreview(s,attacker,origin,targetId,vacatingBlockerId,attackId,null);

        internal static CrownCombatPreview AttackPreview(CrownBattleState s,CrownUnitState attacker,CrownCell origin,int targetId,int vacatingBlockerId,string attackId,List<CrownCell> actionPath)
        {
            // Instance lookup is confined to the rules adapter. No definition key is returned to the planner.
            var target=s.Units.Find(u=>u.Id==targetId && CrownTeamRules.IsEnemy(s,u.Owner,s.CurrentPlayer));
            if(CrownCombatRules.AttackError(s,attacker,origin,target,attackId)!=null)return null;
            if(vacatingBlockerId>=0)return CrownCombatRules.PreviewAfterVacating(s,attacker,origin,target,vacatingBlockerId,attackId);
            return CrownCombatRules.Preview(s,attacker,origin,target,actionPath??CrownBoardRules.Path(s,attacker,origin),attackId);
        }
        public static CrownCombatPreview FollowUpPreview(CrownBattleState s,CrownUnitState attacker,int targetId,int hp,int shield)
        {
            var target=s.Units.Find(u=>u.Id==targetId && CrownTeamRules.IsEnemy(s,u.Owner,s.CurrentPlayer));
            if(target==null || hp<=0 || attacker.Acted || attacker.Hp<=0)return null;
            var proxy=ObjectPool<CrownUnitState>.Alloc();
            try
            {
                proxy.Id=target.Id;proxy.UnitId=target.UnitId;proxy.Owner=target.Owner;proxy.Cell=target.Cell;
                proxy.Hp=hp;proxy.Shield=shield;proxy.TemporaryShield=target.TemporaryShield;proxy.PhysicalBarrier=target.PhysicalBarrier;proxy.MagicalBarrier=target.MagicalBarrier;proxy.TemporaryArmor=target.TemporaryArmor;
                proxy.Buffs.AddRange(target.Buffs);
                CrownAttributeRules.CopySnapshot(target,proxy);
                // Only the observed target's projected HP/shield differ. The normal preview
                // still checks range, reload, armor, terrain and counterattacks.
                var result=CrownCombatRules.Preview(s,attacker,attacker.Cell,proxy);
                return result.Error==null?result:null;
            }
            finally {proxy.CollectToPool();}
        }
    }
}
