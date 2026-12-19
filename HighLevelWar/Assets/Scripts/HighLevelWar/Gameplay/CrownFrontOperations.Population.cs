using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static partial class CrownFrontOperations
    {
        private static double Uniform(ref uint random)
        {random=unchecked(random*1664525u+1013904223u);return random/4294967296d;}
    }
    [TaskComment("Produce an uncommitted front operation proposal using configured score graphs and independent planning random.")]
    public sealed class TaskOnceCrownOperationCandidates : TaskOnceBase
    {
        public string PolicyId;
        public enum EField { PolicyId }
        protected override void RegisterFields()=>RegisterField(EField.PolicyId,PolicyId,(f,c)=>PolicyId=ReadString(f,c));
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownAi)TaskContext;
            if(PolicyId!=CrownFrontOperations.Policy(c.State,c.State.CurrentPlayer).Id)throw new InvalidOperationException("Front policy binding mismatch");
            c.OperationProposal=CrownFrontOperations.Propose(c);return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect()=>PolicyId=null;
    }
    [TaskComment("Revalidate and atomically commit a military proposal; never executes a game action.")]
    public sealed class TaskOnceCrownCommitOperation : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields(){}
        protected override EOnceState OnExecute()=>CrownFrontOperations.Commit((TaskContextCrownAi)TaskContext)?EOnceState.Succeeded:EOnceState.Failed;
    }
}
