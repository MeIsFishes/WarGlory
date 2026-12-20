using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public enum CrownPhase { Ready=1, Presenting=2, Finished=3 }
    public enum CrownOrderKind { None, Recruit, Upgrade, Construction=4, Ritual=5 }
    public enum CrownActionKind { Wait, Attack, Capture, Heal, Scatter, Recruit, Upgrade, Deploy, CancelOrder, Command, EndTurn, Surrender, Research=13, Construction, Skill, BuyHeroUpgrade, BeginRitual=18, ReviveHero, Defer, AttackSettlementDefense, FactionAbility }

    [Serializable] public struct CrownResearchState
    {
        public string TechnologyId,PauseReason;
        public int SubmittedTurn,Remaining;
    }
    [Serializable] public sealed class CrownArmyState
    {
        // Rules and isolated snapshots use the same records that live player components own.
        public CrownPlayerInfo Info=new();
        public CrownPlayerEconomy Economy=new();
        public CrownPlayerProgression Progression=new();
        public CrownPlayerAi Ai=new();
    }
    // Live units and their serializable rule records share one collection, as player components do.
    public sealed class CrownUnitBuffComponent : EcsRawComponent
    {
        public int UnitId { get; private set; }
        public IReadOnlyList<CrownUnitBuff> Buffs { get; private set; }

        internal void Bind(CrownUnitState unit)
        {
            UnitId=unit.Id;
            Buffs=unit.Buffs;
        }

        protected override void OnComponentCollect()
        {
            // A surviving hero may still own persistent counters after leaving the board.
            Buffs=null;
            UnitId=0;
        }
    }

    // Ordered exactly like Units. Never swap the tail forward: order breaks ties in AI and combat.
    internal sealed class CrownUnitTable : PooledObject
    {
        internal struct Vitals { internal int Id,Owner,Hp,Shield,Sp,TemporaryShield,PhysicalBarrier,MagicalBarrier; }
        internal struct Position { internal CrownCell Cell;internal bool FacingLeft; }
        internal struct Activity
        {
            internal long MovementSpent;
            internal CrownCombatStatus Combat;
            internal int UsedFirstAttackModes,TemporaryArmor,TemporaryMove;
            internal bool Acted,Moved,Healed;
        }
        internal Vitals[] Health=Array.Empty<Vitals>();
        internal Position[] Positions=Array.Empty<Position>();
        internal Activity[] Actions=Array.Empty<Activity>();
        internal int[] Values=Array.Empty<int>();
        internal CrownAttribute[] Modifiers=Array.Empty<CrownAttribute>();
        internal readonly CrownRowBank<CrownUnitBuff> Effects=new();
        internal readonly CrownAttackRows Attacks=new();
        internal void EnsureCapacity(List<CrownUnitState> units,int count,int required)
        {
            if(required<=Health.Length)return;
            int length=Math.Max(required,Math.Max(32,count*2));
            Array.Resize(ref Health,length);Array.Resize(ref Positions,length);Array.Resize(ref Actions,length);
            Effects.Ensure(length,0);
            Array.Resize(ref Values,checked(length*(int)ECrownAttribute.Count));
            Array.Resize(ref Modifiers,Values.Length);
            for(int i=0;i<count;i++)units[i].Attributes.BindRow(this,i);
        }
        internal void RemoveAt(List<CrownUnitState> units,int index)
        {
            units[index].Detach();
            int tail=units.Count-index-1;
            if(tail>0)
            {
                Array.Copy(Health,index+1,Health,index,tail);
                Array.Copy(Positions,index+1,Positions,index,tail);
                Array.Copy(Actions,index+1,Actions,index,tail);
                for(int i=index+1;i<units.Count;i++)
                {
                    var unit=units[i];unit.Slot=unit.Buffs.Slot=i-1;
                    unit.Attributes.BindRow(this,i-1);
                }
            }
            Effects.RemoveRow(index,tail);
        }
        protected override void OnCollect()=>Array.Clear(Effects.Items,0,Effects.Items.Length);
    }

    // Keep JsonUtility's original keys and field order. Detached units use these fields
    // directly. Live units only copy into them for serialization or when leaving the roster.
    [Serializable] public abstract class CrownUnitSnapshot : PooledObject
    {
        public int HeroLevel,HeroExperience,HeroUpgradePoints;
        // One-based recruiter keeps zero compatible with units from older battle snapshots.
        public int HeroRecruiter,HeroDeathOwnTurn;
        public List<string> HeroUpgrades=new();
        [UnityEngine.SerializeField] protected int Id,Owner,Hp,Shield,TemporaryArmor,TemporaryMove;
        [UnityEngine.SerializeField] protected int Sp,UsedFirstAttackModes,TemporaryShield,PhysicalBarrier,MagicalBarrier;
        [UnityEngine.SerializeField] protected bool FacingLeft;
        [UnityEngine.SerializeField] protected long MovementSpent;
        [UnityEngine.SerializeField] protected CrownUnitBuff[] Buffs;
        [UnityEngine.SerializeField] protected CrownCell Cell;
        [UnityEngine.SerializeField] protected bool Acted,Healed,Moved;
    }

    [Serializable] public sealed class CrownUnitState : CrownUnitSnapshot, UnityEngine.ISerializationCallbackReceiver
    {
        [NonSerialized] internal CrownUnitTable Table;
        [NonSerialized] internal int Slot;
        [NonSerialized] private CrownCombatStatus detachedCombat;
        [NonSerialized] public new readonly CrownRowList<CrownUnitBuff> Buffs;
        public CrownUnitState(){Buffs=new CrownRowList<CrownUnitBuff>(this);}
        internal ref CrownCombatStatus CombatStatus=>ref (Table==null?ref detachedCombat:ref Table.Actions[Slot].Combat);

        internal void Attach(CrownUnitTable table,int index)
        {
            Table=table;Slot=index;
            WriteRow();
            Buffs.Attach(table.Effects,index);
            if(Attributes==null)Attributes=new CrownUnitStats(table,index);
            else Attributes.BindRow(table,index);
        }
        internal void Detach()
        {
            ReadRow();
            Buffs.Detach();
            Attributes.BindRow(null,0);
            Table=null;Slot=0;
        }
        private void ReadRow()
        {
            ref var health=ref Table.Health[Slot];
            base.Id=health.Id;base.Owner=health.Owner;base.Hp=health.Hp;
            base.Shield=health.Shield;base.Sp=health.Sp;base.TemporaryShield=health.TemporaryShield;
            base.PhysicalBarrier=health.PhysicalBarrier;base.MagicalBarrier=health.MagicalBarrier;
            ref var positions=ref Table.Positions[Slot];
            base.Cell=positions.Cell;base.FacingLeft=positions.FacingLeft;
            ref var actions=ref Table.Actions[Slot];
            base.MovementSpent=actions.MovementSpent;base.UsedFirstAttackModes=actions.UsedFirstAttackModes;base.TemporaryArmor=actions.TemporaryArmor;
            base.TemporaryMove=actions.TemporaryMove;base.Acted=actions.Acted;base.Healed=actions.Healed;
            base.Moved=actions.Moved;
            detachedCombat=actions.Combat;
        }
        private void WriteRow()
        {
            ref var health=ref Table.Health[Slot];
            health.Id=base.Id;health.Owner=base.Owner;health.Hp=base.Hp;
            health.Shield=base.Shield;health.Sp=base.Sp;health.TemporaryShield=base.TemporaryShield;
            health.PhysicalBarrier=base.PhysicalBarrier;health.MagicalBarrier=base.MagicalBarrier;
            ref var positions=ref Table.Positions[Slot];
            positions.Cell=base.Cell;positions.FacingLeft=base.FacingLeft;
            ref var actions=ref Table.Actions[Slot];
            actions.MovementSpent=base.MovementSpent;actions.UsedFirstAttackModes=base.UsedFirstAttackModes;actions.TemporaryArmor=base.TemporaryArmor;
            actions.TemporaryMove=base.TemporaryMove;actions.Acted=base.Acted;actions.Healed=base.Healed;
            actions.Moved=base.Moved;
            actions.Combat=detachedCombat;
        }
        void UnityEngine.ISerializationCallbackReceiver.OnBeforeSerialize()
        {
            if(Table!=null)ReadRow();
            Buffs.CopyTo(ref base.Buffs);
        }
        [NonSerialized] internal string[] RestoredInnateSkills;
        void UnityEngine.ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            RestoredInnateSkills=null;
            detachedCombat=default;
            if(Table!=null)WriteRow();
            Buffs.Restore(base.Buffs);
            base.Buffs=null;
            AttributesReady=false;
        }

        public new int Id {get=>Table==null?base.Id:Table.Health[Slot].Id;set{if(Table==null)base.Id=value;else Table.Health[Slot].Id=value;}}
        public new int Owner {get=>Table==null?base.Owner:Table.Health[Slot].Owner;set{if(Table==null)base.Owner=value;else Table.Health[Slot].Owner=value;}}
        public new int Hp {get=>Table==null?base.Hp:Table.Health[Slot].Hp;set{if(Table==null)base.Hp=value;else Table.Health[Slot].Hp=value;}}
        public new int Shield {get=>Table==null?base.Shield:Table.Health[Slot].Shield;set{if(Table==null)base.Shield=value;else Table.Health[Slot].Shield=value;}}
        public new int Sp {get=>Table==null?base.Sp:Table.Health[Slot].Sp;set{if(Table==null)base.Sp=value;else Table.Health[Slot].Sp=value;}}
        public new int TemporaryShield {get=>Table==null?base.TemporaryShield:Table.Health[Slot].TemporaryShield;set{if(Table==null)base.TemporaryShield=value;else Table.Health[Slot].TemporaryShield=value;}}
        public new int PhysicalBarrier {get=>Table==null?base.PhysicalBarrier:Table.Health[Slot].PhysicalBarrier;set{if(Table==null)base.PhysicalBarrier=value;else Table.Health[Slot].PhysicalBarrier=value;}}
        public new int MagicalBarrier {get=>Table==null?base.MagicalBarrier:Table.Health[Slot].MagicalBarrier;set{if(Table==null)base.MagicalBarrier=value;else Table.Health[Slot].MagicalBarrier=value;}}
        public new CrownCell Cell {get=>Table==null?base.Cell:Table.Positions[Slot].Cell;set{if(Table==null)base.Cell=value;else Table.Positions[Slot].Cell=value;}}
        public new bool FacingLeft {get=>Table==null?base.FacingLeft:Table.Positions[Slot].FacingLeft;set{if(Table==null)base.FacingLeft=value;else Table.Positions[Slot].FacingLeft=value;}}
        public new long MovementSpent {get=>Table==null?base.MovementSpent:Table.Actions[Slot].MovementSpent;set{if(Table==null)base.MovementSpent=value;else Table.Actions[Slot].MovementSpent=value;}}
        public new int UsedFirstAttackModes {get=>Table==null?base.UsedFirstAttackModes:Table.Actions[Slot].UsedFirstAttackModes;set{if(Table==null)base.UsedFirstAttackModes=value;else Table.Actions[Slot].UsedFirstAttackModes=value;}}
        public new int TemporaryArmor {get=>Table==null?base.TemporaryArmor:Table.Actions[Slot].TemporaryArmor;set{if(Table==null)base.TemporaryArmor=value;else Table.Actions[Slot].TemporaryArmor=value;}}
        public new int TemporaryMove {get=>Table==null?base.TemporaryMove:Table.Actions[Slot].TemporaryMove;set{if(Table==null)base.TemporaryMove=value;else Table.Actions[Slot].TemporaryMove=value;}}
        public new bool Acted {get=>Table==null?base.Acted:Table.Actions[Slot].Acted;set{if(Table==null)base.Acted=value;else Table.Actions[Slot].Acted=value;}}
        public new bool Healed {get=>Table==null?base.Healed:Table.Actions[Slot].Healed;set{if(Table==null)base.Healed=value;else Table.Actions[Slot].Healed=value;}}
        public new bool Moved {get=>Table==null?base.Moved:Table.Actions[Slot].Moved;set{if(Table==null)base.Moved=value;else Table.Actions[Slot].Moved=value;}}
        public int CaptureProgress,TemporaryShieldExpiresOnOwnTurn;
        public int SpRecoveryBlockedOwnTurn;
        public int GrantedShieldRemaining,GrantedShieldCapacity;
        [UnityEngine.SerializeReference] public CrownChannelState Channel;
        [UnityEngine.SerializeReference] public CrownSummonState Summon;
        public List<CrownUnitSkillState> Skills=new();
        [NonSerialized] internal readonly List<TaskContextCrownPassive> PassiveSkills=new();
        [NonSerialized] internal long MovementPresentationOperation;
        public long VillageArrival;
        public string ArrivalBuilding;
        public int FormationShieldRemaining,FormationShieldGrantedTurn;
        public List<CrownAttributeSource> AttributeSources = new();
        [NonSerialized] internal CrownBattleState ResourceState;
        [NonSerialized] public CrownArmyState AttributeArmy;
        [NonSerialized] public CrownUnitStats Attributes;
        [NonSerialized] public bool AttributesReady;
        public CrownStrategicTask Strategy=new();
        public bool AiFieldReserve;
        public string AiCompletedObjective;
        public ECrownSquadMemberRole SquadRole;
        // Buffs is the stored authority; this property exposes the attack cooldown.
        public int NextAttackTurn
        {
            get {int turn=0;foreach(var buff in Buffs)if(buff.Kind==CrownBuffKind.AttackBlocked)turn=Math.Max(turn,buff.ExpiresOnOwnTurn);return turn;}
            set => CrownBuffRules.SetReload(this,value);
        }
        public string UnitId,CaptureBuilding;
        // Healed is retained as historical feedback, not a treatment eligibility gate.
        protected override void OnCollect()
        {
            RestoredInnateSkills=null;
            CrownSkillRules.ClearPassives(this);
            // A recycled unit does not need a detached copy of its battlefield effects.
            Buffs.Clear();base.Buffs=null;
            if(Table!=null)Detach();
            ResourceState=null;MovementPresentationOperation=0;
            HeroLevel=HeroExperience=HeroUpgradePoints=0;HeroUpgrades.Clear();
            HeroRecruiter=HeroDeathOwnTurn=0;
            CombatStatus=default;Skills.Clear();Sp=SpRecoveryBlockedOwnTurn=UsedFirstAttackModes=0;
            Channel=null;Summon=null;
            GrantedShieldRemaining=GrantedShieldCapacity=0;
            TemporaryShield=TemporaryShieldExpiresOnOwnTurn=PhysicalBarrier=MagicalBarrier=0;
            FacingLeft=false;
            AttributeSources?.Clear(); Attributes?.Clear(); AttributeArmy=null; AttributesReady=false;
            Strategy?.Clear();
            AiFieldReserve=false;AiCompletedObjective=null;
            SquadRole=ECrownSquadMemberRole.None;
            Id=Owner=Hp=Shield=CaptureProgress=TemporaryArmor=TemporaryMove=0;
            FormationShieldRemaining=FormationShieldGrantedTurn=0;MovementSpent=0;VillageArrival=0;ArrivalBuilding=null;
            UnitId=CaptureBuilding=null; Cell=default; Acted=Healed=Moved=false;
        }
    }
    [Serializable] public sealed class CrownSettlementBuiltStage
    {
        public string RouteId,StageId;
        public int SlotIndex;
        public CrownSettlementBuiltStage Copy()=>new(){RouteId=RouteId,StageId=StageId,SlotIndex=SlotIndex};
    }
    public enum ECrownSettlementClearReason { Captured, Destroyed, ProsperityLost, Neutralized }
    [Serializable] public sealed class CrownSettlementPartSnapshot
    {
        public string VisualId;
        public int SlotIndex;
        public bool ConstructionSite;
    }
    [Serializable] public sealed class CrownSettlementEventSnapshot
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [NonSerialized] internal string RuleBefore;
#endif
        public string BuildingId,BuildingName,StageName;
        public int PreviousOwner;
        public ECrownSettlementClearReason ClearReason;
        public CrownSettlementPartSnapshot[] Before,After;
    }
    [Serializable] public sealed class CrownBuildingState
    {
        public string Id; public int Owner,Tier;
        public int Defense,MaxDefense;
        public bool DefenseDamagedSinceTurnStart;
        public int TierTwoStartOwnTurn;
        public int Prosperity,CapturePoints,CaptureOwner=-1;
        public bool CaptureCelebration;
        public CrownOrderKind Order;
        // Only restored battles can have queued regular recruits.
        public bool HasPendingRecruitment=>Order==CrownOrderKind.Recruit;
        public bool ReadyToDeploy=>HasPendingRecruitment && Remaining==0;
        public string UnitId,PauseReason;
        public int SubmittedTurn,Remaining,PaidFood,PaidGold,PaidTribute,ProductionTotal,ProductionRemaining;
        public int SubmittedOwner=-1;
        public bool RecruitmentUsedThisTurn,SecondRecruitmentUsedThisTurn;
        public int UsedBuilds;
        public string ConstructionStageId;
        public List<CrownSettlementBuiltStage> CompletedConstruction=new();
        public int AiMobilizationId;
    }
    [Serializable] public sealed class CrownBattleState : UnityEngine.ISerializationCallbackReceiver
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [NonSerialized] internal bool RuleDiagnosticsEnabled;
#endif
        [NonSerialized] public readonly ListenableVariable<int> ResourceObserver=new(-1);
        [NonSerialized] internal bool ObserveUnitDetails;
        [NonSerialized] public readonly ListenableVariable<CrownUnitChange> UnitChanges=new(default);
        [NonSerialized] public readonly ListenableVariable<CrownSettlementChange> SettlementChanges=new(default);
        [NonSerialized] public readonly ListenableVariable<int> TerritoryInitialized=new(0);
        [NonSerialized] public CrownTerritoryState Territory;
        [NonSerialized] internal bool ResourcesInitialized,ResourcesDirty;
        [NonSerialized] internal int ResourceBatchDepth;
        public int OwnershipRevision;
        public long NextVillageArrival=1;
        [NonSerialized] public int PendingMovements;
        public int NextTechnologyBuffId=1;
        [NonSerialized] public CrownMapDefinition ActiveMap;
        [NonSerialized] internal CrownPointScenario PointScenario;
        [NonSerialized] public CrownNavigationCache Navigation;
        [NonSerialized] internal CrownBattleOccupancy Occupancy;
        [NonSerialized] private MessageHandler<CrownCell> cellEntries;
        // Subscribe to a board cell. The payload is the mover, valid only during this synchronous call.
        [Newtonsoft.Json.JsonIgnore] public MessageHandler<CrownCell> CellEntered=>cellEntries??=new();
        internal void NotifyEntry(CrownUnitState unit,CrownCell previous)
        {
            if(cellEntries==null || previous.Equals(unit.Cell))return;
            var body=CrownBoardRules.Footprint(unit);
            var old=new CrownUnitFootprint(previous,body.Width,body.Height);
            for(int i=0;i<body.Width*body.Height;i++)
            {
                var cell=body.CellAt(i);
                if(!old.Contains(cell))cellEntries.Dispatch(cell,unit);
                if(unit.Hp<=0 || !body.Anchor.Equals(unit.Cell))break;
            }
        }
        internal void ClearCellListeners()
        {
            cellEntries?.ClearAndRelease();
            cellEntries=null;
        }
        [NonSerialized] internal bool UntrackedUnitPositions;
        [NonSerialized] public CrownFrontTopology FrontTopology;
        [NonSerialized] public CrownAttackDataCache AttackPreviewCache;
        public string MapId;
        public int NextAreaId=1;
        public List<CrownDelayedAreaState> DelayedAreas=new();
        public int CurrentPlayer,FirstPlayer,Round=1,NextUnitId=1,Winner=-2,Revision;
        public uint RandomState;
        // Combat advances RandomState; restarting uses the recorded InitialSeed.
        public uint InitialSeed;
        public bool LocalMultiplayer,AiEnabled;
        public bool SpawnMapUnits=true;
        // Immutable entry provenance used only when restarting the battle.
        [NonSerialized] public CrownPlayerSetup[] InitialPlayers;
        public bool FullTechnology;
        public int HumanPlayer;
        public CrownPhase Phase;
        public string VictoryReason,LastMessage;
        public string HeroFeedbackMessage;
        [NonSerialized] internal string SkillFailureKey;
        public CrownArmyState[] Armies={new(),new()};
        // Live roster changes go through AddUnit / RemoveUnitAt. Isolated previews
        // keep their own detached copies and never share the source battle's table.
        public List<CrownUnitState> Units=new();
        [NonSerialized] internal CrownUnitTable Rows;
        void UnityEngine.ISerializationCallbackReceiver.OnBeforeSerialize() { }
        void UnityEngine.ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            // Unity can deserialize off the main thread. Fresh snapshots have no runtime
            // attributes, so construct rows directly without accessing global pools.
            InvalidateUnitIndex();
            Rows=null;
            if(Units==null || Units.Count==0)return;
            Rows=new CrownUnitTable();
            AttachExistingUnits();
        }
        private void AttachExistingUnits()
        {
            Rows.EnsureCapacity(Units,0,Units.Count);
            for(int i=0;i<Units.Count;i++)Units[i].Attach(Rows,i);
        }
        public void AddUnit(CrownUnitState unit)
        {
            if(unit.Table!=null)throw new InvalidOperationException("Unit already belongs to a battle.");
            if(Rows==null)
            {
                Rows=ObjectPool<CrownUnitTable>.Alloc();
                if(Units.Count!=0)AttachExistingUnits();
            }
            Rows.EnsureCapacity(Units,Units.Count,Units.Count+1);
            unit.Attach(Rows,Units.Count);
            Units.Add(unit);
        }
        public void RemoveUnitAt(int index)
        {
            Rows?.RemoveAt(Units,index);
            Units.RemoveAt(index);
        }
        internal int OwnerAt(int index)
        {
            if(Rows!=null)return Rows.Health[index].Owner;
            return Units[index].Owner;
        }
        internal int HpAt(int index)
        {
            if(Rows!=null)return Rows.Health[index].Hp;
            return Units[index].Hp;
        }

        // Positive, sequential IDs use a direct slot. Never hold a pooled unit in the index.
        [NonSerialized] private int[] unitSlots;
        [NonSerialized] private int indexedUnits;
        internal void InvalidateUnitIndex()=>indexedUnits=-1;
        public CrownUnitState UnitById(int id)
        {
            if(unitSlots==null || indexedUnits!=Units.Count)ReindexUnits();
            if((uint)id<(uint)unitSlots.Length)
            {
                int index=unitSlots[id]-1;
                if(index>=0 && Units[index].Id==id)return Units[index];
            }
            // Sparse scenario IDs and same-size list replacements outside the notification path.
            for(int i=0;i<Units.Count;i++)
            {
                if(Units[i].Id!=id)continue;
                if((uint)id<(uint)unitSlots.Length)unitSlots[id]=i+1;
                return Units[i];
            }
            return null;
        }
        private void ReindexUnits()
        {
            int length=16;
            // Bound memory for imported, non-sequential IDs.
            int limit=Math.Max(4096,Units.Count*8);
            foreach(var unit in Units)
                if(unit.Id>=length && unit.Id<limit)length=unit.Id+1;
            if(unitSlots==null || unitSlots.Length<length)unitSlots=new int[length*2];
            else Array.Clear(unitSlots,0,unitSlots.Length);
            for(int i=Units.Count-1;i>=0;i--)
            {
                int id=Units[i].Id;
                if((uint)id<(uint)unitSlots.Length)unitSlots[id]=i+1;
            }
            indexedUnits=Units.Count;
        }
        // A fallen hero and a field unit are mutually exclusive owners of the same pooled instance.
        [UnityEngine.SerializeField] private List<CrownUnitState> fallenHeroes=new();
        public List<CrownUnitState> FallenHeroes=>fallenHeroes??=new();
        public List<CrownBuildingState> Buildings=new();
        public List<CrownBattleEvent> Events=new();
        [NonSerialized] public readonly List<CrownAttackDeath> PendingAttackDeaths=new();
        public List<CrownActionLog> History=new();
        [NonSerialized] public CrownBattleLog.Pending PendingLog;
        [NonSerialized] internal CrownStatusCatalog StatusCatalog;
        [NonSerialized] public int PresentationPlayer;
        [NonSerialized] public CrownPhase PhaseAfterPresentation=CrownPhase.Ready;
        [NonSerialized] public List<CrownPresentation.BattleFrame> PresentationFrames;
    }
    [Serializable] public sealed class CrownActionLog
    {
        public int Round,Player,Revision;
        public string Action;
        public List<string> Left=new(),Right=new();
        public List<CrownPlayerLog> Observers;
        public List<string> ForPlayer(int player)
        {
            if(Observers==null)
            {
                if(player==0)return Left;if(player==1)return Right;
                throw new ArgumentOutOfRangeException(nameof(player));
            }
            if(player<0 || player>=Observers.Count)throw new ArgumentOutOfRangeException(nameof(player));
            return Observers[player].Lines;
        }
    }
    [Serializable] public sealed class CrownPlayerLog { public List<string> Lines=new(); }
    [Flags]
    public enum CrownHitPresentationOptions { None=0, KeepPosition=1, KeepFacing=2, Simultaneous=4, MuteSound=8, ReplaceImpactEffect=16, CenteredFireBurst=32, BurningTick=64, DispelBurning=128, MuteDefaultSound=256,
        Pounce=512, PackHunt=1024, HeavyArrow=2048, Fetch=4096, PierceImpact=8192,
        DewBlessing=1<<14, Foresight=1<<15, ForesightShield=1<<16, Spring=1<<17, SharedDew=1<<18,
        GrantWard=1<<19, WardSaved=1<<20, FatiguingHit=1<<21, MagicSealed=1<<22 }

    [Serializable] public struct CrownPropagationCell
    {
        public CrownCell Cell;
        public int Depth;
    }
    // These values are serialized in saved battles and replays. Localize at the display boundary only.
    public static class CrownEventKind
    {
        public const string AreaCreated="区域创建";
        public const string AreaInjected="区域注入";
        public const string AreaBurst="区域爆炸";
        public const string AreaDamage="区域伤害";
        public const string AreaHeal="区域治疗";
        public const string Blocked="遭遇阻挡";
        public const string Move="移动";
        public const string Captured="占领完成";
        public const string CaptureProgress="占领进度";
        public const string Neutralized="村庄中立";
        public const string Depart="撤离";
        public const string Death="死亡";
        public const string Heal="治疗";
        public const string Attack="攻击";
        public const string Counter="反击";
        public const string Scatter="散射";
        public const string ScatterMiss="散射落空";
        public const string ResearchStarted="开始研发";
        public const string ResearchCompleted="研发完成";
        public const string Alchemy="炼金术";
        public const string Festival="村庄庆典";
        public const string CapitalUpgrade="主城升级";
        public const string BuildStarted="开始建造";
        public const string BuildCancelled="取消建造";
        public const string BuildCompleted="建筑完成";
        public const string Demolish="建筑拆除";
        public const string Command="指挥能力";
        public const string SkillAnimation="技能动画";
        public const string SpRestore="SP恢复";
        public const string Summon="召唤";
        public const string TerritoryDamage="疆域伤害";
        public const string TemporaryShield="临时护盾";
        public const string KillFood="击杀军粮";
        public const string Channel="持续施法";
        public const string Plunder="掠夺";
        public const string SummonCompleted="召唤完成";
        public const string ShieldExpired="临时护盾到期";

        public static bool IsDirectAttack(string kind)=>kind is Attack or Counter;
        public static bool IsStrike(string kind)=>IsDirectAttack(kind) || kind==Scatter;
        public static bool IsCombatDamage(string kind)=>IsStrike(kind) || kind==AreaDamage;
        public static bool IsDamage(string kind)=>IsCombatDamage(kind) || kind==TerritoryDamage;
    }

    [Serializable] public struct CrownBattleEvent
    {
        public CrownDelayedAreaState Area;
        public CrownPropagationCell[] PropagationCells;
        public string PropagationSkillId;
        public float PropagationArrival;
        // The following committed journal entries belong to this event's shared impact.
        public int AreaResultCount;
        public float AreaFlightSeconds;
        public int SpellBeat, SpellEventCount;
        public float WardContact;
        public int FrostWidth, FrostHeight, FrostAngle, FrostVariation;
        public ECrownSpellEffect SpellEffect;
        public CrownDelivery Delivery;
        public CrownUnitBuff SpellStatus;
        public bool ChainBlast;
        public CrownCell ChainBlastCenter;
        public int ChainBlastBlockedDirections;
        public string Kind; public int Actor,Target,ShieldLoss,HpLoss,HpAfter,ShieldAfter;
        public int TemporaryShieldLoss,TemporaryShieldAfter,PhysicalBarrierAfter,MagicalBarrierAfter;
        public bool EmpoweredDamage;
        // Inverse transport of CrownDamageEvent.PlayHitReaction; default false preserves older journals.
        public bool SuppressHitReaction;
        public CrownHitType HitType;
        public int FrozenUntilOwnTurn;
        public CrownHitPresentationOptions HitPresentation;
        public string ImpactTask;
        public float FixedImpactTime,ActionDuration;
        public CrownActionPose Pose;
        public string AttackPoseGroup;
        public bool AttackPoseMirror;
        public string SubjectId,AttackId;
        // Optional committed source. Empty on ordinary units and pre-module journals.
        public string ActorModelId,ActorModuleId;
        public string DewHealingStyleId,DewHealingAudioKey;
        public string RecruitmentSiteName;
        public int ChainIndex;
        public bool HasEffectOrigin;
        public bool IsBuildingAttack => Actor < 0 && Kind == CrownEventKind.Attack && HasEffectOrigin && !string.IsNullOrEmpty(SubjectId);
        public bool IsSettlementDefenseAttack;
        public UnityEngine.Vector2 EffectOrigin;
        public bool HasAimCell;
        public CrownCell AimCell;
        public UnityEngine.Vector2 AimOrigin;
        // Optional value snapshot of the selected cell area; zero size preserves older journals.
        public UnityEngine.RectInt AimArea;
        public CrownSettlementEventSnapshot Settlement;
        public CrownSummonEventSnapshot Spawn;
        public bool ChannelStateCaptured;
        [UnityEngine.SerializeReference] public CrownChannelState ChannelAfter;
        public int GoldDelta,FoodDelta;
        public int SpChange,SpAfter;
        public string SpFeedbackLocKey;
        public bool HasDisplacement;
        public CrownCell DisplacementOrigin;
        // Visual travel in board cells during the fatal reaction. Never changes occupancy.
        public CrownCell FatalTravel;
        // Optional immutable scalar copied from the submitting Task, without retaining its Context.
        public bool HasPresentationValue;
        public double PresentationValue;
        public int Player;
        public int StrikeIndex,StrikeCount;
        public float VolleyInterval;
        // Resolved roll and bounds, before remaining HP/shield clips the actual loss.
        public int DamageRoll,DamageMinimum,DamageMaximum;
        public CrownAttackRollMode RollMode;
        public long AdvantageLayers,DisadvantageLayers;
        public bool HasDamageRoll;
        public bool HeavyAttack=>HasDamageRoll && CrownAttackTimeline.HighRoll(DamageRoll,DamageMinimum,DamageMaximum);
        public bool PresentationCaptured;
        public bool ActorFacingLeft,TargetFacingLeft;
        public CrownCell Cell;
    }
    public struct CrownAction
    {
        public CrownActionKind Kind;
        public int Player,Revision,Unit,Target;
        public bool QueuedIntent,SkipMovementPresentation,HasRecruitPlacement;
        public int QueuedOwnTurn;
        public CrownCell Destination;
        public string Building,RecruitId,TechnologyId,AttackId,ConstructionStageId,SkillId,HeroUpgradeId;
        public bool SequentialIntent;
        public List<CrownCell> Path;
    }
    public sealed class CrownMoveFlight : PooledObject
    {
        public CrownAction Action;
        public CrownCell Origin;
        public readonly List<CrownCell> Path=new();
        public float Time,Speed;
        public int SoundFrame=-1;
        public int FacingStep=-1;
        public bool FacingLeft;
        public CrownAnimationData Animation;
        public long PresentationOperation;
        public FrameAnimationResourceScope AnimationResources;
        public float Distance=>Math.Min(Path.Count,Time*Speed);
        protected override void OnCollect(){AnimationResources?.Dispose();AnimationResources=null;Action=default;Origin=default;Path.Clear();Time=Speed=0;SoundFrame=FacingStep=-1;FacingLeft=false;Animation=null;PresentationOperation=0;}
    }
    public struct CrownResourceChange
    {
        public object Source;
        public int Player,Revision,Food,Gold,Tribute,Supply;
    }
    public sealed class CrownBattleComponent : EcsSingletonRawComponent
    {
        public CrownTerrainLayout Terrain;
        public bool UnitOrdersLocked=>Terrain?.Factions?.UnitOrdersLocked==true;
        public CrownBattleState State;
        public readonly Dictionary<int,Unity.Entities.Entity> Players=new();
        public readonly Dictionary<int,Unity.Entities.Entity> UnitEntities=new();
        public readonly Queue<CrownAction> Commands=new();
        public readonly List<CrownMoveFlight> Movements=new();
        public CrownMoveFlight MovementFor(int id)=>Movements.Find(m=>m.Action.Unit==id);
        public bool UnitQueued(int id)
        {
            if(MovementFor(id)!=null)return true;
            if(CrownActionScheduling.UnitBusy(this,id))return true;
            foreach(var command in Commands)if(command.Unit==id)return true;
            return false;
        }
        public void QueueUnitIntent(CrownAction action)
        {
            if(UnitQueued(action.Unit))return;
            action.QueuedIntent=true;action.QueuedOwnTurn=State.Armies[action.Player].Info.OwnTurn;
            Commands.Enqueue(action);
            SchedulingVersion++;
        }
        public readonly ListenableVariable<int> Changed=new(0);
        public readonly ListenableVariable<(string Message,string Key)> SkillFailure=new(default);
        public readonly ListenableVariable<CrownResourceChange> ViewedResourceChange=new(default);
        public readonly List<CrownPresentationTrack> Presentations=new();
        internal CrownPresentationTrack CurrentPresentation;
        private readonly CrownPresentationTrack idlePresentation=new();
        internal CrownPresentationTrack Playback=>CurrentPresentation??idlePresentation;
        public CrownActionPoseSample ContinuingPose=>Playback.ContinuingPose;
        public List<CrownBattleEvent> PresentationEvents=>CurrentPresentation?.Sealed==true?CurrentPresentation.Events:State.Events;
        public int PresentationRevision=>CurrentPresentation?.Sealed==true?CurrentPresentation.Revision:State.Revision;
        public int SchedulingVersion;
        public float AiActionDelay;
        // Supplied by the board's existing camera configuration; no camera means no lead-in.
        public float EventCameraPanSeconds;
        public long AiActionNotBefore;
        public CrownAction? AiPreparedAction;
        public readonly HashSet<int> AiDeferredUnits=new();
        public int AiDeferredPlayer=-1,AiDeferredTurn=-1;
        public int AiPlanRevision=-1,AiPlanVersion=-1,AiPlanPlayer=-1,AiPlanTurn=-1;
        public float PresentationTime {get=>Playback.PresentationTime;set=>Playback.PresentationTime=value;}
        public CrownProjectileFlight Projectile=>Playback.Projectile;
        public CrownProjectileFlight[] ScatterProjectiles=>Playback.ScatterProjectiles;
        public List<int> ScatterEventIndices=>Playback.ScatterEventIndices;
        public int ScatterEndIndex {get=>Playback.ScatterEndIndex;set=>Playback.ScatterEndIndex=value;}
        public readonly ListenableVariable<CrownBattleEvent> RecruitmentCommitted=new(default);
        // Presentation observers finish the outgoing event while its visual participants still exist.
        public readonly ListenableVariable<CrownBattleEvent> PresentationEventCompleting=new(default);
        public readonly ListenableVariable<int> PresentationCompleted=new(0);
        public readonly ListenableVariable<CrownBattleEvent> CaptureFlagLanded=new(default);
        internal void NotifyPresentationCompleted()
        {
            if(Presentations.Count==0)PresentationCompleted.SetValue(PresentationCompleted.Value+1);
        }
        internal void NotifyPresentationEventCompleting(CrownBattleEvent e)
        {
            // Consecutive identical entries must still each deliver their final sample.
            if(PresentationEventCompleting.Value.Equals(e))PresentationEventCompleting.SetDirty();
            else PresentationEventCompleting.SetValue(e);
        }
        public CrownAnimationChoices Animations=>Playback.Animations;
        public readonly Dictionary<int,CrownChannelAnimation> ChannelAnimations=new();
        public int PresentationIndex {get=>Playback.PresentationIndex;set=>Playback.PresentationIndex=value;}
        public bool PresentationWasSkipped;
        public int UiBlockers, NonPausingUiBlockers, TurnBannerUiBlockers;
        // The turn banner waits before commands advance, but does not lock the map camera.
        public bool MapNavigationBlocked => UiBlockers>TurnBannerUiBlockers;
        public int AnnouncedTurnPlayer=-1,AnnouncedOwnTurn;
        // The identity banner completes before any queued turn-start presentation can advance.
        public bool TurnBannerPending => State!=null && State.Winner==-2 && State.Armies[State.CurrentPlayer].Info.OwnTurn>0 &&
            (AnnouncedTurnPlayer!=State.CurrentPlayer || AnnouncedOwnTurn!=State.Armies[State.CurrentPlayer].Info.OwnTurn);
        public bool PresentationModalBlocked => UiBlockers>NonPausingUiBlockers;
        public bool PresentationBlocked => PresentationModalBlocked || TurnBannerPending;
        public float AiThinkSeconds;
        public readonly List<CrownUnitState> VisualUnits=new();
        public List<CrownPresentation.BattleFrame> Frames=>Playback.Frames;
        public CrownPresentation.BattleFrame VisualFrame;
        internal readonly List<CrownPresentation.BattleFrame> RetainedFrames=new();
        public bool VisualSnapshot;
        public bool ImpactShown {get=>Playback.ImpactShown;set=>Playback.ImpactShown=value;}
        public int ScatterFrameIndex {get=>Playback.ScatterFrameIndex;set=>Playback.ScatterFrameIndex=value;}
        public int MovingActor {get=>Playback.MovingActor;set=>Playback.MovingActor=value;}
        public int MovementEvent {get=>Playback.MovementEvent;set=>Playback.MovementEvent=value;}
        public float CompletedMoveSeconds {get=>Playback.CompletedMoveSeconds;set=>Playback.CompletedMoveSeconds=value;}
        protected override void OnSingletonCollect()
        {
            CrownChannelAnimations.Clear(this);
            // Invalidation callbacks can finish a banner and publish its final UI change.
            // Keep the state and terrain valid until those listeners have detached.
            State?.ClearCellListeners();
            State?.UnitChanges.MakeInvalid();
            State?.SettlementChanges.MakeInvalid();State?.TerritoryInitialized.MakeInvalid();
            State?.Territory?.Changed.MakeInvalid();
            Changed.MakeInvalid(); Changed.SetValue(0); Commands.Clear();
            SkillFailure.MakeInvalid();SkillFailure.SetValue(default);
            RecruitmentCommitted.MakeInvalid();RecruitmentCommitted.SetValue(default);
            PresentationEventCompleting.MakeInvalid();PresentationEventCompleting.SetValue(default);
            PresentationCompleted.MakeInvalid();PresentationCompleted.SetValue(0);
            CaptureFlagLanded.MakeInvalid();CaptureFlagLanded.SetValue(default);
            ViewedResourceChange.MakeInvalid();ViewedResourceChange.SetValue(default);
            CrownPlayerEntities.Release(this);
            Terrain?.Dispose();Terrain=null;
            foreach(var move in Movements){CrownMovementPresentation.End(State?.Units.Find(u=>u.Id==move.Action.Unit),move.PresentationOperation);move.CollectToPool();}Movements.Clear();
            if(State!=null){CrownDelayedAreaRules.Clear(State);State.AttackPreviewCache?.CollectToPool();State.AttackPreviewCache=null;State.Navigation=null;State.FrontTopology=null;CrownBattleLog.Abort(State);foreach(var u in State.Units)u.CollectToPool();}
            if(State?.Rows!=null){State.Rows.CollectToPool();State.Rows=null;}
            if(State!=null){foreach(var hero in State.FallenHeroes)hero.CollectToPool();State.FallenHeroes.Clear();}
            CrownPresentation.ClearAllSnapshots(this);
            Animations.ResourcesEnabled=false;
            CrownResourceRules.Release(State);
            State=null; PresentationTime=0; PresentationIndex=0; PresentationWasSkipped=false; UiBlockers=0;NonPausingUiBlockers=0;TurnBannerUiBlockers=0;AiThinkSeconds=0;EventCameraPanSeconds=0;
            AnnouncedTurnPlayer=-1;AnnouncedOwnTurn=0;
            AiPreparedAction=null;AiActionDelay=0;AiActionNotBefore=0;AiPlanRevision=AiPlanVersion=AiPlanPlayer=AiPlanTurn=-1;SchedulingVersion=0;
            AiDeferredUnits.Clear();AiDeferredPlayer=AiDeferredTurn=-1;
        }
    }
}
