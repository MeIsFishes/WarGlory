using System;
using System.Collections.Generic;
using System.Globalization;
using BbxCommon;

namespace HighLevelWar
{
    public struct CrownAiScoreRecord
    {
        public int Revision,Turn,Evaluation;
        public string Stage,Candidate,TaskKey,FactorId,LocKey;
        public double Before,Delta,After,Probability;
        public double[] Arguments;
        public string RichText()
        {
            var args=new object[Arguments?.Length??0];
            for(int i=0;i<args.Length;i++)args[i]=Arguments[i].ToString("0.##",CultureInfo.InvariantCulture);
            string label=args.Length==0?LocApi.GetLocText(LocKey):string.Format(CultureInfo.InvariantCulture,LocApi.GetLocText(LocKey),args);
            return label+" <color="+(Delta>=0?"#70C990":"#EF8A80")+">"+Delta.ToString("+0.##;-0.##;0",CultureInfo.InvariantCulture)+"</color>";
        }
    }

    /// <summary>Explicit score records are detached from pooled task contexts and readable without task listeners.</summary>
    public static class CrownAiScoring
    {
        internal static void Record(TaskContextCrownAi c,CrownAiScoreRecord record)
        {
            var a=c.State.Armies[c.State.CurrentPlayer];var records=a.Ai.AiPlan.Trace;
            record.Revision=c.State.Revision;record.Turn=a.Info.OwnTurn;
            record.Stage=c.ScoreStage;record.Candidate=c.ScoreCandidate;record.TaskKey=c.ScoreTask;
            record.Evaluation=c.ScoreEvaluation;
            if(records.Count>=16384)records.RemoveRange(0,4096);
            records.Add(record);
        }
        internal static double Evaluate(TaskContextCrownAi c,string task,string stage,string candidate,string scoreKey="Ai.Score")
            => EvaluateFromBase(c,task,stage,candidate,scoreKey,0);

        internal static double EvaluateFromBase(TaskContextCrownAi c,string task,string stage,string candidate,string scoreKey,double baseScore)
        {
            if(string.IsNullOrWhiteSpace(task))throw new InvalidOperationException("Missing AI score tree: "+stage+"/"+candidate);
            string oldStage=c.ScoreStage,oldCandidate=c.ScoreCandidate,oldTask=c.ScoreTask;double oldLast=c.ScoreLast;
            int oldEvaluation=c.ScoreEvaluation;c.ScoreEvaluation=++c.State.Armies[c.State.CurrentPlayer].Ai.AiPlan.NextEvaluation;
            c.SetBlackBoardLongValue("Ai.Evaluation."+stage+"."+candidate,c.ScoreEvaluation);
            c.ScoreStage=stage;c.ScoreCandidate=candidate;c.ScoreTask=task;c.ScoreLast=0;
            c.SetBlackBoardDoubleValue(scoreKey,baseScore);
            try
            {
                if(TaskApi.RunImmediate(task,c)!=ETaskRunState.Succeeded)throw new InvalidOperationException("AI score tree failed: "+task);
                double score=c.GetBlackBoardDoubleValue(scoreKey);
                if(double.IsNaN(score)||double.IsInfinity(score))throw new InvalidOperationException("Invalid AI score: "+task);
                c.SetBlackBoardDoubleValue("Ai.Candidate."+stage+"."+candidate,score);
                return score;
            }
            finally{c.ScoreStage=oldStage;c.ScoreCandidate=oldCandidate;c.ScoreTask=oldTask;c.ScoreLast=oldLast;c.ScoreEvaluation=oldEvaluation;}
        }
        internal static int Choose(TaskContextCrownAi c,IReadOnlyList<double> scores,IReadOnlyList<string> ids,string stage,double temperature,ref uint random,double minimum=-999,double retention=.95)
        {
            var probabilities=SimplePool<List<double>>.Alloc();probabilities.Clear();
            string oldStage=c.ScoreStage,oldCandidate=c.ScoreCandidate,oldTask=c.ScoreTask;
            int oldEvaluation=c.ScoreEvaluation;
            try
            {
                int selected=CrownAiSystem.Softmax(scores,temperature,minimum,ref random,probabilities,retention);
                c.ScoreStage=stage;c.ScoreTask=null;
                for(int i=0;i<scores.Count;i++)
                {
                    c.ScoreCandidate=ids[i];
                    c.ScoreEvaluation=(int)c.GetBlackBoardLongValue("Ai.Evaluation."+stage+"."+ids[i]);
                    Record(c,new CrownAiScoreRecord{FactorId=i==selected?"selected":"candidate",LocKey="CROWN_AI_SCORE_TOTAL",After=scores[i],
                        Probability=probabilities[i]});
                }
                return selected;
            }
            finally{c.ScoreStage=oldStage;c.ScoreCandidate=oldCandidate;c.ScoreTask=oldTask;c.ScoreEvaluation=oldEvaluation;probabilities.Clear();probabilities.CollectToPool();}
        }
    }

    [TaskComment("Record an AI score factor with a localization key and detached numeric argument snapshots.")]
    public sealed class TaskOnceCrownAiScoreLog : TaskOnceBase
    {
        public string ScoreKey,FactorId,LocKey,ArgumentKeys;
        public enum EField { ScoreKey,FactorId,LocKey,ArgumentKeys }
        protected override void RegisterFields()
        {
            RegisterField(EField.ScoreKey,ScoreKey,(f,c)=>ScoreKey=ReadString(f,c));
            RegisterField(EField.FactorId,FactorId,(f,c)=>FactorId=ReadString(f,c));
            RegisterField(EField.LocKey,LocKey,(f,c)=>LocKey=ReadString(f,c));
            RegisterField(EField.ArgumentKeys,ArgumentKeys,(f,c)=>ArgumentKeys=ReadString(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownAi)TaskContext;
            if(string.IsNullOrEmpty(c.ScoreStage)||string.IsNullOrWhiteSpace(LocKey)||string.IsNullOrWhiteSpace(FactorId))throw new InvalidOperationException("Score log requires a candidate scope and localization key");
            double after=c.GetBlackBoardValue<double>(ScoreKey);
            var keys=string.IsNullOrEmpty(ArgumentKeys)?Array.Empty<string>():ArgumentKeys.Split(';');
            var values=keys.Length==0?Array.Empty<double>():new double[keys.Length];
            for(int i=0;i<keys.Length;i++)values[i]=c.GetBlackBoardValue<double>(keys[i]);
            CrownAiScoring.Record(c,new CrownAiScoreRecord{FactorId=FactorId,LocKey=LocKey,Arguments=values,Before=c.ScoreLast,After=after,Delta=after-c.ScoreLast});
            c.ScoreLast=after;return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){ScoreKey=FactorId=LocKey=ArgumentKeys=null;}
    }
}
