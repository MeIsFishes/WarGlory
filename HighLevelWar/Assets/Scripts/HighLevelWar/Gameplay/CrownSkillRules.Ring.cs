using System;
using System.Collections.Generic;
using System.Globalization;
using BbxCommon;
namespace HighLevelWar
{
    public enum ECrownSkillRequirement { None, Wounded, SpentAction, RingEnemy }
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
        internal static void FaceToward(CrownUnitState unit,CrownCell cell)
        {
            int x=cell.X-unit.Cell.X,y=cell.Y-unit.Cell.Y;
            if(x==0 && y==0)return;
            unit.Facing=Math.Abs(x)>Math.Abs(y)?x>0?1:3:y>0?2:0;
        }
        internal static string RequirementProblem(CrownBattleState state,CrownUnitState unit,ECrownSkillRequirement requirement)
        {
            if(requirement==ECrownSkillRequirement.Wounded && unit.Hp>=CrownBoardRules.UnitData(unit).Hp ||
                requirement==ECrownSkillRequirement.SpentAction && !CrownSkillRecovery.ActionSpent(unit))return LocApi.GetLocText("CROWN_SKILL_NO_EFFECT");
            if(requirement!=ECrownSkillRequirement.RingEnemy)return null;
            foreach(var target in state.Units)
                if(target.Hp>0 && CrownTeamRules.IsEnemy(state,target.Owner,unit.Owner) && CrownBoardRules.UnitVisible(state,unit.Owner,target))
                {
                    for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++)
                        if((x!=0||y!=0) && CrownBoardRules.Footprint(target).Contains(new CrownCell(unit.Cell.X+x,unit.Cell.Y+y)))return null;
                }
            return LocApi.GetLocText("CROWN_SKILL_INVALID_TARGET");
        }
        internal static void RefreshLevelPassives(CrownUnitState unit)
        {
            ClearPassives(unit);
            foreach(var owned in unit.Skills)
            {
                var skill=DataApi.GetData<CrownSkillCsvData>(owned.Id);
                if(skill?.IsPassive==true)MountPassive(unit,skill);
            }
        }
    }
}
