using System.Collections.Generic;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    /// <summary>One committed action's presentation journal. Combat is still resolved once, on the main thread.</summary>
    public sealed class CrownPresentationTrack : PooledObject
    {
        public readonly List<CrownBattleEvent> Events=new();
        public readonly HashSet<int> Participants=new();
        public readonly List<CrownPresentation.KnowledgeFrame> KnowledgeFrames=new();
        public readonly CrownAnimationChoices Animations=new();
        public CrownActionPoseSample ContinuingPose;
        internal int ContinuingOverlayFrame;
        private FrameAnimationResourceScope continuingResources;
        internal void RetainPose(CrownActionPoseSample sample)
        {
            ClearContinuingPose();
            ContinuingPose=sample;
            if(!Animations.ResourcesEnabled)return;
            // Keep both sequences resident when the event's own resource scope advances.
            continuingResources=new FrameAnimationResourceScope();
            continuingResources.Request(sample.Clip);
            continuingResources.Request(sample.Style.Overlay.Animation);
        }
        internal void ClearContinuingPose()
        {
            continuingResources?.Dispose();continuingResources=null;ContinuingPose=default;ContinuingOverlayFrame=-1;
        }
        public readonly CrownProjectileFlight Projectile=new();
        public readonly CrownProjectileFlight[] ScatterProjectiles=new CrownProjectileFlight[CrownSettlementAttributeInfo.MaximumAttackCount];
        public CrownPresentationTrack(){for(int i=0;i<ScatterProjectiles.Length;i++)ScatterProjectiles[i]=new CrownProjectileFlight();}
        public readonly List<int> ScatterEventIndices=new();
        public int Revision=-1,PresentationIndex,ScatterEndIndex,ScatterKnowledgeIndex;
        public int MovingActor=-1,MovementEvent=-1;
        public float PresentationTime,CompletedMoveSeconds;
        public bool ImpactShown,Sealed,Exclusive,Started;
        internal bool AreaFollowupShown;
        internal int SpellAppliedEvents;
        internal readonly List<CrownChainBlast.Pulse> BlastPulses=new(CrownChainBlast.MaximumPulses);
        internal int BlastEvent=-1;
        internal uint BlastAudioMask;
        protected override void OnCollect()
        {
            ClearContinuingPose();
            Events.Clear();Participants.Clear();foreach(var frame in KnowledgeFrames)frame.CollectToPool();KnowledgeFrames.Clear();
            Animations.Clear();Animations.ResourcesEnabled=false;Projectile.Reset();foreach(var stone in ScatterProjectiles)stone.Reset();
            ScatterEventIndices.Clear();Revision=-1;PresentationIndex=ScatterEndIndex=ScatterKnowledgeIndex=0;
            MovingActor=MovementEvent=-1;PresentationTime=CompletedMoveSeconds=0;ImpactShown=Sealed=Exclusive=Started=false;
            AreaFollowupShown=false;SpellAppliedEvents=0;BlastPulses.Clear();BlastEvent=-1;BlastAudioMask=0;
        }
    }

    internal static class CrownChainBlast
    {
        internal const int Steps=CrownAttackTimeline.BlastSteps,MaximumPulses=1+4*Steps;
        internal const float HitDelay=CrownAttackTimeline.BlastHitDelay,Travel=CrownAttackTimeline.BlastTravelSeconds,
            Jitter=.5f,TimeScatter=CrownAttackTimeline.BlastTimeScatter,PulseDuration=CrownAttackTimeline.BlastPulseSeconds;
        internal static float VisualDuration=>CrownAttackTimeline.BlastVisualSpan(Travel,PulseDuration);
        private static readonly CrownCell[] Directions={new(1,0),new(-1,0),new(0,1),new(0,-1)};

        internal struct Pulse
        {
            internal CrownCell Cell;
            internal Vector2 Offset;
            internal float Time,Duration,Size,Variation;
        }

        internal static int BlockedDirections(CrownMapDefinition map,CrownUnitFootprint source,CrownCell center)
        {
            int mask=0;
            for(int i=0;i<Directions.Length;i++)
            {
                var cell=new CrownCell(center.X+Directions[i].X,center.Y+Directions[i].Y);
                if(!map.InBounds(cell) || source.Contains(cell))mask|=1<<i;
            }
            return mask;
        }

        internal static void Schedule(List<Pulse> pulses,CrownBattleEvent entry,int revision,int index)
        {
            pulses.Clear();
            int seed=unchecked(revision*486187739+index*16777619+entry.Actor*31+entry.StrikeIndex);
            var clock=new System.Random(seed^0x31415926);
            var position=new System.Random(seed^0x27D4EB2D);
            Vector2 Scatter()
            {
                float angle=(float)position.NextDouble()*Mathf.PI*2f;
                float radius=Mathf.Sqrt((float)position.NextDouble())*Jitter;
                return new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
            }
            var center=entry.ChainBlastCenter;
            pulses.Add(new Pulse{Cell=center,Offset=Scatter(),Duration=PulseDuration,Size=1,Variation=(float)position.NextDouble()});
            for(int direction=0;direction<Directions.Length;direction++)
            {
                var delta=Directions[direction];
                var cell=new CrownCell(center.X+delta.X,center.Y+delta.Y);
                bool blocked=(entry.ChainBlastBlockedDirections&(1<<direction))!=0;
                int first=pulses.Count;
                for(int step=1;step<=(blocked?1:Steps);step++)
                {
                    float progress=step/(float)Steps;
                    float nominal=Travel*progress;
                    float time=(float)CrownAttackTimeline.BlastPulseAt(nominal,clock.NextDouble());
                    bool arrives=step==Steps;
                    var origin=new Vector2(delta.X,-delta.Y)*(1.14f*progress);
                    pulses.Add(new Pulse{Cell=blocked?center:cell,Offset=origin+Scatter(),Time=time,
                        Duration=PulseDuration*(arrives?1:.65f),Size=arrives?.9f:.48f+progress*.28f,Variation=(float)position.NextDouble()});
                }
                // Keep every anchor in spatial order, with the sampled time values sorted within this branch.
                for(int i=first+1;i<pulses.Count;i++)
                    for(int j=i;j>first && pulses[j].Time<pulses[j-1].Time;j--)
                    {
                        var later=pulses[j-1];var earlier=pulses[j];
                        (later.Time,earlier.Time)=(earlier.Time,later.Time);
                        pulses[j-1]=later;pulses[j]=earlier;
                    }
            }
        }
    }

    /// <summary>Shared availability rules for human intents, AI planning and command execution.</summary>
    public static class CrownActionScheduling
    {
        private static readonly Unity.Profiling.ProfilerMarker sealPresentationMarker=new("HighLevelWar.Presentation.Seal");
        public static bool IsUnitAction(CrownAction action)=>action.Kind is CrownActionKind.Wait or CrownActionKind.Attack or CrownActionKind.Heal or CrownActionKind.Scatter or CrownActionKind.Skill or CrownActionKind.AttackSettlementDefense;
        public static bool HasPendingActions(CrownBattleComponent c)
            =>c.Commands.Count>0 || c.Movements.Count>0 || c.Presentations.Count>0 || c.State.Phase==CrownPhase.Presenting;
        public static bool CanSchedule(CrownBattleComponent c)
        {
            var s=c?.State;
            return s!=null && s.Winner==-2 && (s.Phase==CrownPhase.Ready ||
                s.Phase==CrownPhase.Presenting && s.PresentationPlayer==s.CurrentPlayer && s.PhaseAfterPresentation==CrownPhase.Ready);
        }
        public static bool UnitBusy(CrownBattleComponent c,int id)
        {
            if(id<=0)return false;
            if(c.MovementFor(id)!=null)return true;
            foreach(var move in c.Movements)
                if(move.Action.Kind is CrownActionKind.Attack or CrownActionKind.Heal && move.Action.Target==id)return true;
            foreach(var track in c.Presentations)
                foreach(var e in track.Sealed?track.Events:c.State.Events)
                    if(e.Actor==id || e.Target==id)return true;
            // Also support presentations created by the ordinary rules-only/editor entry.
            if(c.Presentations.Count==0 && c.State.Phase==CrownPhase.Presenting)
                foreach(var e in c.State.Events)if(e.Actor==id || e.Target==id)return true;
            return false;
        }
        public static bool CanStart(CrownBattleComponent c,CrownAction action)
        {
            if(!CanSchedule(c) || action.Player!=c.State.CurrentPlayer)return false;
            bool active=c.Movements.Count>0 || c.State.Phase==CrownPhase.Presenting;
            if(!IsUnitAction(action))return !active;
            foreach(var track in c.Presentations)if(track.Exclusive)return false;
            if(action.SequentialIntent && active || UnitBusy(c,action.Unit))return false;
            if(action.Kind is CrownActionKind.Attack or CrownActionKind.Heal)
            {
                if(UnitBusy(c,action.Target))return false;
                // An incoming move-then-attack already reserves its target for its follow-up.
                foreach(var move in c.Movements)
                    if(move.Action.Kind is CrownActionKind.Attack or CrownActionKind.Heal && move.Action.Target==action.Target)return false;
            }
            if(action.Kind==CrownActionKind.Scatter)
            {
                var map=CrownBoardRules.Map(c.State);var center=new CrownCell(action.Target%map.Width,action.Target/map.Width);
                var area=new CrownUnitFootprint(new CrownCell(center.X-1,center.Y+1),3,3);
                foreach(var unit in c.VisualSnapshot?c.VisualUnits:c.State.Units)
                    if(CrownBoardRules.Footprint(unit).Overlaps(area) && UnitBusy(c,unit.Id))return false;
            }
            if(action.Kind==CrownActionKind.Skill && active)
            {
                var actor=c.State.Units.Find(u=>u.Id==action.Unit);var skill=DataApi.GetData<CrownSkillCsvData>(action.SkillId);
                if(actor==null || skill==null || UnitBusy(c,action.Target))return false;
                if(!string.IsNullOrEmpty(skill.PreviewTargetTask))
                {
                    var preview=CrownSkillRules.PreviewTargets(c.State,actor,skill,c.State.Units.Find(u=>u.Id==action.Target),action.Destination);
                    try
                    {
                        if(preview.Problem!=null)return false;
                        foreach(var cell in preview.TargetCells)
                            foreach(var unit in c.VisualSnapshot?c.VisualUnits:c.State.Units)
                                if(CrownBoardRules.Footprint(unit).Contains(cell) && UnitBusy(c,unit.Id))return false;
                    }
                    finally{preview.CollectToPool();}
                }
                else
                {
                    var grid=CrownSkillRules.QueryCells(c.State,actor,skill,action.Destination);
                    try
                    {
                        if(grid.TargetType==ECrownSkillTarget.Cell)
                            foreach(var cell in grid.HintCells)
                                foreach(var unit in c.VisualSnapshot?c.VisualUnits:c.State.Units)
                                    if(CrownBoardRules.Footprint(unit).Contains(cell) && UnitBusy(c,unit.Id))return false;
                    }
                    finally{grid.CollectToPool();}
                }
            }
            return true;
        }
        public static bool CanPresent(CrownBattleComponent c,CrownPresentationTrack track)
        {
            if(c.TurnBannerPending)return false;
            foreach(var move in c.Movements)if(track.Participants.Contains(move.Action.Unit))return false;
            // Secondary effects (for example kill-triggered healing) are known after
            // the ordinary rules commit. Their shared participants retain event order.
            foreach(var earlier in c.Presentations)
            {
                if(earlier==track)return true;
                if(earlier.Exclusive || earlier.Participants.Overlaps(track.Participants))return false;
            }
            return true;
        }
        public static void Seal(CrownBattleComponent c)
        {
            using var profile=sealPresentationMarker.Auto();
            var track=c.CurrentPresentation;if(track==null || track.Sealed)return;
            track.Events.AddRange(c.State.Events);track.Revision=c.State.Revision;track.Sealed=true;
            foreach(var e in track.Events){if(e.Actor>0)track.Participants.Add(e.Actor);if(e.Target>0)track.Participants.Add(e.Target);}
            c.SchedulingVersion++;
        }
    }
}
