using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Consumes committed events only. Skipping never resolves a second combat.</summary>
    public static partial class CrownPresentation
    {
        private static readonly Unity.Profiling.ProfilerMarker captureSnapshotMarker=new("HighLevelWar.Presentation.Capture");
        private static readonly Unity.Profiling.ProfilerMarker revealParticipantsMarker=new("HighLevelWar.Presentation.Reveal");
        internal const string UnitOverlayEventKind="单位叠层";
        internal const string ChargeRunGroup="CrushingCharge";
        internal const string ChargeContactKind="冲锋碰撞";
        internal const float ChargeTopSpeed=.9f/.32f;
        private const float ChargeAccelerationSeconds=.6f;
        private const float ChargeStartSpeed=ChargeTopSpeed*.4f;
        private const float ChargeAcceleration=(ChargeTopSpeed-ChargeStartSpeed)/ChargeAccelerationSeconds;
        private const float ChargeRampDistance=(ChargeStartSpeed+ChargeTopSpeed)*ChargeAccelerationSeconds*.5f;

        // Integrate only moving time. Contact holds the same clock for both the stride and the speed.
        internal static float ChargeDistance(float seconds)
        {
            if(seconds>=ChargeAccelerationSeconds)return ChargeRampDistance+(seconds-ChargeAccelerationSeconds)*ChargeTopSpeed;
            return seconds*(ChargeStartSpeed+.5f*ChargeAcceleration*seconds);
        }

        internal static float ChargeArrivalTime(float distance)
        {
            if(distance>=ChargeRampDistance)return ChargeAccelerationSeconds+(distance-ChargeRampDistance)/ChargeTopSpeed;
            return 2*distance/(ChargeStartSpeed+MathF.Sqrt(ChargeStartSpeed*ChargeStartSpeed+2*ChargeAcceleration*distance));
        }

        internal static float ChargeProgress(CrownBattleEvent move,float seconds)
        {
            if(seconds<=0)return 0;
            if(seconds>=move.ActionDuration)return 1;
            float start=(float)move.PresentationValue;
            float origin=ChargeDistance(start);
            return Math.Clamp((ChargeDistance(start+seconds)-origin)/(ChargeDistance(start+move.ActionDuration)-origin),0,1);
        }
        private const float ChargeContactSeconds=.42f;
        // This presentation already packages Action Surge's light column and frame-zero sound without a character pose.
        private const string RecruitmentOverlayId="Knighthood";
        public const float DeathSoundDelay=CrownAttackTimeline.DeathSoundDelay;
        internal static void RecordRecruitment(CrownBattleState state,CrownUnitState unit,string recruitmentSiteName=null)
        {
            CrownBattleLog.Add(state,new CrownBattleEvent
            {
                Kind=UnitOverlayEventKind,Actor=unit.Id,Target=unit.Id,Cell=unit.Cell,Player=unit.Owner,
                RecruitmentSiteName=recruitmentSiteName,SubjectId=RecruitmentOverlayId,Spawn=CrownSummonEventSnapshot.Capture(unit)
            });
        }
        public readonly struct HitReaction
        {
            public readonly CrownAnimationData Animation;
            public readonly CrownAnimationPresentationStyle Style;
            public readonly float Duration;
            public readonly bool Fatal, EchoOnly, DedicatedDeath, KeepIdle;
            public readonly CrownUnitModelCsvData Model;
            public bool Enabled=>Animation!=null || KeepIdle;
            public HitReaction(CrownAnimationData animation,CrownAnimationPresentationStyle style,float duration,bool fatal,CrownUnitModelCsvData model=null,bool echoOnly=false,bool dedicatedDeath=false,bool keepIdle=false)
            {Animation=animation;Style=style;Duration=duration;Fatal=fatal;Model=model;EchoOnly=echoOnly;DedicatedDeath=dedicatedDeath;KeepIdle=keepIdle;}
            public float OpacityAt(float seconds)=>Fatal && !DedicatedDeath?1-Math.Clamp(seconds/Duration,0,1):1;
        }
        // The reaction clock owns this cue; render repeats and final-frame catch-up share one cursor.
        public static bool PlayDeathAudio(HitReaction reaction,int unitId,float seconds,HashSet<int> played,IFrameAnimationAudioOutput output)
        {
            if(!reaction.Enabled || !reaction.Fatal || !float.IsFinite(seconds) || seconds<DeathSoundDelay ||
                reaction.Model==null || reaction.Model.DeathSoundKeys.Length==0 || !played.Add(unitId))return false;
            CrownAudio.PlayModelDeath(reaction.Model,output);return true;
        }
        public static float TerritorySecondsPerCell=>DataApi.GetData<CrownPresentationData>()?.TerritorySecondsPerCell??.8f;
        public const float TerritoryStepCells=.5f;
        public static float TerritoryStepSeconds=>TerritorySecondsPerCell*TerritoryStepCells;
        public static float CaptureFlagDropSeconds=>DataApi.GetData<CrownPresentationData>()?.CaptureFlagDropSeconds??.45f;
        public const float CaptureProgressSeconds=.38f;
        public static float CaptureDropAt(CrownBattleComponent component)=>Math.Max(0,component.EventCameraPanSeconds)+CaptureProgressSeconds;
        // A presentation journal owned by the battle component, separate from the rules state.
        public sealed class KnowledgeFrame : PooledObject
        {
            public readonly CrownBattleState State=new();
            public HashSet<int>[] Visible={new(),new()};
            public int Actor,CaptureProgress,TemporaryArmor,TemporaryMove,Revision;
            public long MovementSpent;
            public CrownCell ActorCell;
            public string CaptureBuilding;
            public bool Acted,Moved;
            public void Read(CrownBattleState source,int actorId)
            {
                Revision=source.Revision;CrownDelayedAreaRules.Copy(source,State);
                State.MapId=source.MapId;State.Fog=source.Fog;State.CurrentPlayer=source.CurrentPlayer;State.Round=source.Round;
                State.ActiveMap=CrownBoardRules.Map(source);
                if(State.Armies.Length!=source.Armies.Length)
                {
                    State.Armies=new CrownArmyState[source.Armies.Length];State.Intel=new CrownIntel[source.Armies.Length];Visible=new HashSet<int>[source.Armies.Length];
                    for(int i=0;i<State.Armies.Length;i++){State.Armies[i]=new CrownArmyState();State.Intel[i]=new CrownIntel();Visible[i]=new HashSet<int>();}
                }
                for(int p=0;p<source.Armies.Length;p++)
                {
                    var a=source.Intel[p];var b=State.Intel[p];
                    Copy(a.VisibleCells,b.VisibleCells);Copy(a.RevealedUnits,b.RevealedUnits);
                    Copy(a.BuildingOwners,b.BuildingOwners);Copy(a.HeadquartersTiers,b.HeadquartersTiers);Copy(a.CaptureProgress,b.CaptureProgress);
                    Copy(a.ExploredCells,b.ExploredCells);Copy(a.BuildingObservedRevision,b.BuildingObservedRevision);Copy(a.CapturePlayers,b.CapturePlayers);Copy(a.Prosperity,b.Prosperity);
                    while(b.Settlements.Count<a.Settlements.Count)b.Settlements.Add(new CrownSettlementKnowledge());
                    if(b.Settlements.Count>a.Settlements.Count)b.Settlements.RemoveRange(a.Settlements.Count,b.Settlements.Count-a.Settlements.Count);
                    for(int i=0;i<a.Settlements.Count;i++)CrownSettlementConstructionRules.CopyKnowledge(a.Settlements[i],b.Settlements[i]);
                    var from=source.Armies[p];var to=State.Armies[p];
                    to.Info.Control=from.Info.Control;to.Info.Team=from.Info.Team;to.Info.Defeated=from.Info.Defeated;
                    to.Info.Faction=from.Info.Faction;to.Info.ColorRgb=from.Info.ColorRgb;to.Economy.Food=from.Economy.Food;to.Economy.Gold=from.Economy.Gold;
                    to.Economy.Tribute=from.Economy.Tribute;
                    to.Info.AbilityUsed=from.Info.AbilityUsed;
                    to.Progression.Research=from.Progression.Research;
                    to.Info.OwnTurn=from.Info.OwnTurn;
                    to.Economy.IncomeFood=from.Economy.IncomeFood;to.Economy.IncomeGold=from.Economy.IncomeGold;
                    to.Economy.IncomeTribute=from.Economy.IncomeTribute;
                    Visible[p].Clear();foreach(var u in source.Units)if(CrownBoardRules.UnitVisible(source,p,u))Visible[p].Add(u.Id);
                }
                while(State.Buildings.Count<source.Buildings.Count)State.Buildings.Add(new CrownBuildingState());
                if(State.Buildings.Count>source.Buildings.Count)State.Buildings.RemoveRange(source.Buildings.Count,State.Buildings.Count-source.Buildings.Count);
                for(int i=0;i<source.Buildings.Count;i++)
                {
                    var from=source.Buildings[i];var to=State.Buildings[i];
                    to.Prosperity=from.Prosperity;to.CapturePoints=from.CapturePoints;to.CaptureOwner=from.CaptureOwner;to.Id=from.Id;to.Owner=from.Owner;to.Tier=from.Tier;to.TierTwoStartOwnTurn=from.TierTwoStartOwnTurn;to.Order=from.Order;to.Remaining=from.Remaining;
                    to.Defense=from.Defense;to.MaxDefense=from.MaxDefense;
                    to.UnitId=from.UnitId;to.ProductionTotal=from.ProductionTotal;to.ProductionRemaining=from.ProductionRemaining;
                    to.RecruitmentUsedThisTurn=from.RecruitmentUsedThisTurn;
                    to.SecondRecruitmentUsedThisTurn=from.SecondRecruitmentUsedThisTurn;
                    to.UsedBuilds=from.UsedBuilds;to.ConstructionStageId=from.ConstructionStageId;
                    to.SubmittedTurn=from.SubmittedTurn;to.PaidFood=from.PaidFood;to.PaidGold=from.PaidGold;
                    to.SubmittedOwner=from.SubmittedOwner;
                    to.PaidTribute=from.PaidTribute;
                    to.CompletedConstruction.Clear();foreach(var built in from.CompletedConstruction)to.CompletedConstruction.Add(built.Copy());
                }
                CrownTerritoryRules.Capture(source,State);
                Actor=actorId;var actor=source.Units.Find(u=>u.Id==actorId);
                if(actor!=null){ActorCell=actor.Cell;CaptureProgress=actor.CaptureProgress;CaptureBuilding=actor.CaptureBuilding;Acted=actor.Acted;Moved=actor.Moved;TemporaryArmor=actor.TemporaryArmor;TemporaryMove=actor.TemporaryMove;MovementSpent=actor.MovementSpent;}
            }
            private static void Copy(List<int> from,List<int> to){to.Clear();to.AddRange(from);}
            protected override void OnCollect()
            {
                CrownDelayedAreaRules.Clear(State);
                State.MapId=null;State.ActiveMap=null;Actor=CaptureProgress=TemporaryArmor=TemporaryMove=0;MovementSpent=0;ActorCell=default;CaptureBuilding=null;Acted=Moved=false;
                foreach(var visible in Visible)visible.Clear();
                foreach(var army in State.Armies)army.Progression.Research=default;
                foreach(var intel in State.Intel){intel.VisibleCells.Clear();intel.RevealedUnits.Clear();intel.BuildingOwners.Clear();intel.HeadquartersTiers.Clear();intel.CaptureProgress.Clear();intel.ExploredCells.Clear();intel.BuildingObservedRevision.Clear();intel.CapturePlayers.Clear();intel.Prosperity.Clear();}
                foreach(var intel in State.Intel)intel.Settlements.Clear();
                foreach(var building in State.Buildings){building.Id=building.ConstructionStageId=null;building.CompletedConstruction.Clear();building.UsedBuilds=0;}
            }
        }
        public static void RecordKnowledge(CrownBattleState s,CrownBattleEvent e)
        {
            if(s.PresentationFrames==null)return;
            var frame=ObjectPool<KnowledgeFrame>.Alloc();frame.Read(s,e.Actor);s.PresentationFrames.Add(frame);
        }
        public static void Capture(CrownBattleComponent component)
        {
            using var profile=captureSnapshotMarker.Auto();
            component.PresentationWasSkipped=false;
            if(component.CurrentPresentation!=null)CrownActionScheduling.Seal(component);
            var track=ObjectPool<CrownPresentationTrack>.Alloc();
            track.Animations.ResourcesEnabled=component.Animations.ResourcesEnabled;
            component.Presentations.Add(track);component.CurrentPresentation=track;
            var s=component.State;
            if(component.VisualVisible.Length!=s.Armies.Length)
            {
                component.VisualVisible=new HashSet<int>[s.Armies.Length];
                for(int i=0;i<component.VisualVisible.Length;i++)component.VisualVisible[i]=new HashSet<int>();
            }
            foreach(var source in s.Units)
            {
                if(component.VisualUnits.Exists(u=>u.Id==source.Id))continue;
                var u=ObjectPool<CrownUnitState>.Alloc();u.Id=source.Id;u.UnitId=source.UnitId;u.Owner=source.Owner;u.Cell=source.Cell;u.Hp=source.Hp;u.Shield=source.Shield;u.Acted=source.Acted;u.Moved=source.Moved;u.MovementSpent=source.MovementSpent;
                CrownAttributeRules.CopySnapshot(source,u);
                CrownHeroRules.CopyProgression(source,u);
                u.Sp=source.Sp;u.Skills.Clear();foreach(var skill in source.Skills)u.Skills.Add(new CrownUnitSkillState{Id=skill.Id,ReadyOwnTurn=skill.ReadyOwnTurn,SlotKey=skill.SlotKey,SlotOrder=skill.SlotOrder});
                u.FormationShieldRemaining=source.FormationShieldRemaining;u.FormationShieldGrantedTurn=source.FormationShieldGrantedTurn;
                u.CaptureProgress=source.CaptureProgress;u.CaptureBuilding=source.CaptureBuilding;u.Healed=source.Healed;u.Buffs.Clear();u.Buffs.AddRange(source.Buffs);u.TemporaryArmor=source.TemporaryArmor;u.TemporaryMove=source.TemporaryMove;component.VisualUnits.Add(u);
                for(int p=0;p<s.Armies.Length;p++)if(CrownBoardRules.UnitVisible(s,p,source))component.VisualVisible[p].Add(u.Id);
            }
            var initial=ObjectPool<KnowledgeFrame>.Alloc();initial.Read(s,0);component.KnowledgeFrames.Add(initial);component.VisualKnowledge=initial;
            s.PresentationFrames=component.KnowledgeFrames;
            component.VisualSnapshot=true;component.ImpactShown=false;
            component.Playback.AreaFollowupShown=false;
            component.Playback.BlastEvent=-1;
            component.Playback.BlastAudioMask=0;
            component.Playback.BlastPulses.Clear();
        }
        public static void ClearAllSnapshots(CrownBattleComponent component)
        {
            while(component.Presentations.Count>0)
            {component.CurrentPresentation=component.Presentations[component.Presentations.Count-1];ClearSnapshot(component);}
            ClearSnapshot(component);
        }
        public static void SetResourcesEnabled(CrownBattleComponent component,bool enabled)
        {
            component.Animations.ResourcesEnabled=enabled;
            if(!enabled)component.Animations.Clear();
            foreach(var track in component.Presentations)
            {track.Animations.ResourcesEnabled=enabled;if(!enabled)track.Animations.Clear();}
        }
        public static void SynchronizeUnit(CrownBattleComponent component,int id)
        {
            var actual=component.State.Units.Find(u=>u.Id==id);var visual=component.VisualUnits.Find(u=>u.Id==id);
            if(actual!=null && visual!=null)
            {
                visual.Cell=actual.Cell;visual.Acted=actual.Acted;visual.Moved=actual.Moved;visual.MovementSpent=actual.MovementSpent;
                visual.FacingLeft=actual.FacingLeft;
                visual.Hp=actual.Hp;visual.Shield=actual.Shield;visual.Sp=actual.Sp;
                visual.CaptureProgress=actual.CaptureProgress;visual.CaptureBuilding=actual.CaptureBuilding;
                visual.TemporaryArmor=actual.TemporaryArmor;visual.TemporaryMove=actual.TemporaryMove;
                visual.Buffs.Clear();visual.Buffs.AddRange(actual.Buffs);
            }
            if(component.KnowledgeFrames.Count>0)
            {var frame=component.KnowledgeFrames[component.KnowledgeFrames.Count-1];frame.Read(component.State,id);ApplyKnowledge(component,frame);}
        }
        public static void ClearSnapshot(CrownBattleComponent component)
        {
            component.Playback.ClearContinuingPose();
            var track=component.CurrentPresentation;
            if(track!=null)
            {
                // Keep the most recent knowledge frame alive until the shared visual snapshot ends.
                if(track.KnowledgeFrames.Contains(component.VisualKnowledge))
                {track.KnowledgeFrames.Remove(component.VisualKnowledge);component.RetainedKnowledge.Add(component.VisualKnowledge);}
                component.Presentations.Remove(track);component.CurrentPresentation=null;track.CollectToPool();component.SchedulingVersion++;
                if(component.Presentations.Count>0)
                {component.CurrentPresentation=component.Presentations[0];component.State.PresentationFrames=null;return;}
            }
            if(component.State!=null)CrownChannelAnimations.Tick(component,0,true);else CrownChannelAnimations.Clear(component);
            component.Projectile.Reset();component.Animations.Clear();component.ScatterEventIndices.Clear();component.ScatterEndIndex=0;
            foreach(var stone in component.ScatterProjectiles)stone.Reset();
            if(component.State!=null)component.State.PresentationFrames=null;
            component.VisualKnowledge=null;
            foreach(var frame in component.KnowledgeFrames)frame.CollectToPool();component.KnowledgeFrames.Clear();
            foreach(var frame in component.RetainedKnowledge)frame.CollectToPool();component.RetainedKnowledge.Clear();
            foreach(var u in component.VisualUnits)u.CollectToPool();component.VisualUnits.Clear();
            foreach(var visible in component.VisualVisible)visible.Clear();component.VisualSnapshot=false;component.ImpactShown=false;
            component.MovingActor=component.MovementEvent=-1;component.CompletedMoveSeconds=0;
            component.ScatterKnowledgeIndex=0;
        }
        public static void RevealParticipants(CrownBattleComponent component)
        {
            using var profile=revealParticipantsMarker.Auto();
            if(component.CurrentPresentation!=null)component.CurrentPresentation.Started=true;
            if(component.PresentationIndex>=component.PresentationEvents.Count)return;
            var e=component.PresentationEvents[component.PresentationIndex];
            ApplyParticipantSnapshots(component,e);
            BeginMovement(component,e);
            if(e.Kind=="遭遇阻挡" && component.PresentationIndex+1<component.KnowledgeFrames.Count)
            {
                var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);
                if(actor!=null)actor.Cell=component.KnowledgeFrames[component.PresentationIndex+1].ActorCell;
            }
            if(e.KnowledgeCaptured)
            {
                for(int p=0;p<component.VisualVisible.Length;p++)
                {
                    if((e.ActorMask&(1<<p))!=0)component.VisualVisible[p].Add(e.Actor);else component.VisualVisible[p].Remove(e.Actor);
                    if(e.Target!=e.Actor){if((e.TargetMask&(1<<p))!=0)component.VisualVisible[p].Add(e.Target);else component.VisualVisible[p].Remove(e.Target);}
                }
                return;
            }
            {
                if(e.Kind!="攻击" && e.Kind!="反击" && e.Kind!="散射" && e.Kind!="遭遇阻挡")return;
                var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);var target=component.VisualUnits.Find(u=>u.Id==e.Target);
                for(int p=0;p<component.VisualVisible.Length;p++)
                {
                    if((actor!=null && actor.Owner==p)||(target!=null && target.Owner==p))
                    {if(actor!=null)component.VisualVisible[p].Add(actor.Id);if(target!=null)component.VisualVisible[p].Add(target.Id);}
                }
            }
        }
        private static void ApplyParticipantSnapshots(CrownBattleComponent component,CrownBattleEvent e)
        {
            if(e.ChannelStateCaptured)
            {
                var caster=component.VisualUnits.Find(u=>u.Id==e.Actor);
                if(caster!=null)caster.Channel=e.ChannelAfter?.Copy();
            }
            if(e.Spawn!=null)
            {
                var snapshot=e.Spawn;
                var spawned=component.VisualUnits.Find(u=>u.Id==snapshot.Id);
                if(spawned==null){spawned=ObjectPool<CrownUnitState>.Alloc();component.VisualUnits.Add(spawned);}
                spawned.Id=snapshot.Id;spawned.UnitId=snapshot.UnitId;spawned.Owner=snapshot.Owner;spawned.Cell=snapshot.Cell;
                spawned.Hp=snapshot.Hp;spawned.Shield=snapshot.Shield;spawned.Sp=snapshot.Sp;spawned.Summon=snapshot.Summon?.Copy();
                spawned.HeroLevel=snapshot.HeroLevel;spawned.Acted=snapshot.Acted;spawned.FacingLeft=snapshot.FacingLeft;
                spawned.Attributes??=new CrownUnitStats();spawned.Attributes.CopyFrom(snapshot.Stats);spawned.AttributesReady=true;
            }
        }
        public static bool FacesLeft(CrownBattleComponent component,int unitId)
            =>component.MovementFor(unitId)?.FacingLeft
                ??component.VisualUnits.Find(u=>u.Id==unitId)?.FacingLeft
                ??component.State?.Units.Find(u=>u.Id==unitId)?.FacingLeft
                ??false;
        public static CrownUnitPoses MovementPoses(CrownBattleComponent component,CrownBattleEvent e)
        {
            var actor=component.VisualUnits.Find(u=>u.Id==e.Actor)??component.State.Units.Find(u=>u.Id==e.Actor);
            var poses=actor==null?null:CrownUnitModelRules.MovementPoses(actor);
            if(poses==null || !CrownUnitPoses.PositiveFinite(poses.MovementSpeed) || !CrownUnitPoses.PositiveFinite(1/poses.MovementSpeed))throw new InvalidOperationException("Missing or invalid movement presentation: "+actor?.UnitId);
            return poses;
        }
        internal static float MovementProgress(float segmentProgress,bool startsMove,bool endsMove)
        {
            if(!startsMove && !endsMove)return segmentProgress;
            // Cubic Hermite interpolation uses unit slope where adjacent cell segments meet.
            float t=segmentProgress;
            float endpointSpeed=DataApi.GetData<CrownPresentationData>()?.MovementEndpointSpeedRatio??0f;
            float startSlope=startsMove?endpointSpeed:1f;
            float endSlope=endsMove?endpointSpeed:1f;
            return t+t*(1f-t)*((startSlope-1f)*(1f-t)+(1f-endSlope)*t);
        }
        internal static bool IsOrdinaryMoveBy(CrownBattleComponent component,int index,int actor)
        {
            if(index<0 || index>=component.PresentationEvents.Count)return false;
            var move=component.PresentationEvents[index];
            return move.Actor==actor && move.Kind=="移动" && move.SubjectId!=ChargeRunGroup;
        }
        internal static void BeginMovement(CrownBattleComponent component,CrownBattleEvent e)
        {
            if(component.MovementEvent==component.PresentationIndex)return;
            var previous=component.VisualUnits.Find(u=>u.Id==component.MovingActor);
            if(previous!=null)CrownMovementPresentation.End(previous,previous.MovementPresentationOperation);
            component.MovementEvent=component.PresentationIndex;
            var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);
            int observer=CrownObserver.Player(component.State);
            if(actor!=null && e.KnowledgeCaptured && (e.ActorMask&(1<<observer))!=0)
                actor.FacingLeft=e.ActorFacingLeft;
            if(e.Kind!="移动")
            {
                component.MovingActor=-1;component.CompletedMoveSeconds=0;
                return;
            }
            if(component.MovingActor!=e.Actor){component.MovingActor=e.Actor;component.CompletedMoveSeconds=0;}
            if(e.KnowledgeCaptured && (e.ActorMask&(1<<observer))==0)return;
            if(actor!=null)
                CrownMovementPresentation.Begin(actor);
        }
        public const float FeedbackSeconds=CrownAttackTimeline.FeedbackSeconds;
        public static CrownHeadquartersCsvData.Level UpgradeConfiguration(CrownBattleState state,CrownBattleEvent e)
        {
            var definition=CrownBoardRules.BuildingAt(state,e.Cell);
            var building=CrownBoardRules.Building(state,definition.Id);
            return CrownHeadquartersCsvData.Get(state.Armies[building.Owner].Info.Faction,e.HpAfter-1);
        }
        public static bool IsHeavyHit(int hpLoss,int maxHp)=>CrownAttackTimeline.HeavyReaction(hpLoss,maxHp);

        public static bool IsMultiStrike(CrownBattleEvent e)=>!e.Pose.Enabled && e.StrikeCount>1 && (e.Kind=="攻击" || e.Kind=="反击");
        public static float StrikeDelay(CrownBattleEvent e)=>CrownAttackTimeline.StrikeAt(e.StrikeIndex-1,e.VolleyInterval);
        public static CrownProjectileFlight FlightForStrike(CrownBattleComponent battle,CrownBattleEvent e)
        {
            for(int n=0;n<battle.ScatterEventIndices.Count;n++)
            {
                var item=battle.PresentationEvents[battle.ScatterEventIndices[n]];
                if(item.Actor==e.Actor && item.AttackId==e.AttackId && item.StrikeIndex==e.StrikeIndex && item.ChainIndex==e.ChainIndex)
                    return battle.ScatterProjectiles[n];
            }
            return battle.Projectile;
        }
        public static bool LastStrike(CrownBattleComponent battle,CrownBattleEvent e)
        {
            if(IsFatalImpact(e))return true;
            int last=0;
            foreach(int i in battle.ScatterEventIndices)
            {
                var item=battle.PresentationEvents[i];
                if(item.Actor==e.Actor && item.AttackId==e.AttackId && item.Kind==e.Kind)last=Math.Max(last,item.StrikeIndex);
            }
            return e.StrikeIndex>=(last>0?last:e.StrikeCount);
        }
        public static void ReactionWindow(CrownBattleComponent battle,CrownBattleEvent e,out float first,out float last)
        {
            first=last=0;bool found=false;
            if(!IsMultiStrike(e))return;
            for(int n=0;n<battle.ScatterEventIndices.Count;n++)
            {
                var item=battle.PresentationEvents[battle.ScatterEventIndices[n]];
                if(item.Target!=e.Target || item.Actor!=e.Actor || item.AttackId!=e.AttackId)continue;
                float at=ScatterImpactAt(battle,n);
                if(!found){first=last=at;found=true;}else{first=Math.Min(first,at);last=Math.Max(last,at);}
            }
        }

        public static CrownAnimationPresentationStyle Style(CrownBattleComponent component,CrownAnimationData clip,
            CrownBattleEvent e,CrownUnitState owner,CrownUnitState interaction)
        {
            int impactIndex=e.Kind=="区域伤害"?component.PresentationEvents.IndexOf(e):-1;
            bool displacementContact=impactIndex>0 && DisplacementImpact(component,component.PresentationEvents[impactIndex-1]).HasValue;
            bool contact=PoseAttack(component,e) || displacementContact;
            var attacker=component.VisualUnits.Find(u=>u.Id==e.Actor);
            var attack=string.IsNullOrEmpty(e.AttackId)?null:DataApi.GetData<CrownAttackCsvData>(e.AttackId);
            // Hitscan ranged attacks have no projectile sprite and still skip the melee lunge.
            bool melee=displacementContact || contact && attacker!=null &&
                (attack==null || (attack.Tags&ECrownAttackTag.Ranged)==0) &&
                string.IsNullOrEmpty(attack?.ResolveProjectileId(CrownAnimationRules.Action(component,e,attacker).ActionSettings));
            return component.Animations.Style(component,clip,e,owner,interaction,contact,melee);
        }
        public static float PoseDuration(CrownBattleComponent component,CrownAnimationData clip,CrownBattleEvent e,
            CrownUnitState owner,CrownUnitState interaction)
        {
            var style=Style(component,clip,e,owner,interaction);
            // The independent overlay shares the actor's visual clock, not the event's delivery clock.
            if(clip.ActionSettings.ConcurrentPoseSeconds>0)style.Overlay=default;
            if(e.Kind=="技能动画" && clip.ActionSettings.PlaySkillFrameSequence)
                return Math.Max(clip.Duration,style.Duration);
            return Math.Max(e.Pose.Enabled && owner?.Id==e.Actor?e.Pose.Seconds:style.HoldSeconds>0?style.HoldSeconds:clip.PoseSeconds(style.HasFrame?style.Frame:0),style.Duration);
        }
        public static int SkillAnimationFrame(CrownAnimationData clip,float seconds)
            =>clip.ActionSettings.PlaySkillFrameSequence?clip.FrameAt(seconds):0;
        public static bool PoseAttack(CrownBattleComponent component,CrownBattleEvent e)
        {
            if(e.Pose.Enabled)return true;
            if(e.Kind!="攻击" && e.Kind!="反击" && e.Kind!="散射" && e.Kind!="散射落空")return false;
            var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);
            if(actor==null)return false;
            var clip=CrownAnimationRules.Action(component,e,actor);
            return clip.Kind==CrownAnimationKind.Action;
        }
        public static bool IsDamage(CrownBattleEvent e)=>e.Kind is "攻击" or "反击" or "散射" or "区域伤害" or "疆域伤害";
        public static bool IsFatalImpact(CrownBattleEvent e)=>IsDamage(e) && e.Target>=0 && e.HpAfter<=0 && e.HpLoss>0;
        // One reaction entry owns selection, timing and the living/fatal outcome for every damage source.
        internal const float FireblastEffectSeconds=.9f;
        internal const float SpellBeatInterval=.6f, SpellRelease=.28f, IgniteFlight=.44f,
            BloodlustEffectSeconds=1.2f, StunDelay=.18f;
        internal static bool IsCenteredFireblast(CrownBattleEvent e)
            =>(e.HitPresentation&CrownHitPresentationOptions.CenteredFireBurst)!=0;
        internal static bool IsBurningTick(CrownBattleEvent e)
            =>(e.HitPresentation&CrownHitPresentationOptions.BurningTick)!=0;
        public static float SpellBeatStart(CrownBattleEvent beat)=>beat.SpellEffect==ECrownSpellEffect.ForestFire?beat.PropagationArrival:beat.SpellEffect==ECrownSpellEffect.FrostWard?0:(beat.SpellBeat-1)*(beat.SpellEffect==ECrownSpellEffect.Frostfall?.25f:SpellBeatInterval);
        public static float SpellImpact(CrownBattleEvent beat)
            =>SpellBeatStart(beat)+(beat.SpellEffect switch
            {
                ECrownSpellEffect.FrostNova or ECrownSpellEffect.ForestFire=>0,
                ECrownSpellEffect.FrostWard=>beat.WardContact,
                ECrownSpellEffect.Frostfall=>.18f+1f/3,
                ECrownSpellEffect.Ignite=>SpellRelease+IgniteFlight,
                _=>SpellRelease
            });

        internal static void SealSpellBeats(List<CrownBattleEvent> events,int start)
        {
            for(int i=start;i<events.Count;i++)
            {
                var entry=events[i];
                if(entry.SpellBeat==0)continue;
                entry.SpellEventCount=events.Count-i;
                events[i]=entry;
                return;
            }
        }
        internal static int SpellEnd(CrownBattleComponent battle,CrownBattleEvent first)
            =>Math.Min(battle.PresentationEvents.Count,battle.PresentationIndex+first.SpellEventCount);

        private static float SpellSpan(CrownBattleComponent battle,CrownBattleEvent first)
        {
            float duration=0, impact=0;
            for(int i=battle.PresentationIndex,end=SpellEnd(battle,first);i<end;i++)
            {
                var entry=battle.PresentationEvents[i];
                if(entry.SpellBeat>0)
                {
                    impact=SpellImpact(entry);
                    if(entry.SpellEffect==ECrownSpellEffect.ForestFire)
                    {
                        duration=Math.Max(duration,entry.ActionDuration);
                        continue;
                    }
                    float tail=entry.SpellEffect==ECrownSpellEffect.Bloodlust?BloodlustEffectSeconds:
                        entry.SpellEffect==ECrownSpellEffect.FrostWard?.58f:entry.SpellEffect==ECrownSpellEffect.Frostfall?2f:entry.SpellEffect==ECrownSpellEffect.FrostNova?1f:.2f;
                    duration=Math.Max(duration,impact+tail);
                    var actor=battle.VisualUnits.Find(u=>u.Id==entry.Actor);
                    if(actor!=null)
                    {
                        var pose=battle.Animations.Event(battle,entry.SubjectId,CrownBoardRules.UnitData(actor).VisualId,entry);
                        duration=Math.Max(duration,entry.SpellEffect==ECrownSpellEffect.FrostWard?1f:entry.SpellEffect==ECrownSpellEffect.Frostfall?pose.Frames[0].Seconds:SpellBeatStart(entry)+pose.Duration);
                    }
                }
                else if(IsDamage(entry))duration=Math.Max(duration,impact+ReactionSeconds(battle,entry));
                else if(entry.Kind is "治疗" or "区域治疗" or "SP恢复")duration=Math.Max(duration,impact+FeedbackSeconds);
            }
            return duration;
        }

        public static float ElementalReactionSeconds(CrownHitType hitType)=>CrownAttackTimeline.ElementalReactionSeconds(hitType);
        public static float ElementalEffectSeconds(CrownHitType hitType)=>CrownAttackTimeline.ElementalEffectSeconds(hitType);
        internal const float DewContactSeconds=.87f,DewFeedbackDelay=.24f,DewSurfaceSeconds=1.63f;
        internal static CrownAttackCsvData DewHealingStyle(CrownBattleEvent e)
            =>string.IsNullOrEmpty(e.DewHealingStyleId)?null:DataApi.GetData<CrownAttackCsvData>(e.DewHealingStyleId);

        public static CrownShaderPresentation ReactionShader(CrownBattleEvent e,CrownUnitState source)
        {
            if(DewHealingStyle(e) is { } dew)return dew.ReactionShader;
            if(source==null || !(CrownProjectileSystem.IsAttack(e) || e.Kind=="区域伤害" && !string.IsNullOrEmpty(e.AttackId)))return null;
            var attack=CrownAnimationRules.AttackDefinition(e,CrownBoardRules.UnitData(source));
            return attack.HitType==e.HitType || e.Kind=="治疗"?attack.ReactionShader:null;
        }
        public static HitReaction ResolveHitReaction(CrownBattleComponent component,CrownBattleEvent e,CrownUnitState target,CrownUnitState source)
        {
            bool fatal=IsFatalImpact(e);
            if(target==null || !IsDamage(e) || !fatal && (e.SuppressHitReaction ||
                e.HpLoss+e.ShieldLoss+e.TemporaryShieldLoss<=0 && !PoseAttack(component,e)))return default;
            var stats=CrownBoardRules.UnitData(target);
            var model=CrownUnitModelRules.ForVisual(stats.VisualId);
            if(fatal && e.SuppressHitReaction && (e.HitPresentation&CrownHitPresentationOptions.KeepPosition)!=0)
                return new HitReaction(null,default,Math.Max(DeathSoundDelay,FeedbackSeconds),true,model,keepIdle:true);
            bool dedicated=fatal && !string.IsNullOrEmpty(model.DeathGroup);
            var configuredReaction=ReactionShader(e,source);
            float elemental=configuredReaction is { ReactionSeconds: >0 }?configuredReaction.ReactionSeconds:ElementalReactionSeconds(e.HitType);
            if(!dedicated && (e.HitType is CrownHitType.FrostHeavy or CrownHitType.LightningHeavy))
                return new HitReaction(null,default,elemental,fatal,model,keepIdle:true);
            bool echoOnly=!dedicated && string.IsNullOrEmpty(model.HitGroup);
            var animation=component.Animations.Event(component,dedicated?"Death":echoOnly?"Idle":"Hit",stats.VisualId,e,stats.Hp);
            var styleClip=echoOnly?CrownAnimationRules.Presentation("Shared_NoHitReaction"):animation;
            var style=Style(component,styleClip,e,target,source);
            float duration=dedicated?Math.Max(animation.Duration,style.Duration):echoOnly?styleClip.Duration:PoseDuration(component,animation,e,target,source);
            if(!dedicated && elemental>0)
            {
                duration=IsCenteredFireblast(e) && !echoOnly?Math.Max(elemental,animation.Duration):elemental;
                if(!style.Motion.Enabled)
                    style.Motion=Style(component,CrownAnimationRules.Presentation("Shared_NoHitReaction"),e,target,source).Motion;
                if(style.Motion.Enabled)
                {
                    float scale=duration/Math.Max(.001f,style.Motion.Delay+style.Motion.Duration);
                    style.Motion.Delay*=scale;style.Motion.Duration*=scale;
                }
            }
            if((e.HitPresentation&CrownHitPresentationOptions.KeepPosition)!=0)style.Motion=default;
            return new HitReaction(animation,style,fatal?Math.Max(duration,DeathSoundDelay):duration,fatal,model,echoOnly && elemental==0,dedicated);
        }
        private static float ReactionSeconds(CrownBattleComponent component,CrownBattleEvent e)
        {
            float duration=FeedbackSeconds;
            var source=component.VisualUnits.Find(u=>u.Id==e.Actor)??component.State.Units.Find(u=>u.Id==e.Actor);
            if(source!=null && DewHealingStyle(e) is { } dew)
            {
                var healingClip=component.Animations.Event(component,dew.ImpactAnimationGroupId,CrownBoardRules.UnitData(source).VisualId,e);
                return Math.Max(DewSurfaceSeconds,
                    Math.Max(DewFeedbackDelay+FeedbackSeconds,Math.Max(healingClip.ImpactDuration,dew.ReactionShader?.Duration??0)));
            }
            if(source!=null && CrownProjectileSystem.IsAttack(e))
            {
                var sourceStats=CrownBoardRules.UnitData(source);
                string group=CrownAnimationRules.AttackDefinition(e,sourceStats).ImpactAnimationGroupId;
                if(!string.IsNullOrEmpty(group))duration=Math.Max(duration,component.Animations.Event(component,group,sourceStats.VisualId,e).ImpactDuration);
            }
            var configuredReaction=ReactionShader(e,source);
            if(configuredReaction!=null)duration=Math.Max(duration,configuredReaction.Duration);
            var target=component.VisualUnits.Find(u=>u.Id==e.Target)??component.State.Units.Find(u=>u.Id==e.Target);
            var resolved=ResolveHitReaction(component,e,target,source);
            if(!resolved.Enabled)return duration;
            var clip=resolved.Animation;
            float reaction=Math.Max(resolved.Duration,configuredReaction is { Duration: >0 }?configuredReaction.Duration:ElementalEffectSeconds(e.HitType));
            if(IsMultiStrike(e) && !resolved.DedicatedDeath && ElementalReactionSeconds(e.HitType)==0)
            {
                ReactionWindow(component,e,out float first,out _);
                float at=first;
                for(int n=0;n<component.ScatterEventIndices.Count;n++)
                    if(component.PresentationEvents[component.ScatterEventIndices[n]].StrikeIndex==e.StrikeIndex)at=ScatterImpactAt(component,n);
                reaction=CrownAttackTimeline.RemainingReaction(clip.PoseSeconds(0),reaction,first,at);
            }
            return CrownAttackTimeline.ReactionSpan(reaction,duration);
        }
        public static float Duration(CrownBattleComponent component,CrownBattleEvent e)
        {
            if(!string.IsNullOrEmpty(e.DewHealingStyleId))return DewContactSeconds+ReactionSeconds(component,e);
            if(e.Kind==CrownMythicRitualRules.StartedKind)return 0;
            if(e.Kind==CrownMythicRitualRules.InterruptedKind)return CrownMythicRitualRules.InterruptSeconds;
            if(e.Kind==ChargeContactKind)
            {
                for(int i=component.PresentationIndex+1,end=AreaBatchEnd(component,e);i<end;i++)
                {
                    var result=component.PresentationEvents[i];
                    if(result.Target==e.Actor && IsFatalImpact(result))
                        return Math.Max(ChargeContactSeconds,ReactionSeconds(component,result));
                }
                return ChargeContactSeconds;
            }
            if(e.Kind=="移动" && e.SubjectId==ChargeRunGroup)return e.ActionDuration;
            if(e.AreaFlightSeconds>0)
            {
                var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);
                float pose=actor==null?0:component.Animations.Event(component,e.SubjectId,CrownBoardRules.UnitData(actor).VisualId,e).Duration;
                return Math.Max(pose,e.AreaFlightSeconds+SharedReactionSeconds(component,e));
            }
            if(e.Kind==CrownSkillTossRules.FlightKind && e.HasDisplacement)return CrownSkillTossRules.FlightSeconds;
            if(e.SpellEventCount>0)return SpellSpan(component,e);
            if(e.Kind=="死亡")return 0; // Bookkeeping only; its damage event owns the complete reaction.
            if(e.Kind==UnitOverlayEventKind)
            {
                var unit=component.VisualUnits.Find(u=>u.Id==e.Actor);
                return PoseDuration(component,CrownAnimationRules.UnitOverlay(e.SubjectId),e,unit,unit);
            }
            if(e.HasDisplacement)
            {
                if(e.Kind=="技能动画" && !string.IsNullOrEmpty(e.SubjectId))
                {
                    var owner=component.VisualUnits.Find(u=>u.Id==e.Actor);
                    var other=component.VisualUnits.Find(u=>u.Id==e.Target);
                    if(owner!=null)
                    {
                        var clip=component.Animations.Event(component,e.SubjectId,CrownBoardRules.UnitData(owner).VisualId,e);
                        float duration=Math.Max(clip.Duration,Style(component,clip,e,owner,other).Duration);
                        var impact=DisplacementImpact(component,e);
                        return impact.HasValue?Math.Max(duration,ReactionSeconds(component,impact.Value)):duration;
                    }
                }
                return .9f;
            }
            if(e.Kind=="占领进度")return CaptureProgressSeconds;
            if(e.Kind=="占领完成")return CaptureDropAt(component)+CaptureFlagDropSeconds+TerritoryStepSeconds;
            if(e.Kind=="持续施法")return 0;
            if(e.Area!=null && e.Kind=="区域爆炸")
            {
                float duration=CrownDelayedAreaPresentation.CameraSeconds(component)+component.Animations.AreaBurst(component,e).Duration;
                float impact=CrownDelayedAreaPresentation.ImpactAt(component,e);
                for(int i=component.PresentationIndex+1,end=AreaBatchEnd(component,e);i<end;i++)
                {
                    var result=component.PresentationEvents[i];
                    if(result.Kind!="死亡")duration=Math.Max(duration,impact+ReactionSeconds(component,result));
                }
                return duration;
            }
            if(e.Kind is "区域伤害" or "疆域伤害" || e.Kind=="SP恢复" && e.AreaResultCount>0)return SharedReactionSeconds(component,e);
            if(e.Area!=null)return
                e.Kind=="区域注入"?(CrownDelayedAreaPresentation.ConcurrentInjection(component,e).HasValue?0:Math.Max(.65f,CrownDelayedAreaPresentation.Injection(e.Area).Duration)):.65f;
            if(e.Kind=="区域治疗")return FeedbackSeconds;
            if(e.Pose.Enabled)
            {
                float feedback=e.ChainBlast?SharedReactionSeconds(component,e):ReactionSeconds(component,e);
                float span=Math.Max(e.ActionDuration,e.FixedImpactTime+feedback);
                var owner=component.VisualUnits.Find(u=>u.Id==e.Actor);
                var other=component.VisualUnits.Find(u=>u.Id==e.Target);
                if(owner!=null && CrownProjectileSystem.IsAttack(e))
                {
                    span=Math.Max(span,PoseDuration(component,CrownAnimationRules.Action(component,e,owner),e,owner,other));
                    if(other!=null && e.HpLoss+e.ShieldLoss+e.TemporaryShieldLoss>0)
                        span=Math.Max(span,e.FixedImpactTime+ReactionSeconds(component,e));
                }
                return span;
            }
            if(CrownSettlementPresentation.IsAnimated(e))
            {
                var definition=CrownBoardRules.Map(component.State).Buildings.Find(b=>b.Id==e.Settlement?.BuildingId)
                    ??throw new InvalidOperationException("Missing settlement presentation definition");
                return CrownSettlementPresentation.Duration(e,definition);
            }
            if(e.Kind=="技能动画")
            {
                if(string.IsNullOrEmpty(e.SubjectId))return 0;
                var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);
                float duration=actor==null?.38f:PoseDuration(component,component.Animations.Event(component,e.SubjectId,CrownBoardRules.UnitData(actor).VisualId,e),e,actor,component.VisualUnits.Find(u=>u.Id==e.Target));
                var injection=CrownDelayedAreaPresentation.ConcurrentInjection(component,e);
                return injection.HasValue?Math.Max(duration,CrownDelayedAreaPresentation.Injection(injection.Value.Area).Duration):duration;
            }
            if(e.Kind is "召唤" or "召唤完成" or "撤离")
            {
                var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);
                var entrance=CrownAnimationRules.SummonEntrance(component,e,actor);
                if(entrance!=null && !string.IsNullOrEmpty(e.SubjectId) && DataApi.GetData<CrownMythicRitualCsvData>(e.SubjectId)!=null)return entrance.Duration;
                if(entrance!=null)return PoseDuration(component,entrance,e,actor,actor);
                var clip=CrownAnimationRules.OptionalEvent(component,e.Kind=="撤离"?"Departure":"Spawn",actor,e);
                return clip?.Duration??.38f;
            }
            if(e.IsBuildingAttack)return ImpactAt(component,e)+SharedReactionSeconds(component,e);
            var attack=CrownProjectileSystem.Animation(component,e);
            if(attack!=null)
            {
                float feedback=SharedReactionSeconds(component,e);
                float impact=ImpactAt(component,e);
                float actorDuration=component.Projectile.ReturnsToCaster?Math.Max(attack.Duration,attack.ContactTime+2*component.Projectile.FlightSeconds):attack.Duration;
                var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);
                if(actor!=null)
                {
                    var clip=CrownAnimationRules.Action(component,e,actor);
                    actorDuration=PoseDuration(component,clip,e,actor,component.VisualUnits.Find(u=>u.Id==e.Target));
                    if(component.Projectile.ReturnsToCaster)actorDuration=Math.Max(actorDuration,attack.ContactTime+2*component.Projectile.FlightSeconds);
                }
                if(e.ChainIndex>1)actorDuration=0;
                return CrownAttackTimeline.ActionEnd(actorDuration,impact,feedback);
            }
            if(e.Kind=="主城升级"&&HasWholeHeadquarters(component.State,e))
            {var clip=CrownWholeSettlementRules.HeadquartersClip(component.State,e);return clip==null?0:clip.Duration+CrownAnimationRules.Presentation("Upgrade-Fireworks").Duration;}
            return e.Kind=="村庄庆典"?CrownAnimationRules.Presentation("Upgrade-Fireworks").Duration:e.Kind=="主城升级"?UpgradeConfiguration(component.State,e).UpgradeDuration+CrownAnimationRules.Presentation("Upgrade-Fireworks").Duration:e.Kind=="移动"?1/MovementPoses(component,e).MovementSpeed:CrownProjectileSystem.IsAttack(e)?FeedbackSeconds:.38f;
        }
        public static bool HasWholeHeadquarters(CrownBattleState state,CrownBattleEvent entry)
        {
            var map=CrownBoardRules.Map(state);var building=map.Buildings.Find(x=>x.Headquarters&&x.Anchor.Equals(entry.Cell));
            return building!=null&&CrownSettlementLayoutCsvData.Find(map.Id,building.TemplateId)!=null;
        }
        // Authored actions retain their complete timeline.
        public static float ImpactAt(CrownBattleComponent component,CrownBattleEvent e)
        {
            if(!string.IsNullOrEmpty(e.DewHealingStyleId))return DewContactSeconds;
            if(e.IsBuildingAttack)
            {
                CrownProjectileSystem.Prepare(component,e,null);
                return component.Projectile.FlightSeconds;
            }
            if(e.Kind==ChargeContactKind)return 0;
            if(e.AreaFlightSeconds>0)return e.AreaFlightSeconds;
            if(e.Kind is "死亡" or "区域伤害" or "疆域伤害" || e.Kind==UnitOverlayEventKind || e.Kind=="SP恢复" && e.AreaResultCount>0)return 0;
            if(e.HasDisplacement)return Duration(component,e);
            if(e.Kind=="占领进度")return Duration(component,e);
            if(e.Kind=="占领完成")return CaptureDropAt(component)+CaptureFlagDropSeconds;
            if(e.Kind=="区域爆炸" && e.Area!=null)return CrownDelayedAreaPresentation.ImpactAt(component,e);
            if(e.Pose.Enabled)return e.FixedImpactTime;
            if(CrownSettlementPresentation.IsAnimated(e))return Duration(component,e);
            if(e.Kind=="技能动画" && !string.IsNullOrEmpty(e.SubjectId))
            {
                var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);
                if(actor!=null)
                {
                    var clip=component.Animations.Event(component,e.SubjectId,CrownBoardRules.UnitData(actor).VisualId,e);
                    return 0;
                }
            }
            var attack=CrownProjectileSystem.Animation(component,e);
            if(attack!=null)
            {
                CrownProjectileSystem.Prepare(component,e,attack);
                float release=component.Projectile.HasProjectile?component.Projectile.ReleaseTime:attack.ContactTime;
                return CrownAttackTimeline.ImpactAt(release,component.Projectile.FlightSeconds);
            }
            return e.Kind=="主城升级"?(HasWholeHeadquarters(component.State,e)?CrownWholeSettlementRules.HeadquartersClip(component.State,e)?.Duration??0:UpgradeConfiguration(component.State,e).UpgradeDuration):CrownProjectileSystem.IsAttack(e)?0:Duration(component,e)*.55f;
        }
        public static float ScatterImpactAt(CrownBattleComponent component,int stoneIndex)
        {
            var stone=component.ScatterProjectiles[stoneIndex];
            var fixedEvent=component.PresentationEvents[component.ScatterEventIndices[stoneIndex]];
            if(fixedEvent.Pose.Enabled)return fixedEvent.FixedImpactTime;
            if(fixedEvent.ChainIndex>1 || stone.HasProjectile)return CrownAttackTimeline.ImpactAt(stone.ReleaseTime,stone.FlightSeconds);
            return CrownAttackTimeline.ImpactAt(ImpactAt(component,fixedEvent),IsMultiStrike(fixedEvent)?StrikeDelay(fixedEvent):0);
        }
        public static float ScatterDuration(CrownBattleComponent component,int stoneIndex)
        {
            var e=component.PresentationEvents[component.ScatterEventIndices[stoneIndex]];
            float feedback=e.Kind=="散射落空"?.35f:ReactionSeconds(component,e);
            var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);
            float actorDuration=actor==null?0:PoseDuration(component,CrownAnimationRules.Action(component,e,actor),e,actor,component.VisualUnits.Find(u=>u.Id==e.Target));
            var flight=component.ScatterProjectiles[stoneIndex];
            if(flight.Beam)feedback=Math.Max(feedback,flight.BeamHoldSeconds);
            if(flight.ReturnsToCaster)actorDuration=Math.Max(actorDuration,2*flight.FlightSeconds);
            return CrownAttackTimeline.ActionEnd(Math.Max(e.ActionDuration,actorDuration+(IsMultiStrike(e)?StrikeDelay(e):0)),
                ScatterImpactAt(component,stoneIndex),feedback);
        }
        private static void Apply(CrownBattleComponent component,CrownBattleEvent e,bool complete)
            =>Apply(component,e,complete,component.PresentationIndex);
        private static void Apply(CrownBattleComponent component,CrownBattleEvent e,bool complete,int eventIndex)
            =>Apply(component,e,complete,eventIndex,true);
        private static void Apply(CrownBattleComponent component,CrownBattleEvent e,bool complete,int eventIndex,bool knowledge)
        {
            var target=component.VisualUnits.Find(u=>u.Id==e.Target);
            if(target!=null && (e.Kind is "攻击" or "反击" or "散射" or "区域伤害") &&
                (e.HitPresentation&CrownHitPresentationOptions.KeepFacing)==0 &&
                e.KnowledgeCaptured && (e.TargetMask&(1<<CrownObserver.Player(component.State)))!=0)
                target.FacingLeft=e.TargetFacingLeft;
            if(target!=null && IsBurningTick(e) && complete)
            {
                int index=target.Buffs.FindIndex(buff=>buff.Kind==CrownBuffKind.Burning);
                if(index>=0)
                {
                    var burning=target.Buffs[index];
                    if(--burning.Stacks<=0)target.Buffs.RemoveAt(index);
                    else target.Buffs[index]=burning;
                }
            }
            if(target!=null && (e.HitPresentation&CrownHitPresentationOptions.DispelBurning)!=0)
                CrownBuffRules.DispelBurning(target);
            if(e.HasDisplacement && target!=null)target.Cell=e.Cell;
            if(e.Kind=="SP恢复" && target!=null)target.Sp=e.SpAfter;
            if((e.Kind is "临时护盾" or "临时护盾到期") && target!=null){target.TemporaryShield=e.TemporaryShieldAfter;target.PhysicalBarrier=e.PhysicalBarrierAfter;target.MagicalBarrier=e.MagicalBarrierAfter;}
            if(e.Kind=="移动" && complete)
            {
                component.CompletedMoveSeconds+=Duration(component,e);
                var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);
                if(actor!=null){actor.Cell=e.Cell;CrownMovementPresentation.End(actor,actor.MovementPresentationOperation);}
            }
            if(e.Kind is "区域伤害" or "区域治疗" or "疆域伤害" || e.Kind=="攻击" || e.Kind=="反击" || e.Kind=="散射" || e.Kind=="治疗")
            {
                if(target!=null){target.Hp=e.HpAfter;target.Shield=e.ShieldAfter;if(e.Kind!="治疗" && e.Kind!="区域治疗"){target.TemporaryShield=e.TemporaryShieldAfter;target.PhysicalBarrier=e.PhysicalBarrierAfter;target.MagicalBarrier=e.MagicalBarrierAfter;}}
                if(target!=null && target.Hp>0 && e.FrozenUntilOwnTurn>0)
                    CrownBuffRules.SetFrozenExpiry(target,e.FrozenUntilOwnTurn);
            }
            if((e.Kind=="撤离" || IsFatalImpact(e)) && complete && target!=null){component.VisualUnits.Remove(target);target.CollectToPool();}
            if(knowledge && (complete || e.Kind!="占领进度" && e.Kind!="移动" && e.Kind!="死亡" && !CrownSettlementPresentation.IsAnimated(e)))
                ApplyEventKnowledge(component,e,eventIndex);
            if(e.Kind=="占领完成" && (!component.ImpactShown || component.PresentationWasSkipped))
            {
                var definition=CrownBoardRules.Map(component.State).Buildings.Find(b=>b.Id==e.SubjectId);
                if(definition!=null)
                {
                    CrownTerritoryListener.Flush(component,definition);
                    if(component.VisualKnowledge!=null)CrownTerritoryRules.FlushDirty(component.VisualKnowledge.State,definition);
                    if(!component.PresentationWasSkipped)
                    {
                        if(component.CaptureFlagLanded.Value.Equals(e))component.CaptureFlagLanded.SetDirty();
                        else component.CaptureFlagLanded.SetValue(e);
                    }
                }
            }
        }
        private static void ApplyEventKnowledge(CrownBattleComponent component,CrownBattleEvent e,int eventIndex)
        {
            if(eventIndex+1<component.KnowledgeFrames.Count)
            {
                var frame=component.KnowledgeFrames[eventIndex+1];ApplyKnowledge(component,frame);
                var actor=component.VisualUnits.Find(u=>u.Id==frame.Actor);
                if(actor!=null && e.Kind!="攻击" && e.Kind!="反击" && e.Kind!="散射")
                {
                    actor.Cell=frame.ActorCell;actor.CaptureProgress=frame.CaptureProgress;actor.CaptureBuilding=frame.CaptureBuilding;
                    actor.Acted=frame.Acted;actor.Moved=frame.Moved;actor.TemporaryArmor=frame.TemporaryArmor;actor.TemporaryMove=frame.TemporaryMove;
                    if(e.Kind=="技能动画")actor.MovementSpent=frame.MovementSpent;
                }
            }
        }
        private static void ApplyKnowledge(CrownBattleComponent component,KnowledgeFrame frame)
        {
            if(component.VisualKnowledge!=null && component.VisualKnowledge.Revision>frame.Revision)return;
            if(component.VisualKnowledge!=null && component.VisualKnowledge!=frame)
                CrownTerritoryRules.CopyCommitted(component.VisualKnowledge.State,frame.State);
            component.VisualKnowledge=frame;
            int index=component.PresentationIndex;
            int areaEnd=index<component.PresentationEvents.Count?AreaBatchEnd(component,component.PresentationEvents[index]):index;
            for(int p=0;p<component.VisualVisible.Length;p++)
            {
                component.VisualVisible[p].Clear();component.VisualVisible[p].UnionWith(frame.Visible[p]);
                // Participants of this exchange remain visible until the whole action ends.
                int visibleThrough=component.ScatterEventIndices.Count>1?component.ScatterEndIndex-1:Math.Max(Math.Max(component.PresentationIndex,TerritoryBatchEnd(component)-1),areaEnd-1);
                for(int i=0;i<=visibleThrough && i<component.PresentationEvents.Count;i++)
                {
                    var prior=component.PresentationEvents[i];
                    bool areaParticipant=i>=component.PresentationIndex && i<areaEnd;
                    if(!areaParticipant && prior.Kind!="攻击" && prior.Kind!="反击" && prior.Kind!="散射" && prior.Kind!="遭遇阻挡")continue;
                    if((prior.ActorMask&(1<<p))!=0)component.VisualVisible[p].Add(prior.Actor);
                    if((prior.TargetMask&(1<<p))!=0)component.VisualVisible[p].Add(prior.Target);
                }
                foreach(var other in component.Presentations)
                {
                    if(other==component.CurrentPresentation)continue;
                    int through=other.ScatterEventIndices.Count>1?other.ScatterEndIndex-1:other.PresentationIndex;
                    if(through<other.Events.Count && other.Events[through].Kind=="疆域伤害")
                        while(through+1<other.Events.Count && other.Events[through+1].Kind is "疆域伤害" or "死亡")through++;
                    for(int i=0;i<=through && i<other.Events.Count;i++)
                    {
                        var prior=other.Events[i];
                        if((prior.ActorMask&(1<<p))!=0)component.VisualVisible[p].Add(prior.Actor);
                        if((prior.TargetMask&(1<<p))!=0)component.VisualVisible[p].Add(prior.Target);
                    }
                }
            }
        }
        private static void ShowResult(CrownBattleComponent component)
        {
            if(component.KnowledgeFrames.Count!=component.PresentationEvents.Count+2)return;
            ApplyKnowledge(component,component.KnowledgeFrames[component.KnowledgeFrames.Count-1]);
            foreach(var unit in component.VisualUnits)
            {
                if(!component.PresentationEvents.Exists(e=>e.Actor==unit.Id || e.Target==unit.Id))continue;
                var final=component.State.Units.Find(u=>u.Id==unit.Id);if(final==null)continue;
                unit.Acted=final.Acted;unit.Moved=final.Moved;unit.MovementSpent=final.MovementSpent;unit.Healed=final.Healed;unit.Buffs.Clear();unit.Buffs.AddRange(final.Buffs);
                unit.Sp=final.Sp;unit.TemporaryShield=final.TemporaryShield;unit.PhysicalBarrier=final.PhysicalBarrier;unit.MagicalBarrier=final.MagicalBarrier;unit.TemporaryShieldExpiresOnOwnTurn=final.TemporaryShieldExpiresOnOwnTurn;
                unit.FormationShieldRemaining=final.FormationShieldRemaining;unit.FormationShieldGrantedTurn=final.FormationShieldGrantedTurn;
                unit.CaptureProgress=final.CaptureProgress;unit.CaptureBuilding=final.CaptureBuilding;
                unit.TemporaryArmor=final.TemporaryArmor;unit.TemporaryMove=final.TemporaryMove;
            }
        }
        public static void Tick(CrownBattleComponent component,float seconds,bool skip)
        {
            if(component==null || component.TurnBannerPending)return;
            if(component.Presentations.Count==0){TickCurrent(component,seconds,skip);return;}
            CrownActionScheduling.Seal(component);
            for(int i=0;i<component.Presentations.Count;)
            {
                var track=component.Presentations[i];component.CurrentPresentation=track;
                if(!CrownActionScheduling.CanPresent(component,track)){i++;continue;}
                TickCurrent(component,seconds,skip);
                if(i<component.Presentations.Count && component.Presentations[i]==track)i++;
            }
            component.CurrentPresentation=component.Presentations.Count>0?component.Presentations[0]:null;
        }
        // Environmental losses are committed in one contiguous batch, including their death entries.
        public static int TerritoryBatchEnd(CrownBattleComponent component)
        {
            int end=component.PresentationIndex;
            if(end>=component.PresentationEvents.Count || component.PresentationEvents[end].Kind!="疆域伤害")return end;
            while(end<component.PresentationEvents.Count && component.PresentationEvents[end].Kind is "疆域伤害" or "死亡")end++;
            return end;
        }
        public static int AreaBatchEnd(CrownBattleComponent component,CrownBattleEvent e)
        {
            if(e.Kind=="区域爆炸" && e.Area!=null)return CrownDelayedAreaPresentation.BurstBatchEnd(component);
            int index=component.PresentationIndex;
            if(e.AreaResultCount<=0)return index;
            return index+1+Math.Min(e.AreaResultCount,component.PresentationEvents.Count-index-1);
        }

        private static float SharedReactionSeconds(CrownBattleComponent component,CrownBattleEvent e)
        {
            float duration=ReactionSeconds(component,e);
            float delay=e.ChainBlast?CrownChainBlast.HitDelay:0;
            if(e.ChainBlast)duration=Math.Max(duration,CrownChainBlast.VisualDuration);
            for(int i=component.PresentationIndex+1,end=AreaBatchEnd(component,e);i<end;i++)
            {
                var result=component.PresentationEvents[i];
                if(IsDamage(result) || result.Kind=="治疗")duration=Math.Max(duration,delay+ReactionSeconds(component,result));
            }
            return duration;
        }

        internal static bool IsLatestImpact(CrownBattleComponent component,int index,float impact,float seconds)
        {
            if(seconds<impact)return false;
            var indices=component.ScatterEventIndices;
            int target=component.PresentationEvents[indices[index]].Target;
            for(int other=0;other<indices.Count;other++)
            {
                if(other==index || component.PresentationEvents[indices[other]].Target!=target)continue;
                float at=ScatterImpactAt(component,other);
                if(at<=seconds && (at>impact || at==impact && other>index))return false;
            }
            return true;
        }
        // A target displacement and its adjacent impact retain their journal entries but share one clock.
        public static CrownBattleEvent? DisplacementImpact(CrownBattleComponent component,CrownBattleEvent e)
        {
            if(e.Kind!="技能动画" || !e.HasDisplacement || e.Actor==e.Target)return null;
            int next=component.PresentationEvents.IndexOf(e)+1;
            if(next<=0 || next>=component.PresentationEvents.Count)return null;
            var impact=component.PresentationEvents[next];
            return impact.Kind=="区域伤害" && impact.Area==null && impact.Actor==e.Actor && impact.Target==e.Target
                ?impact:(CrownBattleEvent?)null;
        }
        private static void TickCurrent(CrownBattleComponent component,float seconds,bool skip)
        {
            var state=component?.State;
            if(state==null || state.Phase!=CrownPhase.Presenting)return;
            if(component.PresentationModalBlocked)return;
            if(component.CurrentPresentation!=null && !component.CurrentPresentation.Started)RevealParticipants(component);
            if(!skip && component.PresentationIndex<component.PresentationEvents.Count &&
                !component.Animations.PrepareCurrent(component,component.PresentationEvents[component.PresentationIndex]))return;
            int previous=component.PresentationIndex;
            float delta=Math.Max(0,seconds);
            component.PresentationTime+=delta;
            var track=component.Playback;
            if(track.ContinuingPose.Clip!=null)
            {
                track.ContinuingPose.Seconds+=delta;
                if(skip || track.ContinuingPose.Seconds>=track.ContinuingPose.Clip.ActionSettings.ConcurrentPoseSeconds)
                    track.ClearContinuingPose();
            }
            if(skip)
            {
                component.PresentationWasSkipped=true;
                // Consume the existing visual path so its final facing matches normal playback.
                while(component.PresentationIndex<component.PresentationEvents.Count)
                {
                    var current=component.PresentationEvents[component.PresentationIndex];BeginMovement(component,current);
                    component.NotifyPresentationEventCompleting(current);
                    Apply(component,current,true);component.PresentationIndex++;
                }
            }
            else
            {
                while(component.PresentationIndex<component.PresentationEvents.Count)
                {
                    var current=component.PresentationEvents[component.PresentationIndex];BeginMovement(component,current);
                    if(current.SpellEventCount>0)
                    {
                        if(!AdvanceSpellBeats(component,current))break;
                        if(component.PresentationIndex<component.PresentationEvents.Count &&
                            !component.Animations.PrepareCurrent(component,component.PresentationEvents[component.PresentationIndex]))break;
                        continue;
                    }
                    var displacementImpact=DisplacementImpact(component,current);
                    if(displacementImpact.HasValue)
                    {
                        float span=Duration(component,current);
                        if(!component.ImpactShown)
                        {
                            Apply(component,displacementImpact.Value,false,component.PresentationIndex+1);
                            component.ImpactShown=true;component.Changed.SetValue(component.Changed.Value+1);
                        }
                        if(component.PresentationTime<span)break;
                        for(int i=component.PresentationIndex;i<component.PresentationIndex+2;i++)
                        {component.NotifyPresentationEventCompleting(component.PresentationEvents[i]);Apply(component,component.PresentationEvents[i],true,i);}
                        component.PresentationTime-=span;component.PresentationIndex+=2;component.ImpactShown=false;
                        if(component.PresentationIndex==component.PresentationEvents.Count)ShowResult(component);
                        RevealParticipants(component);
                        if(component.PresentationIndex<component.PresentationEvents.Count && !component.Animations.PrepareCurrent(component,component.PresentationEvents[component.PresentationIndex]))break;
                        continue;
                    }
                    int areaEnd=AreaBatchEnd(component,current);
                    if(areaEnd>component.PresentationIndex)
                    {
                        int end=areaEnd;
                        float burstDuration=Duration(component,current);
                        if(CrownProjectileSystem.IsAttack(current))component.Projectile.Advance(component.PresentationTime);
                        float impactAt=ImpactAt(component,current);
                        int first=component.PresentationIndex;
                        if(!component.ImpactShown && component.PresentationTime>=impactAt)
                        {
                            for(int i=first,immediateEnd=current.ChainBlast?first+1:end;i<immediateEnd;i++)
                            {
                                var result=component.PresentationEvents[i];ApplyParticipantSnapshots(component,result);Apply(component,result,false,i);
                            }
                            component.ImpactShown=true;component.Changed.SetValue(component.Changed.Value+1);
                        }
                        if(current.ChainBlast && !track.AreaFollowupShown &&
                            component.PresentationTime>=CrownAttackTimeline.ReactionAt(impactAt,CrownChainBlast.HitDelay))
                        {
                            for(int i=first+1;i<end;i++)
                            {
                                var result=component.PresentationEvents[i];ApplyParticipantSnapshots(component,result);Apply(component,result,false,i);
                            }
                            track.AreaFollowupShown=true;component.Changed.SetValue(component.Changed.Value+1);
                        }
                        if(component.PresentationTime<burstDuration)break;
                        ContinueCastPose(component,current,burstDuration);
                        for(int i=component.PresentationIndex;i<end;i++)
                        {component.NotifyPresentationEventCompleting(component.PresentationEvents[i]);Apply(component,component.PresentationEvents[i],true,i);}
                        component.PresentationTime-=burstDuration;component.PresentationIndex=end;component.ImpactShown=false;track.AreaFollowupShown=false;
                        if(end==component.PresentationEvents.Count)ShowResult(component);
                        RevealParticipants(component);
                        if(end<component.PresentationEvents.Count && !component.Animations.PrepareCurrent(component,component.PresentationEvents[end]))break;
                        continue;
                    }
                    if(current.Kind=="疆域伤害")
                    {
                        int end=TerritoryBatchEnd(component);
                        if(!component.ImpactShown)
                        {
                            for(int i=component.PresentationIndex;i<end;i++)Apply(component,component.PresentationEvents[i],false,i);
                            component.ImpactShown=true;component.Changed.SetValue(component.Changed.Value+1);
                        }
                        float batchDuration=FeedbackSeconds;
                        for(int i=component.PresentationIndex;i<end;i++)
                            if(IsDamage(component.PresentationEvents[i]))batchDuration=Math.Max(batchDuration,ReactionSeconds(component,component.PresentationEvents[i]));
                        if(component.PresentationTime<batchDuration)break;
                        for(int i=component.PresentationIndex;i<end;i++)
                        {component.NotifyPresentationEventCompleting(component.PresentationEvents[i]);Apply(component,component.PresentationEvents[i],true,i);}
                        component.PresentationTime-=batchDuration;component.PresentationIndex=end;component.ImpactShown=false;
                        if(end==component.PresentationEvents.Count)ShowResult(component);
                        RevealParticipants(component);
                        if(end<component.PresentationEvents.Count && !component.Animations.PrepareCurrent(component,component.PresentationEvents[end]))break;
                        continue;
                    }
                    CrownProjectileSystem.Prepare(component,current,CrownProjectileSystem.Animation(component,current));
                    float duration=Duration(component,current);
                    if(component.ScatterEventIndices.Count>1 || component.ScatterEventIndices.Count==1 && current.Pose.Enabled)
                    {
                        bool changed=false;
                        for(int i=0;i<component.ScatterEventIndices.Count;i++)
                        {
                            int index=component.ScatterEventIndices[i];var stone=component.ScatterProjectiles[i];
                            duration=Math.Max(duration,ScatterDuration(component,i));
                            stone.Advance(component.PresentationTime);
                            if(!stone.ImpactApplied && component.PresentationTime>=ScatterImpactAt(component,i))
                            {
                                Apply(component,component.PresentationEvents[index],false,index,false);stone.ImpactApplied=true;changed=true;
                            }
                        }
                        component.Projectile.Advance(component.PresentationTime);
                        // Keep journal knowledge monotonic when later stones arrive before earlier ones.
                        for(int i=0;i<component.ScatterEventIndices.Count;i++)
                        {
                            int index=component.ScatterEventIndices[i];
                            if(!component.ScatterProjectiles[i].ImpactApplied)break;
                            int through=i+1<component.ScatterEventIndices.Count?component.ScatterEventIndices[i+1]-1:component.ScatterEndIndex-1;
                            while(component.ScatterKnowledgeIndex<=through)
                            {
                                int next=component.ScatterKnowledgeIndex++;
                                ApplyEventKnowledge(component,component.PresentationEvents[next],next);
                                if(component.PresentationEvents[next].Kind is "临时护盾" or "临时护盾到期")Apply(component,component.PresentationEvents[next],true,next,false);
                            }
                        }
                        if(changed)component.Changed.SetValue(component.Changed.Value+1);
                        if(component.PresentationTime<duration)break;
                        ContinueCastPose(component,current,duration);
                        for(int i=component.PresentationIndex;i<component.ScatterEndIndex;i++)
                        {component.NotifyPresentationEventCompleting(component.PresentationEvents[i]);Apply(component,component.PresentationEvents[i],true,i);}
                        component.PresentationTime-=duration;component.PresentationIndex=component.ScatterEndIndex;
                        component.ScatterEventIndices.Clear();component.ImpactShown=false;
                        if(component.PresentationIndex==component.PresentationEvents.Count)ShowResult(component);
                        RevealParticipants(component);
                        if(component.PresentationIndex<component.PresentationEvents.Count && !component.Animations.PrepareCurrent(component,component.PresentationEvents[component.PresentationIndex]))break;
                        continue;
                    }
                    component.Projectile.Advance(component.PresentationTime);
                    if(component.PresentationTime>=duration && current.Kind!="占领完成")component.NotifyPresentationEventCompleting(current);
                    if(component.PresentationTime>=ImpactAt(component,current) && (!component.Projectile.HasProjectile || component.Projectile.Arrived) && !component.ImpactShown)
                    {
                        Apply(component,current,false);component.ImpactShown=true;component.Changed.SetValue(component.Changed.Value+1);
                        // Allow the board to consume the landed flag's territory update before testing wave completion.
                        if(current.Kind=="占领完成" && component.Terrain!=null)
                        {component.PresentationTime=Math.Min(component.PresentationTime,ImpactAt(component,current));break;}
                    }
                    if(component.PresentationTime<duration)break;
                    // The map wave has a distance-dependent duration. Do not spill its wait time into the next event.
                    if(current.Kind=="占领完成" && component.Terrain?.Factions.IsTransitioning==true)
                    {component.PresentationTime=duration;break;}
                    if(current.Kind=="占领完成")component.NotifyPresentationEventCompleting(current);
                    ContinueCastPose(component,current,duration);
                    Apply(component,current,true);component.PresentationTime-=duration;component.PresentationIndex++;component.ImpactShown=false;
                    if(component.PresentationIndex==component.PresentationEvents.Count)ShowResult(component);
                    RevealParticipants(component);
                    if(component.PresentationIndex<component.PresentationEvents.Count && !component.Animations.PrepareCurrent(component,component.PresentationEvents[component.PresentationIndex]))break;
                }
            }
            if(component.PresentationIndex>=component.PresentationEvents.Count && (skip || component.PresentationTime>=.2f && track.ContinuingPose.Clip==null))
            {
                state.Phase=component.Presentations.Count>1?CrownPhase.Presenting:state.Winner==-2?state.PhaseAfterPresentation:CrownPhase.Finished;
                if(state.Phase!=CrownPhase.Presenting){state.PresentationPlayer=0;state.PhaseAfterPresentation=CrownPhase.Ready;}
                CrownResourceRules.UpdateObserver(state);
                UnityEngine.Debug.Log("[CrownFlow] presentation-complete revision="+state.Revision+" phase="+state.Phase+" player="+state.CurrentPlayer);
                if(state.Phase==CrownPhase.Finished)component.Commands.Clear();
                ClearSnapshot(component);
                component.NotifyPresentationCompleted();
                component.Changed.SetValue(component.Changed.Value+1);
            }
            if(previous!=component.PresentationIndex)component.Changed.SetValue(component.Changed.Value+1);
        }

        private static bool AdvanceSpellBeats(CrownBattleComponent battle,CrownBattleEvent first)
        {
            int start=battle.PresentationIndex,end=SpellEnd(battle,first);
            float duration=SpellSpan(battle,first);
            int i=start+battle.Playback.SpellAppliedEvents;
            for(;i<end;)
            {
                var beat=battle.PresentationEvents[i];
                if(battle.PresentationTime<SpellImpact(beat))break;
                do
                {
                    var entry=battle.PresentationEvents[i];
                    ApplyParticipantSnapshots(battle,entry);
                    Apply(battle,entry,false,i++);
                }
                while(i<end && battle.PresentationEvents[i].SpellBeat==0);
                var unit=battle.VisualUnits.Find(u=>u.Id==beat.Target);
                if(unit!=null && unit.Hp>0 && !string.IsNullOrEmpty(beat.SpellStatus.SourceId))
                    CrownBuffRules.StoreStatus(unit,beat.SpellStatus);
            }
            if(i-start!=battle.Playback.SpellAppliedEvents)
            {
                battle.Playback.SpellAppliedEvents=i-start;
                RevealParticipants(battle);
                battle.Changed.SetValue(battle.Changed.Value+1);
            }
            if(battle.PresentationTime<duration)return false;
            for(i=start;i<end;i++)
            {
                var entry=battle.PresentationEvents[i];
                battle.NotifyPresentationEventCompleting(entry);
                if(IsFatalImpact(entry))Apply(battle,entry,true,i,false);
            }
            battle.PresentationIndex=end;
            battle.PresentationTime-=duration;
            battle.Playback.SpellAppliedEvents=0;
            battle.ImpactShown=false;
            if(end==battle.PresentationEvents.Count)ShowResult(battle);
            RevealParticipants(battle);
            return true;
        }
    }
}
