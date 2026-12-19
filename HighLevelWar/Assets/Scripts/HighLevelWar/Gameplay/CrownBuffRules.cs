using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public enum CrownBuffKind { AttackBlocked, ArmorShred, SpawnMovement, ConsumeSpawnMovement, DelayedDamage, Arrears, TimedAttributes, Frozen, Fatigue, MeleeCounterRounds, NextAttackMagical, MeleeGuardSpent, LifeDrainProgress, Stunned, Burning, Bloodlust, Bleeding, Poisoned, PendingAttributeSource, DeathWard, FatiguingStrike }
    public enum CrownCombatEventKind { AttackCompleted, OwnTurnStarted, AttackStarted, HealCompleted, UnitSpawned, OwnTurnEnded, MoveCompleted, SkillStarted, SkillCompleted, DeathsSettled, UnitCreating, DamagePreparing, DamageCompleted, LethalDamagePending, SettlementCaptured, ArmyJoined, ArmyLeft }
    public enum CrownBuffOperation { ApplyReload, Expire, ActivateScheduled, ExpireScheduled }
    [Serializable] public struct CrownUnitBuff
    {
        public CrownBuffKind Kind;
        public int ExpiresOnOwnTurn;
        public string SourceId,MarkSkillId;
        public int StartsOnOwnTurn;
        public double DamagePercent;
        public string DisplayName;
        public string IconKey,EffectDescription;
        public bool Negative;
        public int ReceivedAttackRounds;
        public int Stacks;
        public int SourceActorId,SourcePlayer,EffectAmount;
        public bool ExpiresAtSourceTurnStart;
        public bool ConsumesOnAttack;
        public bool BypassesFatigueImmunity;
        public CrownAttributeSource ScheduledSource;
    }

    // One contiguous slab for a variable number of entries per row. Buffs and attack
    // factors keep stable views when a slab grows. Slots are private to one battle.
    internal sealed class CrownRowBank<T> where T:struct
    {
        internal T[] Items=Array.Empty<T>();
        internal int Stride=2;
        internal void Ensure(int rows,int minimum)
        {
            int capacity=Items.Length/Stride;
            if(capacity>=rows && Stride>=minimum)return;
            int stride=minimum>Stride?Math.Max(Stride*2,minimum):Stride;
            int size=rows>capacity?Math.Max(rows,Math.Max(4,capacity*2)):capacity;
            var next=new T[checked(size*stride)];
            for(int i=0;i<capacity;i++)Array.Copy(Items,i*Stride,next,i*stride,Stride);
            Items=next;Stride=stride;
        }
        internal void RemoveRow(int index,int tail)
        {
            if(tail>0)Array.Copy(Items,(index+1)*Stride,Items,index*Stride,tail*Stride);
            Array.Clear(Items,(index+tail)*Stride,Stride);
        }
    }

    public sealed class CrownRowList<T> : IReadOnlyList<T> where T:struct
    {
        private readonly CrownUnitState owner;
        private CrownRowBank<T> bank;
        internal int Slot;
        private T[] local=Array.Empty<T>();
        internal CrownRowList(CrownUnitState owner=null){this.owner=owner;}
        private void Changed(){if(owner!=null)owner.CombatStatus=default;}
        public int Count {get;private set;}
        private T[] Data=>bank?.Items??local;
        private int Start=>bank==null?0:Slot*bank.Stride;
        internal void Attach(CrownRowBank<T> table,int slot)
        {
            table.Ensure(slot+1,Count);
            // FromJsonOverwrite can reuse an already attached unit from the old roster.
            Array.Copy(Data,Start,table.Items,slot*table.Stride,Count);
            Array.Clear(Data,Start,Count);
            local=Array.Empty<T>();
            bank=table;Slot=slot;
        }
        internal void Detach()
        {
            if(local.Length<Count)Array.Resize(ref local,Count);
            Array.Copy(Data,Start,local,0,Count);
            bank=null;Slot=0;
        }
        private void Ensure(int length)
        {
            if(bank!=null)bank.Ensure(Slot+1,length);
            else if(local.Length<length)Array.Resize(ref local,Math.Max(length,Math.Max(2,local.Length*2)));
        }
        public T this[int index]
        {
            get
            {
                if((uint)index>=(uint)Count)throw new ArgumentOutOfRangeException(nameof(index));
                return Data[Start+index];
            }
            set
            {
                if((uint)index>=(uint)Count)throw new ArgumentOutOfRangeException(nameof(index));
                Data[Start+index]=value;Changed();
            }
        }
        public void Add(T item)
        {
            Ensure(Count+1);Data[Start+Count++]=item;Changed();
        }
        internal void CopyTo(ref T[] snapshot)
        {
            if(Count==0){snapshot=Array.Empty<T>();return;}
            if(snapshot==null || snapshot.Length!=Count)snapshot=new T[Count];
            Array.Copy(Data,Start,snapshot,0,Count);
        }
        internal void Restore(T[] snapshot)
        {
            Clear();
            if(snapshot==null || snapshot.Length==0)return;
            if(bank==null)local=snapshot;
            else
            {
                Ensure(snapshot.Length);
                Array.Copy(snapshot,0,Data,Start,snapshot.Length);
            }
            Count=snapshot.Length;
        }
        public void AddRange(CrownRowList<T> source)
        {
            Ensure(Count+source.Count);
            Array.Copy(source.Data,source.Start,Data,Start+Count,source.Count);
            Count+=source.Count;Changed();
        }
        public void Clear()
        {
            Array.Clear(Data,Start,Count);Count=0;Changed();
        }
        public int FindIndex(Predicate<T> test)
        {
            var data=Data;int start=Start;
            for(int i=0;i<Count;i++)if(test(data[start+i]))return i;
            return -1;
        }
        public bool Exists(Predicate<T> test)=>FindIndex(test)>=0;
        public T Find(Predicate<T> test)
        {
            int i=FindIndex(test);return i<0?default:this[i];
        }
        public void RemoveAt(int index)
        {
            if((uint)index>=(uint)Count)throw new ArgumentOutOfRangeException(nameof(index));
            var data=Data;int start=Start;
            Array.Copy(data,start+index+1,data,start+index,Count-index-1);
            data[start+--Count]=default;Changed();
        }
        public int RemoveAll(Predicate<T> test)
        {
            var data=Data;int start=Start,kept=0;
            for(int i=0;i<Count;i++)
            {
                var item=data[start+i];
                if(!test(item))data[start+kept++]=item;
            }
            int removed=Count-kept;
            if(removed>0){Array.Clear(data,start+kept,removed);Count=kept;Changed();}
            return removed;
        }
        public ArraySegment<T>.Enumerator GetEnumerator()=>new ArraySegment<T>(Data,Start,Count).GetEnumerator();
        IEnumerator<T> IEnumerable<T>.GetEnumerator()=>GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()=>GetEnumerator();
    }

    // Derived from the serialized list. Zero countPlusOne also covers a fresh or recycled unit.
    internal struct CrownCombatStatus
    {
        private int countPlusOne;
        internal int Received,Counter;
        internal bool Magical,Bypasses;
        internal void Refresh(CrownRowList<CrownUnitBuff> buffs)
        {
            if(countPlusOne==buffs.Count+1)return;
            this=default;
            bool foundCounter=false;
            foreach(var buff in buffs)
            {
                switch(buff.Kind)
                {
                    case CrownBuffKind.Fatigue:
                        Received=buff.ReceivedAttackRounds;Bypasses=buff.BypassesFatigueImmunity;break;
                    case CrownBuffKind.MeleeCounterRounds when !foundCounter:
                        Counter=buff.ReceivedAttackRounds;foundCounter=true;break;
                    case CrownBuffKind.NextAttackMagical:Magical=true;break;
                }
            }
            countPlusOne=buffs.Count+1;
        }
    }

    public static partial class CrownBuffRules
    {
        public const string EventTaskKey="CrownBuffEvents";
        public const string SkillStatusPrefix="skill-status:";
        public const string FrozenSourceId="status:frozen";
        public const string FatigueSourceId="CROWN_STATUS_FATIGUE";
        public const int FatigueAttackRounds=3;
        // Only effects tied to the previous life leave here. Skill cooldowns and lifetime counters
        // (including LifeDrainProgress and consumed first attacks) remain on the retained unit.
        internal static void ClearBattlefieldEffects(CrownUnitState unit)
        {
            for(int i=unit.Buffs.Count-1;i>=0;i--)
            {
                var buff=unit.Buffs[i];
                if(buff.Kind is not (CrownBuffKind.ArmorShred or CrownBuffKind.SpawnMovement or CrownBuffKind.ConsumeSpawnMovement
                    or CrownBuffKind.DelayedDamage or CrownBuffKind.Arrears or CrownBuffKind.TimedAttributes
                    or CrownBuffKind.Frozen or CrownBuffKind.Fatigue or CrownBuffKind.Stunned or CrownBuffKind.Burning or CrownBuffKind.Bloodlust or CrownBuffKind.Bleeding or CrownBuffKind.Poisoned or CrownBuffKind.PendingAttributeSource
                    or CrownBuffKind.DeathWard or CrownBuffKind.FatiguingStrike))continue;
                if(!string.IsNullOrEmpty(buff.SourceId))unit.AttributeSources.RemoveAll(source=>source.Id==buff.SourceId);
                if(buff.Kind==CrownBuffKind.Bloodlust)unit.AttributeSources.RemoveAll(source=>source.Id==BloodlustAttackSource);
                unit.Buffs.RemoveAt(i);unit.CombatStatus=default;
            }
            unit.AttributeSources.RemoveAll(source=>source.Id==CrownFormationRules.SourceId || source.Id==CrownTechnologyEffects.SpawnSource);
        }
        public static bool IsFatigueImmune(CrownUnitState unit)
            =>unit!=null && !string.IsNullOrEmpty(unit.UnitId) && (CrownBoardRules.UnitData(unit).Tags&ECrownUnitTag.Construct)!=0;
        public static int ReceivedAttackRounds(CrownUnitState unit)
        {
            if(unit==null)return 0;
            unit.CombatStatus.Refresh(unit.Buffs);
            var status=unit.CombatStatus;
            return status.Received==0 || status.Bypasses || !IsFatigueImmune(unit)?status.Received:0;
        }
        public static bool IsFatigued(CrownUnitState unit)=>ReceivedAttackRounds(unit)>=FatigueAttackRounds;
        internal static void DispelFatigue(CrownUnitState unit)
        {
            if(!IsFatigued(unit))return;
            unit.Buffs.RemoveAll(b=>b.Kind==CrownBuffKind.Fatigue);unit.CombatStatus=default;
            RemoveFatigueRoll(unit);
            CrownUnitChanges.Detail(unit);
        }
        internal static void RecordAttackRound(CrownUnitState unit) => AddFatigueRounds(unit,1);
        internal static void ApplyFatigue(CrownUnitState unit,bool bypassImmunity=false)
            =>AddFatigueRounds(unit,FatigueAttackRounds,bypassImmunity);
        private static void AddFatigueRounds(CrownUnitState unit,int rounds,bool bypassImmunity=false)
        {
            if(unit==null || unit.Hp<=0 || (!bypassImmunity && IsFatigueImmune(unit)) || IsFatigued(unit))return;
            int index=unit.Buffs.FindIndex(b=>b.Kind==CrownBuffKind.Fatigue);
            var buff=index<0?new CrownUnitBuff{Kind=CrownBuffKind.Fatigue,SourceId=FatigueSourceId}:unit.Buffs[index];
            buff.BypassesFatigueImmunity|=bypassImmunity;
            buff.ReceivedAttackRounds=Math.Min(FatigueAttackRounds,buff.ReceivedAttackRounds+rounds);
            if(index<0)unit.Buffs.Add(buff);else unit.Buffs[index]=buff;
            unit.CombatStatus=default;
            if(buff.ReceivedAttackRounds!=FatigueAttackRounds || unit.AttributeSources.Exists(s=>s.Id==FatigueSourceId))
            {
                CrownUnitChanges.Detail(unit);
                return;
            }
            // Fatigue only adds an incoming roll. Keep its declaration for saves, UI and
            // future rebuilds, and update the live projection without reapplying other sources.
            var source=new CrownAttributeSource{Id=FatigueSourceId,
                Description=LocApi.GetLocText(FatigueSourceId),Duration=LocApi.GetLocText("CROWN_STATUS_FATIGUE_DURATION"),
                IncomingRollRules=new[]{new CrownAttackRollModifier{Advantage=1}}};
            unit.AttributeSources.Add(source);
            if(unit.AttributesReady)unit.Attributes.Add(source);
            CrownUnitChanges.Detail(unit,CrownUnitChangeKind.Stats|CrownUnitChangeKind.AttackProfile);
        }
        private static void RemoveFatigueRoll(CrownUnitState unit)
        {
            if(unit.AttributeSources.RemoveAll(s=>s.Id==FatigueSourceId)==0)return;
            if(unit.AttributesReady)unit.Attributes.RemoveFatigueRoll();
            CrownUnitChanges.Detail(unit,CrownUnitChangeKind.AttackProfile);
        }
        // Attribute binding also covers late grants and restored snapshots carrying old fatigue.
        internal static void ReconcileFatigue(CrownUnitState unit)
        {
            if(!unit.AttributesReady || unit.Attributes==null || (unit.Attributes.Tags&ECrownUnitTag.Construct)==0)return;
            if(unit.Buffs.Exists(b=>b.Kind==CrownBuffKind.Fatigue && b.BypassesFatigueImmunity))return;
            if(unit.Buffs.RemoveAll(b=>b.Kind==CrownBuffKind.Fatigue)>0)
            {unit.CombatStatus=default;CrownUnitChanges.Detail(unit);}
            RemoveFatigueRoll(unit);
        }
        internal static void ArmMagicalAttack(CrownUnitState unit)
        {
            if(unit.Buffs.Exists(buff=>buff.Kind==CrownBuffKind.NextAttackMagical))return;
            unit.CombatStatus=default;
            unit.Buffs.Add(new CrownUnitBuff{Kind=CrownBuffKind.NextAttackMagical,SourceId="CROWN_GEORGE_HOLY_LANCE",ExpiresOnOwnTurn=int.MaxValue});
            CrownUnitChanges.Detail(unit,CrownUnitChangeKind.AttackProfile);
        }
        internal static void ConsumeNextAttackMagical(CrownUnitState attacker)
        {
            if(attacker.Buffs.RemoveAll(buff=>buff.Kind==CrownBuffKind.NextAttackMagical)>0)
            {attacker.CombatStatus=default;CrownUnitChanges.Detail(attacker,CrownUnitChangeKind.AttackProfile);}
        }
        internal static void CompleteAttackRound(TaskContextCrownAttack context)
        {
            ConsumeNextAttackMagical(context.Attacker);
            var attacker=context.Attacker;
            for(int i=attacker.Buffs.Count-1;i>=0;i--)
            {
                var buff=attacker.Buffs[i];
                if(!buff.ConsumesOnAttack)continue;
                RemoveAt(attacker,i);
            }
            if(context.ReceivedAttackTargets.Count==0)return;
            context.State.PointScenario?.CountAttacks(context.ReceivedAttackTargets);
            foreach(var unit in context.State.Units)if(context.ReceivedAttackTargets.Contains(unit.Id))RecordAttackRound(unit);
            context.ReceivedAttackTargets.Clear();
            if(context.Counter && (DataApi.GetData<CrownAttackCsvData>(context.AttackId).Tags&ECrownAttackTag.Melee)!=0)
            {
                var actor=context.Attacker;
                if(!actor.Buffs.Exists(b=>b.Kind==CrownBuffKind.MeleeCounterRounds))
                {
                    actor.Buffs.Add(new CrownUnitBuff{Kind=CrownBuffKind.MeleeCounterRounds,ReceivedAttackRounds=1});
                    actor.CombatStatus=default;
                }
            }
        }
        internal static int MeleeCounterRounds(CrownUnitState unit)
        {unit.CombatStatus.Refresh(unit.Buffs);return unit.CombatStatus.Counter;}
        internal static bool HasMeleeGuard(CrownBattleState state,CrownUnitState unit,ECrownAttackTag tags)
            =>(tags&ECrownAttackTag.Melee)!=0 && unit.HeroUpgrades.Count>0 &&
                !unit.Buffs.Exists(b=>b.Kind==CrownBuffKind.MeleeGuardSpent && b.ExpiresOnOwnTurn==state.Round) &&
                CrownHeroRules.ModifierAmount(unit,"MeleeGuard")>0;
        internal static bool TrySpendMeleeGuard(CrownBattleState state,CrownUnitState unit,ECrownAttackTag tags,decimal damage)
        {
            if(damage<1 || !HasMeleeGuard(state,unit,tags))return false;
            Apply(unit,CrownBuffKind.MeleeGuardSpent,state.Round);
            return true;
        }
        private static void ClearFatigue(CrownBattleState state,int player)
        {
            foreach(var unit in state.Units)
            {
                if(unit.Owner!=player)continue;
                if(IsFatigued(unit))RemoveFatigueRoll(unit);
                if(unit.Buffs.RemoveAll(b=>b.Kind==CrownBuffKind.Fatigue || b.Kind==CrownBuffKind.MeleeCounterRounds)>0)
                {unit.CombatStatus=default;CrownUnitChanges.Detail(unit);}
            }
            foreach(var hero in state.FallenHeroes)
                if(hero.Owner==player && hero.Buffs.RemoveAll(b=>b.Kind==CrownBuffKind.MeleeCounterRounds)>0)hero.CombatStatus=default;
        }
        public static bool IsFrozen(CrownUnitState unit)=>unit!=null && unit.Buffs.Exists(x=>x.Kind==CrownBuffKind.Frozen);
        public static void ApplyFrozen(CrownBattleState state,CrownUnitState unit,CrownUnitState caster=null,int ownTurns=1)
        {
            if(unit==null || unit.Hp<=0)return;
            if(unit.Channel!=null)CrownChannelRules.Cancel(state,unit,"frozen");
            int expiry=checked(OwnTurn(state,unit.Owner)+ownTurns);
            SetFrozenExpiry(unit,expiry,caster);
            CrownAttributeRules.SetTemporary(unit,FrozenSource(expiry));
        }
        internal static void SetFrozenExpiry(CrownUnitState unit,int expiry,CrownUnitState caster=null)
        {
            int index=unit.Buffs.FindIndex(buff=>buff.Kind==CrownBuffKind.Frozen);
            var frozen=new CrownUnitBuff{Kind=CrownBuffKind.Frozen,SourceId=FrozenSourceId,ExpiresOnOwnTurn=expiry,
                SourceActorId=caster?.Id??0,SourcePlayer=caster?.Owner??-1};
            if(index<0)unit.Buffs.Add(frozen);
            else unit.Buffs[index]=frozen;
        }
        private static CrownAttributeSource FrozenSource(int expiry)=>new CrownAttributeSource{Id=FrozenSourceId,
                Description=LocApi.GetLocText("CROWN_STATUS_FROZEN"),Duration=LocApi.GetLocText("CROWN_SKILL_UNTIL_OWN_END",expiry)};
        internal static void RebaseFrozen(CrownBattleState state,CrownUnitState unit,int previousOwner)
        {
            for(int i=0;i<unit.Buffs.Count;i++)
            {
                var buff=unit.Buffs[i];if(buff.Kind!=CrownBuffKind.Frozen)continue;
                int remaining=Math.Max(1,buff.ExpiresOnOwnTurn-OwnTurn(state,previousOwner));
                buff.ExpiresOnOwnTurn=checked(OwnTurn(state,unit.Owner)+remaining);unit.Buffs[i]=buff;
                CrownAttributeRules.SetTemporary(unit,FrozenSource(buff.ExpiresOnOwnTurn));
            }
        }
        public static int SkillStatusTurns(CrownBattleState state,CrownUnitState unit,string skillId)
        {
            string source=SkillStatusPrefix+skillId;
            foreach(var buff in unit.Buffs)
                if(buff.Kind==CrownBuffKind.TimedAttributes && buff.SourceId==source)
                    return Math.Max(0,buff.ExpiresOnOwnTurn-OwnTurn(state,unit.Owner)+1);
            return 0;
        }
        public static int OwnTurn(CrownBattleState state,int player)=>player<0?state.Round:state.Armies[player].Info.OwnTurn;
        public static bool CannotAttack(CrownBattleState state,CrownUnitState unit,int turnsAhead=0)
            =>unit.NextAttackTurn>OwnTurn(state,unit.Owner)+turnsAhead;

        public static int Dispatch(CrownBattleState state,CrownCombatEventKind kind,CrownUnitState unit=null,int player=-1,CrownUnitState target=null,System.Collections.Generic.List<CrownAttackDeath> deaths=null,int healingRoll=0,int primaryHealing=0,string attackId=null,string skillId=null,CrownDamageEvent damage=null,ECrownAttackTag? attackTags=null,CrownBuildingState settlement=null)
        {
            if(kind==CrownCombatEventKind.OwnTurnEnded)CrownSummonRules.OwnTurnEnded(state,player);
            if(kind is CrownCombatEventKind.OwnTurnStarted or CrownCombatEventKind.OwnTurnEnded)
                foreach(var subject in state.Units)
                {
                    for(int i=subject.Buffs.Count-1;i>=0;i--)
                    {
                        var buff=subject.Buffs[i];
                        bool expires=buff.ExpiresAtSourceTurnStart?
                            kind==CrownCombatEventKind.OwnTurnStarted && buff.SourcePlayer==player && buff.ExpiresOnOwnTurn<=OwnTurn(state,player):
                            kind==CrownCombatEventKind.OwnTurnEnded && (buff.Kind is CrownBuffKind.Bloodlust or CrownBuffKind.FatiguingStrike?buff.SourcePlayer==player && buff.ExpiresOnOwnTurn<=OwnTurn(state,player):
                            subject.Owner==player && (buff.Kind is CrownBuffKind.TimedAttributes or CrownBuffKind.Frozen or CrownBuffKind.Stunned) &&
                            buff.ExpiresOnOwnTurn<=OwnTurn(state,subject.Owner));
                        if(!expires)continue;
                        RemoveAt(subject,i);
                        CrownUnitChanges.Detail(subject);
                        subject.AttributesReady=false;
                        if (buff.Kind == CrownBuffKind.DeathWard && subject.Hp > 0)
                        {
                            var blessing = DataApi.GetData<CrownSkillCsvData>(buff.SourceId);
                            CrownSharedRecovery.Recover(state, subject, blessing.EffectBlackboard.GetString("RecoverySkillId"));
                        }
                    }
                }
            if(kind==CrownCombatEventKind.OwnTurnStarted)
            {
                foreach(var subject in state.Units)
                {
                    if(subject.Owner!=player || subject.Hp<=0)continue;
                    CrownFollowUpRules.Reset(subject);
                    int turn=OwnTurn(state,player);
                    for(int i=subject.Buffs.Count-1;i>=0;i--)
                    {
                        var scheduled=subject.Buffs[i];
                        if(scheduled.Kind!=CrownBuffKind.PendingAttributeSource || scheduled.StartsOnOwnTurn>turn)continue;
                        subject.Buffs.RemoveAt(i);
                        if(scheduled.ScheduledSource==null)CrownAttributeRules.RemoveTemporary(subject,scheduled.SourceId);
                        else CrownAttributeRules.SetTemporary(subject,scheduled.ScheduledSource);
                        CrownUnitChanges.Detail(subject);
                    }
                }
                int turnOwner=unit?.Owner??player;
                ClearFatigue(state,turnOwner);
                TickBurning(state,turnOwner);
                TickLifeLossLayers(state,turnOwner);
                // Neutral turns have no army. Resolve player effects after old fatigue and before passives.
                if(turnOwner>=0)CrownFactionAbilityRules.OwnTurnStarted(state,turnOwner);
            }
            var context=TaskApi.CreateContext<TaskContextCrownBuff>();
            try
            {
                context.State=state;context.Unit=unit;context.Player=unit?.Owner??player;context.Event=kind;context.Target=target;context.Deaths=deaths;
                context.HealingRoll=healingRoll;context.PrimaryHealing=primaryHealing;
                context.AttackId=attackId;context.AttackTags=attackTags;context.SkillId=skillId;context.Damage=damage;context.Settlement=settlement;
                if(TaskApi.RunImmediate(EventTaskKey,context)!=ETaskRunState.Succeeded)
                    throw new InvalidOperationException("Buff event graph failed: "+kind);
                CrownSkillRules.DispatchPassives(context);
                if(kind==CrownCombatEventKind.DeathsSettled && deaths!=null)
                    CrownTechnologyRules.DispatchDeathRewards(context);
                if(kind is CrownCombatEventKind.SkillStarted or CrownCombatEventKind.SkillCompleted or CrownCombatEventKind.SettlementCaptured)
                    CrownTechnologyRules.DispatchEffects(context);
                return context.CompletedCallbacks;
            }
            finally {context.CollectToPool();}
        }

        // Duration includes the current own turn when applied to its active player.
        // A source key represents one stack group. All layers refresh together.
        public static void AddTimed(CrownBattleState state,CrownUnitState target,CrownUnitState caster,
            CrownAttributeSource perLayer,int turns,string iconKey,string description,bool negative=false,int maxStacks=1)
        {
            if(state==null || target==null || caster==null || perLayer==null)throw new ArgumentNullException();
            if(turns<1 || maxStacks<1)throw new ArgumentOutOfRangeException(turns<1?nameof(turns):nameof(maxStacks));
            if(string.IsNullOrWhiteSpace(perLayer.Id) || string.IsNullOrWhiteSpace(perLayer.Description) ||
                string.IsNullOrWhiteSpace(iconKey) || string.IsNullOrWhiteSpace(description))
                throw new ArgumentException("A timed effect needs an ID, name, icon and description.");
            if(target.Hp<=0)return;
            var source=perLayer.Copy();
            source.Id="buff:"+perLayer.Id;
            int expires=checked(OwnTurn(state,target.Owner)+turns-(state.CurrentPlayer==target.Owner?1:0));
            int stacks=1;
            foreach(var previous in target.Buffs)
                if(previous.Kind==CrownBuffKind.TimedAttributes && previous.SourceId==source.Id)
                {
                    stacks=previous.Stacks>=maxStacks?maxStacks:previous.Stacks+1;
                    expires=Math.Max(expires,previous.ExpiresOnOwnTurn);
                    break;
                }
            for(int i=0;i<source.Changes.Count;i++)
            {
                var change=source.Changes[i];
                change.Flat=checked(change.Flat*stacks);
                change.Multiplier=source.Layer==ECrownAttributeLayer.Legacy
                    ?Math.Pow(change.Multiplier,stacks):1+(change.Multiplier-1)*stacks;
                source.Changes[i]=change;
            }
            source.Duration=LocApi.GetLocText("CROWN_SKILL_UNTIL_OWN_END",expires);
            SetTimedAttributes(target,source,caster.Owner,expires,stacks:stacks,sourceActorId:caster.Id,
                iconKey:iconKey,description:description,negative:negative);
        }

        // Convert the different combat clocks to display turns without changing the saved records.
        public static int? RemainingTurns(CrownBattleState state,CrownUnitState target,CrownUnitBuff buff)
        {
            if(buff.Kind is CrownBuffKind.Poisoned or CrownBuffKind.Bleeding or CrownBuffKind.Burning)
                return buff.Stacks;
            if(buff.Kind==CrownBuffKind.Fatigue)return 1;
            if(buff.ExpiresOnOwnTurn==int.MaxValue || buff.Kind is CrownBuffKind.Arrears or CrownBuffKind.NextAttackMagical)
                return null;
            int owner=buff.ExpiresAtSourceTurnStart || buff.Kind==CrownBuffKind.Bloodlust?buff.SourcePlayer:target.Owner;
            int final=buff.Kind==CrownBuffKind.PendingAttributeSource?buff.StartsOnOwnTurn:buff.ExpiresOnOwnTurn;
            bool includeCurrent=!buff.ExpiresAtSourceTurnStart && state.CurrentPlayer==owner &&
                buff.Kind is not (CrownBuffKind.AttackBlocked or CrownBuffKind.PendingAttributeSource);
            return Math.Max(0,final-OwnTurn(state,owner)+(includeCurrent?1:0));
        }

        public static bool RemoveTimed(CrownUnitState unit,string id)
            =>Remove(unit,CrownBuffKind.TimedAttributes,"buff:"+id)>0;

        internal static void SetReload(CrownUnitState unit,int turn)
        {
            if(turn>0)StoreStatus(unit,new CrownUnitBuff{Kind=CrownBuffKind.AttackBlocked,ExpiresOnOwnTurn=turn});
            else Remove(unit,CrownBuffKind.AttackBlocked);
        }

        internal static void AddLayer(CrownUnitState unit,CrownUnitBuff buff)
        {
            unit.Buffs.Add(buff);unit.CombatStatus=default;
            CrownUnitChanges.Detail(unit);
        }

        internal static int Remove(CrownUnitState unit,CrownBuffKind kind,string sourceId=null,int throughTurn=int.MaxValue)
        {
            int count=0;
            for(int i=unit.Buffs.Count-1;i>=0;i--)
            {
                var buff=unit.Buffs[i];
                if(buff.Kind!=kind || sourceId!=null && buff.SourceId!=sourceId || buff.ExpiresOnOwnTurn>throughTurn)continue;
                RemoveAt(unit,i);
                count++;
            }
            if(count>0)CrownUnitChanges.Detail(unit);
            return count;
        }

        private static void RemoveAt(CrownUnitState unit,int index)
        {
            var buff=unit.Buffs[index];
            unit.Buffs.RemoveAt(index);unit.CombatStatus=default;
            if(buff.Kind is CrownBuffKind.TimedAttributes or CrownBuffKind.Frozen or CrownBuffKind.Stunned
                or CrownBuffKind.ArmorShred or CrownBuffKind.DelayedDamage or CrownBuffKind.Bloodlust or CrownBuffKind.Fatigue)
            {
                if(!string.IsNullOrEmpty(buff.SourceId))CrownAttributeRules.RemoveTemporary(unit,buff.SourceId);
                if(buff.Kind==CrownBuffKind.Bloodlust)CrownAttributeRules.RemoveTemporary(unit,BloodlustAttackSource);
            }
            if(buff.Kind==CrownBuffKind.SpawnMovement)CrownAttributeRules.RemoveTemporary(unit,CrownTechnologyEffects.SpawnSource);
        }

        internal static void ClearSource(CrownUnitState unit,string id)
        {
            int removed=unit.Buffs.RemoveAll(buff=>buff.SourceId==id);
            if(removed>0)unit.CombatStatus=default;
            if(removed==0 && !unit.AttributeSources.Exists(source=>source.Id==id))return;
            CrownAttributeRules.RemoveTemporary(unit,id);
            CrownUnitChanges.Detail(unit);
        }

        internal static void SetTimedAttributes(CrownUnitState target,CrownAttributeSource source,int sourcePlayer,int expires,
            bool atSourceTurnStart=false,bool consumesOnAttack=false,int stacks=0,int sourceActorId=0,
            string iconKey=null,string description=null,bool negative=false)
        {
            CrownAttributeRules.SetTemporary(target,source);
            var buff=new CrownUnitBuff{Kind=CrownBuffKind.TimedAttributes,SourceId=source.Id,DisplayName=source.Description,
                ExpiresOnOwnTurn=expires,SourcePlayer=sourcePlayer,ExpiresAtSourceTurnStart=atSourceTurnStart,
                ConsumesOnAttack=consumesOnAttack,Stacks=stacks,SourceActorId=sourceActorId,
                IconKey=iconKey,EffectDescription=description,Negative=negative};
            int existing=target.Buffs.FindIndex(b=>b.Kind==CrownBuffKind.TimedAttributes && b.SourceId==source.Id);
            if(existing<0)target.Buffs.Add(buff);else target.Buffs[existing]=buff;
            CrownUnitChanges.Detail(target);
        }

        public static void Apply(CrownUnitState unit,CrownBuffKind kind,int expiry)
        {
            for(int i=0;i<unit.Buffs.Count;i++)
                if(unit.Buffs[i].Kind==kind)
                {
                    var buff=unit.Buffs[i];buff.ExpiresOnOwnTurn=Math.Max(buff.ExpiresOnOwnTurn,expiry);unit.Buffs[i]=buff;
                    CrownUnitChanges.Detail(unit);return;
                }
            AddLayer(unit,new CrownUnitBuff{Kind=kind,ExpiresOnOwnTurn=expiry});
        }

        public static void ScheduleDamage(CrownBattleState state,CrownUnitState unit,string stackKey,string name,double percent)
        {
            if(unit.Hp<=0 || unit.Owner<0)return;
            if(string.IsNullOrWhiteSpace(stackKey) || percent<=0 || double.IsNaN(percent) || double.IsInfinity(percent) || percent>99)
                throw new ArgumentException("Invalid scheduled damage reward");
            int turn=checked(OwnTurn(state,unit.Owner)+1);
            string id="scheduled-damage:"+stackKey+":"+turn;
            for(int i=0;i<unit.Buffs.Count;i++)
            {
                var buff=unit.Buffs[i];
                if(buff.Kind!=CrownBuffKind.DelayedDamage || buff.SourceId!=id)continue;
                buff.DamagePercent=Math.Max(buff.DamagePercent,percent);unit.Buffs[i]=buff;return;
            }
            unit.Buffs.Add(new CrownUnitBuff{Kind=CrownBuffKind.DelayedDamage,SourceId=id,DisplayName=name,
                StartsOnOwnTurn=turn,ExpiresOnOwnTurn=turn,DamagePercent=percent});
        }

        internal static void UpdateScheduled(CrownBattleState state,int player,bool activate)
        {
            int turn=OwnTurn(state,player);
            foreach(var unit in state.Units)
            {
                if(unit.Owner!=player)continue;
                for(int i=unit.Buffs.Count-1;i>=0;i--)
                {
                    var buff=unit.Buffs[i];if(buff.Kind!=CrownBuffKind.DelayedDamage)continue;
                    if(buff.ExpiresOnOwnTurn<turn || !activate && buff.ExpiresOnOwnTurn<=turn)
                    {CrownAttributeRules.RemoveTemporary(unit,buff.SourceId);unit.Buffs.RemoveAt(i);continue;}
                    if(!activate || buff.StartsOnOwnTurn>turn || unit.Hp<=0)continue;
                    var source=new CrownAttributeSource{Id=buff.SourceId,Description=buff.DisplayName,
                        Duration=BbxCommon.LocApi.GetLocText("CROWN_HERO_BUFF_CURRENT_TURN"),
                        Layer=ECrownAttributeLayer.Growth,AttackExcludedTags=ECrownAttackTag.Healing};
                    source.Changes.Add(new CrownAttributeChange{Attribute=ECrownAttribute.DamageMin,Multiplier=1+buff.DamagePercent});
                    source.Changes.Add(new CrownAttributeChange{Attribute=ECrownAttribute.DamageMax,Multiplier=1+buff.DamagePercent});
                    CrownAttributeRules.SetTemporary(unit,source);
                }
            }
        }

        public static string DescribeScheduled(CrownBattleState state,CrownUnitState unit)
        {
            var text=new System.Text.StringBuilder();
            int turn=OwnTurn(state,unit.Owner);
            int bleedLayers=0,poisonLayers=0;
            foreach(var buff in unit.Buffs)
            {
                if(buff.Kind==CrownBuffKind.Frozen)
                {text.Append('\n').Append(LocApi.GetLocText("CROWN_STATUS_FROZEN_DESC"));continue;}
                if(buff.Kind==CrownBuffKind.Stunned)
                {text.Append('\n').Append(LocApi.GetLocText("CROWN_STATUS_STUNNED_DESC"));continue;}
                if(buff.Kind==CrownBuffKind.Burning)
                {text.Append('\n').Append(LocApi.GetLocText("CROWN_STATUS_BURNING_DESC",buff.EffectAmount,buff.Stacks));continue;}
                if(buff.Kind==CrownBuffKind.Bleeding){bleedLayers++;continue;}
                if(buff.Kind==CrownBuffKind.Poisoned){poisonLayers++;continue;}
                if(buff.Kind==CrownBuffKind.LifeDrainProgress)
                {text.Append('\n').Append(CrownKillGrowth.ProgressDescription(unit,buff));continue;}
                if(buff.Kind==CrownBuffKind.Arrears)
                {text.Append('\n').Append(BbxCommon.LocApi.GetLocText("CROWN_UPKEEP_ARREARS_DESC",DataApi.GetData<CrownUnitCsvData>(unit.UnitId).GoldUpkeep));continue;}
                if(buff.Kind!=CrownBuffKind.DelayedDamage || buff.ExpiresOnOwnTurn<turn)continue;
                bool pending=buff.StartsOnOwnTurn>turn;
                text.Append('\n').Append(BbxCommon.LocApi.GetLocText(pending?"CROWN_HERO_BUFF_PENDING":"CROWN_HERO_BUFF_ACTIVE",
                    buff.DisplayName,(buff.DamagePercent*100).ToString("0.#",System.Globalization.CultureInfo.InvariantCulture)));
            }
            if(bleedLayers>0)text.Append('\n').Append(LocApi.GetLocText("CROWN_STATUS_BLEEDING_DESC",bleedLayers));
            if(poisonLayers>0)text.Append('\n').Append(LocApi.GetLocText("CROWN_STATUS_POISONED_DESC",poisonLayers));
            return text.ToString();
        }
    }
}
