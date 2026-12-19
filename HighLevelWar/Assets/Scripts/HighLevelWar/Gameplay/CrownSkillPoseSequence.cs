using System;
using BbxCommon;

namespace HighLevelWar
{
    [Serializable]
    public struct CrownPoseRecovery
    {
        public string Group,TaskKey,Parameters;
        public float Seconds;
        public void Validate()
        {
            if(!CrownUnitPoses.PositiveFinite(Seconds) || string.IsNullOrWhiteSpace(Group) || string.IsNullOrWhiteSpace(TaskKey) ||
                !TaskBlackboardInjection.TryParse(Parameters,out _,out _))
                throw new InvalidOperationException("Invalid pose recovery declaration");
        }
    }

    [Serializable]
    public struct CrownActionPose
    {
        public string AnimationGroup;
        public int Frame;
        public float Seconds;
        public bool FacingLeft;
        public CrownPoseRecovery Recovery;
        public bool Enabled=>!string.IsNullOrEmpty(AnimationGroup);
        public void Validate()
        {
            if(!Enabled || Frame<0 || !CrownUnitPoses.PositiveFinite(Seconds))throw new InvalidOperationException("Invalid action pose declaration");
            Recovery.Validate();
        }
    }

    public struct CrownSkillPoseStep
    {
        public CrownCell Cell;
        public CrownActionPose Pose;
        public int? AlternateFrame;
    }

    public struct CrownActionPoseSample
    {
        public CrownBattleEvent Event;
        public CrownAnimationData Clip;
        public int Frame;
        public float Seconds;
        public bool Recovery;
        internal float GroupMotionOffset;
        public float MotionTime=>Seconds+GroupMotionOffset;
        public CrownAnimationPresentationStyle Style;
    }

    public static partial class CrownPresentation
    {
        // Preserve the visual sample before advancing releases the current event's animation leases.
        private static void ContinueCastPose(CrownBattleComponent battle,CrownBattleEvent entry,float eventDuration)
        {
            bool skill=entry.Kind==CrownEventKind.SkillAnimation && !string.IsNullOrEmpty(entry.SubjectId);
            if(!skill && !CrownProjectileSystem.IsAttack(entry) || entry.Pose.Enabled || entry.ChainIndex>1)return;
            var actor=battle.VisualUnits.Find(u=>u.Id==entry.Actor);
            if(actor==null)return;
            var clip=skill?battle.Animations.Event(battle,entry.SubjectId,CrownBoardRules.UnitData(actor).VisualId,entry):
                CrownAnimationRules.Action(battle,entry,actor);
            if(battle.PresentationTime>=clip.ActionSettings.ConcurrentPoseSeconds)return;
            var target=battle.VisualUnits.Find(u=>u.Id==entry.Target);
            var style=Style(battle,clip,entry,actor,target);
            battle.Playback.RetainPose(new CrownActionPoseSample{Event=entry,Clip=clip,Frame=style.HasFrame?style.Frame:0,
                Seconds=battle.PresentationTime,Style=style});
            if(style.Overlay.Sample(Math.Max(0,eventDuration-.00001f),out var local))
                battle.Playback.ContinuingOverlayFrame=style.Overlay.Animation.FrameAt(local);
        }

        public static CrownActionPoseSample SampleActionPose(CrownBattleComponent battle,CrownBattleEvent entry,CrownUnitState actor,float seconds)
        {
            if(entry.Pose.Enabled)
            {
                float recoveryAt=entry.ActionDuration-entry.Pose.Recovery.Seconds;
                if(seconds>=recoveryAt)
                {
                    var recovery=entry.Pose.Recovery;
                    var idle=battle.Animations.Event(battle,recovery.Group,CrownBoardRules.UnitData(actor).VisualId,entry);
                    return new CrownActionPoseSample{Event=entry,Clip=idle,Frame=0,Seconds=seconds-recoveryAt,Recovery=true,
                        Style=battle.Animations.RecoveryStyle(idle,recovery,entry,actor)};
                }
                foreach(int index in battle.ScatterEventIndices)
                {
                    var candidate=battle.PresentationEvents[index];
                    if(candidate.Pose.Enabled && seconds>=candidate.FixedImpactTime)entry=candidate;
                }
                var clip=CrownAnimationRules.Action(battle,entry,actor);
                if(entry.Pose.Frame>=clip.Frames.Length)throw new InvalidOperationException("Pose frame outside bank: "+clip.Id);
                var other=battle.VisualUnits.Find(u=>u.Id==entry.Target);
                return new CrownActionPoseSample{Event=entry,Clip=clip,Frame=entry.Pose.Frame,Seconds=seconds-entry.FixedImpactTime,
                    Style=Style(battle,clip,entry,actor,other)};
            }
            float firstAt=0,lastAt=0;
            var firstStrike=entry;
            if(IsMultiStrike(entry))
            {
                firstAt=lastAt=StrikeDelay(entry);
                float selectedAt=firstAt<=seconds?firstAt:float.NegativeInfinity;
                foreach(int index in battle.ScatterEventIndices)
                {
                    var candidate=battle.PresentationEvents[index];
                    if(candidate.Actor!=actor.Id || candidate.AttackId!=entry.AttackId || candidate.Kind!=entry.Kind)continue;
                    float start=StrikeDelay(candidate);
                    if(start<firstAt){firstAt=start;firstStrike=candidate;}
                    lastAt=Math.Max(lastAt,start);
                    if(start<=seconds && start>selectedAt){entry=candidate;selectedAt=start;}
                }
                if(selectedAt<firstAt)entry=firstStrike;
                seconds-=StrikeDelay(entry);
            }
            var action=CrownAnimationRules.Action(battle,entry,actor);
            var target=battle.VisualUnits.Find(u=>u.Id==entry.Target);
            var style=Style(battle,action,entry,actor,target);
            bool sequence=action.ActionSettings.PlaySkillFrameSequence;
            int frame=sequence?action.FrameAt(seconds):style.HasFrame?style.Frame:0;
            if(sequence)style.Overlay.BindOrigin(action.ActionSettings,frame);
            float hold=sequence?Math.Max(action.Duration,style.Duration):
                style.HoldSeconds>0?style.HoldSeconds:Math.Max(action.PoseSeconds(frame),style.Duration);
            if(action.ActionSettings.ConcurrentPoseSeconds>0)hold=action.ActionSettings.ConcurrentPoseSeconds;
            var flight=FlightForStrike(battle,entry);
            if(flight.ReturnsToCaster)hold=Math.Max(hold,2*flight.FlightSeconds);
            var selected=seconds>=hold?battle.Animations.Event(battle,"Idle",CrownBoardRules.UnitData(actor).VisualId,entry):action;
            var sample=new CrownActionPoseSample{Event=entry,Clip=selected,Frame=ReferenceEquals(selected,action)?frame:0,Seconds=seconds,Style=style};
            if(lastAt>firstAt)
            {
                // Pose, audio and overlays still use strike time. One continuous
                // body motion follows the first strike's direction for the group.
                if(entry.StrikeIndex!=firstStrike.StrikeIndex)
                {
                    var firstAction=CrownAnimationRules.Action(battle,firstStrike,actor);
                    var firstTarget=battle.VisualUnits.Find(u=>u.Id==firstStrike.Target);
                    sample.Style.Motion=Style(battle,firstAction,firstStrike,actor,firstTarget).Motion;
                }
                if(sample.Style.Motion.Enabled)
                {
                    sample.Style.Motion.Duration+=lastAt-firstAt;
                    sample.Style.Motion.HoldEnd=true;
                    sample.GroupMotionOffset=StrikeDelay(entry)-firstAt;
                }
            }
            return sample;
        }
    }
}
