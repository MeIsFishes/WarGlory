using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public struct CrownAiAttackInfo
    {
        public int Minimum,Maximum,Strikes,MinRange,MaxRange,ReloadTurns,ReloadRemaining;
        public ArraySegment<int> BonusValues;
        public ECrownUnitTag[] BonusTags;
        public bool Scatter,Reload;
        public int IgnoreArmorPercent;
        public ECrownAttackTag Tags;
        internal ECrownAttackTag EffectiveTags;
        public CrownAttackRollTargetRules RollRules;
        public int TargetHealthDamagePercent,AdvantageDamage;
    }
    // A decision owns its slices until the AI context returns to the pool. Growing a
    // buffer copies its prefix, so slices handed out before growth remain valid too.
    internal sealed class CrownAiAttackBuffer
    {
        private CrownAiAttackInfo[] attacks=Array.Empty<CrownAiAttackInfo>();
        private int[] bonuses=Array.Empty<int>();
        private readonly List<CrownAttackFactor> factors=new();
        private int used,bonusCount;
        private int firstAttackModes;
        private bool magical;
        private CrownAiUnitInfo observed;
        private int receivedRounds,temporaryArmor;
        private CrownMapRuntimeInfo observedField;

        // Keep decision snapshots independent of a later rebuild or pool return.
        internal CrownAiUnitInfo ReadObserved(CrownBattleState state,CrownUnitState unit,CrownUnitStats stats,CrownMapRuntimeInfo field)
        {
            var source=stats.ObservedAttacks;
            if(source==null || source.firstAttackModes!=stats.UsedFirstAttackModes || source.magical!=stats.NextAttackMagical)
            {
                source??=SimplePool<CrownAiAttackBuffer>.Alloc();
                stats.ObservedAttacks=null;
                source.Clear();
                try
                {
                    source.Build(stats);
                    stats.ObservedAttacks=source;
                }
                catch
                {
                    source.Clear();SimplePool<CrownAiAttackBuffer>.Collect(source);
                    throw;
                }
            }
            int first=used;
            for(int i=0;i<source.used;i++)
            {
                var attack=source.attacks[i];
                if(attack.Reload)attack.ReloadRemaining=Math.Max(0,unit.NextAttackTurn-CrownBuffRules.OwnTurn(state,unit.Owner));
                int count=attack.BonusValues.Count;
                ReserveBonuses(count);
                if(count>0)attack.BonusValues.CopyTo(bonuses,bonusCount);
                attack.BonusValues=new ArraySegment<int>(bonuses,bonusCount,count);
                bonusCount+=count;
                attack.RollRules=attack.RollRules.CopyTo(factors);
                Add(attack);
            }
            var info=source.ReadUnit(state,unit,stats,field);
            info.Attacks=Since(first);
            return info;
        }

        // The cache belongs to the unit's attribute projection, not its board index.
        // Labels and reload countdowns belong only to the current decision.
        private CrownAiUnitInfo ReadUnit(CrownBattleState state,CrownUnitState unit,CrownUnitStats d,CrownMapRuntimeInfo field)
        {
            int shield=checked(unit.Shield+unit.TemporaryShield);
            bool samePosition=observed.Hp>0 && observed.Owner==unit.Owner && observed.Footprint.Anchor.Equals(unit.Cell);
            bool sameField=samePosition && field!=null && observedField==field;
            int armor=sameField && temporaryArmor==unit.TemporaryArmor
                ?observed.EffectiveArmor:CrownCombatRules.Armor(state,unit);
            uint terrain=sameField?observed.TerrainMask:CrownAttackData.TerrainMask(state,unit);
            if(!samePosition || observed.Id!=unit.Id || observed.Hp!=unit.Hp || observed.Shield!=shield ||
                observed.EffectiveArmor!=armor || observed.TerrainMask!=terrain || receivedRounds!=d.ReceivedAttackRounds)
            {
                observed=ObserveUnit(unit,d,shield,armor,terrain);
                receivedRounds=d.ReceivedAttackRounds;
            }
            temporaryArmor=unit.TemporaryArmor;
            observedField=field;
            return observed;
        }

        private static CrownAiUnitInfo ObserveUnit(CrownUnitState unit,CrownUnitStats d,int shield,int armor,uint terrain)
        {
            return new CrownAiUnitInfo
            {
                Tags=d.Tags,IncomingDamageListeners=d.IncomingDamageListeners,IncomingRollRules=CrownAttackRollRules.IncomingSnapshot(d),
                CombatPower=CrownCombatPowerRules.Evaluate(d,unit.Hp,shield,armor),
                Id=unit.Id,Owner=unit.Owner,Hp=unit.Hp,MaxHp=d.Hp,Shield=shield,Attack=d.Attack,Strikes=d.Strikes,
                BaseArmor=CrownUnitStats.BaseArmorOf(d),Armor=d.Armor,ScatterCount=d.ScatterCount,Move=d.Move,MinRange=d.MinRange,MaxRange=d.MaxRange,
                EffectiveArmor=armor,Healer=d.Healer,Indirect=d.Indirect,Reload=d.Reload,Scatter=d.Scatter,
                TerrainMask=terrain,Footprint=CrownBoardRules.Footprint(unit)
            };
        }

        private void Build(CrownUnitStats d)
        {
            firstAttackModes=d.UsedFirstAttackModes;
            magical=d.NextAttackMagical;
            foreach(var id in d.AttackIds)
            {
                var profile=new CrownAttackProfile(d,id);if(profile.Definition.IsHealing || profile.Definition.SkillOnly)continue;
                var payload=CrownAttackData.Create(profile);
                try
                {
                    var bonusTags=profile.BonusKinds;
                    var bonuses=ReadBonuses(profile,bonusTags);
                    Add(new CrownAiAttackInfo{Tags=profile.Tags,EffectiveTags=profile.EffectiveTags,Minimum=payload.Minimum,Maximum=payload.Maximum,Strikes=payload.Strikes,
                        TargetHealthDamagePercent=d.CombatAttribute(ECrownAttribute.TargetHealthDamagePercent,profile.EffectiveTags),
                        AdvantageDamage=d.CombatAttribute(ECrownAttribute.AdvantageDamage,profile.EffectiveTags),
                        MinRange=profile.MinRange,MaxRange=profile.MaxRange,IgnoreArmorPercent=payload.IgnoreArmorPercent,
                        BonusTags=bonusTags,BonusValues=bonuses,Scatter=profile.Definition.Scatter,Reload=profile.Definition.Reload,
                        ReloadTurns=profile.ReloadTurns,
                        RollRules=ReadRoll(payload)});
                }finally{payload.CollectToPool();}
            }
        }
        private CrownAttackRollTargetRules ReadRoll(CrownAttackData payload)
        {
            int first=factors.Count;
            payload.AppendRollFactors(factors);
            return new CrownAttackRollTargetRules(factors,first);
        }
        internal void Clear()
        {
            observed=default;observedField=null;
            Array.Clear(attacks,0,used);
            factors.Clear();used=bonusCount=0;
        }
        private void Add(CrownAiAttackInfo attack)
        {
            if(used==attacks.Length)Array.Resize(ref attacks,Math.Max(2,used*2));
            attacks[used++]=attack;
        }
        private ArraySegment<CrownAiAttackInfo> Since(int start)=>new(attacks,start,used-start);
        private void ReserveBonuses(int count)
        {
            int end=bonusCount+count;
            if(end>bonuses.Length)Array.Resize(ref bonuses,Math.Max(end,Math.Max(4,bonuses.Length*2)));
        }
        private ArraySegment<int> ReadBonuses(CrownAttackProfile profile,ECrownUnitTag[] tags)
        {
            int start=bonusCount;
            ReserveBonuses(tags.Length);
            foreach(var tag in tags)bonuses[bonusCount++]=profile.BonusForTag(tag);
            return new ArraySegment<int>(bonuses,start,tags.Length);
        }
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
        public ArraySegment<CrownAiAttackInfo> Attacks;
        public double CombatPower;
    }

    // One bit per (observation index, cell). Rows use exactly the order of the supplied enemies.
    internal sealed class CrownThreatMap : PooledObject
    {
        private readonly HashSet<CrownCell> scratch=new();
        private ulong[] bits=Array.Empty<ulong>();
        private int width,height,stride;
        internal void Read(CrownBattleState state,List<CrownAiUnitInfo> enemies)
        {
            var map=CrownBoardRules.Map(state);width=map.Width;height=map.Height;
            stride=(checked(width*height)+63)/64;
            int length=checked(stride*enemies.Count);
            if(bits.Length<length)bits=new ulong[length];else Array.Clear(bits,0,length);
            for(int i=0;i<enemies.Count;i++)
            {
                var unit=state.UnitById(enemies[i].Id);
                if(unit==null || CrownBuffRules.IsFrozen(unit))continue;
                CrownThreatRules.FillUnit(state,state.CurrentPlayer,unit,true,true,scratch);
                foreach(var cell in scratch)
                {
                    if(!map.InBounds(cell))continue;
                    int index=cell.Y*width+cell.X;
                    bits[i*stride+(index>>6)]|=1UL<<(index&63);
                }
            }
        }
        internal bool Intersects(int row,CrownUnitFootprint footprint)
        {
            for(int y=Math.Max(0,footprint.Top);y<=Math.Min(height-1,footprint.Bottom);y++)
            for(int x=Math.Max(0,footprint.Anchor.X);x<=Math.Min(width-1,footprint.Right);x++)
            {
                int index=y*width+x;
                if((bits[row*stride+(index>>6)]&(1UL<<(index&63)))!=0)return true;
            }
            return false;
        }
        protected override void OnCollect()=>scratch.Clear();
    }

    // Count each typed barrier once across all incoming attacks it can actually absorb.
    internal struct CrownAiPressure
    {
        internal double Total;
        private double physical,magical;
        internal void Add(double amount,ECrownAttackTag tags)
        {
            Total+=amount;
            if((tags&ECrownAttackTag.Magical)!=0)magical+=amount;
            else if((tags&ECrownAttackTag.Physical)!=0)physical+=amount;
        }
        internal double Protection(CrownUnitState ally)
            =>(double)ally.Shield+CrownTemporaryShieldRules.Available(ally,ECrownAttackTag.None)
                +Math.Min(physical,ally.PhysicalBarrier)+Math.Min(magical,ally.MagicalBarrier);
    }

    /// <summary>Adapter between authoritative rules and the AI's label-free observation surface.</summary>
    public static class CrownAiObservation
    {
        /// <summary>Mobile opponents only. Future paths ignore unit occupancy;
        /// terrain costs remain authoritative, and neutral guards never advance.</summary>
        public static Dictionary<CrownCell,int> ReadConstructionApproach(CrownBattleState s,int enemyId,int turns)
        {
            var unit=s.UnitById(enemyId);
            if(unit==null || unit.Owner<0 || !CrownTeamRules.IsEnemy(s,unit.Owner,s.CurrentPlayer) || unit.Hp<=0)return null;
            var data=CrownBoardRules.UnitData(unit);if(data.Move<=0)return null;
            int budget=(int)Math.Clamp((long)data.Move*turns,0,int.MaxValue);
            return CrownBoardRules.ReachableCosts(s,unit,movementBudget:budget,ignoreUnitOccupancy:true);
        }
        public static void ReadEnemies(CrownBattleState s,List<CrownAiUnitInfo> output,Func<int,string> labelReader=null)
            =>ReadEnemies(s,output,new CrownAiAttackBuffer(),labelReader);

        internal static void ReadEnemies(CrownBattleState s,List<CrownAiUnitInfo> output,CrownAiAttackBuffer attacks,Func<int,string> labelReader)
        {
            output.Clear();attacks.Clear();
            // The simulation field has no changing garrisons. Navigation rebuilds replace
            // MapInfo. On settlement maps the same tile can gain or lose owner bonuses.
            var field=s.PointScenario!=null && CrownBoardRules.Map(s).Buildings.Count==0
                ?CrownNavigationCache.For(s,true).MapInfo:null;
            for(int index=0;index<s.Units.Count;index++)
            {
                if(s.HpAt(index)<=0 || !CrownTeamRules.IsEnemy(s,s.OwnerAt(index),s.CurrentPlayer))continue;
                var unit=s.Units[index];
                var d=CrownBoardRules.UnitData(unit);
                var info=attacks.ReadObserved(s,unit,d,field);
                if(labelReader!=null)info.Label=labelReader(unit.Id);
                output.Add(info);
            }
        }

        public static int ExpectedGroupDamage(CrownAiUnitInfo attacker,ICrownUnitStats target,int armor,int reduction,int targetHp=-1)
            =>ExpectedGroupDamage(attacker,target,armor,reduction,targetHp,out _);
        internal static int ExpectedGroupDamage(CrownAiUnitInfo attacker,ICrownUnitStats target,int armor,int reduction,int targetHp,out ECrownAttackTag tags)
        {
            long best=0;tags=ECrownAttackTag.None;
            if(attacker.Attacks.Count>0)foreach(var attack in attacker.Attacks)
            {
                long bonus=0;
                for(int i=0;i<attack.BonusValues.Count;i++)
                    if(CrownAttackRules.MatchesBonusTag(attack.BonusTags[i],target.Tags))bonus+=attack.BonusValues[i];
                var mode=ObservedRoll(attack,attacker.Tags,target,targetHp).Mode;
                bonus+=CrownAttackDynamicRules.HealthBonus(targetHp,attack.TargetHealthDamagePercent)+(mode==CrownAttackRollMode.Advantage?attack.AdvantageDamage:0);
                long damage=(long)CrownCombatRules.ExpectedDamage(attack.Minimum,attack.Maximum,(int)Math.Min(int.MaxValue,bonus),CrownAttackData.EffectiveArmor(armor,attack.IgnoreArmorPercent),reduction,
                    CrownIncomingDamageListeners.Reduction(attack.Tags,target),mode)*attack.Strikes;
                if(damage>best){best=damage;tags=attack.EffectiveTags!=0?attack.EffectiveTags:attack.Tags;}
            }
            return (int)Math.Min(int.MaxValue,best);
        }
        /// <summary>Observed weapons share the real reload gate; a free melee attack can fill blocked turns.</summary>
        public static double ExpectedEngagementDamage(CrownAiUnitInfo attacker,ICrownUnitStats target,int armor,int turns,int turnsAhead=0,int targetHp=-1)
        {
            if(turns<=0 || attacker.Attacks.Count==0)return 0;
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
                    for(int i=0;i<attack.BonusValues.Count;i++)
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
                        for(int i=0;i<attacker.Attacks.Count;i++)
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
            =>CrownAttackRollRules.Combine(attack.RollRules.Resolve(target.Tags,targetHp:targetHp,targetMaxHp:target.Hp,targetBaseArmor:CrownUnitStats.BaseArmorOf(target)),
                CrownAttackRollRules.Incoming(attack.Tags,attackerTags,target,targetHp));

        // Explicit inspection only. Decision trees use observed statistics and never request a battle snapshot.
        public static CrownCombatPreview AttackPreview(CrownBattleState s,CrownUnitState attacker,CrownCell origin,int targetId,int vacatingBlockerId=-1,string attackId=null)
        {
            // Instance lookup is confined to the rules adapter. No definition key is returned to the planner.
            var target=s.UnitById(targetId);
            if(target==null || !CrownTeamRules.IsEnemy(s,target.Owner,s.CurrentPlayer))return null;
            if(CrownCombatRules.AttackError(s,attacker,origin,target,attackId)!=null)return null;
            if(vacatingBlockerId>=0)return CrownCombatRules.PreviewAfterVacating(s,attacker,origin,target,vacatingBlockerId,attackId);
            return CrownCombatRules.Preview(s,attacker,origin,target,attackId:attackId);
        }
        public static CrownCombatPreview FollowUpPreview(CrownBattleState s,CrownUnitState attacker,int targetId,int hp,int shield)
        {
            var target=s.UnitById(targetId);
            if(target==null || !CrownTeamRules.IsEnemy(s,target.Owner,s.CurrentPlayer))return null;
            if(hp<=0 || attacker.Acted || attacker.Hp<=0)return null;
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
