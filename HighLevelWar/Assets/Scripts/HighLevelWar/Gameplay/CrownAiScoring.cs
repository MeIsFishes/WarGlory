using System;
using BbxCommon;

namespace HighLevelWar
{
    public static class CrownAiScoring
    {
        internal static double Evaluate(TaskContextCrownAi c,string task,string scoreKey="Ai.Score",double baseScore=0)
        {
            if(string.IsNullOrWhiteSpace(task))throw new InvalidOperationException("Missing AI score tree");
            c.SetBlackBoardDoubleValue(scoreKey,baseScore);
            if(TaskApi.RunImmediate(task,c)!=ETaskRunState.Succeeded)throw new InvalidOperationException("AI score tree failed: "+task);
            double score=c.GetBlackBoardDoubleValue(scoreKey);
            if(!double.IsFinite(score))throw new InvalidOperationException("Invalid AI score: "+task);
            return score;
        }
    }
}
