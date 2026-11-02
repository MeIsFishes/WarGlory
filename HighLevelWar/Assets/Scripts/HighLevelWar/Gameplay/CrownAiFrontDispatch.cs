using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    internal static class CrownAiFrontDispatch
    {
        internal static void Assign(TaskContextCrownAi c,int maximumObjectives,int squadsPerObjective,bool includeReplenishing,string candidateTaskKey)
        {
            if(maximumObjectives<0 || squadsPerObjective<0 || string.IsNullOrWhiteSpace(candidateTaskKey))
                throw new ArgumentException("Invalid strategic point dispatch configuration");
            var s=c.State;var army=s.Armies[s.CurrentPlayer];var campaign=army.Ai.AiCampaign;
            var previous=c.StrategySquad;c.SquadAssignments.Clear();
            var candidates=SimplePool<List<CrownSquadState>>.Alloc();candidates.Clear();
            var goals=SimplePool<List<CrownCell>>.Alloc();goals.Clear();
            try
            {
                foreach(var q in army.Ai.Squads)
                {
                    if(q.Members.Count==0 || !includeReplenishing && (q.Replenishing || q.Phase!=ECrownSquadPhase.Active))continue;
                    c.StrategySquad=q;
                    if(TaskApi.RunImmediate(candidateTaskKey,c)==ETaskRunState.Succeeded)candidates.Add(q);
                }
                int count=Math.Min(maximumObjectives,campaign?.ActiveFrontCount??0);
                for(int i=0;i<count;i++)
                {
                    var front=campaign.Fronts[i];goals.Clear();
                    var target=CrownBoardRules.Map(s).Buildings.Find(b=>b.Id==front.TargetBuilding);
                    if(target==null)continue;goals.Add(target.Anchor);goals.AddRange(target.Members);
                    var distances=CrownAiPlanner.Distances(s,goals);
                    for(int slot=0;slot<squadsPerObjective;slot++)
                    {
                        CrownSquadState best=null;int bestDistance=int.MaxValue;
                        foreach(var q in candidates)
                        {
                            if(c.SquadAssignments.ContainsKey(q))continue;c.StrategySquad=q;
                            var center=CrownAiSquadCommand.Center(c);CrownUnitState representative=null;int gap=int.MaxValue;
                            foreach(var u in c.Friendly)
                            {
                                if(u.Hp<=0 || !q.Members.Contains(u.Id))continue;
                                int d=u.Cell.Distance(center);
                                if(d<gap || d==gap && (representative==null || u.Id<representative.Id)){gap=d;representative=u;}
                            }
                            if(representative==null)continue;
                            var map=CrownBoardRules.Map(s);int distance=distances[representative.Cell.Y*map.Width+representative.Cell.X];
                            if(distance==int.MaxValue)continue;
                            int identity=best==null?-1:string.CompareOrdinal(q.TemplateId,best.TemplateId);
                            if(distance<bestDistance || distance==bestDistance && (identity<0 || identity==0 && q.Copy<best.Copy))
                            {best=q;bestDistance=distance;}
                        }
                        if(best==null)break;c.SquadAssignments.Add(best,front);
                    }
                }
            }
            catch{c.SquadAssignments.Clear();throw;}
            finally
            {
                c.StrategySquad=previous;candidates.Clear();candidates.CollectToPool();
                goals.Clear();goals.CollectToPool();
            }
        }
    }

    [TaskComment("Assign each prioritized strategic point to the closest eligible unassigned squad using traversable distance.")]
    public sealed class TaskOnceCrownDispatchFronts : TaskOnceBase
    {
        public int MaximumObjectives,SquadsPerObjective;
        public bool IncludeReplenishing;
        public string CandidateTaskKey;
        public enum EField { MaximumObjectives,SquadsPerObjective,IncludeReplenishing,CandidateTaskKey }
        protected override void RegisterFields()
        {
            RegisterField(EField.MaximumObjectives,MaximumObjectives,(f,c)=>MaximumObjectives=ReadInt(f,c));
            RegisterField(EField.SquadsPerObjective,SquadsPerObjective,(f,c)=>SquadsPerObjective=ReadInt(f,c));
            RegisterField(EField.IncludeReplenishing,IncludeReplenishing,(f,c)=>IncludeReplenishing=ReadBool(f,c));
            RegisterField(EField.CandidateTaskKey,CandidateTaskKey,(f,c)=>CandidateTaskKey=ReadString(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownAi)TaskContext;
            if(!c.MilitarySquadsReady || c.MilitaryFrontsDispatched || c.MilitaryOrdersReady)return EOnceState.Failed;
            CrownAiFrontDispatch.Assign(c,MaximumObjectives,SquadsPerObjective,IncludeReplenishing,CandidateTaskKey);
            c.MilitaryFrontsDispatched=true;return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){MaximumObjectives=SquadsPerObjective=0;IncludeReplenishing=false;CandidateTaskKey=null;}
    }
}
