using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    [TaskComment("根据单位的入伍与离队事件注册或撤销按兵种筛选的招募价格来源")]
    public sealed class TaskOnceCrownRecruitmentPriceSource : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var context=(TaskContextCrownBuff)TaskContext;
            var unit=context.Unit;
            if(unit==null || unit.Owner<0)return EOnceState.Succeeded;
            string prefix="recruitment:"+context.SkillId+":"+unit.Id+":";
            if(context.Event==CrownCombatEventKind.ArmyLeft)
            {
                CrownAttributeRules.ReplacePermanentSources(context.State,unit.Owner,prefix,Array.Empty<CrownAttributeSource>());
                return EOnceState.Succeeded;
            }
            if(context.Event!=CrownCombatEventKind.ArmyJoined)return EOnceState.Succeeded;
            string ids=CrownTaskInputs.Text(context,"UnitIds");
            int gold=checked((int)context.GetBlackBoardLongValue("Gold"));
            if(ids.Length==0 || gold==0)throw new ArgumentException("Recruitment pricing requires unit ids and an adjustment.");
            var source=new CrownAttributeSource
            {
                Id=prefix+"price",
                Description=context.SourceName,
                IncludedUnitIds=ids.Split('|',StringSplitOptions.RemoveEmptyEntries),
                Changes=new List<CrownAttributeChange>{new(){Attribute=ECrownAttribute.Gold,Flat=gold,Multiplier=1}}
            };
            CrownAttributeRules.ReplacePermanentSources(context.State,unit.Owner,prefix,new[]{source});
            return EOnceState.Succeeded;
        }
    }
}
