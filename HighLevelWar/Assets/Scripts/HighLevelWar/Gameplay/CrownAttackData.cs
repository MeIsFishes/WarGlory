using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public enum ECrownAttackFactorKind { DamageBonus, Armor, Reduction, Advantage, Disadvantage }
    public enum ECrownAttackExplanationTone { Bonus, Penalty, Neutral }
    public struct CrownAttackExplanation
    {
        public string LocKey;
        public ECrownAttackExplanationTone Tone;
        public string Text=>LocApi.GetLocText(LocKey);
        public string Color=>Tone==ECrownAttackExplanationTone.Bonus?"#80C884":Tone==ECrownAttackExplanationTone.Penalty?"#E8877E":"#FFFFFF";
    }
    public struct CrownAttackFactor
    {
        public ECrownAttackFactorKind Kind;
        public int Amount;
        public string LocKey,SourceLocKey,SourceId;
        public ECrownUnitTag TargetAnyTags,TargetAllTags,TargetExcludedTags,LabelTags;
        public ECrownAttackTag AttackTags;
        public uint TargetTerrainMask;
        public int TargetHpBelowPercent;
        public bool MatchesSelectors(ECrownUnitTag tags,uint terrainMask=0)=>(TargetTerrainMask==0 || (TargetTerrainMask&terrainMask)!=0) && (tags&TargetAllTags)==TargetAllTags &&
            (TargetAnyTags==0 || (tags&TargetAnyTags)!=0) && (tags&TargetExcludedTags)==0;
        public bool Matches(ECrownUnitTag tags,uint terrainMask=0,int targetHp=-1,int targetMaxHp=0)
            =>MatchesSelectors(tags,terrainMask) && CrownAttackRollRules.MatchesTargetHealth(TargetHpBelowPercent,targetHp,targetMaxHp);
        public string Text
        {
            get
            {
                if(string.IsNullOrEmpty(LocKey))return "";
                if(Kind==ECrownAttackFactorKind.DamageBonus)return LocApi.GetLocText(LocKey,CrownAttributeRules.Tags(LabelTags),Amount);
                if(Kind==ECrownAttackFactorKind.Reduction)return LocApi.GetLocText(LocKey,Amount,CrownAttributeRules.AttackTags(AttackTags));
                if(Kind is ECrownAttackFactorKind.Armor)return LocApi.GetLocText(LocKey,Amount);
                return LocApi.GetLocText(LocKey,string.IsNullOrEmpty(SourceLocKey)?"":LocApi.GetLocText(SourceLocKey));
            }
        }
    }
    /// <summary>Task-built payload. Building is pure; Process is the only authoritative hit mutation.</summary>
    public sealed class CrownAttackData : PooledObject
    {
        public CrownAttackProfile Profile {get;private set;}
        public ICrownUnitStats TargetStats {get;private set;}
        public int InputArmor {get;private set;}
        public ECrownUnitTag TargetTags {get;private set;}
        public uint TargetTerrainMask {get;private set;}
        public int TargetMaxHp {get;private set;}
        public int TargetCurrentHp {get;private set;}=-1;
        public int Minimum,Maximum,Strikes,Bonus,Armor,Reduction,LastRoll;
        public bool Healing,Initialized;
        public int IgnoreArmorPercent;
        public bool IgnoreArmor=>IgnoreArmorPercent==100;
        public int ArmorAgainst(int armor)=>EffectiveArmor(armor,IgnoreArmorPercent);
        public static int EffectiveArmor(int armor,int ignorePercent)=>(int)(((long)Math.Max(0,armor)*(100-ignorePercent)+99)/100);
        public readonly List<CrownAttackFactor> Factors=new();
        public readonly List<CrownAttackExplanation> Explanations=new();
        internal bool Cached;
        internal int Revision,ActorId,TargetId;
        internal CrownCell ActorCell,TargetCell;
        internal int TargetHp,TargetShield;
        public CrownAttackRollInfo RollInfo=>RollAgainst(TargetTags,TargetTerrainMask,TargetCurrentHp,TargetMaxHp);
        public bool FactorApplies(CrownAttackFactor factor)=>factor.Matches(TargetTags,TargetTerrainMask,TargetCurrentHp,TargetMaxHp);
        public CrownAttackRollInfo RollAgainst(ECrownUnitTag targetTags,uint terrainMask=0,int targetHp=-1,int targetMaxHp=0)
        {
            long advantage=0,disadvantage=0;
            foreach(var factor in Factors)
            {
                if(!factor.Matches(targetTags,terrainMask,targetHp,targetMaxHp))continue;
                if(factor.Kind==ECrownAttackFactorKind.Advantage)advantage+=factor.Amount;
                if(factor.Kind==ECrownAttackFactorKind.Disadvantage)disadvantage+=factor.Amount;
            }
            return new CrownAttackRollInfo(advantage,disadvantage);
        }
        public int DamageMinimum=>Healing?Minimum:CrownCombatRules.DamageFromStats((long)Minimum+Bonus,0,false,Armor,0,Reduction);
        public int DamageMaximum=>Healing?Maximum:CrownCombatRules.DamageFromStats((long)Maximum+Bonus,0,false,Armor,0,Reduction);
        public int ExpectedDamage=>Healing?(int)(((long)Minimum+Maximum)/2):CrownCombatRules.ExpectedDamage(Minimum,Maximum,Bonus,Armor,0,Reduction,RollInfo.Mode);
        public static CrownAttackData Create(CrownAttackProfile profile,ICrownUnitStats target=null,int armor=0,uint targetTerrainMask=0,int targetHp=-1)
        {
            var data=ObjectPool<CrownAttackData>.Alloc();
            try{data.Build(profile,target,armor,targetTerrainMask,targetHp);return data;}catch{data.CollectToPool();throw;}
        }
        public void Build(CrownAttackProfile profile,ICrownUnitStats target=null,int armor=0,uint targetTerrainMask=0,int targetHp=-1)
        {
            TargetCurrentHp=targetHp;
            TargetTerrainMask=targetTerrainMask;
            Profile=profile;TargetStats=target;TargetTags=target?.Tags??0;TargetMaxHp=target?.Hp??0;InputArmor=Math.Max(0,armor);Factors.Clear();Explanations.Clear();
            Minimum=Maximum=Strikes=Bonus=Armor=Reduction=LastRoll=0;IgnoreArmorPercent=0;Healing=Initialized=false;
            var context=TaskApi.CreateContext<TaskContextCrownAttackBuild>();
            try
            {
                context.AttackData=this;context.ApplyBlackBoardInjection(profile.Definition.BuildBlackboard);
                if(TaskApi.RunImmediate(profile.Definition.BuildTask,context)!=ETaskRunState.Succeeded || !Initialized)
                    throw new InvalidOperationException("Attack build task failed: "+profile.Definition.Id);
            }
            finally{context.CollectToPool();}
        }
        public static CrownAttackData Acquire(CrownBattleState state,CrownUnitState actor,CrownUnitState target,string attackId,bool force=true)
        {
            if(state.AttackPreviewCache!=null && state.AttackPreviewCache.SelectedUnit==actor.Id)
                return state.AttackPreviewCache.Get(state,actor,target,attackId,force);
            return Create(new CrownAttackProfile(CrownBoardRules.UnitData(actor),attackId),CrownBoardRules.UnitData(target),CrownCombatRules.Armor(state,target),TerrainMask(state,target),target.Hp);
        }
        public void Release(){if(!Cached)CollectToPool();}
        public void AddFactor(CrownAttackFactor factor)
        {
            if(string.IsNullOrWhiteSpace(factor.LocKey))throw new ArgumentException("Attack factor requires LocKey");
            // Keep health predicates as declarations: a later strike can cross their threshold.
            if(TargetStats==null || factor.MatchesSelectors(TargetTags,TargetTerrainMask))Factors.Add(factor);
        }
        public static uint TerrainMask(CrownBattleState state,CrownUnitState target)
        {
            var map=CrownBoardRules.Map(state);var footprint=CrownBoardRules.Footprint(target);uint mask=0;
            for(int i=0;i<footprint.Width*footprint.Height;i++)
                if(map.InBounds(footprint.CellAt(i)))mask|=1u<<(int)map.BaseTerrain(footprint.CellAt(i));
            return mask;
        }
        public CrownAttackFactor[] RollSnapshot()
        {
            var items=SimplePool<List<CrownAttackFactor>>.Alloc();items.Clear();
            try
            {
                foreach(var factor in Factors)if(factor.Kind is ECrownAttackFactorKind.Advantage or ECrownAttackFactorKind.Disadvantage)
                {var copy=factor;copy.LocKey=copy.SourceId=copy.SourceLocKey=null;items.Add(copy);}
                return items.ToArray();
            }
            finally{items.Clear();items.CollectToPool();}
        }
        public void Process(TaskContextCrownAttack context,CrownUnitState target,CrownCell cell,string kind,int index,int count)
        {
            var state=context.State;var attacker=context.Attacker;
            if(!Initialized || Healing || attacker.Hp<=0 || target.Hp<=0)throw new InvalidOperationException("Invalid attack process payload");
            bool wasAlive=target.Hp>0;
            TargetCurrentHp=target.Hp;TargetMaxHp=CrownBoardRules.UnitData(target).Hp;
            var rollInfo=RollInfo;
            var damage=ObjectPool<CrownDamageEvent>.Alloc();
            try
            {
                damage.Actor=attacker;damage.Target=target;damage.AttackId=Profile.Definition.Id;
                int roll=CrownCombatRules.RollDamage(state,Minimum,Maximum,rollInfo.Mode);
                decimal baseAmount=PostMitigation(roll,context.DamageScale);
                damage.Amount=baseAmount;
                CrownBuffRules.Dispatch(state,CrownCombatEventKind.DamagePreparing,attacker,target:target,attackId:damage.AttackId,damage:damage);
                decimal preparationScale=baseAmount>0?damage.Amount/baseAmount:1;
                damage.Amount=CrownCombatRules.CounterAmount(damage.Amount,Profile.Unit,context.Counter);
                LastRoll=(int)Math.Min(int.MaxValue,Math.Max(0,decimal.Floor(damage.Amount)));
                var loss=CrownTemporaryShieldRules.Absorb(target,LastRoll);
                var hit=new CrownBattleEvent{Kind=kind,Actor=attacker.Id,Target=target.Id,Cell=cell,HpLoss=loss.HpLoss,ShieldLoss=loss.ShieldLoss,HpAfter=loss.HpAfter,ShieldAfter=loss.ShieldAfter,
                    TemporaryShieldLoss=loss.TemporaryShieldLoss,TemporaryShieldAfter=loss.TemporaryShieldAfter,EmpoweredDamage=damage.Empowered,
                    AttackId=Profile.Definition.Id,RollMode=rollInfo.Mode,AdvantageLayers=rollInfo.Advantage,DisadvantageLayers=rollInfo.Disadvantage,
                    HasDamageRoll=true,DamageRoll=LastRoll,DamageMinimum=(int)Math.Min(int.MaxValue,decimal.Floor(CrownCombatRules.CounterAmount(PostMitigation(Minimum,context.DamageScale)*preparationScale,Profile.Unit,context.Counter))),
                    DamageMaximum=(int)Math.Min(int.MaxValue,decimal.Floor(CrownCombatRules.CounterAmount(PostMitigation(Maximum,context.DamageScale)*preparationScale,Profile.Unit,context.Counter))),
                    StrikeIndex=index,StrikeCount=count,VolleyInterval=Profile.Definition.VolleyInterval,
                    FixedImpactTime=context.PoseTime,Pose=context.Pose,HasAimCell=true,AimCell=context.Scatter?context.Center:target.Cell,
                    AimOrigin=CrownBoardRules.Footprint(attacker).Center};
                damage.Loss=hit;CrownBattleLog.Add(state,hit);
                if(wasAlive && target.Hp<=0)
                {
                    if(target.Owner>=0)state.Armies[target.Owner].Info.Lost++;
                    var death=new CrownAttackDeath{ActorId=attacker.Id,ActorOwner=attacker.Owner,TargetId=target.Id,TargetOwner=target.Owner,Tags=TargetTags};
                    context.Deaths.Add(death);state.PendingAttackDeaths.Add(death);
                    CrownBattleLog.Add(state,new CrownBattleEvent{Kind="死亡",Actor=attacker.Id,Target=target.Id,Cell=target.Cell});CrownFormationRules.Refresh(state);
                }
                CrownBuffRules.Dispatch(state,CrownCombatEventKind.DamageCompleted,attacker,target:target,attackId:damage.AttackId,damage:damage);
            }
            finally{damage.CollectToPool();}
        }
        private decimal PostMitigation(int roll,double scale)
        {
            if(scale<=0 || double.IsNaN(scale) || double.IsInfinity(scale))throw new ArgumentException("Invalid damage scale");
            return Math.Max(1m,Math.Max(0m,(roll+(decimal)Bonus)*(decimal)scale-Math.Max(0,Armor))*(100-Math.Clamp(Reduction,0,100))/100m);
        }
        public int Process(CrownBattleState state,CrownUnitState actor,CrownUnitState target)
        {
            if(!Initialized || !Healing)throw new InvalidOperationException("Invalid healing process payload");
            LastRoll=CrownCombatRules.RollDamage(state,Minimum,Maximum,RollInfo.Mode);
            return CrownHealingRules.ApplySingle(state,actor,target,LastRoll,attackId:Profile.Definition.Id,payload:this);
        }
        protected override void OnCollect()
        {
            Profile=default;TargetStats=null;TargetTags=0;TargetTerrainMask=0;TargetMaxHp=0;TargetCurrentHp=-1;InputArmor=0;Minimum=Maximum=Strikes=Bonus=Armor=Reduction=LastRoll=0;
            IgnoreArmorPercent=0;Healing=Initialized=Cached=false;Factors.Clear();Explanations.Clear();Revision=ActorId=TargetId=TargetHp=TargetShield=0;ActorCell=TargetCell=default;
        }
    }
    /// <summary>Owns data until the selected actor changes. Revisions refresh contents, not identity.</summary>
    public sealed class CrownAttackDataCache : PooledObject
    {
        private readonly Dictionary<(int target,string attack),CrownAttackData> entries=new();
        public int SelectedUnit {get;private set;}=-1;
        public int Count=>entries.Count;
        public void Select(int unit)
        {
            if(SelectedUnit==unit)return;
            Clear();SelectedUnit=unit;
        }
        public CrownAttackData Get(CrownBattleState state,CrownUnitState actor,CrownUnitState target,string attackId,bool force=false)
        {
            if(actor.Id!=SelectedUnit)throw new InvalidOperationException("Attack cache actor differs from selection");
            var key=(target.Id,attackId);
            if(!entries.TryGetValue(key,out var data))
            {data=ObjectPool<CrownAttackData>.Alloc();data.Cached=true;entries.Add(key,data);force=true;}
            if(force || data.Revision!=state.Revision || !data.ActorCell.Equals(actor.Cell) || !data.TargetCell.Equals(target.Cell) || data.TargetHp!=target.Hp || data.TargetShield!=target.Shield || data.TargetMaxHp!=CrownBoardRules.UnitData(target).Hp)
            {
                data.Build(new CrownAttackProfile(CrownBoardRules.UnitData(actor),attackId),CrownBoardRules.UnitData(target),CrownCombatRules.Armor(state,target),CrownAttackData.TerrainMask(state,target),target.Hp);
                data.Revision=state.Revision;data.ActorId=actor.Id;data.TargetId=target.Id;data.ActorCell=actor.Cell;data.TargetCell=target.Cell;data.TargetHp=target.Hp;data.TargetShield=target.Shield;
            }
            return data;
        }
        private void Clear(){foreach(var value in entries.Values){value.Cached=false;value.CollectToPool();}entries.Clear();}
        protected override void OnCollect(){Clear();SelectedUnit=-1;}
    }
}
