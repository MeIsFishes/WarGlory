using System;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    /// <summary>Pure axial footprint reflection shared by selection, confirmation and execution.</summary>
    public static class CrownSkillTossRules
    {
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
        public static string Problem(CrownBattleState state,CrownUnitState caster,CrownCell selected,
            out CrownUnitState target,out CrownCell landing)
        {
            target=null;landing=default;
            if(caster==null || caster.Hp<=0)return LocApi.GetLocText("CROWN_SKILL_INVALID");
            int side=Side(caster,selected);
            if(side<0 || !CrownBoardRules.CellVisible(state,caster.Owner,selected))return LocApi.GetLocText("CROWN_SKILL_OUT_OF_RANGE");
            var candidate=CrownBoardRules.UnitAt(state,selected);
            if(candidate==null || candidate==caster || candidate.Hp<=0 || (CrownBoardRules.UnitData(candidate).Tags&ECrownUnitTag.Building)!=0 ||
                !CrownBoardRules.UnitVisible(state,caster.Owner,candidate))return LocApi.GetLocText("CROWN_TOSS_NO_TARGET");
            target=candidate;
            landing=Reflect(CrownBoardRules.Footprint(caster),CrownBoardRules.Footprint(target),side);
            var footprint=CrownBoardRules.Footprint(target,landing);var map=CrownBoardRules.Map(state);
            if(!footprint.InBounds(map) || CrownBoardRules.FootprintCost(state,CrownBoardRules.UnitData(target),landing)<0 ||
                CrownBoardRules.Occupant(state,target,landing)!=null)return LocApi.GetLocText("CROWN_TOSS_NO_LANDING");
            for(int i=0;i<footprint.Width*footprint.Height;i++)
                if(!CrownBoardRules.CellVisible(state,caster.Owner,footprint.CellAt(i)))return LocApi.GetLocText("CROWN_TOSS_NO_LANDING");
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
            c.Problem=Problem(c.State,c.Unit,c.Cell,out var target,out var landing);
            if(c.Problem==null)
            {
                var footprint=CrownBoardRules.Footprint(target,landing);
                for(int i=0;i<footprint.Width*footprint.Height;i++)c.HintCells.Add(footprint.CellAt(i));
            }
        }
    }
    [TaskComment("只读两格抓取区与完整目标轴对称落点，统一通行和占位校验")]
    public sealed class TaskOnceCrownSkillHornCells : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute(){CrownSkillTossRules.Query((TaskContextCrownSkill)TaskContext);return EOnceState.Succeeded;}
    }
    [TaskComment("重验完整落点后提交位移和一次物理载荷；费用与攻击行动由技能入口结算")]
    public sealed class TaskOnceCrownSkillHornToss : TaskOnceBase
    {
        public string TossImpactAttackId;
        public enum EField { TossImpactAttackId }
        protected override void RegisterFields()=>RegisterField(EField.TossImpactAttackId,TossImpactAttackId,(f,c)=>TossImpactAttackId=ReadString(f,c));
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            if(CrownSkillTossRules.Problem(c.State,c.Unit,c.Cell,out var target,out var landing)!=null || target!=c.Target)return EOnceState.Failed;
            var attack=DataApi.GetData<CrownAttackCsvData>(TossImpactAttackId);
            if(attack==null || !attack.SkillOnly || attack.IsHealing)throw new InvalidOperationException("Toss requires a skill-only damage payload");
            var origin=target.Cell;
            if(!string.IsNullOrEmpty(c.Skill.AnimationGroup))CrownBattleLog.Add(c.State,new CrownBattleEvent{Kind="技能动画",Actor=c.Unit.Id,Target=c.Unit.Id,Cell=c.Unit.Cell,SubjectId=c.Skill.AnimationGroup});
            CrownBattleLog.Add(c.State,new CrownBattleEvent{Kind="抛投",Actor=c.Unit.Id,Target=target.Id,Cell=landing,HasDisplacement=true,DisplacementOrigin=origin});
            target.Cell=landing;CrownUnitChanges.Notify(c.State,CrownUnitChangeKind.Position,target);
            CrownFormationRules.Refresh(c.State);CrownBoardRules.UpdateVisibility(c.State);
            CrownCombatRules.SkillImpact(c.State,c.Unit,target,TossImpactAttackId);
            c.Resolved=true;return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){TossImpactAttackId=null;}
    }
}
