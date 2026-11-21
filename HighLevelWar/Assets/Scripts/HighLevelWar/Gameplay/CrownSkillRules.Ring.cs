using System;
using System.Collections.Generic;
using System.Globalization;
using BbxCommon;
namespace HighLevelWar
{
    public static partial class CrownSkillRules
    {
        internal static void BuildPoseSequence(TaskContextCrownSkill context,string key,CrownPoseRecovery recovery)
        {
            string visual=CrownBoardRules.UnitData(context.Unit).VisualId;
            var recoveryClip=CrownAnimationRules.Select(recovery.Group,visual);
            TaskBlackboardInjection.TryParse(recovery.Parameters,out var recoveryParameters,out _);
            var recoveryStyle=CrownAnimationPresentationStyles.Resolve(recoveryClip,default,context.Unit,null,false,false,recovery.TaskKey,recoveryParameters);
            if(recoveryStyle.Duration>recovery.Seconds+.00001f)throw new InvalidOperationException("Recovery exceeds declared hold");
            var declaration=TaskApi.CreateContext<TaskContextCrownSkill>();
            try
            {
                declaration.State=context.State;declaration.Unit=context.Unit;declaration.Skill=context.Skill;
                declaration.FacingLeft=context.FacingLeft;declaration.Recovery=recovery;declaration.DeclaringPoses=true;
                if(TaskApi.RunImmediate(key,declaration)!=ETaskRunState.Succeeded || declaration.PoseSteps.Count==0)
                    throw new InvalidOperationException("Empty or invalid pose sequence: "+key);
                context.PoseSteps.Clear();context.TargetCells.Clear();context.Recovery=recovery;
                float duration=recovery.Seconds;
                foreach(var step in declaration.PoseSteps)
                {
                    duration+=step.Pose.Seconds;
                    if(!CrownProjectileStyle.Finite(duration))throw new InvalidOperationException("Pose sequence duration overflow");
                    var clip=CrownAnimationRules.Select(step.Pose.AnimationGroup,CrownBoardRules.UnitData(context.Unit).VisualId);
                    if(clip.Kind!=CrownAnimationKind.SkillAction || step.Pose.Frame>=clip.Frames.Length ||
                        step.AlternateFrame.HasValue && (step.AlternateFrame.Value<0 || step.AlternateFrame.Value>=clip.Frames.Length))
                        throw new InvalidOperationException("Pose declaration does not match its formal bank: "+clip.Id);
                    var style=CrownAnimationPresentationStyles.Resolve(clip,default,context.Unit,null,true,true);
                    if(style.Duration>step.Pose.Seconds+.00001f)throw new InvalidOperationException("Pose presentation exceeds declared hold");
                    context.PoseSteps.Add(step);context.TargetCells.Add(step.Cell);
                }
            }
            finally{declaration.CollectToPool();}
        }
    }
}
