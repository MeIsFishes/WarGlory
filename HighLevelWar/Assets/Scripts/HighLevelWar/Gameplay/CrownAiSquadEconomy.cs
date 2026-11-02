using System;
using BbxCommon;
namespace HighLevelWar
{
    public enum ECrownSquadSelection { Invalid,BeginBudget,TryExisting,BeginCandidates,ConsiderTemplate,CommitBest,Finish }
    public enum ECrownSquadExistingFilter { Any,Replenishing,HasMembers }
    [TaskComment("小队预算选择：配置补员顺序、候选模板、权重和名额，完成时统一提交")]
    public sealed class TaskOnceCrownSquadSelection : TaskOnceBase
    {
        public ECrownSquadSelection Operation;
        public ECrownSquadExistingFilter Filter;
        public string TemplateId;
        public int Weight,MaxCopies;
        public enum EField { Operation,Filter,TemplateId,Weight,MaxCopies }
        protected override void RegisterFields()
        {
            RegisterField(EField.Operation,Operation,(f,c)=>Operation=ReadEnum<ECrownSquadSelection>(f,c));
            RegisterField(EField.Filter,Filter,(f,c)=>Filter=ReadEnum<ECrownSquadExistingFilter>(f,c));
            RegisterField(EField.TemplateId,TemplateId,(f,c)=>TemplateId=ReadString(f,c));
            RegisterField(EField.Weight,Weight,(f,c)=>Weight=ReadInt(f,c));
            RegisterField(EField.MaxCopies,MaxCopies,(f,c)=>MaxCopies=ReadInt(f,c));
        }
        protected override EOnceState OnExecute()=>throw new InvalidOperationException("Squad replenishment selection was removed; use the mobilization planner");
        protected override void OnTaskCollect(){Operation=default;Filter=default;TemplateId=null;Weight=MaxCopies=0;}
    }
}
