using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static partial class CrownFrontOperations
    {
        /// <summary>Only unlaunched preparations may move to an available frontline rally.
        /// Identity, route count, squads, orders and composition remain fixed; paths commit together.</summary>
        private static void RebasePreparation(TaskContextCrownAi c,CrownFrontOperation batch,CrownAiFrontPolicyData policy)
        {
            var s=c.State;int player=s.CurrentPlayer;var campaign=s.Armies[player].Ai.AiCampaign;
            batch.FrontRevision=campaign.FrontRevision;
            if(batch.Phase!=ECrownOperationPhase.Assembling || batch.Routes.Count==0)return;
            var q=Squad(s,player,batch.Routes[0].SquadId);if(q==null)return;
            var template=CrownAiSquads.Template(q);int oldG=GDistance(s,player,batch.Source,batch.Target);
            var sources=new List<string>();var alternatives=new List<List<CrownOperationRoute>>();var scores=new List<double>();
            var sourceFacts=new List<(int distance,int travel)>();int nearestG=int.MaxValue;
            foreach(var front in campaign.ObservedFronts)
            {
                if(front.Source==batch.Source || sources.Contains(front.Source) || AssignedToAnotherFront(s,player,front.Source,null,batch))continue;
                int g=GDistance(s,player,front.Source,batch.Target);if(g==int.MaxValue || IsFront(s,player,batch.Source) && g>=oldG)continue;
                var routes=Routes(s,policy,front.Source,batch.Target,template);if(routes.Count<batch.Routes.Count)continue;
                OrderRoutes(s,policy,front.Source,batch.Target,routes,null,batch);
                bool valid=true;
                foreach(var old in batch.Routes)
                {
                    var squad=Squad(s,player,old.SquadId);if(squad==null){valid=false;break;}
                    foreach(string id in squad.CompositionUnits)
                        foreach(var route in routes)if(!RouteSupports(s,CrownAttributeRules.ForPlayer(s,player,id),route.Cells)){valid=false;break;}
                }
                if(!valid)continue;
                int travel=int.MaxValue;var map=CrownBoardRules.Map(s);
                foreach(var old in batch.Routes)
                {
                    var squad=Squad(s,player,old.SquadId);
                    foreach(int id in squad.Members)
                    {
                        var unit=c.Friendly.Find(u=>u.Id==id && u.Hp>0);if(unit==null)continue;
                        var field=CrownNavigationCache.For(s).BuildingField(map.Buildings.FindIndex(b=>b.Id==front.Source));
                        travel=Math.Min(travel,field[unit.Cell.Y*map.Width+unit.Cell.X]);
                    }
                }
                sources.Add(front.Source);alternatives.Add(routes);
                sourceFacts.Add((g,travel==int.MaxValue?0:travel));nearestG=Math.Min(nearestG,g);
            }
            if(sources.Count==0)return;
            for(int i=0;i<sources.Count;i++)scores.Add(SourceScore(c,sources[i],batch.Target,sourceFacts[i].distance,sourceFacts[i].travel,nearestG));
            uint random=campaign.PlanningRandom==0?unchecked(s.InitialSeed^(uint)(player+1)*2246822519u):campaign.PlanningRandom;
            var ids=new List<string>();foreach(var source in sources)ids.Add(source+"/"+batch.Target);
            int selected=CrownAiScoring.Choose(c,scores,ids,"operation-source",policy.SourceTemperature,ref random,minimum:double.MinValue,retention:policy.CandidateRetention);
            if(selected<0)return;
            var replacement=alternatives[selected];
            // All routes have been validated before the persistent source or any route is touched.
            for(int i=0;i<batch.Routes.Count;i++)
            {
                var old=batch.Routes[i];var route=replacement[i];route.SquadId=old.SquadId;route.Version=old.Version+1;
                route.MinimumPopulation=old.MinimumPopulation;route.MaximumPopulation=old.MaximumPopulation;route.PlannedPopulation=old.PlannedPopulation;
                route.RealizedPopulation=old.RealizedPopulation;route.Weight=old.Weight;route.RandomWeight=old.RandomWeight;route.BudgetUse=old.BudgetUse;
                batch.Routes[i]=route;var squad=Squad(s,player,route.SquadId);squad.Rally=Building(s,sources[selected]).Anchor;squad.ProductionBuilding=sources[selected];
            }
            batch.Source=sources[selected];campaign.PlanningRandom=random;
        }
    }
}
