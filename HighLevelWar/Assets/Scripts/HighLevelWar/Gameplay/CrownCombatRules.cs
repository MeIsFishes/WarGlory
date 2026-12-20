using System;
using System.Collections.Generic;
using BbxCommon;
using BigInteger = System.Numerics.BigInteger;

namespace HighLevelWar
{
    public enum CrownAttackRollMode { Normal, Disadvantage, Advantage }

    public sealed class CrownCombatPreview
    {
        public string Error,CounterReason;
        public int AttackerHp,AttackerShield,TargetHp,TargetShield,DamageMinimum,DamageMaximum;
        public int AttackerTemporaryShield,TargetTemporaryShield;
        internal int FortificationLoss;
        public CrownAttackRollInfo RollInfo;
        public List<CrownBattleEvent> Hits=new();
    }
    public static partial class CrownCombatRules
    {
        private static readonly Unity.Profiling.ProfilerMarker attackResolveMarker=new("HighLevelWar.Attack.Resolve");
        private static readonly Unity.Profiling.ProfilerMarker attackTaskMarker=new("HighLevelWar.Attack.Task");
        private static readonly Unity.Profiling.ProfilerMarker attackExecuteMarker=new("HighLevelWar.Attack.ExecuteGroup");
        private static readonly Unity.Profiling.ProfilerMarker attackStrikeMarker=new("HighLevelWar.Attack.ApplyStrike");
        /// <summary>Post-mitigation outgoing counter modifier; zeroed effects remain zero.</summary>
        public static decimal CounterAmount(decimal amount,ICrownUnitStats attacker,bool counter)
        {
            if(!counter || amount<=0 || attacker.CounterDamageReduction==0)return amount;
            return Math.Min(amount,Math.Max(1m,amount*(100-attacker.CounterDamageReduction)/100m));
        }
        // The least protected occupied cell determines terrain armor, also for preview proxies.
        public static int Armor(CrownBattleState s,CrownUnitState unit)
            =>Armor(s,unit,unit.Cell);
        public static int Armor(CrownBattleState s,CrownUnitState unit,CrownCell anchor)
            =>(int)Math.Min(int.MaxValue,Math.Max(0,(long)CrownBoardRules.UnitData(unit).Armor+unit.TemporaryArmor+CrownBoardRules.TerrainArmor(s,unit,anchor)+CrownBoardRules.BuildingArmor(s,unit,anchor)));


        public static int Damage(CrownBattleState s,CrownUnitState attacker,CrownUnitState target,string attackId=null)
        {
            var stats=CrownBoardRules.UnitData(attacker);
            var attack=CrownAttackRules.Select(stats,CrownBoardRules.Distance(attacker,attacker.Cell,target),requestedId:attackId)
                ??CrownAttackRules.Select(stats,stats.MinRange,requestedId:attackId);
            if(!attack.HasValue)return 0;
            var data=CrownAttackData.CreateForTarget(s,attacker,target,attack.Value);
            try{return data.ExpectedDamage;}finally{data.CollectToPool();}
        }
        public static int Damage(CrownBattleState s,ICrownUnitStats a,CrownUnitState target)
        {
            var t=CrownBoardRules.UnitData(target);
            var attack=CrownAttackRules.Select(a,a.MinRange);
            if(!attack.HasValue)return 0;
            return ExpectedDamage(attack.Value,t,Armor(s,target),CrownAttackData.TerrainMask(s,target),target.Hp);
        }
        /// <summary>Unpositioned roster estimate: no terrain, building or temporary modifiers.</summary>
        public static int BaseDamage(ICrownUnitStats attacker,ICrownUnitStats target)
            =>DamageAfterArmor(attacker,target,target.Armor);
        private static int DamageAfterArmor(ICrownUnitStats attacker,ICrownUnitStats target,int armor)
        {
            var attack=CrownAttackRules.Select(attacker,attacker.MinRange);
            if(!attack.HasValue)return 0;
            return ExpectedDamage(attack.Value,target,armor);
        }
        /// <summary>Shared damage arithmetic for authoritative units and generic observed statistics.</summary>
        public static int SourceReduction(CrownAttackProfile attack,ICrownUnitStats target)
            =>CrownIncomingDamageListeners.Reduction(attack.Tags,target);
        public static int DamageFromStats(long attack,int armor,int reduction=0,int sourceReduction=0)
            =>sourceReduction>=100?0:(int)Math.Min(int.MaxValue,Math.Max(1,Math.Max(0,attack-Math.Max(0,armor))*(100-Math.Max(0,Math.Min(100,reduction)))*(100-Math.Max(0,Math.Min(100,sourceReduction)))/10000));
        public static int DamageBound(CrownBattleState s,CrownUnitState attacker,CrownUnitState target,bool upper,string attackId=null)
        {
            var a=CrownBoardRules.UnitData(attacker);
            CrownAttackProfile? selected=string.IsNullOrEmpty(attackId)?CrownAttackRules.Select(a,CrownBoardRules.Distance(attacker,attacker.Cell,target)):new CrownAttackProfile(a,attackId);
            if(!selected.HasValue && string.IsNullOrEmpty(attackId))selected=CrownAttackRules.Select(a,a.MinRange);
            if(!selected.HasValue)return 0;
            var data=CrownAttackData.CreateForTarget(s,attacker,target,selected.Value);
            try
            {
                if(data.Strikes==1 && CrownBuffRules.HasMeleeGuard(s,target,selected.Value.EffectiveTags))return 0;
                return upper?data.DamageMaximum:data.DamageMinimum;
            }
            finally{data.CollectToPool();}
        }
        public static string DamageRange(CrownBattleState s,CrownUnitState attacker,CrownUnitState target)
            =>DamageBound(s,attacker,target,false)+"—"+DamageBound(s,attacker,target,true);

        public static int RollDamage(CrownBattleState s,int minimum,int maximum,CrownAttackRollMode mode=CrownAttackRollMode.Normal)
        {
            if(maximum<minimum)throw new ArgumentOutOfRangeException(nameof(maximum));
            if(minimum==maximum)return minimum;
            if(mode==CrownAttackRollMode.Normal)return minimum+(int)NextRandom(s,(uint)((long)maximum-minimum+1));
            uint range=(uint)((long)maximum-minimum+1);
            int first=minimum+(int)NextRandom(s,range),second=minimum+(int)NextRandom(s,range);
            return mode==CrownAttackRollMode.Advantage?Math.Max(first,second):Math.Min(first,second);
        }
        public static int ExpectedDamage(int minimum,int maximum,int bonus,int armor,int reduction,int sourceReduction,CrownAttackRollMode mode,int strikes=1)
        {
            if(strikes<=0)return 0;
            long count=(long)maximum-minimum+1;
            if(count<=0)throw new ArgumentOutOfRangeException(nameof(maximum));
            int factor=(100-Math.Clamp(reduction,0,100))*(100-Math.Clamp(sourceReduction,0,100));
            if(factor==0)return sourceReduction>=100?0:strikes;
            long offset=(long)bonus-Math.Max(0,armor);
            // The transform is constant below damage 2 and above the int saturation point.
            long start=Math.Max(minimum,(20000L+factor-1)/factor-offset);
            long end=Math.Min(maximum,((long)int.MaxValue*10000+factor-1)/factor-offset-1);
            decimal sum=RollWeightSum(minimum,Math.Min(maximum,start-1),minimum,maximum,mode);
            sum+=(decimal)int.MaxValue*RollWeightSum(Math.Max(minimum,end+1),maximum,minimum,maximum,mode);
            if(start<=end)
            {
                // floor((roll+offset)*factor/10000) repeats modulo this period.
                // Each residue is an arithmetic progression; at most 10000 are needed.
                int divisor=10000,value=factor;
                while(value!=0){int remainder=divisor%value;divisor=value;value=remainder;}
                int period=10000/divisor,damageStep=factor/divisor;
                for(long first=start;first<=end && first-start<period;first++)
                {
                    decimal n=(end-first)/period+1;
                    decimal damage=(first+offset)*factor/10000;
                    decimal weight=mode==CrownAttackRollMode.Normal?1:mode==CrownAttackRollMode.Advantage?2*(first-minimum)+1:2*(maximum-first)+1;
                    decimal weightStep=mode==CrownAttackRollMode.Normal?0:mode==CrownAttackRollMode.Advantage?2*period:-2*period;
                    decimal sumK=n*(n-1)/2,sumK2=n*(n-1)*(2*n-1)/6;
                    sum+=n*weight*damage+(weight*damageStep+weightStep*damage)*sumK+weightStep*damageStep*sumK2;
                }
            }
            decimal denominator=mode==CrownAttackRollMode.Normal?count:(decimal)count*count;
            if(sum>=(decimal)int.MaxValue*denominator/strikes)return int.MaxValue;
            return (int)Math.Clamp(decimal.Floor(sum*strikes/denominator),1,int.MaxValue);
        }
        private static decimal RollWeightSum(long start,long end,int minimum,int maximum,CrownAttackRollMode mode)
        {
            if(start>end)return 0;
            if(mode==CrownAttackRollMode.Normal)return end-start+1;
            decimal first=mode==CrownAttackRollMode.Advantage?2*(start-minimum)+1:2*(maximum-start)+1;
            decimal last=mode==CrownAttackRollMode.Advantage?2*(end-minimum)+1:2*(maximum-end)+1;
            return (end-start+1)*(first+last)/2;
        }
        private static int ExpectedDamage(CrownAttackProfile attack,ICrownUnitStats target,int armor,uint terrainMask=0,int targetHp=-1,bool targetFromBehind=false)
        {
            var data=CrownAttackData.Create(attack,target,armor,terrainMask,targetHp,targetFromBehind);
            try{return data.ExpectedDamage;}finally{data.CollectToPool();}
        }
        public static double KillProbability(CrownBattleState state,CrownUnitState attacker,CrownUnitState target,string attackId,int strikes)
        {
            var data=CrownAttackData.CreateForTarget(state,attacker,target,new CrownAttackProfile(CrownBoardRules.UnitData(attacker),attackId));
            try
            {
                if(strikes>1 && (data.DependsOnTargetHealth || data.Factors.Exists(f=>f.TargetHpBelowPercent>0)))
                    return TargetHealthKillProbability(data,strikes,target.Hp,checked(target.Shield+CrownTemporaryShieldRules.Available(target,data.Profile.EffectiveTags)));
                return KillProbability(data.Minimum,data.Maximum,strikes,target.Hp,checked(target.Shield+CrownTemporaryShieldRules.Available(target,data.Profile.EffectiveTags)),data.Bonus,data.Armor,0,data.Reduction,data.RollInfo.Mode);
            }
            finally{data.CollectToPool();}
        }
        private static double TargetHealthKillProbability(CrownAttackData data,int strikes,int hp,int shield)
        {
            long required=(long)hp+shield;
            if(!data.DependsOnTargetHealth && required<=(long)data.DamageMinimum*strikes)return 1;
            if(!data.DependsOnTargetHealth && required>(long)data.DamageMaximum*strikes)return 0;
            var current=SimplePool<Dictionary<long,double>>.Alloc();current.Clear();current[0]=1;
            var next=SimplePool<Dictionary<long,double>>.Alloc();next.Clear();
            var weights=SimplePool<Dictionary<(CrownAttackRollMode,int,int,int,int),double>>.Alloc();weights.Clear();
            try
            {
                double kill=0;
                for(int hit=0;hit<strikes && current.Count>0;hit++)
                {
                    next.Clear();
                    foreach(var pair in current)
                    {
                        int remainingHp=(int)(hp-Math.Max(0,pair.Key-shield));
                        int remainingShield=(int)Math.Max(0,shield-pair.Key);
                        if(data.DependsOnTargetHealth)data.Build(data.Profile,data.TargetStats,data.InputArmor,data.TargetTerrainMask,remainingHp,data.TargetFromBehindFact,data.Counter);
                        var mode=data.RollAgainst(data.TargetTags,data.TargetTerrainMask,remainingHp,data.TargetMaxHp,data.TargetFromBehindFact).Mode;
                        double Tail(int amount)=>KillProbability(data.Minimum,data.Maximum,1,amount,0,data.Bonus,data.Armor,0,data.Reduction,mode);
                        long lethal=required-pair.Key;
                        // A lethal tail can exceed int.MaxValue when shields and HP are combined.
                        kill+=pair.Value*KillProbability(data.Minimum,data.Maximum,1,remainingHp,remainingShield,data.Bonus,data.Armor,0,data.Reduction,mode);
                        for(long damage=data.DamageMinimum;damage<=data.DamageMaximum && damage<lethal;damage++)
                        {
                            var key=(mode,data.Minimum,data.Maximum,data.Bonus,(int)damage);
                            if(!weights.TryGetValue(key,out double probability))
                            {
                                probability=Tail((int)damage)-(damage==int.MaxValue?0:Tail((int)damage+1));
                                weights.Add(key,probability);
                            }
                            if(probability<=0)continue;
                            long total=pair.Key+damage;next.TryGetValue(total,out double prior);next[total]=prior+pair.Value*probability;
                        }
                    }
                    var swap=current;current=next;next=swap;
                }
                return Math.Clamp(kill,0,1);
            }
            finally{current.Clear();current.CollectToPool();next.Clear();next.CollectToPool();weights.Clear();weights.CollectToPool();}
        }
        /// <summary>Uses the same raw roll transform as every authoritative strike.</summary>
        public static double KillProbability(int rawMinimum,int rawMaximum,int strikes,int hp,int shield,int bonus,int armor,int reduction,int sourceReduction,CrownAttackRollMode mode)
        {
            int minimum=DamageFromStats((long)rawMinimum+bonus,armor,reduction,sourceReduction);
            int maximum=DamageFromStats((long)rawMaximum+bonus,armor,reduction,sourceReduction);
            long required=(long)hp+shield;
            if(required<=(long)minimum*strikes)return 1;
            if(strikes<=0 || required>(long)maximum*strikes)return 0;
            long FirstRoll(long damage)
            {
                long low=rawMinimum,high=(long)rawMaximum+1;
                while(low<high)
                {
                    long middle=low+(high-low)/2;
                    if(DamageFromStats(middle+bonus,armor,reduction,sourceReduction)>=damage)high=middle;
                    else low=middle+1;
                }
                return low;
            }
            long rawCount=(long)rawMaximum-rawMinimum+1;
            decimal denominator=mode==CrownAttackRollMode.Normal?rawCount:(decimal)rawCount*rawCount;
            double AtLeast(long damage)=> (double)RollWeightSum(FirstRoll(damage),rawMaximum,rawMinimum,rawMaximum,mode)/(double)denominator;
            if(strikes==1)return AtLeast(required);
            if(strikes==2)
            {
                // The second-roll threshold shifts by one period whenever the first
                // transformed roll advances by a period. Its tail is quadratic and
                // the first-roll weight linear, so each residue sums a cubic.
                int factor=(100-Math.Clamp(reduction,0,100))*(100-Math.Clamp(sourceReduction,0,100));
                int divisor=10000,value=factor;
                while(value!=0){int remainder=divisor%value;divisor=value;value=remainder;}
                int period=10000/divisor;
                long count=(long)rawMaximum-rawMinimum+1;
                double result=(double)RollWeightSum(FirstRoll(required-minimum),rawMaximum,rawMinimum,rawMaximum,mode)/(double)denominator;
                // Clamp regions have a constant first-hit damage.
                result+=(double)RollWeightSum(rawMinimum,FirstRoll(2)-1,rawMinimum,rawMaximum,mode)/(double)denominator*AtLeast(required-1);
                if((long)int.MaxValue<required-minimum)
                    result+=(double)RollWeightSum(FirstRoll(int.MaxValue),rawMaximum,rawMinimum,rawMaximum,mode)/(double)denominator*AtLeast(required-int.MaxValue);
                long damageLow=Math.Max(2,required-maximum);
                long damageHigh=Math.Min((long)int.MaxValue-1,required-minimum-1);
                if(damageLow<=damageHigh)
                {
                    long start=FirstRoll(damageLow),end=FirstRoll(damageHigh+1)-1;
                    double square=(double)count*count,step=(double)period/count;
                    for(long first=start;first<=end && first-start<period;first++)
                    {
                        double n=(end-first)/period+1;
                        int damage=DamageFromStats(first+bonus,armor,reduction,sourceReduction);
                        long threshold=FirstRoll(required-damage);
                        double tail=(double)((long)rawMaximum-threshold+1)/count;
                        double q0,q1,q2;
                        if(mode==CrownAttackRollMode.Normal)
                        {q0=tail;q1=step;q2=0;}
                        else if(mode==CrownAttackRollMode.Advantage)
                        {q0=tail*(2-tail);q1=2*step*(1-tail);q2=-step*step;}
                        else {q0=tail*tail;q1=2*tail*step;q2=step*step;}
                        double w0=mode==CrownAttackRollMode.Normal?1d/count:(mode==CrownAttackRollMode.Advantage?2*(first-rawMinimum)+1:2*((long)rawMaximum-first)+1)/square;
                        double w1=mode==CrownAttackRollMode.Normal?0:(mode==CrownAttackRollMode.Advantage?2L*period:-2L*period)/square;
                        double k1=n*(n-1)/2,k2=n*(n-1)*(2*n-1)/6,k3=k1*k1;
                        result+=w0*q0*n+(w0*q1+w1*q0)*k1+(w0*q2+w1*q1)*k2+w1*q2*k3;
                    }
                }
                return Math.Clamp(result,0,1);
            }
            if(strikes<=64 && (long)maximum-minimum==(long)rawMaximum-rawMinimum)
                return mode==CrownAttackRollMode.Normal?KillProbability(minimum,maximum,strikes,hp,shield):WeightedUniformKillProbability(minimum,maximum,strikes,required,mode);
            // Aggregate all raw rolls producing each damage value. Lethal rolls are one tail.
            // Work now depends on nonlethal damage totals, never the raw roll span.
            var distribution=SimplePool<Dictionary<int,double>>.Alloc();distribution.Clear();
            var current=SimplePool<Dictionary<long,double>>.Alloc();current.Clear();current[0]=1;
            var next=SimplePool<Dictionary<long,double>>.Alloc();next.Clear();
            try
            {
                long firstRoll=FirstRoll(minimum);
                for(long damage=minimum;damage<=maximum && damage<required;damage++)
                {
                    long nextRoll=FirstRoll(damage+1);
                    double probability=(double)RollWeightSum(firstRoll,nextRoll-1,rawMinimum,rawMaximum,mode)/(double)denominator;
                    if(probability>0)distribution.Add((int)damage,probability);
                    firstRoll=nextRoll;
                }
                double kill=0;
                for(int hit=0;hit<strikes && current.Count>0;hit++)
                {
                    next.Clear();
                    foreach(var pair in current)
                    {
                        kill+=pair.Value*AtLeast(required-pair.Key);
                        foreach(var damage in distribution)
                        {
                            long total=pair.Key+damage.Key;if(total>=required)continue;
                            double probability=pair.Value*damage.Value;
                            next.TryGetValue(total,out double prior);next[total]=prior+probability;
                        }
                    }
                    var swap=current;current=next;next=swap;
                }
                return Math.Clamp(kill,0,1);
            }
            finally{distribution.Clear();distribution.CollectToPool();current.Clear();current.CollectToPool();next.Clear();next.CollectToPool();}
        }
        public static string AttackError(CrownBattleState s,CrownUnitState a,CrownCell origin,CrownUnitState target,string attackId=null,bool allowSkill=false,bool useCastRange=false)
        {
            var problem=AttackProblem(s,a,origin,target,attackId,out _,allowSkill,useCastRange,explain:true);
            return problem==null?null:BbxCommon.LocApi.GetLocText(problem);
        }

        internal static string AttackProblem(CrownBattleState s,CrownUnitState a,CrownCell origin,CrownUnitState target,string attackId,
            out CrownAttackProfile? selected,bool allowSkill=false,bool useCastRange=false,bool explain=false)
        {
            selected=null;
            var d=CrownBoardRules.UnitData(a);
            if(d.Strikes<=0)return "CROWN_TEXT_0164";
            var targetProblem=AttackTargetProblem(s,a,target);
            if(targetProblem!=null)return targetProblem;
            var fortification=CrownSettlementDefenseRules.ProtectingSite(s,a.Owner,target);
            if(fortification!=null)
                return CrownSettlementDefenseRules.AttackProblem(s,a,origin,fortification,attackId,out selected,allowSkill,useCastRange);
            int distance=useCastRange?new CrownAttackProfile(d,attackId).MinRange:CrownBoardRules.Distance(a,origin,target);
            selected=CrownAttackRules.FindAvailable(s,a,distance,false,attackId,false,false,allowSkill,explain,out bool reloading);
            return selected.HasValue?null:reloading?"CROWN_TEXT_0169":"CROWN_TEXT_0168";
        }
        internal static string AttackTargetProblem(CrownBattleState s,CrownUnitState a,CrownUnitState target)
        {
            if(target==null || target.Hp<=0 || !CrownTeamRules.IsEnemy(s,target.Owner,a.Owner))return "CROWN_TEXT_0165";
            return null;
        }
        internal sealed class PreviewSnapshot : PooledObject
        {
            // Planner hypotheses move copies and change HP without publishing battle changes.
            internal readonly CrownBattleState State=new(){UntrackedUnitPositions=true};
            internal void Read(CrownBattleState source)
            {

                State.MapId=source.MapId;State.ActiveMap=source.ActiveMap;State.Armies=source.Armies;State.Buildings=source.Buildings;
                State.CurrentPlayer=source.CurrentPlayer;State.Round=source.Round;
                foreach(var original in source.Units)
                {
                    var copy=ObjectPool<CrownUnitState>.Alloc();State.Units.Add(copy);
                    copy.Id=original.Id;copy.UnitId=original.UnitId;copy.Owner=original.Owner;copy.Cell=original.Cell;
                    copy.Hp=original.Hp;copy.Shield=original.Shield;copy.Acted=original.Acted;copy.Healed=original.Healed;copy.Moved=original.Moved;copy.MovementSpent=original.MovementSpent;
                    CrownHeroRules.CopyProgression(original,copy);
                    copy.TemporaryArmor=original.TemporaryArmor;copy.TemporaryMove=original.TemporaryMove;
                    copy.FormationShieldRemaining=original.FormationShieldRemaining;copy.FormationShieldGrantedTurn=original.FormationShieldGrantedTurn;
                    copy.Skills.AddRange(original.Skills);
                    copy.Buffs.AddRange(original.Buffs);copy.AttributeSources.AddRange(original.AttributeSources);
                    CrownAttributeRules.BindPreview(source,original,State,copy);
                }
            }
            protected override void OnCollect()
            {
                foreach(var unit in State.Units)unit.CollectToPool();State.Units.Clear();
                State.Armies=null;State.Buildings=null;State.ActiveMap=null;State.MapId=null;
            }
        }
        /// <summary>AI hypothesis: an unacted friendly blocker first leaves this firing lane.
        /// Remove it only from an isolated snapshot, then use normal path and combat rules.</summary>
        internal static CrownCombatPreview PreviewAfterVacating(CrownBattleState s,CrownUnitState attacker,CrownCell origin,CrownUnitState target,int blockerId,string attackId=null)
        {
            var blocker=s.UnitById(blockerId);
            if(blocker==null || blocker==attacker || blocker.Owner!=attacker.Owner || blocker.Acted || blocker.Hp<=0 ||
                !CrownBoardRules.Footprint(blocker).Overlaps(CrownBoardRules.Footprint(attacker,origin)))return null;
            var snapshot=ObjectPool<PreviewSnapshot>.Alloc();
            try
            {
                snapshot.Read(s);var state=snapshot.State;
                var removed=state.UnitById(blockerId);state.Units.Remove(removed);removed.CollectToPool();
                var actor=state.UnitById(attacker.Id);var defender=state.UnitById(target.Id);
                return Preview(state,actor,origin,defender,attackId:attackId);
            }
            finally{snapshot.CollectToPool();}
        }
        public static CrownCombatPreview Preview(CrownBattleState s,CrownUnitState attacker,CrownCell origin,CrownUnitState target,List<CrownCell> path=null,string attackId=null)
        {
            var result=new CrownCombatPreview{Error=AttackError(s,attacker,origin,target,attackId)};
            if(result.Error!=null)return result;
            path??=CrownBoardRules.Path(s,attacker,origin);
            if(path==null){result.Error=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0170");return result;}
            result.Error=CrownBoardRules.ValidatePath(s,attacker,path,origin);if(result.Error!=null)return result;
            var fortification=CrownSettlementDefenseRules.ProtectingSite(s,attacker.Owner,target);
            if(fortification!=null)
            {
                CrownSettlementDefenseRules.AttackProblem(s,attacker,origin,fortification,attackId,out var weapon);
                var defense=CrownBoardRules.Building(s,fortification.Id);
                var payload=ObjectPool<CrownAttackData>.Alloc();
                try
                {
                    payload.BuildForSettlementDefense(weapon.Value,defense.Defense,defense.MaxDefense);
                    var forecast=new CrownAttackForecast(payload,null,payload.Strikes);
                    result.FortificationLoss=Math.Min(defense.Defense,forecast.Expected);
                    result.DamageMinimum=payload.DamageMinimum;result.DamageMaximum=payload.DamageMaximum;result.RollInfo=payload.RollInfo;
                    result.TargetHp=target.Hp;result.TargetShield=target.Shield;result.TargetTemporaryShield=target.TemporaryShield;
                    result.AttackerHp=attacker.Hp;result.AttackerShield=attacker.Shield;result.AttackerTemporaryShield=attacker.TemporaryShield;
                    result.CounterReason=LocApi.GetLocText("CROWN_TEXT_0173");
                    return result;
                }
                finally{payload.CollectToPool();}
            }
            var snapshot=ObjectPool<PreviewSnapshot>.Alloc();
            try
            {
                snapshot.Read(s);var state=snapshot.State;
                var actor=state.UnitById(attacker.Id);var defender=state.UnitById(target.Id);
                if(actor==null || defender==null){result.Error=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0171");return result;}
                actor.Hp=attacker.Hp;actor.Shield=attacker.Shield;actor.TemporaryShield=attacker.TemporaryShield;actor.PhysicalBarrier=attacker.PhysicalBarrier;actor.MagicalBarrier=attacker.MagicalBarrier;
                // Follow-up AI forecasts may supply a target proxy with projected damage.
                CrownFormationRules.ShieldDamaged(defender,Math.Max(0,defender.Shield-target.Shield));
                defender.Hp=target.Hp;defender.Shield=target.Shield;defender.TemporaryShield=target.TemporaryShield;defender.PhysicalBarrier=target.PhysicalBarrier;defender.MagicalBarrier=target.MagicalBarrier;
                foreach(var cell in path)
                {
                    CrownBoardRules.FaceHorizontally(actor,cell.X-actor.Cell.X);
                    actor.Cell=cell;
                }
                CrownBoardRules.FaceToward(actor,defender);
                ApplyPreviewArmorShred(state,actor,defender);
                var attack=CrownAttackRules.Available(state,actor,CrownBoardRules.Distance(actor,actor.Cell,defender),requestedId:attackId,scatter:false).Value;
                attackId=attack.Definition.Id;
                string followUp=CrownFollowUpRules.Resolve(actor,defender,ref attackId);
                var rollData=CrownAttackData.Acquire(state,actor,defender,attackId);
                try{result.RollInfo=rollData.RollInfo;}finally{rollData.Release();}
                result.DamageMinimum=DamageBound(state,actor,defender,false,attackId);result.DamageMaximum=DamageBound(state,actor,defender,true,attackId);
                var chain=MagicAttackChain(state,actor,attack);
                var chainOrigin=chain.Enabled?CrownBoardRules.Footprint(defender):default;
                AppendPreviewStrikes(state,actor,defender,false,result.Hits,attackId,combo:followUp!=null);
                if(followUp!=null && defender.Hp>0)
                {
                    result.DamageMinimum+=DamageBound(state,actor,defender,false,followUp);
                    result.DamageMaximum+=DamageBound(state,actor,defender,true,followUp);
                    AppendPreviewStrikes(state,actor,defender,false,result.Hits,followUp,combo:true,continuation:true);
                }
                if(chain.Enabled)AppendPreviewChain(state,actor,defender,attack,chain,chainOrigin,result.Hits);
                result.TargetHp=defender.Hp;result.TargetShield=defender.Shield;result.TargetTemporaryShield=defender.TemporaryShield;
                var data=CrownBoardRules.UnitData(defender);int distance=CrownBoardRules.Distance(actor,actor.Cell,defender);
                var counterAttack=CrownAttackRules.FindAvailable(state,defender,distance,false,null,true,false,false,true,out bool reloading);
                bool canCounter=defender.Hp>0 && counterAttack.HasValue;
                result.CounterReason=LocApi.GetLocText(defender.Hp<=0?"CROWN_TEXT_0172":
                    canCounter?"CROWN_TEXT_0175":reloading?"CROWN_TEXT_0174":"CROWN_TEXT_0173");
                if(canCounter)
                {
                    CrownBoardRules.FaceToward(defender,actor);
                    ApplyPreviewArmorShred(state,defender,actor);
                    AppendPreviewStrikes(state,defender,actor,true,result.Hits,counterAttack.Value.Definition.Id);
                }
                result.AttackerHp=actor.Hp;result.AttackerShield=actor.Shield;result.AttackerTemporaryShield=actor.TemporaryShield;return result;
            }
            finally{snapshot.CollectToPool();}
        }
        public static double KillProbability(int minimum,int maximum,int strikes,int hp,int shield)
        {
            long required=(long)hp+shield;
            if(required<=(long)minimum*strikes)return 1;
            if(strikes<=0 || required>(long)maximum*strikes)return 0;
            if(strikes==1)return Math.Clamp((maximum-required+1d)/((long)maximum-minimum+1),0,1);
            if(strikes==2)
            {
                decimal count=(long)maximum-minimum+1;
                long threshold=required-1-2L*minimum;
                decimal Triangle(long top)=>top<0?0:((decimal)top+1)*(top+2)/2;
                decimal nonlethal=Triangle(threshold)-2*Triangle(threshold-(long)count)+Triangle(threshold-2*(long)count);
                return (double)((count*count-nonlethal)/(count*count));
            }
            if(strikes<=64)
            {
                // Inclusion-exclusion counts bounded integer compositions exactly.
                // BigInteger prevents both overflow and cancellation between terms.
                long count=(long)maximum-minimum+1;
                long support=((long)maximum-minimum)*strikes;
                long top=(long)maximum*strikes-required;
                bool complement=top>support/2;
                if(complement)top=support-top-1;
                BigInteger numerator=0,coefficient=1;
                int terms=(int)Math.Min(strikes,top/count);
                for(int excluded=0;excluded<=terms;excluded++)
                {
                    BigInteger combinations=Binomial(top-excluded*count+strikes,strikes);
                    numerator+=(excluded%2==0?coefficient:-coefficient)*combinations;
                    coefficient=coefficient*(strikes-excluded)/(excluded+1);
                }
                double probability=ProbabilityRatio(numerator,BigInteger.Pow(new BigInteger(count),strikes));
                return Math.Clamp(complement?1-probability:probability,0,1);
            }
            // Independent uniform damage rolls; only nonlethal totals need storage.
            var current=SimplePool<Dictionary<long,double>>.Alloc();current.Clear();current[0]=1;
            var next=SimplePool<Dictionary<long,double>>.Alloc();next.Clear();
            try
            {
                double kill=0,probability=1d/((long)maximum-minimum+1);
                for(int hit=0;hit<strikes && current.Count>0;hit++)
                {
                    next.Clear();
                    foreach(var pair in current)
                    {
                        long lethal=Math.Max(minimum,required-pair.Key);
                        if(lethal<=maximum)kill+=pair.Value*(maximum-lethal+1)*probability;
                        for(long damage=minimum;damage<=maximum && pair.Key+damage<required;damage++)
                        {long total=pair.Key+damage;next.TryGetValue(total,out double prior);next[total]=prior+pair.Value*probability;}
                    }
                    var swap=current;current=next;next=swap;
                }
                return Math.Clamp(kill,0,1);
            }
            finally{current.Clear();current.CollectToPool();next.Clear();next.CollectToPool();}
        }

        private static BigInteger Binomial(long top,int count)
        {
            if(top<count)return BigInteger.Zero;
            BigInteger value=BigInteger.One;
            for(int i=1;i<=count;i++)value=value*(top-count+i)/i;
            return value;
        }

        private static double WeightedUniformKillProbability(int minimum,int maximum,int strikes,long required,CrownAttackRollMode mode)
        {
            // A two-roll maximum/minimum has arithmetic weights across its integer support.
            // Its finite generating function is (A(z)+z^N B(z))/(1-z)^2.
            // Raising the numerator and using bounded compositions gives an exact CDF;
            // no loop visits individual damage values or HP totals.
            long count=(long)maximum-minimum+1,support=((long)maximum-minimum)*strikes;
            long top=(long)maximum*strikes-required;
            bool complement=top>support/2;
            if(complement)top=support-top-1;
            else mode=mode==CrownAttackRollMode.Advantage?CrownAttackRollMode.Disadvantage:CrownAttackRollMode.Advantage;
            long a0=mode==CrownAttackRollMode.Advantage?1:2*count-1;
            long a1=mode==CrownAttackRollMode.Advantage?1:-(2*count+1);
            long b0=mode==CrownAttackRollMode.Advantage?-(2*count+1):1;
            long b1=mode==CrownAttackRollMode.Advantage?2*count-1:1;
            double probability=FiniteWeightedCdf(strikes,top,count,a0,a1,b0,b1,count);
            return Math.Clamp(complement?1-probability:probability,0,1);
        }

        private static double FiniteWeightedCdf(int strikes,long top,long shift,
            BigInteger a0,BigInteger a1,BigInteger b0,BigInteger b1,long rawCount)
        {
            var polynomial=SimplePool<List<BigInteger>>.Alloc();
            try
            {
                BigInteger numerator=0,choose=1;
                int terms=(int)Math.Min(strikes,top/shift);
                for(int shifted=0;shifted<=terms;shifted++)
                {
                    polynomial.Clear();polynomial.Add(BigInteger.One);
                    for(int factor=0;factor<strikes;factor++)
                    {
                        bool first=factor<strikes-shifted;
                        var constant=first?a0:b0;var linear=first?a1:b1;
                        polynomial.Add(BigInteger.Zero);
                        for(int degree=polynomial.Count-1;degree>=0;degree--)
                            polynomial[degree]=polynomial[degree]*constant+(degree<1?BigInteger.Zero:polynomial[degree-1]*linear);
                    }
                    long remaining=top-shifted*shift;
                    BigInteger subtotal=0,combinations=Binomial(remaining+2L*strikes,2*strikes);
                    for(int degree=0;degree<polynomial.Count&&degree<=remaining;degree++)
                    {
                        subtotal+=polynomial[degree]*combinations;
                        combinations=combinations*(remaining-degree)/(remaining-degree+2L*strikes);
                    }
                    numerator+=choose*subtotal;
                    choose=choose*(strikes-shifted)/(shifted+1);
                }
                return ProbabilityRatio(numerator,BigInteger.Pow(new BigInteger(rawCount),2*strikes));
            }
            finally{polynomial.Clear();polynomial.CollectToPool();}
        }
        private static double ProbabilityRatio(BigInteger numerator,BigInteger denominator)
        {
            if(numerator.IsZero)return 0;
            // Normalize the operands separately; converting a large denominator
            // directly to double could produce Infinity even for an ordinary ratio.
            int numeratorShift=Math.Max(0,(int)BigInteger.Log(numerator,2)-52);
            int denominatorShift=Math.Max(0,(int)BigInteger.Log(denominator,2)-52);
            double ratio=(double)(numerator>>numeratorShift)/(double)(denominator>>denominatorShift);
            int exponent=numeratorShift-denominatorShift;
            int first=Math.Max(-1022,exponent);
            return ratio*Math.Pow(2,first)*Math.Pow(2,exponent-first);
        }

        private static void ApplyPreviewArmorShred(CrownBattleState state,CrownUnitState attacker,CrownUnitState target)
        {
            var technology=CrownTechnologyRules.Capability(state,attacker.Owner,CrownBoardRules.UnitData(attacker),"ArmorShred");
            if(technology==null)return;
            CrownAttributeRules.SetTemporary(target,new CrownAttributeSource{Id="preview:armor-shred",Description=technology.Value.DisplayName,
                Changes=new List<CrownAttributeChange>{new CrownAttributeChange{Attribute=ECrownAttribute.Armor,Flat=-technology.Value.EffectAmount,Multiplier=1}}});
        }
        internal static CrownSkillChainSpec MagicAttackChain(CrownBattleState state,CrownUnitState attacker,CrownAttackProfile attack)
        {
            if(attack.DamageType!=CrownDamageType.Magical)return default;
            // Adjacent targets tie on distance, so NearestEnemy resolves by lowest current HP.
            if ((attack.Tags & ECrownAttackTag.Ranged) != 0 && CrownHeroRules.ModifierAmount(attacker, "SandBounce") > 0)
                return new CrownSkillChainSpec(2, 1, ECrownSkillChainPolicy.NearestEnemy);
            var modifier=CrownTechnologyRules.Capability(state,attacker.Owner,attack.Unit,"MagicAttackBounce");
            return modifier is CrownTechnologyModifier value && value.EffectAmount>0 && value.EffectRange>0?
                new CrownSkillChainSpec(checked(1+value.EffectAmount),value.EffectRange,ECrownSkillChainPolicy.NearestEnemy):default;
        }

        private static void AppendPreviewChain(CrownBattleState state,CrownUnitState attacker,CrownUnitState first,
            CrownAttackProfile attack,CrownSkillChainSpec chain,CrownUnitFootprint source,List<CrownBattleEvent> events)
        {
            var visited=SimplePool<HashSet<int>>.Alloc();
            visited.Clear();
            try
            {
                visited.Add(first.Id);
                for(int index=2;index<=chain.MaxTargets;index++)
                {
                    var target=CrownSkillChainRules.Next(state,attacker,chain,source,visited);
                    if(target==null)break;
                    var step=new CrownSkillChainStep(target,source);
                    visited.Add(target.Id);
                    AppendPreviewStrikes(state,attacker,target,false,events,attack.Definition.Id,index,step);
                    source=step.Footprint;
                }
            }
            finally{visited.Clear();visited.CollectToPool();}
        }

        private static void AppendPreviewStrikes(CrownBattleState state,CrownUnitState attacker,CrownUnitState target,
            bool counter,List<CrownBattleEvent> events,string attackId,int chainIndex=0,CrownSkillChainStep chainStep=default,bool combo=false,bool continuation=false)
        {
            var attack=combo || chainIndex>1?new CrownAttackProfile(CrownBoardRules.UnitData(attacker),attackId):
                CrownAttackRules.Available(state,attacker,CrownBoardRules.Distance(attacker,attacker.Cell,target),
                    requestedId:attackId,counter:counter,scatter:false).Value;
            bool fromBehind=CrownAttackRollRules.FromBehind(attacker,target);
            var payload=CrownAttackData.CreateForTarget(state,attacker,target,attack,counter);
            try
            {
                int count=chainIndex>1?1:payload.Strikes;
                for(int i=0;i<count && target.Hp>0;i++)
                {
                    if(i>0)payload.BuildForTarget(state,attacker,target,attack,counter,fromBehind);
                    var rollInfo=payload.RollInfo;
                    int damage=ExpectedDamage(payload.Minimum,payload.Maximum,payload.Bonus,payload.Armor,
                        counter?attack.Unit.CounterDamageReduction:0,payload.Reduction,rollInfo.Mode);
                    if(CrownBuffRules.TrySpendMeleeGuard(state,target,attack.EffectiveTags,damage))damage=0;
                    var hit=CrownTemporaryShieldRules.Absorb(target,damage,tags:attack.EffectiveTags);
                    CrownBoardRules.FaceToward(target,attacker);
                    hit.Actor=attacker.Id;hit.Target=target.Id;hit.Cell=target.Cell;hit.Kind=counter?CrownEventKind.Counter:CrownEventKind.Attack;
                    hit.AttackId=attack.Definition.Id;
                    CrownUnitModelRules.CaptureModule(ref hit,attack.Unit);
                    hit.RollMode=rollInfo.Mode;hit.AdvantageLayers=rollInfo.Advantage;hit.DisadvantageLayers=rollInfo.Disadvantage;
                    hit.StrikeIndex=i+1;hit.StrikeCount=count;
                    hit.ChainIndex=chainIndex;hit.HasEffectOrigin=chainIndex>1;hit.EffectOrigin=chainStep.Origin;
                    if(chainIndex>1){hit.DamageMinimum=payload.DamageMinimum;hit.DamageMaximum=payload.DamageMaximum;}
                    events.Add(hit);
                }
                if(count>0 && !continuation)CrownBuffRules.RecordAttackRound(target);
                if(count>0 && counter && (attack.Definition.Tags&ECrownAttackTag.Melee)!=0 && !attacker.Buffs.Exists(b=>b.Kind==CrownBuffKind.MeleeCounterRounds))
                    CrownBuffRules.StoreStatus(attacker,new CrownUnitBuff{Kind=CrownBuffKind.MeleeCounterRounds,ReceivedAttackRounds=1});
            }
            finally{payload.CollectToPool();}
        }
        public static List<CrownCell> ScatterArea(CrownBattleState s,CrownCell center)
        {
            var cells=new List<CrownCell>(9);var map=CrownBoardRules.Map(s);
            for(int y=center.Y-1;y<=center.Y+1;y++)for(int x=center.X-1;x<=center.X+1;x++)
            {var c=new CrownCell(x,y);if(map.InBounds(c))cells.Add(c);}
            return cells;
        }
        public static string ScatterError(CrownBattleState s,CrownUnitState u,CrownCell origin,CrownCell center,string attackId=null,bool allowSkill=false)
        {
            var problem=ScatterProblem(s,u,origin,center,attackId,out _,allowSkill);
            return problem==null?null:BbxCommon.LocApi.GetLocText(problem);
        }
        internal static string ScatterProblem(CrownBattleState s,CrownUnitState u,CrownCell origin,CrownCell center,string attackId,out CrownAttackProfile? selected,bool allowSkill=false)
        {
            selected=null;
            if(!CrownBoardRules.Map(s).InBounds(center))return "CROWN_TEXT_0176";
            int distance=CrownBoardRules.Footprint(u,origin).DistanceTo(center);
            selected=CrownAttackRules.Available(s,u,distance,requestedId:attackId,scatter:true,allowSkill:allowSkill);
            if(!selected.HasValue)return "CROWN_TEXT_0176";
            return null;
        }
        public static bool Resolve(CrownBattleState s,CrownUnitState attacker,CrownUnitState target,CrownCell center,bool scatter,string attackId=null,bool skill=false,IReadOnlyList<CrownCell> selectedCells=null,IReadOnlyList<CrownSkillPoseStep> poseSteps=null,double damageScale=1,CrownHitType hitType=CrownHitType.Inherit)
            =>ResolveAttack(s,attacker,target,center,scatter,attackId,null,skill,selectedCells,poseSteps,damageScale,hitType);

        internal static bool ResolveAttack(CrownBattleState s,CrownUnitState attacker,CrownUnitState target,CrownCell center,bool scatter,string attackId,CrownAttackProfile? weapon,
            bool skill=false,IReadOnlyList<CrownCell> selectedCells=null,IReadOnlyList<CrownSkillPoseStep> poseSteps=null,double damageScale=1,CrownHitType hitType=CrownHitType.Inherit)
        {
            using var profile=attackResolveMarker.Auto();
            using var resources=CrownResourceRules.Batch(s);
            if(poseSteps!=null)
            {
                if(!scatter || selectedCells==null || poseSteps.Count!=selectedCells.Count || poseSteps.Count==0)
                    throw new ArgumentException("Invalid pose attack");
                for(int i=0;i<poseSteps.Count;i++)
                {
                    poseSteps[i].Pose.Validate();
                    if(!poseSteps[i].Cell.Equals(selectedCells[i]))throw new ArgumentException("Pose and target declarations differ");
                }
            }
            string problem=null;
            if(!weapon.HasValue && !(skill && scatter && selectedCells!=null))
                problem=scatter?ScatterProblem(s,attacker,attacker.Cell,center,attackId,out weapon,skill):
                    AttackProblem(s,attacker,attacker.Cell,target,attackId,out weapon,skill,skill && selectedCells!=null,explain:true);
            if(problem!=null || !skill && attacker.Acted || attacker.Hp<=0)throw new InvalidOperationException(BbxCommon.LocApi.GetLocText(problem??"CROWN_TEXT_0007"));
            if(!scatter && weapon.HasValue && CrownSettlementDefenseRules.ProtectingSite(s,attacker.Owner,target) is { } fortification)
            {
                CrownSettlementDefenseRules.Resolve(s,attacker,fortification,weapon.Value,skill,damageScale);
                if(!skill)CollectDead(s);
                CrownResourceRules.Changed(s);
                return true;
            }
            if(target==null && scatter && selectedCells==null)CrownBoardRules.FaceHorizontally(attacker,center.X-CrownBoardRules.Footprint(attacker).Center.x);
            if(!RunGroup(s,attacker,target,center,scatter,false,attackId,out bool directional,skill,selectedCells,poseSteps,damageScale,hitType,weapon:weapon))return false;
            if(!skill)attacker.Acted=true;
            if(!skill && !scatter && target!=null && target.Hp>0 && attacker.Hp>0)
            {
                int distance=CrownBoardRules.Distance(target,target.Cell,attacker);
                var counter=CrownAttackRules.Available(s,target,distance,counter:true,scatter:false);
                if(counter.HasValue)
                {
                    RunGroup(s,target,attacker,default,false,true,counter.Value.Definition.Id,out _,preserveTargetFacing:directional,weapon:counter);
                }
            }
            if(!skill)CollectDead(s);
            CrownResourceRules.RepairsChanged(s);
            return true;
        }
        internal static void CollectDead(CrownBattleState s)
        {
            using var resources=CrownResourceRules.Batch(s);
            try
            {
                CrownChannelRules.Validate(s);
                if(s.PendingAttackDeaths.Count>0)
                    CrownBuffRules.Dispatch(s,CrownCombatEventKind.DeathsSettled,deaths:s.PendingAttackDeaths);
                CrownCompanionRules.Settle(s);
                CrownHeroRules.SettleKillRewards(s);
                CrownHeroRules.SettleDeathExperience(s);
                for(int i=s.Units.Count-1;i>=0;i--)
                {
                    var unit=s.Units[i];if(unit.Hp>0)continue;
                    CrownUnitChanges.Notify(s,CrownUnitChangeKind.Removed,unit);s.RemoveUnitAt(i);
                    CrownResourceRules.Changed(s);
                    CrownHeroRules.SettleRemovedUnit(s,unit);
                }
            }
            finally{s.PendingAttackDeaths.Clear();}
        }
        private static bool RunGroup(CrownBattleState state,CrownUnitState attacker,CrownUnitState target,CrownCell center,bool scatter,bool counter,string attackId,out bool directional,bool skill=false,IReadOnlyList<CrownCell> selectedCells=null,IReadOnlyList<CrownSkillPoseStep> poseSteps=null,double damageScale=1,CrownHitType hitType=CrownHitType.Inherit,bool preserveTargetFacing=false,bool forcedContact=false,CrownAttackProfile? weapon=null)
        {
            using var profile=attackTaskMarker.Auto();
            var context=TaskApi.CreateContext<TaskContextCrownAttack>();
            try
            {
                context.FacingBeforeAttack=attacker.FacingLeft;
                context.Weapon=weapon;
                context.PreserveTargetFacing=preserveTargetFacing;
                if(target!=null)CrownBoardRules.FaceToward(attacker,target);
                context.State=state;context.Attacker=attacker;context.Target=target;context.Center=center;context.Scatter=scatter;context.Counter=counter;
                context.AttackId=attackId;context.Skill=skill;context.ForcedContact=forcedContact;context.SelectedCells=selectedCells;context.PoseSteps=poseSteps;context.DamageScale=damageScale;
                context.HitType=hitType;
                bool succeeded=TaskApi.RunImmediate("CrownAttackGroup",context)==ETaskRunState.Succeeded;
                directional=context.DirectionalAttack;
                if(succeeded)return true;
                if(poseSteps!=null)return false;
                throw new InvalidOperationException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0179"));
            }
            finally {context.CollectToPool();}
        }
        internal static void ResolveContactExchange(CrownBattleState state,CrownUnitState actor,CrownUnitState other)
        {
            if(actor.Hp<=0 || other.Hp<=0)return;
            // Both attacks are committed at contact, before either side can take lethal damage.
            var attack=ContactWeapon(state,actor);
            var reply=ContactWeapon(state,other);
            if(attack.HasValue)
                RunGroup(state,actor,other,other.Cell,false,false,attack.Value.Definition.Id,out _,forcedContact:true,weapon:attack);
            if(reply.HasValue && actor.Hp>0)
                RunGroup(state,other,actor,actor.Cell,false,false,reply.Value.Definition.Id,out _,forcedContact:true,weapon:reply);
        }

        private static CrownAttackProfile? ContactWeapon(CrownBattleState state,CrownUnitState actor)
        {
            var attack=CrownAttackRules.Available(state,actor,1,scatter:false);
            if(attack.HasValue)return attack;
            var stats=CrownBoardRules.UnitData(actor);
            foreach(var id in stats.AttackIds)
            {
                var candidate=new CrownAttackProfile(stats,id);
                if(candidate.Definition.IsHealing || candidate.Definition.SkillOnly || candidate.Definition.Scatter)continue;
                attack=CrownAttackRules.Available(state,actor,candidate.MinRange,requestedId:id,scatter:false);
                if(attack.HasValue)return attack;
            }
            return null;
        }

        internal static bool ExecuteGroup(TaskContextCrownAttack context)
        {
            using var profile=attackExecuteMarker.Auto();
            var s=context.State;var attacker=context.Attacker;var target=context.Target;
            if(attacker==null || attacker.Hp<=0 && !context.ForcedContact)return false;
            var selected=context.Weapon;
            context.Weapon=null;
            if(!selected.HasValue)
            {
                if(context.ForcedContact || context.Counter || context.Skill && context.Scatter && context.SelectedCells!=null)
                {
                    if(context.Counter && target==null)return false;
                    int distance=context.Counter?CrownBoardRules.Distance(attacker,attacker.Cell,target):
                        new CrownAttackProfile(CrownBoardRules.UnitData(attacker),context.AttackId).MinRange;
                    selected=CrownAttackRules.Available(s,attacker,distance,requestedId:context.AttackId,counter:context.Counter,scatter:context.Scatter,allowSkill:context.Skill);
                }
                else if((context.Scatter?ScatterProblem(s,attacker,attacker.Cell,context.Center,context.AttackId,out selected,context.Skill):
                    AttackProblem(s,attacker,attacker.Cell,target,context.AttackId,out selected,context.Skill,context.Skill && context.SelectedCells!=null))!=null)return false;
            }
            if(!selected.HasValue)return false;
            var attack=selected.Value;context.AttackId=attack.Definition.Id;
            if(context.ForcedContact)
            {
                if(target==null || target.Hp<=0 || target==attacker)return false;
            }
            else if(context.Counter)
            {
                if(attack.Definition.Indirect || target==null || target.Hp<=0 || !CrownTeamRules.IsEnemy(s,target.Owner,attacker.Owner))return false;
            }
            else if(!context.Skill && attacker.Acted)return false;
            int before=CrownBuffRules.Dispatch(s,CrownCombatEventKind.AttackStarted,attacker,target:target,deaths:context.Deaths,attackId:context.AttackId,attackTags:attack.EffectiveTags);
            if(context.Scatter)
            {
                int journalStart=s.Events.Count,pendingStart=s.PendingLog?.Entries.Count??0,emitted=0;
                var cells=context.SelectedCells??ScatterArea(s,context.Center);int count=context.SelectedCells!=null?cells.Count:Math.Min(cells.Count,attack.ScatterCount);
                // A volley also has a built payload when every selected cell misses.
                var scatterData=CrownAttackData.Create(attack);
                var hitUnits=SimplePool<HashSet<int>>.Alloc();hitUnits.Clear();
                try
                {
                    for(int i=0;i<count;i++)
                    {
                        if(attacker.Hp<=0 || !s.Units.Contains(attacker))break;
                        CrownCell cell;
                        if(context.SelectedCells!=null)cell=cells[i];
                        else
                        {
                            // Only the ordinary scatter path owns random selection here.
                            var mutable=(List<CrownCell>)cells;
                            int pick=i+(int)NextRandom(s,(uint)(mutable.Count-i));var swap=mutable[i];mutable[i]=mutable[pick];mutable[pick]=swap;
                            cell=mutable[i];
                        }var victim=CrownBoardRules.UnitAt(s,cell);
                        // Random area fire hits either team; directed pose sequences retain enemy-only targets.
                        if(victim==null || victim.Hp<=0 || context.PoseSteps!=null && !CrownTeamRules.IsEnemy(s,victim.Owner,attacker.Owner) || !hitUnits.Add(victim.Id))
                        {
                            if(context.PoseSteps!=null)continue;
                            CrownBattleLog.Add(s,new CrownBattleEvent{Kind=CrownEventKind.ScatterMiss,Actor=attacker.Id,Target=-1,Cell=cell,StrikeIndex=i+1,StrikeCount=count,AttackId=scatterData.Profile.Definition.Id,VolleyInterval=scatterData.Profile.Definition.VolleyInterval,
                                HasAimCell=true,AimCell=context.Center,AimOrigin=CrownBoardRules.Footprint(attacker).Center});
                        }
                        else
                        {
                            if(context.PoseSteps!=null)
                            {
                                var step=context.PoseSteps[i];context.Pose=step.Pose;
                                if((emitted&1)!=0 && step.AlternateFrame.HasValue)context.Pose.Frame=step.AlternateFrame.Value;
                            }
                            ApplyStrike(context,victim,cell,CrownEventKind.Scatter,context.PoseSteps!=null?emitted+1:i+1,count);
                            if(context.PoseSteps!=null)context.PoseTime+=context.Pose.Seconds;
                        }
                        emitted++;
                    }
                    if(context.PoseSteps!=null)
                    {
                        if(emitted==0)return false;
                        CrownBattleLog.CompletePoseVolley(s,journalStart,pendingStart,attacker.Id,context.AttackId,emitted,context.PoseTime+context.Pose.Recovery.Seconds);
                    }
                }
                finally {hitUnits.Clear();hitUnits.CollectToPool();scatterData.CollectToPool();}
            }
            else
            {
                var chain=!context.Counter && !context.Skill && !context.ForcedContact?MagicAttackChain(s,attacker,attack):default;
                var chainOrigin=chain.Enabled?CrownBoardRules.Footprint(target):default;
                string opening=context.AttackId;
                string followUp=context.Counter || context.Skill || context.ForcedContact ? null :
                    CrownFollowUpRules.Resolve(attacker,target,ref opening);
                if(followUp!=null)CrownFollowUpRules.Record(attacker);
                var payload=CrownAttackData.Acquire(s,attacker,target,opening,counter:context.Counter);
                try
                {
                    int count=payload.Strikes;
                    // A reaction can turn the defender after hit one. The whole group uses the initial approach.
                    bool fromBehind=payload.TargetFromBehindFact;
                    for(int i=0;i<count && target.Hp>0 && (attacker.Hp>0 || context.ForcedContact);i++)
                    {
                        if(i>0)payload.BuildForTarget(s,attacker,target,new CrownAttackProfile(CrownBoardRules.UnitData(attacker),context.AttackId),context.Counter,fromBehind);
                        payload.Process(context,target,target.Cell,context.Counter?CrownEventKind.Counter:CrownEventKind.Attack,i+1,count);
                    }
                    if(followUp!=null && target.Hp>0 && attacker.Hp>0)
                    {
                        ApplyStrike(context,target,target.Cell,CrownEventKind.Attack,1,1,pounceWeapon:followUp);
                    }
                }
                finally{payload.Release();}
                if(chain.Enabled && context.ReceivedAttackTargets.Contains(target.Id))
                {
                    for(int index=2;index<=chain.MaxTargets && attacker.Hp>0 && s.Winner==-2;index++)
                    {
                        var next=CrownSkillChainRules.Next(s,attacker,chain,chainOrigin,context.ReceivedAttackTargets);
                        if(next==null)break;
                        var step=new CrownSkillChainStep(next,chainOrigin);
                        ApplyStrike(context,next,next.Cell,CrownEventKind.Attack,1,1,index,step);
                        chainOrigin=step.Footprint;
                    }
                }
            }
            CrownBuffRules.CompleteAttackRound(context);
            attacker.UsedFirstAttackModes|=(attack.Definition.Tags&ECrownAttackTag.Melee)!=0?1:2;
            int after=CrownBuffRules.Dispatch(s,CrownCombatEventKind.AttackCompleted,attacker,target:target,deaths:context.Deaths,attackId:context.AttackId,attackTags:attack.EffectiveTags);
            if(CrownBattleLog.FlowEnabled)UnityEngine.Debug.Log("[CrownFlow] attack-group actor="+attacker.Id+" counter="+context.Counter+" scatter="+context.Scatter+" before="+before+" after="+after+" deaths="+context.Deaths.Count+" rng="+s.RandomState);
            return true;
        }
        private static void ApplyStrike(TaskContextCrownAttack context,CrownUnitState target,CrownCell cell,string kind,
            int index,int count,int chainIndex=0,CrownSkillChainStep chainStep=default,string pounceWeapon=null)
        {
            using var profile=attackStrikeMarker.Auto();
            var data=CrownAttackData.Acquire(context.State,context.Attacker,target,pounceWeapon??context.AttackId);
            try{data.Process(context,target,cell,kind,index,count,chainIndex,chainStep,pounce:pounceWeapon!=null);}finally{data.Release();}
        }
        /// <summary>One already-validated skill impact, including allies; no ordinary attack or counter selection.</summary>
        internal static int SkillImpact(CrownBattleState state,CrownUnitState actor,CrownUnitState target,string attackId,double damageScale=1,CrownHitType hitType=CrownHitType.Inherit,bool preserveFacing=false,int flatBonus=0)
        {
            var context=TaskApi.CreateContext<TaskContextCrownAttack>();
            try
            {
                context.State=state;context.Attacker=actor;context.Target=target;context.AttackId=attackId;context.Skill=true;
                context.DamageScale=damageScale;context.HitType=hitType;
                context.PreserveTargetFacing=preserveFacing;
                var data=CrownAttackData.Acquire(state,actor,target,attackId);
                try
                {
                    data.Minimum=checked(data.Minimum+flatBonus);
                    data.Maximum=checked(data.Maximum+flatBonus);
                    data.Process(context,target,target.Cell,CrownEventKind.AreaDamage,1,1);
                    CrownBuffRules.CompleteAttackRound(context);
                    CrownResourceRules.RepairsChanged(state);
                    return data.LastRoll;
                }
                finally{data.Release();}
            }
            finally{context.CollectToPool();}
        }
        public static uint NextRandom(CrownBattleState s,uint bound)
        {
            if(bound==0)throw new ArgumentOutOfRangeException(nameof(bound));
            // Rejection avoids modulo bias; preview never calls this routine.
            uint threshold=unchecked(0u-bound)%bound,value;
            do {value=s.RandomState;if(value==0)value=0xA341316Cu;value^=value<<13;value^=value>>17;value^=value<<5;s.RandomState=value;} while(value<threshold);
            return value%bound;
        }
    }
}
