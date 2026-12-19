using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    /// <summary>Pure axial footprint reflection shared by selection, confirmation and execution.</summary>
    public static class CrownSkillTossRules
    {
        internal const string NoLandingLocKey="CROWN_TOSS_NO_LANDING";
        internal const string LandingOccupiedLocKey="CROWN_TOSS_LANDING_OCCUPIED";
        internal const string FlightKind="抛投";
        internal const float FlightSeconds=.9f;
        public readonly struct Toss
        {
            public readonly CrownUnitState Unit;
            public readonly CrownCell Origin,Landing;
            public Toss(CrownUnitState unit,CrownCell landing){Unit=unit;Origin=unit.Cell;Landing=landing;}
        }
        internal static bool ValidArea(CrownSkillCsvData skill)
            =>skill.CastCellBlackboard.GetLong("AreaWidth")>=1 && skill.CastCellBlackboard.GetLong("AreaDepth")>=1;
        public static bool Enabled(CrownSkillCsvData skill)
        {
            if(skill==null)return false;
            foreach(var entry in skill.EffectBlackboard.Entries)if(entry.Key=="TossImpactAttackId")return true;
            return false;
        }
        internal static CrownUnitFootprint Grab(CrownUnitFootprint origin,int side,CrownSkillCsvData skill)
            =>CrownSkillAreaRules.Side(origin,side,checked((int)skill.CastCellBlackboard.GetLong("AreaWidth")),
                checked((int)skill.CastCellBlackboard.GetLong("AreaDepth")));

        public static int Side(CrownUnitState caster,CrownCell selected,CrownSkillCsvData skill)
        {
            var origin=CrownBoardRules.Footprint(caster);
            for(int i=0;i<4;i++)if(Grab(origin,i,skill).Contains(selected))return i;
            return -1;
        }
        public static CrownCell Reflect(CrownUnitFootprint caster,CrownUnitFootprint target,int side)
        {
            if(side<0 || side>3)throw new ArgumentOutOfRangeException(nameof(side));
            return side%2==0?new CrownCell(target.Anchor.X,checked(2*caster.Anchor.Y-caster.Height-target.Anchor.Y+target.Height)):
                new CrownCell(checked(2*caster.Anchor.X+caster.Width-target.Anchor.X-target.Width),target.Anchor.Y);
        }
        public static string PlanProblemKey(CrownBattleState state,CrownUnitState caster,CrownCell selected,List<Toss> targets,CrownSkillCsvData skill)
        {
            targets.Clear();
            if(caster==null || caster.Hp<=0)return "CROWN_SKILL_INVALID";
            int side=Side(caster,selected,skill);
            if(side<0)return "CROWN_SKILL_OUT_OF_RANGE";
            return PlanFrom(state,caster,CrownBoardRules.Footprint(caster),side,targets,skill);
        }
        // A projected approach vacates the caster's old cells. Never move a live unit to preview it.
        internal static string PlanFrom(CrownBattleState state,CrownUnitState caster,CrownUnitFootprint origin,int side,
            List<Toss> targets,CrownSkillCsvData skill)
        {
            targets.Clear();
            var grab=Grab(origin,side,skill);
            for(int i=0;i<grab.Width*grab.Height;i++)
            {
                var cell=grab.CellAt(i);
                if(!CrownBoardRules.Map(state).InBounds(cell))continue;
                var candidate=CrownBoardRules.UnitAt(state,cell);
                if(candidate==null || candidate==caster || targets.Exists(t=>t.Unit==candidate) ||
                    (CrownBoardRules.UnitData(candidate).Tags&ECrownUnitTag.Building)!=0)continue;
                targets.Add(new Toss(candidate,Reflect(origin,CrownBoardRules.Footprint(candidate),side)));
            }
            if(targets.Count==0)return "CROWN_TOSS_NO_TARGET";
            var map=CrownBoardRules.Map(state);
            foreach(var toss in targets)
            {
                var footprint=CrownBoardRules.Footprint(toss.Unit,toss.Landing);
                string entryProblem=CrownBoardRules.SettlementEntryProblem(state,toss.Unit.Owner,footprint);
                if(entryProblem!=null)return entryProblem;
                if(!footprint.InBounds(map) || CrownBoardRules.FootprintCost(state,CrownBoardRules.UnitData(toss.Unit),toss.Landing)<0)
                    return NoLandingLocKey;
                if(footprint.Overlaps(origin))return LandingOccupiedLocKey;
                foreach(var other in state.Units)
                    if(other!=caster && other!=toss.Unit && other.Hp>0 && footprint.Overlaps(CrownBoardRules.Footprint(other)))
                        return LandingOccupiedLocKey;
            }
            return null;
        }
        internal static void Query(TaskContextCrownSkill c)
        {
            c.TargetType=ECrownSkillTarget.Cell;c.MinimumRange=1;c.MaximumRange=checked((int)c.GetBlackBoardLongValue("AreaDepth"));
            if(!ColorUtility.TryParseHtmlString(CrownTaskInputs.Text(c,"GridColor"),out c.GridColor))
                throw new ArgumentException("Invalid toss grid color");
            c.Cells.Clear();c.HintCells.Clear();var origin=CrownBoardRules.Footprint(c.Unit);var map=CrownBoardRules.Map(c.State);
            for(int side=0;side<4;side++)
            {
                var grab=Grab(origin,side,c.Skill);
                for(int i=0;i<grab.Width*grab.Height;i++)
                {
                    var cell=grab.CellAt(i);
                    if(map.InBounds(cell))c.Cells.Add(cell);
                }
            }
            if(!c.CheckTargetCell)return;
            var targets=SimplePool<List<Toss>>.Alloc();
            try
            {
                c.ProblemKey=PlanProblemKey(c.State,c.Unit,c.Cell,targets,c.Skill);
                if(c.ProblemKey!=null){c.Problem=LocApi.GetLocText(c.ProblemKey);return;}
                foreach(var toss in targets)
                {
                    var footprint=CrownBoardRules.Footprint(toss.Unit,toss.Landing);
                    for(int i=0;i<footprint.Width*footprint.Height;i++)c.HintCells.Add(footprint.CellAt(i));
                }
            }
            finally{targets.Clear();targets.CollectToPool();}
        }
    }
    [TaskComment("只读选中侧配置区域内全部目标与完整轴对称落点，统一通行和占位校验")]
    public sealed class TaskOnceCrownSkillHornCells : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute(){CrownSkillTossRules.Query((TaskContextCrownSkill)TaskContext);return EOnceState.Succeeded;}
    }
    [TaskComment("预检选中侧整批落点，提交与抬角同步的位移和落地载荷")]
    public sealed class TaskOnceCrownSkillHornToss : TaskOnceBase
    {
        public string TossImpactAttackId;
        private CrownHitType hitType=CrownHitType.Inherit;
        public enum EField { TossImpactAttackId,HitType }
        protected override void RegisterFields()
        {
            RegisterField(EField.TossImpactAttackId,TossImpactAttackId,(f,c)=>TossImpactAttackId=ReadString(f,c));
            RegisterField(EField.HitType,hitType,(f,c)=>hitType=ReadEnum<CrownHitType>(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            var attack=DataApi.GetData<CrownAttackCsvData>(TossImpactAttackId);
            if(attack==null || !attack.SkillOnly || attack.IsHealing || string.IsNullOrEmpty(c.Skill.AnimationGroup))
                throw new InvalidOperationException("Toss requires a skill-only damage payload and an animation group");
            var targets=SimplePool<List<CrownSkillTossRules.Toss>>.Alloc();
            try
            {
                if(CrownSkillTossRules.PlanProblemKey(c.State,c.Unit,c.Cell,targets,c.Skill)!=null)return EOnceState.Failed;
                int first=c.State.Events.Count,pendingFirst=c.State.PendingLog?.Entries.Count??-1;
                CrownBattleLog.Add(c.State,new CrownBattleEvent{Kind=CrownEventKind.SkillAnimation,Actor=c.Unit.Id,Target=c.Unit.Id,
                    Cell=c.Unit.Cell,SubjectId=c.Skill.AnimationGroup,AreaFlightSeconds=CrownSkillTossRules.FlightSeconds});
                foreach(var toss in targets)
                    CrownBattleLog.Add(c.State,new CrownBattleEvent{Kind=CrownSkillTossRules.FlightKind,Actor=c.Unit.Id,
                        Target=toss.Unit.Id,Cell=toss.Landing,HasDisplacement=true,DisplacementOrigin=toss.Unit.Cell});
                foreach(var toss in targets)toss.Unit.Cell=toss.Landing;
                foreach(var toss in targets)CrownUnitChanges.Notify(c.State,CrownUnitChangeKind.Position,toss.Unit);
                foreach(var toss in targets)c.State.NotifyEntry(toss.Unit,toss.Origin);
                foreach(var toss in targets)
                    if(toss.Unit.Hp>0)CrownCombatRules.SkillImpact(c.State,c.Unit,toss.Unit,TossImpactAttackId,hitType:hitType,preserveFacing:true);
                CrownBattleLog.CompleteAreaBurst(c.State,first,pendingFirst);
                c.Resolved=true;return EOnceState.Succeeded;
            }
            finally{targets.Clear();targets.CollectToPool();}
        }
        protected override void OnTaskCollect(){TossImpactAttackId=null;hitType=CrownHitType.Inherit;}
    }
}
