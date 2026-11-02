using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static partial class CrownFrontOperations
    {
        private sealed class TargetOption
        {
            public string Source,Target;
            public double Value,Distance,AssemblyTravel;
            public readonly List<(CrownAiSquadData template,List<CrownOperationRoute> routes,long minimum,long maximum,double score)> Templates=new();
        }
        private static List<CrownOperationRoute> Routes(CrownBattleState s,CrownAiFrontPolicyData policy,
            string source,string target,CrownAiSquadData template)
        {
            var result=new List<CrownOperationRoute>();
            if(!s.FrontTopology.MarchRoutes.TryGetValue((s.CurrentPlayer,source,target),out var cached))return result;
            foreach(var geometry in cached)
            {
                bool supports=true;
                foreach(string position in template.Base.Keys)
                    if(Cheapest(s,s.CurrentPlayer,position,geometry)==null){supports=false;break;}
                if(!supports)continue;
                // Proposals own mutable population, identity and route progress. Cached geometry is never shared with them.
                var route=new CrownOperationRoute{OriginalCost=geometry.OriginalCost,
                    PollutedCost=geometry.PollutedCost,ArmyCost9=geometry.ArmyCost9,PollutedArmyCost9=geometry.PollutedArmyCost9,
                    Detour=geometry.Detour,Overlap=geometry.Overlap};
                route.Cells.AddRange(geometry.Cells);route.Waypoints.AddRange(geometry.Waypoints);result.Add(route);
            }
            OrderRoutes(s,policy,source,target,result,null);
            return result;
        }
        // Reuse the march overlay for live traffic. Cached geometry remains ownership-local and immutable.
        private static void OrderRoutes(CrownBattleState s,CrownAiFrontPolicyData policy,string source,string target,
            List<CrownOperationRoute> routes,CrownOperationProposal proposal,CrownFrontOperation except=null)
        {
            if(routes.Count==0)return;
            var costs=ObjectPool<CrownMarchRouteCosts>.Alloc();var tail=SimplePool<List<CrownCell>>.Alloc();tail.Clear();
            try
            {
                costs.Initialize(s,Building(s,source),Building(s,target),policy);
                void Traffic(CrownFrontOperation batch,bool proposed)
                {
                    if(batch==except || !batch.Active)return;
                    foreach(var route in batch.Routes)
                    {
                        int first=0;
                        if(!proposed && batch.Phase==ECrownOperationPhase.Attacking)
                        {
                            first=route.Cells.Count;var squad=Squad(s,s.CurrentPlayer,route.SquadId);
                            if(squad==null)continue;
                            foreach(int id in squad.Members)
                            {
                                var unit=s.Units.Find(u=>u.Id==id && u.Owner==s.CurrentPlayer && u.Hp>0);if(unit==null)continue;
                                if(unit.Strategy.WaypointIndex>=route.Waypoints.Count)continue;
                                int start=Math.Max(0,unit.Strategy.WaypointIndex*policy.WaypointSpacing-policy.WaypointArrivalRadius);
                                int nearest=route.Cells.Count,distance=int.MaxValue;
                                for(int i=Math.Max(0,start);i<route.Cells.Count;i++)
                                {int gap=CrownBoardRules.Footprint(unit).DistanceTo(route.Cells[i]);if(gap<distance){distance=gap;nearest=i;}}
                                first=Math.Min(first,nearest);
                            }
                        }
                        tail.Clear();for(int i=first;i<route.Cells.Count;i++)tail.Add(route.Cells[i]);costs.AddRoute(tail);
                    }
                }
                foreach(var batch in s.Armies[s.CurrentPlayer].Ai.AiCampaign.Operations)Traffic(batch,false);
                if(proposal!=null)foreach(var batch in proposal.Batches)Traffic(batch,true);
                foreach(var route in routes)
                {route.PollutedArmyCost9=costs.PathCost9(route.Cells,true);route.PollutedCost=route.OriginalCost+costs.RawPollutionCost(route.Cells);}
                routes.Sort((a,b)=>
                {
                    int order=a.PollutedArmyCost9.CompareTo(b.PollutedArmyCost9);if(order!=0)return order;
                    order=a.OriginalCost.CompareTo(b.OriginalCost);if(order!=0)return order;
                    for(int i=0;i<Math.Min(a.Cells.Count,b.Cells.Count);i++)
                    {order=a.Cells[i].Y.CompareTo(b.Cells[i].Y);if(order==0)order=a.Cells[i].X.CompareTo(b.Cells[i].X);if(order!=0)return order;}
                    return a.Cells.Count.CompareTo(b.Cells.Count);
                });
            }
            finally{tail.Clear();tail.CollectToPool();costs.CollectToPool();}
        }
        internal static void RefreshMarchRoutes(CrownBattleState s,int player,CrownAiFrontPolicyData policy)
        {
            var topology=s.FrontTopology;int revision=s.Intel[player].OwnershipRevision;
            if(topology.MarchOwnershipRevisions.TryGetValue(player,out int previous) && previous==revision)return;
            var timer=System.Diagnostics.Stopwatch.StartNew();
            var keys=new List<(int player,string source,string target)>();
            foreach(var key in topology.MarchRoutes.Keys)if(key.player==player)keys.Add(key);
            foreach(var key in keys)topology.MarchRoutes.Remove(key);
            foreach(var source in CrownBoardRules.Map(s).Buildings)
            {
                if(KnownOwner(s,player,source.Id)!=player)continue;
                foreach(var target in CrownBoardRules.Map(s).Buildings)
                {
                    int owner=KnownOwner(s,player,target.Id);
                    if(owner< -1 || CrownTeamRules.SameTeam(s,owner,player))continue;
                    topology.MarchRoutes[(player,source.Id,target.Id)]=BuildMarchRoutes(s,player,policy,source.Id,target.Id);
                }
            }
            topology.MarchOwnershipRevisions[player]=revision;topology.MarchBuildCount++;
            timer.Stop();topology.MarchBuildMilliseconds+=timer.Elapsed.TotalMilliseconds;
        }
        private static List<CrownOperationRoute> BuildMarchRoutes(CrownBattleState s,int player,CrownAiFrontPolicyData policy,
            string source,string target)
        {
            var result=new List<CrownOperationRoute>();var query=CrownNavigationQuery.Foot;
            if(!s.FrontTopology.Pairs.TryGetValue((source,target),out var pair) || pair.Cells==null)return result;
            var excluded=SimplePool<HashSet<CrownCell>>.Alloc();excluded.Clear();
            var marchCosts=ObjectPool<CrownMarchRouteCosts>.Alloc();
            try
            {
                marchCosts.Initialize(s,Building(s,source),Building(s,target),policy);
                // Known hostile occupied sites may be bypassed but never traversed as friendly transit.
                foreach(var b in CrownBoardRules.Map(s).Buildings)
                {
                    if(b.Id==source || b.Id==target || CrownTeamRules.SameTeam(s,KnownOwner(s,player,b.Id),player))continue;
                    excluded.Add(b.Anchor);foreach(var cell in b.Members)excluded.Add(cell);
                }
                var starts=CrownFrontTopology.Endpoints(s,Building(s,source));var goals=CrownFrontTopology.Endpoints(s,Building(s,target));
                List<CrownCell> path=pair.Cells;
                if(s.FrontTopology.UseArmyAverageCosts!=policy.UseArmyAverageCosts ||
                    s.FrontTopology.ArmyBlockedCostMultiplier!=policy.ArmyBlockedCostMultiplier ||
                    path.Exists(cell=>query.At(cell).Intersects(excluded)))
                {path=CrownBoardRules.PathAStarQuery(s,query,starts,goals,reserved:excluded,stepCosts:marchCosts,minimumStepCost:marchCosts.MinimumStepCost);s.FrontTopology.MarchSearchCount++;}
                long first=0;
                for(int attempt=0;attempt<policy.RouteSearches && result.Count<policy.MaxRoutes;attempt++)
                {
                    if(path==null || path.Count<2)break;
                    long original=CrownBoardRules.PathCost(s,query,path,true);if(result.Count==0)first=original;
                    double overlap=0;int interior=0;
                    foreach(var cell in path)
                    {
                        if(marchCosts.IsShared(cell))continue;
                        interior++;bool covered=false;
                        foreach(var old in result)
                        {foreach(var other in old.Cells)if(cell.Distance(other)<policy.PollutionRadius){covered=true;break;}if(covered)break;}
                        if(covered)overlap++;
                    }
                    overlap=interior>0?overlap/interior:result.Count==0?0:1;
                    double detour=first>0?(double)original/first:1;
                    if(detour<=policy.MaxDetourRatio && (result.Count==0 || overlap<=policy.MaxOverlap))
                    {
                        var route=new CrownOperationRoute{OriginalCost=original,Detour=detour,Overlap=overlap};route.Cells.AddRange(path);
                        route.PollutedCost=original+marchCosts.RawPollutionCost(path);
                        route.ArmyCost9=marchCosts.PathCost9(path,false);route.PollutedArmyCost9=marchCosts.PathCost9(path,true);
                        for(int i=policy.WaypointSpacing;i<path.Count;i+=policy.WaypointSpacing)route.Waypoints.Add(path[i]);
                        if(route.Waypoints.Count==0 || !route.Waypoints[route.Waypoints.Count-1].Equals(path[path.Count-1]))route.Waypoints.Add(path[path.Count-1]);
                        result.Add(route);
                    }
                    if(attempt+1>=policy.RouteSearches || result.Count>=policy.MaxRoutes)break;
                    marchCosts.AddRoute(path);
                    path=CrownBoardRules.PathAStarQuery(s,query,starts,goals,reserved:excluded,stepCosts:marchCosts,minimumStepCost:marchCosts.MinimumStepCost);
                    s.FrontTopology.MarchSearchCount++;
                }
                return result;
            }
            finally{excluded.Clear();excluded.CollectToPool();marchCosts.CollectToPool();}
        }
        private static bool OnlyRaidAttacks(CrownAiCampaignState campaign)
        {
            bool any=false;
            foreach(var batch in campaign.Operations)if(batch.Phase==ECrownOperationPhase.Attacking)
            {if(!batch.SideRaid)return false;any=true;}
            return any;
        }
        private static bool KnownEnemyPlayer(CrownBattleState s,int player,string target)
        {
            int owner=KnownOwner(s,player,target);
            return owner>=0 && CrownTeamRules.IsEnemy(s,owner,player);
        }
        internal static int GDistance(CrownBattleState s,int player,string source,string target)
        {
            var map=CrownBoardRules.Map(s);int from=map.Buildings.FindIndex(b=>b.Id==source),to=map.Buildings.FindIndex(b=>b.Id==target);
            if(from<0 || to<0)return int.MaxValue;
            return CrownNavigationCache.For(s).BuildingDistance(from,to);
        }
        internal static bool IsFront(CrownBattleState s,int player,string id)
            =>s.Armies[player].Ai.AiCampaign.ObservedFronts.Exists(f=>f.Source==id);
        private static double SourceScore(TaskContextCrownAi c,string source,string target,double distance,double travel,double nearest)
        {
            Fact(c,"SourceG",distance);Fact(c,"SourceNearestG",nearest);Fact(c,"SourceAssemblyTravel",travel);
            return CrownAiScoring.Evaluate(c,Policy(c.State,c.State.CurrentPlayer).SourceTask,"operation-source",source+"/"+target,"Front.Score");
        }
        private static bool AssignedToAnotherFront(CrownBattleState s,int player,string id,CrownOperationProposal proposal=null,CrownFrontOperation except=null)
        {
            foreach(var batch in s.Armies[player].Ai.AiCampaign.Operations)
                if(batch!=except && NeedsProduction(s,player,batch) && (batch.Source==id || batch.ProductionBuildings?.Contains(id)==true))return true;
            if(proposal!=null)foreach(var batch in proposal.Batches)
                if(batch!=except && batch.Phase==ECrownOperationPhase.Assembling && (batch.Source==id || batch.ProductionBuildings?.Contains(id)==true))return true;
            return false;
        }
        private static void AssignProductionSupport(TaskContextCrownAi c,CrownFrontOperation batch,CrownOperationProposal proposal,ref uint random)
        {
            var s=c.State;int player=s.CurrentPlayer;var policy=Policy(s,player);
            batch.ProductionBuildings??=new List<string>();batch.ProductionBuildings.Clear();batch.ProductionAssigned=true;
            var sites=SimplePool<List<(string id,int distance)>>.Alloc();sites.Clear();
            var scores=SimplePool<List<double>>.Alloc();scores.Clear();var ids=SimplePool<List<string>>.Alloc();ids.Clear();
            try
            {
                int nearest=int.MaxValue,farthest=0;
                foreach(var definition in CrownBoardRules.Map(s).Buildings)
                {
                    if(KnownOwner(s,player,definition.Id)!=player || !CrownEconomyRules.RecruitmentEnabled(definition))continue;
                    int distance=GDistance(s,player,definition.Id,batch.Source);if(distance==int.MaxValue)continue;
                    sites.Add((definition.Id,distance));nearest=Math.Min(nearest,distance);farthest=Math.Max(farthest,distance);
                }
                sites.Sort((a,b)=>string.CompareOrdinal(a.id,b.id));
                foreach(var site in sites)
                {
                    bool assigned=AssignedToAnotherFront(s,player,site.id,proposal,batch);
                    Fact(c,"SupportDistanceG",site.distance);
                    Fact(c,"SupportProximity",farthest>nearest?1-(site.distance-nearest)/(double)(farthest-nearest):1);
                    Fact(c,"SupportIsFront",IsFront(s,player,site.id)?1:0);Fact(c,"SupportAssigned",assigned?1:0);
                    scores.Clear();ids.Clear();
                    for(int choice=0;choice<2;choice++)
                    {
                        Fact(c,"SupportProduce",choice);string id=batch.Source+"/"+batch.Target+"/"+site.id+(choice==0?"/skip":"/produce");
                        ids.Add(id);scores.Add(CrownAiScoring.Evaluate(c,policy.ProductionSupportTask,"operation-support",id,"Front.Score"));
                    }
                    int selected=CrownAiScoring.Choose(c,scores,ids,"operation-support",policy.ProductionSupportTemperature,ref random,
                        minimum:policy.MinimumScore,retention:policy.CandidateRetention);
                    // The score exposes the requested assignment penalty; an existing binding is also
                    // revalidated here so configurations can never transfer another front's producer.
                    if(selected==1 && !assigned)batch.ProductionBuildings.Add(site.id);
                }
            }
            finally{sites.Clear();sites.CollectToPool();scores.Clear();scores.CollectToPool();ids.Clear();ids.CollectToPool();}
        }
        private static bool CanSupplyFormation(CrownBattleState s,int player,CrownFrontOperation batch,CrownAiSquadData template,CrownOperationRoute route)
        {
            foreach(string position in template.Base.Keys)
            {
                bool supported=false;
                foreach(var entry in Roster(s,player).Units)
                {
                    if(Array.IndexOf(entry.Positions,position)<0 || !CrownAiRecruitment.CanRecruit(s,player,entry.UnitId))continue;
                    var data=CrownAttributeRules.ForPlayer(s,player,entry.UnitId);
                    if(data.Tier>CrownEconomyRules.HeadquartersTier(s,player) || !RouteSupports(s,data,route.Cells))continue;
                    foreach(string id in batch.ProductionBuildings)
                    {
                        var producer=CrownBoardRules.Building(s,id);
                        if(producer?.Owner==player && CrownEconomyRules.RecruitmentEnabled(Building(s,id))){supported=true;break;}
                    }
                    if(supported)break;
                }
                if(!supported)return false;
            }
            return true;
        }
        private static List<TargetOption> Candidates(TaskContextCrownAi c,CrownAiFrontPolicyData policy,long available)
        {
            var s=c.State;int player=s.CurrentPlayer;var army=s.Armies[player];var campaign=army.Ai.AiCampaign;
            var result=new List<TargetOption>();var targets=new HashSet<string>();var sources=new HashSet<string>();
            foreach(var front in campaign.ObservedFronts)
            {
                if(!front.Unknown)targets.Add(front.Target);
                if(!AssignedToAnotherFront(s,player,front.Source))sources.Add(front.Source);
            }
            var orderedTargets=new List<string>(targets);orderedTargets.Sort(StringComparer.Ordinal);
            var orderedSources=new List<string>(sources);orderedSources.Sort(StringComparer.Ordinal);
            foreach(string target in orderedTargets)
            {
                if(KnownOwner(s,player,target)< -1 || CrownTeamRules.SameTeam(s,KnownOwner(s,player,target),player))continue;
                var income=CrownEconomyRules.KnownBuildingIncome(s,player,Building(s,target));
                Fact(c,"FoodProduction",income.Food);Fact(c,"GoldProduction",income.Gold);Fact(c,"UpgradePotential",s.FrontTopology.UpgradePotential[target]);
                double value=CrownAiScoring.Evaluate(c,policy.ValueTask,"point-value",target,"Front.Value");
                foreach(string source in orderedSources)
                {
                    int distance=GDistance(s,player,source,target);if(distance==int.MaxValue)continue;
                    var option=new TargetOption{Source=source,Target=target,Value=value,Distance=distance};
                    foreach(var template in CrownSetupRules.Role(army.Info.RoleId).Squads)
                    {
                        if(!template.Enabled || template.UnlockTier>CrownEconomyRules.HeadquartersTier(s,player) ||
                            !Array.Exists(Roster(s,player).Units,u=>Array.Exists(u.Positions,p=>template.Base.ContainsKey(p) && (Roster(s,player).Positions[p]&(ECrownSquadMemberRole.Tank|ECrownSquadMemberRole.Assault|ECrownSquadMemberRole.Ranged))!=0)))continue;
                        long minimum=TemplatePopulation(s,player,template);if(minimum<=0 || minimum>available)continue;
                        var routes=Routes(s,policy,source,target,template);if(routes.Count==0 || !CanFundNew(c,null,template,routes,1,source))continue;
                        long maximum=TemplatePopulation(s,player,template,true);if(maximum<minimum)continue;
                        TemplatePopulationFacts(c,template,available);TemplateAvailability(c,template,routes[0],source,target);
                        double score=CrownAiScoring.Evaluate(c,policy.TemplateTask,"operation-template",source+"/"+target+"/"+template.Id,"Front.Score");
                        if(score>=policy.MinimumScore)option.Templates.Add((template,routes,minimum,maximum,score));
                    }
                    if(option.Templates.Count==0)continue;
                    int travel=int.MaxValue;int site=CrownBoardRules.Map(s).Buildings.FindIndex(b=>b.Id==source);
                    foreach(var unit in c.Friendly)if(FreeForAssembly(c,unit))
                        travel=Math.Min(travel,CrownNavigationCache.For(s).BuildingField(site)[unit.Cell.Y*CrownBoardRules.Map(s).Width+unit.Cell.X]);
                    option.AssemblyTravel=travel==int.MaxValue?0:travel;result.Add(option);
                }
            }
            return result;
        }
        private static double TargetScore(TaskContextCrownAi c,string target,List<TargetOption> candidates,CrownOperationProposal proposal)
        {
            var s=c.State;int player=s.CurrentPlayer;var campaign=s.Armies[player].Ai.AiCampaign;
            double distance=double.MaxValue;
            foreach(var option in candidates)
            {
                if(option.Target==target)distance=Math.Min(distance,option.Distance);
            }
            var value=candidates.Find(o=>o.Target==target).Value;int ownHome=int.MaxValue,enemyHome=int.MaxValue;
            foreach(var b in CrownBoardRules.Map(s).Buildings)if(b.Headquarters)
            {
                int owner=KnownOwner(s,player,b.Id),g=GDistance(s,player,b.Id,target);
                if(owner==player)ownHome=Math.Min(ownHome,g);else if(CrownTeamRules.IsEnemy(s,owner,player))enemyHome=Math.Min(enemyHome,g);
            }
            bool neutralTarget=KnownOwner(s,player,target)==-1,guardKnown=false;
            long committed=0;double deployedPower=0,guardPower=0;int guardRevision=-1;
            foreach(var batch in campaign.Operations)
            {
                if(!batch.Active || batch.Target!=target)continue;
                foreach(var route in batch.Routes)committed+=route.PlannedPopulation;
                if(!neutralTarget)continue;
                if(batch.GuardKnown && batch.GuardObservedRevision>=guardRevision)
                {guardKnown=true;guardPower=batch.ObservedGuardPower;guardRevision=batch.GuardObservedRevision;}
                if(batch.Phase!=ECrownOperationPhase.Attacking)continue;
                foreach(var route in batch.Routes)
                {
                    var squad=Squad(s,player,route.SquadId);if(squad==null)continue;
                    foreach(int id in squad.Members)
                    {
                        var unit=c.Friendly.Find(u=>u.Id==id && u.Owner==player && u.Hp>0);if(unit==null)continue;
                        deployedPower+=CrownCombatPowerRules.Evaluate(CrownBoardRules.UnitData(unit),unit.Hp,unit.Shield,CrownCombatRules.Armor(s,unit));
                    }
                }
            }
            foreach(var batch in proposal.Batches)if(batch.Target==target)foreach(var route in batch.Routes)committed+=route.PlannedPopulation;
            Fact(c,"NeutralCommittedPower",deployedPower);Fact(c,"NeutralGuardPower",guardPower);Fact(c,"NeutralGuardKnown",guardKnown?1:0);
            Fact(c,"HomeKnown",ownHome<int.MaxValue && enemyHome<int.MaxValue?1:0);
            Fact(c,"HomeDistanceAdvantage",ownHome<int.MaxValue && enemyHome<int.MaxValue?(long)enemyHome-ownHome:0);
            Fact(c,"OwnNeutralSecured",CrownBoardRules.Map(s).Buildings.Exists(b=>b.Owner==-1 && KnownOwner(s,player,b.Id)==player)?1:0);
            double distanceCells=distance/c.GetBlackBoardDoubleValue("Front.Fact.InfantryPlainG");
            Fact(c,"NeutralDistanceReward",neutralTarget?Math.Max(0,
                c.GetBlackBoardDoubleValue("Front.Config.NeutralDistanceBonus")-
                c.GetBlackBoardDoubleValue("Front.Config.NeutralDistanceDecay")*distanceCells):0);
            Fact(c,"Value",value);Fact(c,"Distance",distance);Fact(c,"AssemblyTravel",0);
            Fact(c,"IsNeutral",neutralTarget?1:0);Fact(c,"SideRaid",0);
            Fact(c,"RaidOnlyLocked",OnlyRaidAttacks(campaign)?1:0);Fact(c,"EnemyFrontOpportunity",KnownEnemyPlayer(s,player,target)?1:0);
            Fact(c,"CommittedPopulation",committed);Fact(c,"RemainingPopulation",proposal.AvailablePopulation);
            return CrownAiScoring.Evaluate(c,Policy(s,player).TargetTask,"operation-target",target,"Front.Score");
        }
        internal static CrownOperationProposal Propose(TaskContextCrownAi c)
        {
            var s=c.State;int player=s.CurrentPlayer;var army=s.Armies[player];var campaign=army.Ai.AiCampaign;var policy=Policy(s,player);
            if(campaign.PlanningTurn==army.Info.OwnTurn)return null;
            campaign.PlanningTurn=army.Info.OwnTurn;long available=AvailablePopulation(c,policy);
            if(available<=0)return EmptyProposal(c,available);
            var options=Candidates(c,policy,available);if(options.Count==0)return EmptyProposal(c,available);
            uint random=campaign.PlanningRandom==0?unchecked(s.InitialSeed^(uint)(player+1)*2246822519u):campaign.PlanningRandom;
            var proposal=new CrownOperationProposal{Revision=s.Revision,Player=player,FrontRevision=campaign.FrontRevision,
                PreviousRandom=campaign.PlanningRandom,NextRandom=random,AvailablePopulation=available};
            var scores=SimplePool<List<double>>.Alloc();scores.Clear();var ids=SimplePool<List<string>>.Alloc();ids.Clear();
            var attempted=new HashSet<(string source,string target)>();long remaining=available;
            int nextBatch=campaign.NextOperationId,nextSquad=army.Ai.AiNextMobilizationId;
            try
            {
                while(remaining>0)
                {
                    var feasible=options.FindAll(o=>!attempted.Contains((o.Source,o.Target)) &&
                        !AssignedToAnotherFront(s,player,o.Source,proposal) && o.Templates.Exists(t=>t.minimum<=remaining && CanFundNew(c,proposal,t.template,t.routes,1,o.Source)));
                    if(feasible.Count==0)break;
                    var targets=new List<string>();foreach(var option in feasible)if(!targets.Contains(option.Target))targets.Add(option.Target);targets.Sort(StringComparer.Ordinal);
                    scores.Clear();ids.Clear();
                    foreach(string target in targets){ids.Add(target);scores.Add(TargetScore(c,target,feasible,proposal));}
                    int selected=CrownAiScoring.Choose(c,scores,ids,"operation-target",policy.TargetTemperature,ref random,minimum:policy.MinimumScore,retention:policy.CandidateRetention);
                    if(selected<0)break;string chosenTarget=targets[selected];
                    var sources=feasible.FindAll(o=>o.Target==chosenTarget);sources.Sort((a,b)=>string.CompareOrdinal(a.Source,b.Source));scores.Clear();ids.Clear();
                    double nearestG=double.MaxValue;foreach(var option in sources)nearestG=Math.Min(nearestG,option.Distance);
                    foreach(var option in sources)
                    {
                        ids.Add(option.Source+"/"+option.Target);scores.Add(SourceScore(c,option.Source,option.Target,option.Distance,option.AssemblyTravel,nearestG));
                    }
                    selected=CrownAiScoring.Choose(c,scores,ids,"operation-source",policy.SourceTemperature,ref random,minimum:double.MinValue,retention:policy.CandidateRetention);
                    if(selected<0)break;var chosen=sources[selected];attempted.Add((chosen.Source,chosen.Target));
                    var batch=new CrownFrontOperation{Id=nextBatch,Source=chosen.Source,Target=chosen.Target,CreatedTurn=army.Info.OwnTurn,FrontRevision=campaign.FrontRevision};
                    AssignProductionSupport(c,batch,proposal,ref random);
                    foreach(var item in chosen.Templates)OrderRoutes(s,policy,chosen.Source,chosen.Target,item.routes,proposal);
                    var eligible=chosen.Templates.FindAll(t=>t.minimum<=remaining && CanFundNew(c,proposal,t.template,t.routes,1,chosen.Source) && CanSupplyFormation(s,player,batch,t.template,t.routes[0]));
                    if(eligible.Count==0)continue;
                    scores.Clear();ids.Clear();
                    foreach(var item in eligible)
                    {
                        TemplatePopulationFacts(c,item.template,remaining);TemplateAvailability(c,item.template,item.routes[0],chosen.Source,chosen.Target,proposal);
                        string id=chosen.Source+"/"+chosen.Target+"/"+item.template.Id;ids.Add(id);scores.Add(CrownAiScoring.Evaluate(c,policy.TemplateTask,"operation-template",id,"Front.Score"));
                    }
                    selected=CrownAiScoring.Choose(c,scores,ids,"operation-template",policy.TemplateTemperature,ref random,minimum:policy.MinimumScore,retention:policy.CandidateRetention);
                    if(selected<0)continue;var composition=eligible[selected];
                    int routeMax=(int)Math.Min(composition.routes.Count,remaining/composition.minimum);scores.Clear();ids.Clear();
                    Fact(c,"IsNeutral",KnownOwner(s,player,chosen.Target)==-1?1:0);Fact(c,"OwnTurn",army.Info.OwnTurn);
                    for(int r=1;r<=routeMax;r++)
                    {
                        if(!CanFundNew(c,proposal,composition.template,composition.routes,r,chosen.Source))break;
                        Fact(c,"ExtraRouteCount",r-1);Fact(c,"RouteCount",r);Fact(c,"MinimumPopulation",composition.minimum*r);Fact(c,"RemainingPopulation",remaining);
                        Fact(c,"CountPreference",c.GetBlackBoardDoubleValue("Front.Config.RouteCountPreference."+r));string id=batch.Id+"/"+chosen.Target+"/"+r;
                        ids.Add(id);scores.Add(CrownAiScoring.Evaluate(c,policy.RouteCountTask,"operation-route-count",id,"Front.Score"));
                    }
                    selected=CrownAiScoring.Choose(c,scores,ids,"operation-route-count",policy.RouteCountTemperature,ref random,minimum:policy.MinimumScore,retention:policy.CandidateRetention);
                    if(selected<0)continue;
                    for(int r=0;r<=selected;r++)
                    {
                        var route=composition.routes[r];route.SquadId=nextSquad++;route.MinimumPopulation=composition.minimum;
                        route.MaximumPopulation=composition.maximum;route.PlannedPopulation=composition.minimum;batch.Routes.Add(route);remaining-=composition.minimum;
                        var template=composition.template;
                        proposal.Squads.Add(new CrownSquadState{OperationId=batch.Id,OperationRoute=r,TemplateId=template.Id,MobilizationId=route.SquadId,
                            CreatedTurn=army.Info.OwnTurn,ProductionBuilding=chosen.Source,FrontId=chosen.Target,TargetBuilding=chosen.Target,
                            Destination=Building(s,chosen.Target).Anchor,Rally=Building(s,chosen.Source).Anchor,Order=ECrownSquadOrder.Advance,
                            BehaviorTask=template.BehaviorTask,CommandTask=template.CommandTask,FormationSlots=BaseSlots(template),
                            FormationRandom=unchecked(s.InitialSeed^(uint)route.SquadId*2654435761u^(uint)(player+1)*2246822519u)});
                    }
                    proposal.Batches.Add(batch);nextBatch++;
                }
                if(!FitMembers(c,MemberRequests(proposal),true))return null;
                foreach(var batch in proposal.Batches)foreach(var route in batch.Routes)
                {
                    var squad=proposal.Squads.Find(q=>q.MobilizationId==route.SquadId);
                    route.PlannedPopulation=ConfirmedPopulation(s,player,squad,route);
                    route.RealizedPopulation=Population(s,squad);
                }
                var distinctTargets=new HashSet<string>();foreach(var batch in campaign.Operations)if(batch.Active)distinctTargets.Add(batch.Target);
                foreach(var batch in proposal.Batches)distinctTargets.Add(batch.Target);
                proposal.TargetCount=distinctTargets.Count;proposal.NextRandom=random;return proposal;
            }
            finally{scores.Clear();scores.CollectToPool();ids.Clear();ids.CollectToPool();}
        }
        private static CrownOperationProposal EmptyProposal(TaskContextCrownAi c,long available)
        {
            var campaign=c.State.Armies[c.State.CurrentPlayer].Ai.AiCampaign;var targets=new HashSet<string>();
            foreach(var batch in campaign.Operations)if(batch.Active)targets.Add(batch.Target);
            return new CrownOperationProposal{Revision=c.State.Revision,Player=c.State.CurrentPlayer,FrontRevision=campaign.FrontRevision,
                TargetCount=targets.Count,AvailablePopulation=available,PreviousRandom=campaign.PlanningRandom,NextRandom=campaign.PlanningRandom};
        }
        internal static bool Commit(TaskContextCrownAi c)
        {
            var proposal=c.OperationProposal;if(proposal==null)return true;var s=c.State;var army=s.Armies[s.CurrentPlayer];var campaign=army.Ai.AiCampaign;
            if(proposal.Revision!=s.Revision || proposal.Player!=s.CurrentPlayer || proposal.FrontRevision!=campaign.FrontRevision || proposal.PreviousRandom!=campaign.PlanningRandom)return false;
            long total=0,matchedPopulation=0;var memberIds=new HashSet<int>();var ids=new HashSet<int>();var targets=new HashSet<string>();
            foreach(var old in campaign.Operations)if(old.Active)targets.Add(old.Target);
            foreach(var batch in proposal.Batches)
            {
                if(KnownOwner(s,s.CurrentPlayer,batch.Source)!=s.CurrentPlayer || CrownTeamRules.SameTeam(s,KnownOwner(s,s.CurrentPlayer,batch.Target),s.CurrentPlayer))return false;
                if(!campaign.ObservedFronts.Exists(f=>!f.Unknown && f.Target==batch.Target) || !IsFront(s,s.CurrentPlayer,batch.Source) || AssignedToAnotherFront(s,s.CurrentPlayer,batch.Source,proposal,batch) ||
                    !batch.ProductionAssigned || batch.ProductionBuildings==null || batch.ProductionBuildings.Count==0)return false;
                var producers=new HashSet<string>();
                foreach(string id in batch.ProductionBuildings)
                    if(!producers.Add(id) || KnownOwner(s,s.CurrentPlayer,id)!=s.CurrentPlayer || !CrownEconomyRules.RecruitmentEnabled(Building(s,id)) || GDistance(s,s.CurrentPlayer,id,batch.Source)==int.MaxValue ||
                        AssignedToAnotherFront(s,s.CurrentPlayer,id,proposal,batch))return false;
                targets.Add(batch.Target);
                foreach(var route in batch.Routes)
                {
                    if(!ids.Add(route.SquadId) || army.Ai.Squads.Exists(q=>q.MobilizationId==route.SquadId))return false;
                    var q=proposal.Squads.Find(x=>x.MobilizationId==route.SquadId);if(q==null)return false;
                    long actual=ConfirmedPopulation(s,s.CurrentPlayer,q,route);
                    if(actual<route.MinimumPopulation || actual>route.PlannedPopulation)return false;
                    foreach(var slot in q.FormationSlots)
                    {
                        if(slot.MemberId==0)continue;
                        var unit=c.Friendly.Find(u=>u.Id==slot.MemberId && u.Hp>0);
                        if(unit==null || !memberIds.Add(unit.Id) || CrownAiSquads.Find(s,unit)!=null || !Roster(s,s.CurrentPlayer).Fits(unit.UnitId,slot.Position) || !RouteSupports(s,CrownBoardRules.UnitData(unit),route.Cells))return false;
                        matchedPopulation+=CrownBoardRules.UnitData(unit).Supply;
                    }
                    total+=actual;
                }
            }
            if(targets.Count!=proposal.TargetCount || total>AvailablePopulation(c,Policy(s,s.CurrentPlayer)) || total-matchedPopulation>FreeRecruitPopulation(c))return false;
            // No persistent changes precede this point. The selected random snapshot commits with the proposal.
            army.Ai.Squads.AddRange(proposal.Squads);campaign.Operations.AddRange(proposal.Batches);
            foreach(var q in proposal.Squads)foreach(var slot in q.FormationSlots)
                if(slot.MemberId>0)c.Friendly.Find(u=>u.Id==slot.MemberId).SquadRole=Roster(s,s.CurrentPlayer).Positions[slot.Position];
            foreach(var q in proposal.Squads)army.Ai.AiNextMobilizationId=Math.Max(army.Ai.AiNextMobilizationId,q.MobilizationId+1);
            foreach(var b in proposal.Batches)campaign.NextOperationId=Math.Max(campaign.NextOperationId,b.Id+1);
            campaign.PlanningRandom=proposal.NextRandom;campaign.PlanningTurn=army.Info.OwnTurn;c.OperationProposal=null;
            Maintain(c);return true;
        }
    }
}
