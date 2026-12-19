using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static class CrownAiUnitBehavior
    {
        private static string NodeProblem(Type type,IReadOnlyList<TaskFieldInfo> fields)
        {
            if(type==typeof(TaskBtRoot) || type==typeof(TaskNodeSelector) || type==typeof(TaskNodeSequence))return null;
            if(type!=typeof(TaskOnceCrownUnitAction))return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0052")+type.Name;
            foreach(var field in fields)
                if(field.FieldName!=nameof(TaskOnceCrownUnitAction.Policy) || field.ValueSource!=ETaskFieldValueSource.Value ||
                    !Enum.TryParse(field.Value,out ECrownUnitActionPolicy policy) || !Enum.IsDefined(typeof(ECrownUnitActionPolicy),policy))
                    return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0053");
            return null;
        }
        public static string ContentProblem(CrownAiRoleData role)
        {
            if(role.CautiousRiskPercent<1 || role.AggressiveRiskPercent>100 || role.CautiousRiskPercent>role.AggressiveRiskPercent)
                return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0054");
            string problem=TaskApi.ValidateImmediateDefinition(role.UnitTask,typeof(TaskContextCrownUnit),NodeProblem);
            if(problem!=null)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0055")+problem;
            foreach(string id in role.AllowedUnits)
            {
                var row=role.Tactics.Unit(id);var unit=DataApi.GetData<CrownUnitCsvData>(id);
                if(row==null || unit==null || (unit.AttackIds.Length==0
                    ?!string.IsNullOrEmpty(row.PrimaryAttackId)
                    :Array.IndexOf(unit.AttackIds,row.PrimaryAttackId)<0))return "Missing unit tactical configuration: "+id;
                problem=TaskApi.ValidateImmediateDefinition(row.BehaviorTask,typeof(TaskContextCrownUnit),NodeProblem);
                if(problem!=null)return problem;
                foreach(string key in new[]{row.TargetTask,row.PositionTask,row.MarchScoreTask,row.AfterMarchAttackTask})
                {
                    if(string.IsNullOrWhiteSpace(key) || ResourceApi.LoadTextAsset(key)==null)return "Missing unit tactical tree: "+id+" / "+key;
                }
            }
            var ids=SimplePool<HashSet<string>>.Alloc();ids.Clear();
            try
            {
                for(int i=0;i<role.UnitOverrideIds.Length;i++)
                {
                    string id=role.UnitOverrideIds[i];
                    if(!ids.Add(id) || Array.IndexOf(role.AllowedUnits,id)<0)return "Invalid or duplicate unit behavior override: "+id;
                    problem=TaskApi.ValidateImmediateDefinition(role.UnitOverrideTasks[i],typeof(TaskContextCrownUnit),NodeProblem);
                    if(problem!=null)return problem;
                }
                return null;
            }
            finally{ids.Clear();ids.CollectToPool();}
        }
        internal static void Choose(TaskContextCrownUnit c)
        {
            var state=c.Planner.State;
            var role=CrownSetupRules.Role(state.Armies[c.Unit.Owner].Info.RoleId);
            var tactics=state.PointScenario?.TacticsFor(c.Unit.Owner) ?? role?.Tactics ?? throw new InvalidOperationException("Missing unit decision configuration");
            if(role!=null)c.ApplyBlackBoardInjection(role.Blackboard);
            string key=tactics.Behavior(c.Unit.UnitId)?.BehaviorTask ?? role?.UnitTask;bool found=false;
            for(int i=0;role!=null && i<role.UnitOverrideIds.Length;i++)
                if(role.UnitOverrideIds[i]==c.Unit.UnitId)
                {
                    if(found)throw new InvalidOperationException("Duplicate unit behavior override");
                    key=role.UnitOverrideTasks[i];found=true;
                }
            c.SelectedIndex=-1;
            var result=TaskApi.RunImmediate(key,c);
            if(result!=ETaskRunState.Succeeded)c.SelectedIndex=-1;
        }

        internal static int Distance(CrownBattleState s,CrownUnitState u)
            =>CrownAiStrategy.DistanceField(s,u)[u.Cell.Y*CrownBoardRules.Map(s).Width+u.Cell.X];
        internal static void RecordOutcome(CrownBattleState s,CrownAction action,CrownCell before,int previousDistance)
        {
            var u=s.Units.Find(x=>x.Id==action.Unit && x.Owner==action.Player && x.Hp>0);
            if(u==null || u.Strategy==null || u.Strategy.Kind==ECrownStrategicTask.None)return;
            var t=u.Strategy;int turn=s.Armies[u.Owner].Info.OwnTurn;t.OutcomeTurn=turn;
            bool blocked=false,useful=false;
            foreach(var ev in s.Events)
                if(ev.Actor==u.Id)
                {if(ev.Kind==CrownEventKind.Blocked)blocked=true;if(ev.HpLoss!=0 || ev.ShieldLoss>0 || ev.TemporaryShieldLoss>0)useful=true;}
            bool moved=!before.Equals(u.Cell),arrived=CrownAiStrategy.Arrived(s,u,u.Cell);
            bool cooldown=turn<u.NextAttackTurn;
            bool holding=!moved && action.Kind==CrownActionKind.Wait &&
                (cooldown || t.WaitStartedTurn>=0 || arrived || u.CaptureProgress>0);
            if(blocked)t.Outcome=ECrownUnitTaskOutcome.Blocked;
            else if(u.Hp*3<CrownBoardRules.UnitData(u).Hp)t.Outcome=ECrownUnitTaskOutcome.RetreatRequested;
            else if(holding)t.Outcome=ECrownUnitTaskOutcome.Holding;
            else if(arrived)t.Outcome=ECrownUnitTaskOutcome.Arrived;
            else if(moved || useful)t.Outcome=ECrownUnitTaskOutcome.Progress;
            else t.Outcome=ECrownUnitTaskOutcome.Blocked;
            // Shooting/healing and actual route progress are useful; lateral shuffling is not.
            // Cooldown waiting only buys its real cooldown turn, not an arbitrary idle extension.
            if(!blocked && (useful || Distance(s,u)<previousDistance || holding && cooldown))t.LastProgressTurn=turn;
        }
    }
}
