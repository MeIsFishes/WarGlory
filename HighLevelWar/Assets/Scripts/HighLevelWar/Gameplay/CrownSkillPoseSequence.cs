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
        public CrownAnimationPresentationStyle Style;
    }

    public static partial class CrownPresentation
    {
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
            if(IsMultiStrike(entry))
            {
                foreach(int index in battle.ScatterEventIndices)
                {
                    var candidate=battle.PresentationEvents[index];
                    if(candidate.Actor==actor.Id && candidate.AttackId==entry.AttackId && candidate.Kind==entry.Kind && seconds>=StrikeDelay(candidate))entry=candidate;
                }
                seconds-=StrikeDelay(entry);
            }
            var action=CrownAnimationRules.Action(battle,entry,actor);
            var target=battle.VisualUnits.Find(u=>u.Id==entry.Target);
            var style=Style(battle,action,entry,actor,target);
            int frame=style.HasFrame?style.Frame:0;
            float hold=style.HoldSeconds>0?style.HoldSeconds:Math.Max(action.PoseSeconds(frame),style.Duration);
            var flight=FlightForStrike(battle,entry);
            if(flight.ReturnsToCaster)hold=Math.Max(hold,2*flight.FlightSeconds);
            var selected=seconds>=hold?battle.Animations.Event(battle,"Idle",CrownBoardRules.UnitData(actor).VisualId,entry):action;
            return new CrownActionPoseSample{Event=entry,Clip=selected,Frame=ReferenceEquals(selected,action)?frame:0,Seconds=seconds,Style=style};
        }
    }
}
