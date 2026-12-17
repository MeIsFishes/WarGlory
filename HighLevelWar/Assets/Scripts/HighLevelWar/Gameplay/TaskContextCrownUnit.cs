using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public enum ECrownUnitActionPolicy { All,MoveOnly,HoldPosition,Engage,Plan,Skill,Combat }
    public struct CrownUnitActionCandidate
    {
        public CrownAction Action;
        public float Score;
        public int Priority;
        public bool UsefulAttack;
    }
    public sealed class TaskContextCrownUnit : TaskContextBase
    {
        internal TaskContextCrownAi Planner;
        internal CrownUnitState Unit;
        internal readonly List<CrownUnitActionCandidate> Candidates=new();
        internal int SelectedIndex=-1;
        public enum EField { }
        public override Type GetFieldEnumType()=>typeof(EField);
        protected override void RegisterFields() { }
        protected override void OnContextCollect()
        {Planner=null;Unit=null;Candidates.Clear();SelectedIndex=-1;}
    }

    [TaskComment("单位行动：在已通过游戏规则与任务边界的当前单位候选中选择，不执行命令")]
    public sealed class TaskOnceCrownUnitAction : TaskOnceBase
    {
        public ECrownUnitActionPolicy Policy;
        public enum EField { Policy }
        protected override void RegisterFields()
            =>RegisterField(EField.Policy,Policy,(f,c)=>Policy=ReadEnum<ECrownUnitActionPolicy>(f,c));
        protected override EOnceState OnExecute()
        {
            if(!Enum.IsDefined(typeof(ECrownUnitActionPolicy),Policy))throw new InvalidOperationException("Invalid unit action policy");
            var c=(TaskContextCrownUnit)TaskContext;c.SelectedIndex=-1;
            if(c.Unit==null || c.Unit.Hp<=0 || c.Unit.Acted || c.Unit.Owner!=c.Planner.State.CurrentPlayer)return EOnceState.Failed;
            if(Policy is ECrownUnitActionPolicy.Plan or ECrownUnitActionPolicy.Skill or ECrownUnitActionPolicy.Combat)
            {
                var skill=Policy switch {
                    ECrownUnitActionPolicy.Skill=>CrownSkillRules.BestSkill(c.Planner,c.Unit),
                    ECrownUnitActionPolicy.Plan=>CrownSkillRules.AiAction(c.Planner.State,c.Unit),
                    _=>(CrownAction?)null
                };
                if(skill.HasValue && !IsStationaryWait(skill.Value))
                {c.Candidates.Clear();c.Candidates.Add(new CrownUnitActionCandidate{Action=skill.Value,Priority=c.Unit.Strategy.Priority,Score=1,UsefulAttack=skill.Value.Kind==CrownActionKind.Skill && !string.IsNullOrEmpty(DataApi.GetData<CrownSkillCsvData>(skill.Value.SkillId).AttackId)});c.SelectedIndex=0;return EOnceState.Succeeded;}
                c.Candidates.Clear();c.SelectedIndex=-1;
                if(Policy==ECrownUnitActionPolicy.Skill)return EOnceState.Failed;
                var planned=CrownAiSystem.PlanUnitTactics(c.Planner,c.Unit);
                if(!planned.HasValue)return EOnceState.Failed;
                c.Candidates.Add(planned.Value);c.SelectedIndex=0;
                return EOnceState.Succeeded;
            }
            for(int i=0;i<c.Candidates.Count;i++)
            {
                var candidate=c.Candidates[i];
                if(candidate.Action.Unit!=c.Unit.Id || IsStationaryWait(candidate.Action))continue;
                if(Policy==ECrownUnitActionPolicy.Engage && (!candidate.UsefulAttack || c.Unit.Strategy.Kind==ECrownStrategicTask.Retreat || CrownAiSquads.AvoidsCombat(c.Planner.State,c.Unit)))continue;
                if(Policy==ECrownUnitActionPolicy.MoveOnly && candidate.Action.Kind!=CrownActionKind.Wait)continue;
                if(Policy==ECrownUnitActionPolicy.HoldPosition && !candidate.Action.Destination.Equals(c.Unit.Cell))continue;
                if(c.SelectedIndex>=0)
                {
                    var old=c.Candidates[c.SelectedIndex];
                    if(candidate.Priority<old.Priority || candidate.Priority==old.Priority &&
                        candidate.Score+CrownAiVariation.Command(c.Planner.State,candidate.Action)<=old.Score+CrownAiVariation.Command(c.Planner.State,old.Action))continue;
                }
                c.SelectedIndex=i;
            }
            return c.SelectedIndex>=0?EOnceState.Succeeded:EOnceState.Failed;
        }
        // Wait with a path is the existing move-only command. An empty path spends an action in place.
        private static bool IsStationaryWait(CrownAction action)
            =>action.Kind==CrownActionKind.Wait && action.Path is not { Count: >0 };
        protected override void OnTaskCollect()=>Policy=default;
    }
}
