using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public enum ECrownTechnologyMode { Complete,Spawn,Describe }
    public sealed class TaskContextCrownTechnology : TaskContextBase
    {
        internal CrownBattleState State;
        internal int Player;
        internal string SourceId,SourceName;
        internal CrownAttributeSource Source;
        internal readonly List<CrownAttributeSource> DescribedSources=new();
        internal CrownUnitState Unit;
        internal ECrownTechnologyMode Mode;
        public enum EField { }
        public override Type GetFieldEnumType()=>typeof(EField);
        protected override void RegisterFields() { }
        protected override void OnContextCollect(){State=null;SourceId=SourceName=null;Source=null;Unit=null;Player=0;Mode=default;DescribedSources.Clear();}
    }
    [TaskComment("按科技配置登记玩家永久来源；生成只处理目标初始化")]
    public sealed class TaskOnceCrownTechnology : TaskOnceBase
    {
        public string InputPrefix="";
        public enum EField { InputPrefix }
        protected override void RegisterFields()=>RegisterField(EField.InputPrefix,InputPrefix,(f,c)=>InputPrefix=ReadString(f,c)??"");
        protected override void OnTaskCollect(){InputPrefix="";}
        protected override EOnceState OnExecute()
        {
            var context=(TaskContextCrownTechnology)TaskContext;
            if(!Enum.IsDefined(typeof(ECrownTechnologyMode),context.Mode))return EOnceState.Failed;
            if(context.Mode!=ECrownTechnologyMode.Describe && (context.State==null || context.Player<0 || context.Player>=context.State.Armies.Length))return EOnceState.Failed;
            if(context.Mode==ECrownTechnologyMode.Spawn && (context.Unit==null || context.Unit.Owner!=context.Player))return EOnceState.Failed;
            string skillId=CrownTaskInputs.Text(context,InputPrefix+"SkillId");
            if(context.Mode!=ECrownTechnologyMode.Describe && !string.IsNullOrEmpty(skillId))
            {
                if(context.Mode==ECrownTechnologyMode.Spawn)
                {if(context.Unit!=null && CrownTaskInputs.Matches(context,CrownBoardRules.UnitData(context.Unit),InputPrefix))CrownSkillRules.Grant(context.Unit,skillId);}
                else foreach(var subject in context.State.Units)if(subject.Owner==context.Player && CrownTaskInputs.Matches(context,CrownBoardRules.UnitData(subject),InputPrefix))CrownSkillRules.Grant(subject,skillId);
            }
            if(context.Mode==ECrownTechnologyMode.Spawn)return context.Unit!=null && context.Unit.Owner==context.Player?EOnceState.Succeeded:EOnceState.Failed;
            string sourceId=InputPrefix.Length==0 || string.IsNullOrEmpty(context.SourceId)
                ? context.SourceId : context.SourceId+":"+InputPrefix;
            context.Source=CrownTaskInputs.Source(context,sourceId,context.SourceName,InputPrefix);
            if(context.Mode==ECrownTechnologyMode.Describe)
            {
                var skill=string.IsNullOrEmpty(skillId)?null:DataApi.GetData<CrownSkillCsvData>(skillId);
                if(skill?.IsPassive==true && context.GetBlackBoardLongValue(InputPrefix+"MountSkillSourceOnly")==0)context.Source=CrownSkillRules.DescribePassiveSource(skill)??context.Source;
                context.DescribedSources.Add(context.Source);
                return EOnceState.Succeeded;
            }
            if(context.State==null || context.Player<0 || context.Player>=context.State.Armies.Length)return EOnceState.Failed;
            if(context.Mode==ECrownTechnologyMode.Complete)
            {
                CrownAttributeRules.SetPermanent(context.State,context.Player,context.Source);
                int grant=checked((int)context.GetBlackBoardLongValue(InputPrefix+"InitialSp"));
                if(grant>0)foreach(var unit in context.State.Units)
                    if(unit.Owner==context.Player && context.Source.Applies(CrownBoardRules.UnitData(unit)))
                        CrownSkillRules.Restore(unit,grant,context.Source.Id);
            }
            else if(context.Unit==null || context.Unit.Owner!=context.Player)return EOnceState.Failed;
            // Existing player sources are bound by AddUnit after every Spawn-mode task.
            return EOnceState.Succeeded;
        }
    }
}
