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
        public int? Amount;
        public string Text=>Amount.HasValue?LocApi.GetLocText(LocKey,Amount.Value):LocApi.GetLocText(LocKey);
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
        public int TargetHpBelowPercent,TargetMinBaseArmor;
        public bool TargetFromBehind;
        public bool MatchesSelectors(ECrownUnitTag tags,uint terrainMask=0,int targetBaseArmor=0)=>targetBaseArmor>=TargetMinBaseArmor &&
            (TargetTerrainMask==0 || (TargetTerrainMask&terrainMask)!=0) && (tags&TargetAllTags)==TargetAllTags &&
            (TargetAnyTags==0 || (tags&TargetAnyTags)!=0) && (tags&TargetExcludedTags)==0;
        public bool Matches(ECrownUnitTag tags,uint terrainMask=0,int targetHp=-1,int targetMaxHp=0,bool targetFromBehind=false,int targetBaseArmor=0)
            =>(!TargetFromBehind || targetFromBehind) && MatchesSelectors(tags,terrainMask,targetBaseArmor) && CrownAttackRollRules.MatchesTargetHealth(TargetHpBelowPercent,targetHp,targetMaxHp);
        public string Text
        {
            get
            {
                if(string.IsNullOrEmpty(LocKey))return "";
                if(Kind==ECrownAttackFactorKind.DamageBonus)return LocApi.GetLocText(LocKey,string.IsNullOrEmpty(SourceLocKey)?CrownAttributeRules.Tags(LabelTags):LocApi.GetLocText(SourceLocKey),Amount);
                if(Kind==ECrownAttackFactorKind.Reduction)return LocApi.GetLocText(LocKey,Amount,CrownAttributeRules.AttackTags(AttackTags));
                if(Kind is ECrownAttackFactorKind.Armor)return LocApi.GetLocText(LocKey,Amount);
                return LocApi.GetLocText(LocKey,string.IsNullOrEmpty(SourceLocKey)?"":LocApi.GetLocText(SourceLocKey));
            }
        }
    }
    public readonly struct CrownDirectionalAttack
    {
        public readonly int Depth;
        private readonly string up,down,side;
        private readonly bool mirrorLeft;
        public bool Enabled=>Depth>0;

        public CrownDirectionalAttack(int depth,string up,string down,string side,bool mirrorLeft)
        {Depth=depth;this.up=up;this.down=down;this.side=side;this.mirrorLeft=mirrorLeft;}

        public bool TryResolve(CrownUnitFootprint origin,CrownUnitFootprint target,
            out CrownUnitFootprint area,out string group,out bool mirror)
        {
            area=default;group=null;mirror=false;
            if(!Enabled)return false;
            bool spansX=origin.Anchor.X<=target.Right && target.Anchor.X<=origin.Right;
            bool spansY=origin.Top<=target.Bottom && target.Top<=origin.Bottom;
            int direction=spansX && target.Bottom<origin.Top?0:spansY && target.Anchor.X>origin.Right?1:
                spansX && target.Top>origin.Bottom?2:spansY && target.Right<origin.Anchor.X?3:-1;
            if(direction<0)return false;
            // Cover the attacking edge and one extra cell beyond each end.
            int edgeLength=direction is 0 or 2?origin.Width:origin.Height;
            area=CrownSkillAreaRules.Side(origin,direction,edgeLength+2,Depth);
            group=direction==0?up:direction==2?down:side;
            mirror=direction==3 && mirrorLeft;
            return true;
        }
    }

    /// <summary>The numerical forecast shared by the combat panel and decision observers.</summary>
    public readonly struct CrownAttackForecast
    {
        public readonly long Minimum,Maximum;
        public readonly int HpMinimum,HpMaximum,ShieldMinimum,ShieldMaximum,TemporaryMinimum,TemporaryMaximum;
        public readonly int HealMinimum,HealMaximum,Expected;
        public readonly CrownAttackRollMode RollMode;

        public CrownAttackForecast(CrownAttackData data,CrownUnitState target,int strikes)
        {
            RollMode=data.RollInfo.Mode;
            if(target==null)
            {
                Minimum=(long)data.DamageMinimum*strikes;Maximum=(long)data.DamageMaximum*strikes;
                HpMinimum=(int)Math.Min(data.TargetCurrentHp,Minimum);HpMaximum=(int)Math.Min(data.TargetCurrentHp,Maximum);
                Expected=CrownCombatRules.ExpectedDamage(data.Minimum,data.Maximum,data.Bonus,data.Armor,0,data.Reduction,RollMode,strikes);
                ShieldMinimum=ShieldMaximum=TemporaryMinimum=TemporaryMaximum=HealMinimum=HealMaximum=0;
                return;
            }
            if(data.Healing)
            {
                int missing=Math.Max(0,data.TargetMaxHp-target.Hp);
                Minimum=HealMinimum=Math.Min(missing,CrownHealingRules.ReceivedHealing(target,data.Minimum));
                Maximum=HealMaximum=Math.Min(missing,CrownHealingRules.ReceivedHealing(target,data.Maximum));
                Expected=Math.Min(missing,CrownHealingRules.ReceivedHealing(target,data.ExpectedDamage));
                HpMinimum=HpMaximum=ShieldMinimum=ShieldMaximum=TemporaryMinimum=TemporaryMaximum=0;
                return;
            }
            HealMinimum=HealMaximum=0;
            Minimum=(long)data.DamageMinimum*strikes;Maximum=(long)data.DamageMaximum*strikes;
            int eligible=CrownTemporaryShieldRules.Available(target,data.Profile.EffectiveTags);
            TemporaryMinimum=(int)Math.Min(eligible,Minimum);
            TemporaryMaximum=(int)Math.Min(eligible,Maximum);
            long lower=Minimum-TemporaryMinimum,upper=Maximum-TemporaryMaximum;
            ShieldMinimum=(int)Math.Min(target.Shield,lower);ShieldMaximum=(int)Math.Min(target.Shield,upper);
            HpMinimum=(int)Math.Min(target.Hp,lower-ShieldMinimum);HpMaximum=(int)Math.Min(target.Hp,upper-ShieldMaximum);
            if(target.Hp>0 && HpMaximum==target.Hp && target.ResourceState!=null &&
                (target.Skills.Count>0 || target.Buffs.Exists(buff => buff.Kind == CrownBuffKind.DeathWard)))
            {
                long shields=(long)eligible+target.Shield;
                HpMaximum=ForecastLethalLoss(target,data.DamageMaximum,strikes,shields);
                if(HpMinimum==target.Hp)HpMinimum=data.DamageMinimum==data.DamageMaximum?HpMaximum:
                    ForecastLethalLoss(target,data.DamageMinimum,strikes,shields);
            }
            Expected=CrownCombatRules.ExpectedDamage(data.Minimum,data.Maximum,data.Bonus,data.Armor,0,data.Reduction,RollMode,strikes);
        }

        private static int ForecastLethalLoss(CrownUnitState target,int perStrike,int strikes,long shields)
        {
            // Skip the guaranteed nonlethal prefix; simulate each possible save on a private cooldown list.
            int skipped=(int)((shields+target.Hp-1)/perStrike);
            long spent=(long)skipped*perStrike;
            int hp=target.Hp-(int)Math.Max(0,spent-shields);
            int firstLoss=perStrike-(int)Math.Max(0,shields-spent);
            var skills=SimplePool<List<CrownUnitSkillState>>.Alloc();
            try
            {
                skills.AddRange(target.Skills);
                for(int i=skipped;i<strikes && hp>0;i++)
                    hp=Math.Max(0,hp-CrownTemporaryShieldRules.ResolveHpLoss(target,hp,i==skipped?firstLoss:perStrike,skills,out _,out _));
                return target.Hp-hp;
            }
            finally { skills.Clear();skills.CollectToPool(); }
        }
    }

    // Nested attacks can outlive the source unit. Lease by payload, never by the actor's slot.
    internal sealed class CrownAttackRows
    {
        internal struct Values
        {
            internal int Minimum,Maximum,Strikes,Bonus,Armor,Reduction,LastRoll,IgnoreArmorPercent;
            internal bool Healing,Initialized,Counter,DependsOnTargetHealth,MuteDefaultHitSound;
        }
        internal Values[] Items=new Values[4];
        internal readonly CrownRowBank<CrownAttackFactor> Factors=new();
        internal readonly CrownRowBank<CrownAttackExplanation> Explanations=new();
        private readonly Stack<int> free=new();
        private int next;
        internal int Rent()
        {
            if(free.Count!=0)return free.Pop();
            if(next==Items.Length)Array.Resize(ref Items,next*2);
            return next++;
        }
        internal void Release(int index){Items[index]=default;free.Push(index);}
    }

    /// <summary>Task-built payload. Building is pure; Process is the only authoritative hit mutation.</summary>
    public sealed class CrownAttackData : PooledObject
    {
        public CrownAttackProfile Profile {get;private set;}
        public ICrownUnitStats TargetStats {get;private set;}
        private int TargetBaseArmor {get;set;}
        public int InputArmor {get;private set;}
        public bool TargetFromBehindFact {get;private set;}
        public ECrownUnitTag TargetTags {get;private set;}
        public uint TargetTerrainMask {get;private set;}
        public int TargetMaxHp {get;private set;}
        public int TargetCurrentHp {get;private set;}=-1;
        internal bool HasTarget=>TargetStats!=null || TargetMaxHp>0;
        private CrownAttackRows rows;
        private int slot;
        private CrownAttackRows.Values standalone;
        private ref CrownAttackRows.Values Numbers=>ref (rows==null?ref standalone:ref rows.Items[slot]);
        private void BindAttack(CrownAttackRows next)
        {
            if(rows==next)return;
            Factors.Clear();Explanations.Clear();
            if(rows!=null)
            {
                Factors.Detach();Explanations.Detach();
                rows.Release(slot);
            }
            rows=next;
            if(rows==null)return;
            slot=rows.Rent();
            Factors.Attach(rows.Factors,slot);
            Explanations.Attach(rows.Explanations,slot);
        }
        public CrownDirectionalAttack Directional;
        public int Minimum { get=>Numbers.Minimum; set=>Numbers.Minimum=value; }
        public int Maximum { get=>Numbers.Maximum; set=>Numbers.Maximum=value; }
        public int Strikes { get=>Numbers.Strikes; set=>Numbers.Strikes=value; }
        public int Bonus { get=>Numbers.Bonus; set=>Numbers.Bonus=value; }
        public int Armor { get=>Numbers.Armor; set=>Numbers.Armor=value; }
        public int Reduction { get=>Numbers.Reduction; set=>Numbers.Reduction=value; }
        public int LastRoll { get=>Numbers.LastRoll; set=>Numbers.LastRoll=value; }
        public int IgnoreArmorPercent { get=>Numbers.IgnoreArmorPercent; set=>Numbers.IgnoreArmorPercent=value; }
        public bool Healing { get=>Numbers.Healing; set=>Numbers.Healing=value; }
        public bool Initialized { get=>Numbers.Initialized; set=>Numbers.Initialized=value; }
        public bool Counter { get=>Numbers.Counter; set=>Numbers.Counter=value; }
        public bool DependsOnTargetHealth { get=>Numbers.DependsOnTargetHealth; set=>Numbers.DependsOnTargetHealth=value; }
        internal bool MuteDefaultHitSound { get=>Numbers.MuteDefaultHitSound; set=>Numbers.MuteDefaultHitSound=value; }
        public bool IgnoreArmor=>IgnoreArmorPercent==100;
        public int ArmorAgainst(int armor)=>EffectiveArmor(armor,IgnoreArmorPercent);
        public static int EffectiveArmor(int armor,int ignorePercent)=>(int)(((long)Math.Max(0,armor)*(100-ignorePercent)+99)/100);
        public readonly CrownRowList<CrownAttackFactor> Factors=new();
        public readonly CrownRowList<CrownAttackExplanation> Explanations=new();
        internal bool Cached,PackHunt;
        internal int Revision,ActorId,TargetId;
        internal CrownCell ActorCell,TargetCell;
        internal int TargetHp,TargetShield;
        internal bool TargetFatigued;
        public CrownAttackRollInfo RollInfo=>RollAgainst(TargetTags,TargetTerrainMask,TargetCurrentHp,TargetMaxHp,TargetFromBehindFact);
        public bool FactorApplies(CrownAttackFactor factor)=>factor.Matches(TargetTags,TargetTerrainMask,TargetCurrentHp,TargetMaxHp,TargetFromBehindFact,TargetBaseArmor);
        public CrownAttackRollInfo RollAgainst(ECrownUnitTag targetTags,uint terrainMask=0,int targetHp=-1,int targetMaxHp=0,bool targetFromBehind=false,int? targetBaseArmor=null)
        {
            long advantage=0,disadvantage=0;
            foreach(var factor in Factors)
            {
                if(!factor.Matches(targetTags,terrainMask,targetHp,targetMaxHp,targetFromBehind,targetBaseArmor??TargetBaseArmor))continue;
                if(factor.Kind==ECrownAttackFactorKind.Advantage)advantage+=factor.Amount;
                if(factor.Kind==ECrownAttackFactorKind.Disadvantage)disadvantage+=factor.Amount;
            }
            return new CrownAttackRollInfo(advantage,disadvantage);
        }
        public int DamageMinimum=>Healing?Minimum:CrownCombatRules.DamageFromStats((long)Minimum+Bonus,Armor,0,Reduction);
        public int DamageMaximum=>Healing?Maximum:CrownCombatRules.DamageFromStats((long)Maximum+Bonus,Armor,0,Reduction);
        public int ExpectedDamage=>Healing?(int)(((long)Minimum+Maximum)/2):CrownCombatRules.ExpectedDamage(Minimum,Maximum,Bonus,Armor,0,Reduction,RollInfo.Mode);
        public static CrownAttackData Create(CrownAttackProfile profile,ICrownUnitStats target=null,int armor=0,uint targetTerrainMask=0,int targetHp=-1,bool targetFromBehind=false,bool counter=false)
        {
            var data=ObjectPool<CrownAttackData>.Alloc();
            try{data.Build(profile,target,armor,targetTerrainMask,targetHp,targetFromBehind,counter);return data;}catch{data.CollectToPool();throw;}
        }
        public void Build(CrownAttackProfile profile,ICrownUnitStats target=null,int armor=0,uint targetTerrainMask=0,int targetHp=-1,bool targetFromBehind=false,bool counter=false)
            =>Build(profile,target,armor,targetTerrainMask,targetHp,target?.Hp??0,target?.Tags??0,targetFromBehind,counter);

        internal void BuildForSettlementDefense(CrownAttackProfile profile,int defense,int maximum)
            =>Build(profile,null,0,0,defense,maximum,ECrownUnitTag.Construct,false,false);

        private void Build(CrownAttackProfile profile,ICrownUnitStats target,int armor,uint targetTerrainMask,
            int targetHp,int targetMaxHp,ECrownUnitTag targetTags,bool targetFromBehind,bool counter)
        {
            BindAttack((profile.Unit as CrownUnitStats)?.Table?.Attacks);
            Counter=counter;
            Directional=default;
            DependsOnTargetHealth=false;
            TargetCurrentHp=targetHp;TargetFromBehindFact=targetFromBehind;
            TargetTerrainMask=targetTerrainMask;
            Profile=profile;TargetStats=target;TargetBaseArmor=CrownUnitStats.BaseArmorOf(target);TargetTags=targetTags;TargetMaxHp=targetMaxHp;InputArmor=Math.Max(0,armor);Factors.Clear();Explanations.Clear();
            Minimum=Maximum=Strikes=Bonus=Armor=Reduction=LastRoll=0;IgnoreArmorPercent=0;PackHunt=MuteDefaultHitSound=Healing=Initialized=false;
            var context=TaskApi.CreateContext<TaskContextCrownAttackBuild>();
            try
            {
                context.AttackData=this;context.ApplyBlackBoardInjection(profile.Definition.BuildBlackboard);
                if(TaskApi.RunImmediate(profile.ConvertedToMagic?"CrownAttackMagical":profile.Definition.BuildTask,context)!=ETaskRunState.Succeeded || !Initialized)
                    throw new InvalidOperationException("Attack build task failed: "+profile.Definition.Id);
            }
            finally{context.CollectToPool();}
        }
        public static CrownAttackData Acquire(CrownBattleState state,CrownUnitState actor,CrownUnitState target,string attackId,bool force=true,bool counter=false)
        {
            if(!counter && state.AttackPreviewCache!=null && state.AttackPreviewCache.SelectedUnit==actor.Id)
                return state.AttackPreviewCache.Get(state,actor,target,attackId,force);
            return CreateForTarget(state,actor,target,new CrownAttackProfile(CrownBoardRules.UnitData(actor),attackId),counter);
        }
        internal static CrownAttackData CreateForTarget(CrownBattleState state,CrownUnitState actor,CrownUnitState target,
            CrownAttackProfile profile,bool counter=false,CrownCell? origin=null)
        {
            var data=ObjectPool<CrownAttackData>.Alloc();
            try{data.BuildForTarget(state,actor,target,profile,counter,origin:origin);return data;}
            catch{data.CollectToPool();throw;}
        }
        internal void BuildForTarget(CrownBattleState state,CrownUnitState actor,CrownUnitState target,
            CrownAttackProfile profile,bool counter=false,bool? fromBehind=null,CrownCell? origin=null)
        {
            var actorBody=CrownBoardRules.Footprint(actor,origin??actor.Cell);
            var targetCell=actor==target?actorBody.Anchor:target.Cell;
            Build(profile,CrownBoardRules.UnitData(target),CrownCombatRules.Armor(state,target,targetCell),TerrainMask(state,target,targetCell),
                target.Hp,fromBehind??(actor!=target && CrownAttackRollRules.FromBehind(actorBody,target)),counter);
            if(Healing)
            {
                // The bonus uses wounds before the roll. Keep the preview, AI and actual heal on one payload.
                if(actor!=target && target.Hp<TargetMaxHp &&
                    CrownTechnologyRules.Capability(state,actor.Owner,profile.Unit,"MissingHealthHealing") is { } modifier)
                {
                    int extra=checked((int)decimal.Round((TargetMaxHp-target.Hp)*(decimal)modifier.EffectMultiplier,
                        0,MidpointRounding.AwayFromZero));
                    Minimum=checked(Minimum+extra);Maximum=checked(Maximum+extra);
                }
                string skillId=profile.Definition.BuildBlackboard?.GetString("HealingSkillId");
                if(!string.IsNullOrEmpty(skillId))
                {
                    var skill=DataApi.GetData<CrownSkillCsvData>(skillId);
                    if(skill==null || skill.AttackId!=profile.Definition.Id)throw new InvalidOperationException("Invalid healing skill: "+skillId);
                    int bonus=CrownBaptismRules.HealingBonus(state,actor,target,actorBody,skill.EffectBlackboard);
                    Minimum=checked(Minimum+bonus);Maximum=checked(Maximum+bonus);
                }
                return;
            }
            CrownMarkRules.ApplyMark(state,actor,target,this);
            foreach(var source in state.Units)
            {
                if(source.Id==target.Id || source.Hp<=0 || source.HeroUpgrades.Count==0 ||
                    !CrownTeamRules.IsEnemy(state,source.Owner,actor.Owner) ||
                    !CrownSkillAreaRules.IsNeighbor(actorBody,CrownBoardRules.Footprint(source),true))continue;
                int layers=CrownHeroRules.ModifierAmount(source,"AdjacentEnemyOtherTargetDisadvantage");
                if(layers<=0)continue;
                AddFactor(new CrownAttackFactor{Kind=ECrownAttackFactorKind.Disadvantage,Amount=layers,
                    LocKey="CROWN_ATTACK_FACTOR_SOURCE",SourceLocKey="CROWN_JOHN_UPGRADE_INQUISITION"});
                break;
            }
        }
        public void Release(){if(!Cached)CollectToPool();}
        public void AddFactor(CrownAttackFactor factor)
        {
            if(string.IsNullOrWhiteSpace(factor.LocKey))throw new ArgumentException("Attack factor requires LocKey");
            // Keep health predicates as declarations: a later strike can cross their threshold.
            if(!HasTarget || factor.MatchesSelectors(TargetTags,TargetTerrainMask,TargetBaseArmor))Factors.Add(factor);
        }
        public static uint TerrainMask(CrownBattleState state,CrownUnitState target)
            =>TerrainMask(state,target,target.Cell);
        internal static uint TerrainMask(CrownBattleState state,CrownUnitState target,CrownCell anchor)
        {
            var map=CrownBoardRules.Map(state);var footprint=CrownBoardRules.Footprint(target,anchor);uint mask=0;
            for(int i=0;i<footprint.Width*footprint.Height;i++)
                if(map.InBounds(footprint.CellAt(i)))mask|=1u<<(int)map.BaseTerrain(footprint.CellAt(i));
            return mask;
        }
        internal void AppendRollFactors(List<CrownAttackFactor> items)
        {
            foreach(var factor in Factors)if(factor.Kind is ECrownAttackFactorKind.Advantage or ECrownAttackFactorKind.Disadvantage)
            {var copy=factor;copy.LocKey=copy.SourceId=copy.SourceLocKey=null;items.Add(copy);}
        }
        public CrownAttackFactor[] RollSnapshot()
        {
            var items=SimplePool<List<CrownAttackFactor>>.Alloc();items.Clear();
            try
            {
                AppendRollFactors(items);
                return items.ToArray();
            }
            finally{items.Clear();items.CollectToPool();}
        }
        public void Process(TaskContextCrownAttack context,CrownUnitState target,CrownCell cell,string kind,
            int index,int count,int chainIndex=0,CrownSkillChainStep chainStep=default,bool pounce=false)
        {
            var state=context.State;var attacker=context.Attacker;
            if(!Initialized || Healing || attacker.Hp<=0 && !context.ForcedContact || target.Hp<=0)
                throw new InvalidOperationException("Invalid attack process payload");
            if(CrownSettlementDefenseRules.InterceptStrike(context,target,cell,Profile,index,count))return;
            bool directional=Directional.TryResolve(CrownBoardRules.Footprint(attacker),CrownBoardRules.Footprint(target),
                out var area,out var group,out bool mirror);
            if(directional)
            {
                context.DirectionalAttack=true;
                if(context.FacingBeforeAttack.HasValue)attacker.FacingLeft=context.FacingBeforeAttack.Value;
            }
            bool wasAlive=target.Hp>0;
            TargetCurrentHp=target.Hp;TargetMaxHp=CrownBoardRules.UnitData(target).Hp;
            var rollInfo=RollInfo;
            var damage=ObjectPool<CrownDamageEvent>.Alloc();
            try
            {
                damage.DamageTags=Profile.EffectiveTags;damage.Actor=attacker;damage.Target=target;damage.AttackId=Profile.Definition.Id;damage.AttackRound=context;
                damage.DirectionalArea=area;
                damage.TargetFacingLeft=target.FacingLeft;
                damage.HitType=context.HitType==CrownHitType.Inherit?Profile.Definition.HitType:context.HitType;
                if(damage.HitType==CrownHitType.FrostHeavy && context.Skill &&
                    !CrownTeamRules.IsEnemy(context.State,context.Attacker.Owner,target.Owner))damage.HitType=CrownHitType.Physical;
                int roll=CrownCombatRules.RollDamage(state,Minimum,Maximum,rollInfo.Mode);
                decimal baseAmount=PostMitigation(roll,context.DamageScale);
                damage.Amount=baseAmount;
                CrownBuffRules.Dispatch(state,CrownCombatEventKind.DamagePreparing,attacker,target:target,attackId:damage.AttackId,damage:damage);
                decimal preparationScale=baseAmount>0?damage.Amount/baseAmount:1;
                if(damage.FlatAttackBonus!=0)
                    damage.Amount=PostMitigation(roll,context.DamageScale,damage.FlatAttackBonus)*preparationScale;
                damage.PreMitigationAmount=CrownCombatRules.CounterAmount(
                    Math.Max(0m,(roll+(decimal)Bonus+damage.FlatAttackBonus)*(decimal)context.DamageScale)*preparationScale,Profile.Unit,context.Counter);
                damage.Amount=CrownCombatRules.CounterAmount(damage.Amount,Profile.Unit,context.Counter);
                if(CrownBuffRules.TrySpendMeleeGuard(state,target,Profile.EffectiveTags,damage.Amount))
                {
                    if(!directional)damage.PreMitigationAmount=0;
                    damage.Amount=0;damage.PlayHitReaction=false;preparationScale=0;
                }
                var loss=CrownCombatRules.ApplyDamage(damage);
                if(!context.PreserveTargetFacing)CrownBoardRules.FaceToward(target,attacker);
                LastRoll=loss.DamageRoll;
                var hit=new CrownBattleEvent{Kind=kind,Actor=attacker.Id,Target=target.Id,Cell=cell,HpLoss=loss.HpLoss,ShieldLoss=loss.ShieldLoss,HpAfter=loss.HpAfter,ShieldAfter=loss.ShieldAfter,
                    PhysicalBarrierAfter=loss.PhysicalBarrierAfter,MagicalBarrierAfter=loss.MagicalBarrierAfter,TemporaryShieldLoss=loss.TemporaryShieldLoss,TemporaryShieldAfter=loss.TemporaryShieldAfter,EmpoweredDamage=damage.Empowered,SuppressHitReaction=loss.SuppressHitReaction,
                    ImpactTask=loss.ImpactTask,HitPresentation=loss.HitPresentation|(MuteDefaultHitSound?CrownHitPresentationOptions.MuteDefaultSound:CrownHitPresentationOptions.None),
                    AttackId=Profile.Definition.Id,HitType=loss.HitType,RollMode=rollInfo.Mode,AdvantageLayers=rollInfo.Advantage,DisadvantageLayers=rollInfo.Disadvantage,
                    HasDamageRoll=true,DamageRoll=LastRoll,DamageMinimum=(int)Math.Min(int.MaxValue,decimal.Floor(CrownCombatRules.CounterAmount(PostMitigation(Minimum,context.DamageScale,damage.FlatAttackBonus)*preparationScale,Profile.Unit,context.Counter))),
                    DamageMaximum=(int)Math.Min(int.MaxValue,decimal.Floor(CrownCombatRules.CounterAmount(PostMitigation(Maximum,context.DamageScale,damage.FlatAttackBonus)*preparationScale,Profile.Unit,context.Counter))),
                    StrikeIndex=index,StrikeCount=count,VolleyInterval=Profile.Definition.VolleyInterval,
                    ChainIndex=chainIndex,HasEffectOrigin=chainIndex>1,EffectOrigin=chainStep.Origin,
                    AttackPoseGroup=group,AttackPoseMirror=mirror,
                    FixedImpactTime=context.PoseTime,Pose=context.Pose,HasAimCell=true,AimCell=context.Scatter?context.Center:target.Cell,
                    AimOrigin=CrownBoardRules.Footprint(attacker).Center};
                CrownUnitModelRules.CaptureModule(ref hit,Profile.Unit);
                if(pounce)hit.HitPresentation|=CrownHitPresentationOptions.Pounce;
                if(PackHunt)hit.HitPresentation|=CrownHitPresentationOptions.PackHunt;
                hit.HitPresentation|=CrownHeroRules.HitVisual(attacker,hit.AttackId);
                bool fatigueStrike=!context.Counter && !context.ForcedContact &&
                    attacker.Buffs.Exists(b=>b.Kind==CrownBuffKind.FatiguingStrike) && CrownTeamRules.IsEnemy(state,attacker.Owner,target.Owner);
                bool canFatigue=fatigueStrike && target.Hp>0 && CrownMythicRitualRules.Candidate(target.UnitId)==null;
                if(canFatigue && !CrownBuffRules.IsFatigueImmune(target) && !CrownBuffRules.IsFatigued(target))
                    hit.HitPresentation|=CrownHitPresentationOptions.FatiguingHit;
                hit.SpellStatus=CrownMarkRules.OnHit(state,attacker,target,Profile.Definition);
                damage.Loss=hit;CrownBattleLog.Add(state,hit);context.ReceivedAttackTargets.Add(target.Id);
                if(wasAlive && target.Hp<=0)
                {
                    if(target.Owner>=0)state.Armies[target.Owner].Info.Lost++;
                    var death=new CrownAttackDeath{ActorId=attacker.Id,ActorOwner=attacker.Owner,TargetId=target.Id,
                        TargetOwner=target.Owner,Tags=TargetTags,ActorCell=attacker.Cell,TargetCell=target.Cell,
                        TargetMaxHp=CrownBoardRules.UnitData(target).Hp,DirectAttack=true,AttackId=damage.AttackId};
                    context.Deaths.Add(death);state.PendingAttackDeaths.Add(death);
                    CrownBattleLog.Add(state,new CrownBattleEvent{Kind=CrownEventKind.Death,Actor=attacker.Id,Target=target.Id,Cell=target.Cell});
                }

                if (fatigueStrike)
                {
                    CrownBuffRules.Remove(attacker, CrownBuffKind.FatiguingStrike);
                    if (canFatigue)
                        CrownBuffRules.ApplyFatigue(target);
                }
                if(damage.StunTurns>0 && loss.DamageRoll>0 && target.Hp>0)CrownBuffRules.Stun(state,target,damage.StunTurns,attacker);
                CrownBuffRules.Dispatch(state,CrownCombatEventKind.DamageCompleted,attacker,target:target,attackId:damage.AttackId,damage:damage);
            }
            finally{damage.CollectToPool();}
        }
        private decimal PostMitigation(int roll,double scale,int flatBonus=0)
        {
            if(scale<=0 || double.IsNaN(scale) || double.IsInfinity(scale))throw new ArgumentException("Invalid damage scale");
            return CrownCombatRules.MitigatedAmount((roll+(decimal)Bonus+flatBonus)*(decimal)scale,Armor,Reduction);
        }
        public int Process(CrownBattleState state,CrownUnitState actor,CrownUnitState target)
        {
            if(!Initialized || !Healing)throw new InvalidOperationException("Invalid healing process payload");
            LastRoll=CrownCombatRules.RollDamage(state,Minimum,Maximum,RollInfo.Mode);
            return CrownHealingRules.ApplySingle(state,actor,target,LastRoll,attackId:Profile.Definition.Id,payload:this);
        }
        protected override void OnCollect()
        {
            Profile=default;TargetStats=null;TargetBaseArmor=0;TargetTags=0;TargetTerrainMask=0;TargetMaxHp=0;TargetCurrentHp=-1;TargetFromBehindFact=false;InputArmor=0;Minimum=Maximum=Strikes=Bonus=Armor=Reduction=LastRoll=0;
            IgnoreArmorPercent=0;PackHunt=MuteDefaultHitSound=Healing=Initialized=Cached=TargetFatigued=false;Factors.Clear();Explanations.Clear();Revision=ActorId=TargetId=TargetHp=TargetShield=0;ActorCell=TargetCell=default;
            Counter=false;Directional=default;
            BindAttack(null);
            DependsOnTargetHealth=false;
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
            if(force || data.TargetFatigued!=CrownBuffRules.IsFatigued(target) || data.TargetFromBehindFact!=CrownAttackRollRules.FromBehind(actor,target) || data.Revision!=state.Revision || !data.ActorCell.Equals(actor.Cell) || !data.TargetCell.Equals(target.Cell) || data.TargetHp!=target.Hp || data.TargetShield!=target.Shield || data.TargetMaxHp!=CrownBoardRules.UnitData(target).Hp)
            {
                data.BuildForTarget(state,actor,target,new CrownAttackProfile(CrownBoardRules.UnitData(actor),attackId));
                data.TargetFatigued=CrownBuffRules.IsFatigued(target);
                data.Revision=state.Revision;data.ActorId=actor.Id;data.TargetId=target.Id;data.ActorCell=actor.Cell;data.TargetCell=target.Cell;data.TargetHp=target.Hp;data.TargetShield=target.Shield;
            }
            return data;
        }
        private void Clear(){foreach(var value in entries.Values){value.Cached=false;value.CollectToPool();}entries.Clear();}
        protected override void OnCollect(){Clear();SelectedUnit=-1;}
    }
}
