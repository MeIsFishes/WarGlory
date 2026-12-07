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
            public readonly CrownCell Landing;
            public Toss(CrownUnitState unit,CrownCell landing){Unit=unit;Landing=landing;}
        }
        public static bool Enabled(CrownSkillCsvData skill)
        {
            if(skill==null)return false;
            foreach(var entry in skill.EffectBlackboard.Entries)if(entry.Key=="TossImpactAttackId")return true;
            return false;
        }
        public static int Side(CrownUnitState caster,CrownCell selected)
        {
            var origin=CrownBoardRules.Footprint(caster);
            for(int i=0;i<4;i++)if(CrownSkillAreaRules.Side(origin,i,2,1).Contains(selected))return i;
            return -1;
        }
        public static CrownCell Reflect(CrownUnitFootprint caster,CrownUnitFootprint target,int side)
        {
            if(side<0 || side>3)throw new ArgumentOutOfRangeException(nameof(side));
            return side%2==0?new CrownCell(target.Anchor.X,checked(2*caster.Anchor.Y-caster.Height-target.Anchor.Y+target.Height)):
                new CrownCell(checked(2*caster.Anchor.X+caster.Width-target.Anchor.X-target.Width),target.Anchor.Y);
        }
        public static string Plan(CrownBattleState state,CrownUnitState caster,CrownCell selected,List<Toss> targets)
        {
            targets.Clear();
            if(caster==null || caster.Hp<=0)return LocApi.GetLocText("CROWN_SKILL_INVALID");
            int side=Side(caster,selected);
            if(side<0 || !CrownBoardRules.CellVisible(state,caster.Owner,selected))return LocApi.GetLocText("CROWN_SKILL_OUT_OF_RANGE");
            var origin=CrownBoardRules.Footprint(caster);
            var grab=CrownSkillAreaRules.Side(origin,side,2,1);
            for(int i=0;i<grab.Width*grab.Height;i++)
            {
                var cell=grab.CellAt(i);
                if(!CrownBoardRules.Map(state).InBounds(cell) || !CrownBoardRules.CellVisible(state,caster.Owner,cell))continue;
                var candidate=CrownBoardRules.UnitAt(state,cell);
                if(candidate==null || candidate==caster || targets.Exists(t=>t.Unit==candidate) ||
                    (CrownBoardRules.UnitData(candidate).Tags&ECrownUnitTag.Building)!=0 ||
                    !CrownBoardRules.UnitVisible(state,caster.Owner,candidate))continue;
                targets.Add(new Toss(candidate,Reflect(origin,CrownBoardRules.Footprint(candidate),side)));
            }
            if(targets.Count==0)return LocApi.GetLocText("CROWN_TOSS_NO_TARGET");
            var map=CrownBoardRules.Map(state);
            foreach(var toss in targets)
            {
                var footprint=CrownBoardRules.Footprint(toss.Unit,toss.Landing);
                string entryProblem=CrownBoardRules.SettlementEntryProblem(state,toss.Unit.Owner,footprint);
                if(entryProblem!=null)return LocApi.GetLocText(entryProblem);
                if(!footprint.InBounds(map) || CrownBoardRules.FootprintCost(state,CrownBoardRules.UnitData(toss.Unit),toss.Landing)<0)
                    return LocApi.GetLocText(NoLandingLocKey);
                for(int i=0;i<footprint.Width*footprint.Height;i++)
                    if(!CrownBoardRules.CellVisible(state,caster.Owner,footprint.CellAt(i)))return LocApi.GetLocText(NoLandingLocKey);
                var occupant=CrownBoardRules.Occupant(state,toss.Unit,toss.Landing);
                if(occupant!=null)
                    return LocApi.GetLocText(CrownBoardRules.UnitVisible(state,caster.Owner,occupant)?LandingOccupiedLocKey:NoLandingLocKey);
            }
            return null;
        }
        internal static void Query(TaskContextCrownSkill c)
        {
            c.TargetType=ECrownSkillTarget.Cell;c.MinimumRange=1;c.MaximumRange=1;c.GridColor=new Color(1,.7f,.2f,.45f);
            c.Cells.Clear();c.HintCells.Clear();var origin=CrownBoardRules.Footprint(c.Unit);var map=CrownBoardRules.Map(c.State);
            for(int side=0;side<4;side++)
            {
                var grab=CrownSkillAreaRules.Side(origin,side,2,1);
                for(int i=0;i<grab.Width*grab.Height;i++)
                {
                    var cell=grab.CellAt(i);
                    if(map.InBounds(cell) && CrownBoardRules.CellVisible(c.State,c.Unit.Owner,cell))c.Cells.Add(cell);
                }
            }
            if(!c.CheckTargetCell)return;
            var targets=SimplePool<List<Toss>>.Alloc();
            try
            {
                c.Problem=Plan(c.State,c.Unit,c.Cell,targets);
                if(c.Problem!=null)return;
                foreach(var toss in targets)
                {
                    var footprint=CrownBoardRules.Footprint(toss.Unit,toss.Landing);
                    for(int i=0;i<footprint.Width*footprint.Height;i++)c.HintCells.Add(footprint.CellAt(i));
                }
            }
            finally{targets.Clear();targets.CollectToPool();}
        }
    }
    [TaskComment("只读选中侧两格内全部目标与完整轴对称落点，统一通行和占位校验")]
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
                if(CrownSkillTossRules.Plan(c.State,c.Unit,c.Cell,targets)!=null)return EOnceState.Failed;
                int first=c.State.Events.Count,pendingFirst=c.State.PendingLog?.Entries.Count??-1;
                CrownBattleLog.Add(c.State,new CrownBattleEvent{Kind="技能动画",Actor=c.Unit.Id,Target=c.Unit.Id,
                    Cell=c.Unit.Cell,SubjectId=c.Skill.AnimationGroup,AreaFlightSeconds=CrownSkillTossRules.FlightSeconds});
                foreach(var toss in targets)
                    CrownBattleLog.Add(c.State,new CrownBattleEvent{Kind=CrownSkillTossRules.FlightKind,Actor=c.Unit.Id,
                        Target=toss.Unit.Id,Cell=toss.Landing,HasDisplacement=true,DisplacementOrigin=toss.Unit.Cell});
                foreach(var toss in targets)toss.Unit.Cell=toss.Landing;
                foreach(var toss in targets)CrownUnitChanges.Notify(c.State,CrownUnitChangeKind.Position,toss.Unit);
                CrownFormationRules.Refresh(c.State);CrownBoardRules.UpdateVisibility(c.State);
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
