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

    [Serializable] public sealed class CrownUnitState : PooledObject
    {
        public int HeroLevel,HeroExperience,HeroUpgradePoints;
        // One-based recruiter keeps zero compatible with units from older battle snapshots.
        public int HeroRecruiter,HeroDeathOwnTurn;
        public List<string> HeroUpgrades=new();
        public int Id,Owner,Hp,Shield,CaptureProgress,TemporaryArmor,TemporaryMove;
        public int Sp;
        public int UsedFirstAttackModes;
        public int SpRecoveryBlockedOwnTurn;
        public int TemporaryShield,TemporaryShieldExpiresOnOwnTurn;
        // Typed portions of TemporaryShield; its remainder absorbs all damage.
        public int PhysicalBarrier,MagicalBarrier;
        public bool FacingLeft;
        public int GrantedShieldRemaining,GrantedShieldCapacity;
        [UnityEngine.SerializeReference] public CrownChannelState Channel;
        [UnityEngine.SerializeReference] public CrownSummonState Summon;
        public List<CrownUnitSkillState> Skills=new();
        [NonSerialized] internal readonly List<TaskContextCrownPassive> PassiveSkills=new();
        [NonSerialized] internal long MovementPresentationOperation;
        public long MovementSpent;
        public long VillageArrival;
        public string ArrivalBuilding;
        public int FormationShieldRemaining,FormationShieldGrantedTurn;
        public List<CrownUnitBuff> Buffs=new();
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
        public CrownCell Cell;
        // Healed is retained as historical feedback, not a treatment eligibility gate.
        public bool Acted,Healed,Moved;
        protected override void OnCollect()
        {
            CrownSkillRules.ClearPassives(this);
            ResourceState=null;MovementPresentationOperation=0;
            HeroLevel=HeroExperience=HeroUpgradePoints=0;HeroUpgrades.Clear();
            HeroRecruiter=HeroDeathOwnTurn=0;
            Buffs.Clear();Skills.Clear();Sp=SpRecoveryBlockedOwnTurn=UsedFirstAttackModes=0;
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
        public string UnitId,PauseReason;
        public int SubmittedTurn,Remaining,PaidFood,PaidGold,PaidTribute,ProductionTotal,ProductionRemaining;
        public int SubmittedOwner=-1;
        public bool RecruitmentUsedThisTurn,SecondRecruitmentUsedThisTurn;
        public int UsedBuilds;
        public string ConstructionStageId;
        public List<CrownSettlementBuiltStage> CompletedConstruction=new();
        public int AiMobilizationId;
        public string AiObjective;
        public ECrownStrategicTask AiObjectiveKind;
    }
    [Serializable] public sealed class CrownBattleState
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
        public CrownArmyState[] Armies={new(),new()};
        public List<CrownUnitState> Units=new();
        // A fallen hero and a field unit are mutually exclusive owners of the same pooled instance.
        [UnityEngine.SerializeField] private List<CrownUnitState> fallenHeroes=new();
        public List<CrownUnitState> FallenHeroes=>fallenHeroes??=new();
        public List<CrownBuildingState> Buildings=new();
        public List<CrownBattleEvent> Events=new();
        [NonSerialized] public readonly List<CrownAttackDeath> PendingAttackDeaths=new();
        public List<CrownActionLog> History=new();
        [NonSerialized] public CrownBattleLog.Pending PendingLog;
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
    public enum CrownHitPresentationOptions { None=0, KeepPosition=1, KeepFacing=2, Simultaneous=4, MuteSound=8, ReplaceImpactEffect=16, CenteredFireBurst=32, BurningTick=64, DispelBurning=128, MuteDefaultSound=256 }

    [Serializable] public struct CrownPropagationCell
    {
        public CrownCell Cell;
        public int Depth;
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
        public string DewHealingStyleId,DewHealingAudioKey;
        public string RecruitmentSiteName;
        public int ChainIndex;
        public bool HasEffectOrigin;
        public bool IsBuildingAttack => Actor < 0 && Kind == "攻击" && HasEffectOrigin && !string.IsNullOrEmpty(SubjectId);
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
        public readonly ListenableVariable<string> SkillFailure=new(null);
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
            State?.UnitChanges.MakeInvalid();
            State?.SettlementChanges.MakeInvalid();State?.TerritoryInitialized.MakeInvalid();
            State?.Territory?.Changed.MakeInvalid();
            Changed.MakeInvalid(); Changed.SetValue(0); Commands.Clear();
            SkillFailure.MakeInvalid();SkillFailure.SetValue(null);
            RecruitmentCommitted.MakeInvalid();RecruitmentCommitted.SetValue(default);
            PresentationEventCompleting.MakeInvalid();PresentationEventCompleting.SetValue(default);
            PresentationCompleted.MakeInvalid();PresentationCompleted.SetValue(0);
            CaptureFlagLanded.MakeInvalid();CaptureFlagLanded.SetValue(default);
            ViewedResourceChange.MakeInvalid();ViewedResourceChange.SetValue(default);
            CrownPlayerEntities.Release(this);
            Terrain?.Dispose();Terrain=null;
            foreach(var move in Movements){CrownMovementPresentation.End(State?.Units.Find(u=>u.Id==move.Action.Unit),move.PresentationOperation);move.CollectToPool();}Movements.Clear();
            if(State!=null){CrownDelayedAreaRules.Clear(State);State.AttackPreviewCache?.CollectToPool();State.AttackPreviewCache=null;State.Navigation=null;State.FrontTopology=null;CrownBattleLog.Abort(State);foreach(var u in State.Units)u.CollectToPool();}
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
