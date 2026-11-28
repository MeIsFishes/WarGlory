using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Military planning owns no state; the battle campaign, squads and orders are the authorities.</summary>
    public static partial class CrownFrontOperations
    {
        internal static CrownAiFrontPolicyData Policy(CrownBattleState s,int player)
            =>s.PointScenario?.FrontParameters ?? DataApi.GetData<CrownAiFrontPolicyData>(CrownSetupRules.Role(s.Armies[player].Info.RoleId).FrontPolicyId)
              ??throw new InvalidOperationException("Missing front policy");
        internal static void Fact(TaskContextCrownAi c,string key,double value)=>c.SetBlackBoardDoubleValue("Front.Fact."+key,value);
        internal static CrownBuildingDefinition Building(CrownBattleState s,string id)=>CrownBoardRules.Map(s).Buildings.Find(b=>b.Id==id);
        internal static int KnownOwner(CrownBattleState s,int player,string id)=>s.Intel[player].BuildingOwners[CrownBoardRules.Map(s).Buildings.FindIndex(b=>b.Id==id)];
        internal static CrownSquadState Squad(CrownBattleState s,int player,int id)=>s.Armies[player].Ai.Squads.Find(q=>q.MobilizationId==id);
        internal static long Population(CrownBattleState s,CrownSquadState squad)
        {
            long n=0;if(squad==null)return 0;
            foreach(int id in squad.Members){var unit=s.Units.Find(u=>u.Id==id && u.Hp>0);if(unit!=null)n+=CrownBoardRules.UnitData(unit).Supply;}
            return n;
        }
        internal static long PendingPopulation(CrownBattleState s,int player,int squadId)
        {
            long n=0;foreach(var b in s.Buildings)if(b.Owner==player && b.AiMobilizationId==squadId && b.Order==CrownOrderKind.Recruit)
                n+=(long)CrownAttributeRules.ForPlayer(s,b.Owner,b.UnitId).Supply*CrownEconomyRules.PendingUnits(b);
            return n;
        }
        public static long DefenseReserve(CrownBattleState s,int player)=>Reserve(s,player,Policy(s,player));
        internal static long Reserve(CrownBattleState s,int player,CrownAiFrontPolicyData p)
        {
            long capacity=CrownEconomyRules.SupplyCapacity(s,player);
            return Math.Min(capacity,Math.Clamp((long)Math.Round(capacity*p.ReserveRatio),p.MinimumReserveSupply,p.MaximumReserveSupply));
        }
        internal static long MissingPopulation(CrownBattleState s,int player)
        {
            long missing=0;var campaign=s.Armies[player].Ai.AiCampaign;if(campaign==null)return 0;
            foreach(var batch in campaign.Operations)if(batch.Phase==ECrownOperationPhase.Assembling)
                foreach(var route in batch.Routes)
                {var q=Squad(s,player,route.SquadId);if(q?.FormationSlots!=null)missing+=ConfirmedPopulation(s,player,q,route,true);}

            return missing;
        }
        private static bool NeedsProduction(CrownBattleState s,int player,CrownFrontOperation batch)
        {
            if(batch.Phase!=ECrownOperationPhase.Assembling)return false;
            foreach(var route in batch.Routes)
            {
                var squad=Squad(s,player,route.SquadId);
                if(squad==null || !squad.ExpansionClosed || squad.FormationSlots==null ||
                    squad.FormationSlots.Exists(slot=>slot.MemberId==0 && slot.ProducerId==null))return true;
            }
            return false;
        }
        internal static long AvailablePopulation(TaskContextCrownAi c,CrownAiFrontPolicyData policy)
        {
            long idle=0;foreach(var u in c.Friendly)if(FreeForAssembly(c,u))idle+=CrownBoardRules.UnitData(u).Supply;
            return idle+Math.Max(0,CrownEconomyRules.SupplyCapacity(c.State,c.State.CurrentPlayer)-Reserve(c.State,c.State.CurrentPlayer,policy)
                -CrownEconomyRules.SupplyUsed(c.State,c.State.CurrentPlayer)-MissingPopulation(c.State,c.State.CurrentPlayer));
        }
        internal static void RefreshFronts(CrownBattleState s,int player)
        {
            var campaign=s.Armies[player].Ai.AiCampaign??=new CrownAiCampaignState();
            if(s.FrontTopology?.Ready!=true)return;
            int revision=s.Intel[player].OwnershipRevision;
            if(campaign.ObservedOwnershipRevision==revision)
            {RefreshMarchRoutes(s,player,Policy(s,player));return;}
            campaign.ObservedFronts.Clear();var policy=Policy(s,player);
            foreach(var source in CrownBoardRules.Map(s).Buildings)
            {
                if(KnownOwner(s,player,source.Id)!=player)continue;
                if(!s.FrontTopology.Neighbors.TryGetValue(source.Id,out var neighbors))continue;
                foreach(string target in neighbors)
                {
                    int owner=KnownOwner(s,player,target);if(CrownTeamRules.SameTeam(s,owner,player))continue;
                    campaign.ObservedFronts.Add(new CrownObservedFront{Source=source.Id,Target=target,Neutral=owner==-1,Unknown=owner< -1});
                }
            }
            campaign.ObservedFronts.Sort((a,b)=>{int n=string.CompareOrdinal(a.Source,b.Source);return n==0?string.CompareOrdinal(a.Target,b.Target):n;});
            campaign.ObservedOwnershipRevision=revision;campaign.FrontRevision++;campaign.PlanningTurn=-1;
            RefreshMarchRoutes(s,player,policy);
        }
        internal static void Maintain(TaskContextCrownAi c)
        {
            var s=c.State;int player=s.CurrentPlayer;var army=s.Armies[player];var policy=Policy(s,player);
            RefreshFronts(s,player);var campaign=army.Ai.AiCampaign;
            foreach(var batch in campaign.Operations)
            {
                if(!batch.Active)
                {
                    if(batch.ProductionAssigned || batch.ProductionBuildings?.Count>0)campaign.PlanningTurn=-1;
                    batch.ProductionBuildings?.Clear();batch.ProductionAssigned=false;continue;
                }
                int owner=KnownOwner(s,player,batch.Target);
                if(CrownTeamRules.SameTeam(s,owner,player))Complete(batch,ECrownOperationPhase.Captured);
                else if(batch.Phase==ECrownOperationPhase.Attacking)
                {
                    bool living=false;foreach(var route in batch.Routes)
                        if(Squad(s,player,route.SquadId)?.Members.Exists(id=>s.Units.Exists(u=>u.Id==id && u.Owner==player && u.Hp>0))==true)living=true;
                    if(!living)Complete(batch,ECrownOperationPhase.Destroyed);
                }
                else if(KnownOwner(s,player,batch.Source)!=player)
                {
                    // Only unlaunched preparations can be invalidated by a lost source.
                    Complete(batch,ECrownOperationPhase.Destroyed);
                }
                if(!batch.Active)continue;
                bool productionChanged=false;
                if(batch.Phase==ECrownOperationPhase.Assembling)
                {
                    bool changed=batch.FrontRevision!=campaign.FrontRevision;
                    if(changed || !IsFront(s,player,batch.Source))
                    {
                        string previous=batch.Source;RebasePreparation(c,batch,policy);changed|=batch.Source!=previous;
                    }
                    productionChanged=changed;
                }
                var targetDefinition=Building(s,batch.Target);
                bool visible=CrownBoardRules.CellVisible(s,player,targetDefinition.Anchor);
                foreach(var cell in targetDefinition.Members)visible&=CrownBoardRules.CellVisible(s,player,cell);
                bool defenderSeen=false;double observedPower=0;
                foreach(var enemy in c.Enemies)if(enemy.Hp>0 && CrownFrontTopology.Gap(enemy.Footprint,targetDefinition)<=policy.AssemblyRadius)
                {observedPower+=enemy.CombatPower;if(enemy.Footprint.Intersects(targetDefinition))defenderSeen=true;}
                // A positively observed defender is usable knowledge even before the entire site is revealed.
                // A zero garrison requires full visibility; an unseen defender is never treated as zero.
                if(visible || defenderSeen)
                {batch.GuardKnown=true;batch.ObservedGuardPower=observedPower;batch.GuardObservedRevision=s.Revision;}
                foreach(var route in batch.Routes)
                {
                    var squad=Squad(s,player,route.SquadId);if(squad==null)continue;
                    RefreshSlots(s,player,squad);
                    if(batch.Phase==ECrownOperationPhase.Assembling)
                    {
                        var template=CrownAiSquads.Template(squad);
                        route.PlannedPopulation=ConfirmedPopulation(s,player,squad,route);
                        route.MinimumPopulation=TemplatePopulation(s,player,template);
                        route.MaximumPopulation=Math.Max(route.PlannedPopulation,TemplatePopulation(s,player,template,true));
                    }
                    AssignUnclaimed(c,batch,route,squad);
                    if(batch.Phase==ECrownOperationPhase.Assembling)
                    {
                        Expand(s,player,squad,route);
                        AssignUnclaimed(c,batch,route,squad);
                        route.PlannedPopulation=ConfirmedPopulation(s,player,squad,route);
                    }
                    route.RealizedPopulation=Population(s,squad);
                    if(batch.Phase==ECrownOperationPhase.Attacking)route.PlannedPopulation=route.RealizedPopulation;
                    foreach(int id in squad.Members)
                    {
                        var u=c.Friendly.Find(x=>x.Id==id && x.Hp>0);if(u==null)continue;
                        if(u.Strategy.OperationId!=batch.Id || u.Strategy.RouteVersion!=route.Version)SetDuty(s,u,batch,route,squad);
                        if(batch.Phase==ECrownOperationPhase.Attacking)AdvanceWaypoint(s,u,batch,route,policy);
                    }
                }
                if(batch.Phase==ECrownOperationPhase.Assembling)
                {
                    if(!NeedsProduction(s,player,batch))
                    {
                        if(batch.ProductionAssigned || batch.ProductionBuildings?.Count>0)campaign.PlanningTurn=-1;
                        batch.ProductionBuildings?.Clear();batch.ProductionAssigned=false;
                    }
                    else if(productionChanged || !batch.ProductionAssigned || batch.ProductionBuildings==null)
                    {
                        uint random=campaign.PlanningRandom==0?unchecked(s.InitialSeed^(uint)(player+1)*2246822519u):campaign.PlanningRandom;
                        AssignProductionSupport(c,batch,null,ref random);campaign.PlanningRandom=random;
                    }
                }
                if(batch.Phase==ECrownOperationPhase.Assembling && !batch.GuardKnown && KnownOwner(s,player,batch.Target)==-1)
                {
                    CrownUnitState scout=null;CrownOperationRoute scoutRoute=null;int bestApproach=int.MaxValue,bestTarget=int.MaxValue;
                    var sourceDefinition=Building(s,batch.Source);
                    foreach(var route in batch.Routes)
                    {
                        var q=Squad(s,player,route.SquadId);if(q==null)continue;
                        foreach(int id in q.Members)
                        {
                            var candidate=c.Friendly.Find(u=>u.Id==id && u.Hp>0);if(candidate==null)continue;
                            if(candidate.Strategy.Reconnaissance){scout=candidate;scoutRoute=route;break;}
                            // The reconnaissance member follows this source's route. A unit closer to
                            // the target on another flank can otherwise walk backwards to its start.
                            int approach=CrownFrontTopology.Gap(CrownBoardRules.Footprint(candidate),sourceDefinition);
                            int targetGap=CrownFrontTopology.Gap(CrownBoardRules.Footprint(candidate),targetDefinition);
                            if(scout==null || approach<bestApproach || approach==bestApproach && (targetGap<bestTarget || targetGap==bestTarget && candidate.Id<scout.Id))
                            {scout=candidate;scoutRoute=route;bestApproach=approach;bestTarget=targetGap;}
                        }
                        if(scout?.Strategy.Reconnaissance==true)break;
                    }
                    if(scout!=null)
                    {
                        scout.Strategy.Reconnaissance=true;
                        if(scout.Strategy.Waypoints.Count==0)scout.Strategy.Waypoints.AddRange(scoutRoute.Waypoints);
                        AdvanceWaypoint(s,scout,batch,scoutRoute,policy);
                    }
                }
                else if(batch.Phase==ECrownOperationPhase.Assembling && (batch.GuardKnown || KnownOwner(s,player,batch.Target)>=0))
                    foreach(var route in batch.Routes)
                    {
                        var q=Squad(s,player,route.SquadId);if(q==null)continue;
                        foreach(int id in q.Members){var unit=c.Friendly.Find(u=>u.Id==id);if(unit?.Strategy.Reconnaissance==true)SetDuty(s,unit,batch,route,q);}
                    }
                if(batch.Phase==ECrownOperationPhase.Assembling && DepartureAllowed(c,batch,policy))Launch(c,batch,policy);
            }
            void Complete(CrownFrontOperation batch,ECrownOperationPhase phase)
            {
                batch.Phase=phase;batch.CompletedTurn=army.Info.OwnTurn;campaign.PlanningTurn=-1;
                batch.ProductionBuildings?.Clear();batch.ProductionAssigned=false;
                foreach(var route in batch.Routes)
                {
                    var squad=Squad(s,player,route.SquadId);if(squad==null)continue;
                    foreach(int id in squad.Members){var u=c.Friendly.Find(x=>x.Id==id);if(u!=null){u.Strategy.Clear();u.SquadRole=ECrownSquadMemberRole.None;}}
                    foreach(var b in s.Buildings)if(b.Owner==player && b.AiMobilizationId==squad.MobilizationId){b.AiMobilizationId=0;b.AiObjective=null;}
                    army.Ai.Squads.Remove(squad);
                }
            }
        }
        private static void AssignUnclaimed(TaskContextCrownAi c,CrownFrontOperation batch,CrownOperationRoute route,CrownSquadState squad)
        {
            if(!batch.Active)return;
            if(!c.Friendly.Exists(u=>FreeForAssembly(c,u)))return;
            var slots=SimplePool<List<CrownFormationSlot>>.Alloc();slots.Clear();
            var pending=SimplePool<CrownSquadState>.Alloc();pending.Members.Clear();pending.TemplateId=squad.TemplateId;pending.FormationSlots=slots;
            var requests=SimplePool<List<(CrownSquadState squad,CrownOperationRoute route,string source)>>.Alloc();requests.Clear();
            try
            {
                foreach(var slot in squad.FormationSlots)if(slot.MemberId==0 && slot.ProducerId==null)slots.Add(slot);
                // Existing members fill unpaid vacancies before recruitment or successor planning.
                // Match marching reinforcements toward the target without returning to rally.
                if(slots.Count==0)return;
                string destination=batch.Phase==ECrownOperationPhase.Assembling?batch.Source:batch.Target;
                requests.Add((pending,route,destination));FitMembers(c,requests,true,false);
                foreach(var slot in slots)if(slot.MemberId>0)
                {
                    squad.Members.Add(slot.MemberId);var unit=c.Friendly.Find(u=>u.Id==slot.MemberId);
                    unit.SquadRole=Roster(c.State,unit.Owner).Positions[slot.Position];SetDuty(c.State,unit,batch,route,squad);
                }
                if(pending.Members.Count>0)SyncComposition(c.State,c.State.CurrentPlayer,squad);
            }
            finally
            {
                slots.Clear();slots.CollectToPool();requests.Clear();requests.CollectToPool();pending.Members.Clear();
                pending.FormationSlots=null;pending.CompositionUnits=null;pending.CompositionRoles=null;pending.Desired=null;pending.TemplateId=null;
                SimplePool<CrownSquadState>.Collect(pending);
            }
        }
        internal static bool RouteSupports(CrownBattleState s,ICrownUnitStats data,IReadOnlyList<CrownCell> cells)
        {foreach(var cell in cells)if(CrownNavigationCache.For(s).Cost(data,cell)<0)return false;return true;}
        internal static void SetDuty(CrownBattleState s,CrownUnitState u,CrownFrontOperation batch,CrownOperationRoute route,CrownSquadState squad)
        {
            var duty=u.Strategy;duty.Clear();duty.OperationId=batch.Id;duty.RouteVersion=route.Version;duty.Owner=u.Owner;
            duty.TargetBuilding=batch.Target;duty.Kind=ECrownStrategicTask.Capture;duty.Stance=ECrownBattleStance.Hurry;
            duty.Priority=CrownAiSquads.Template(squad).Priority;duty.AssignedTurn=duty.LastProgressTurn=s.Armies[u.Owner].Info.OwnTurn;
            if(batch.Phase==ECrownOperationPhase.Assembling){duty.Destination=squad.Rally;duty.Radius=Policy(s,u.Owner).AssemblyRadius;}
            else
            {
                duty.Destination=Building(s,batch.Target).Anchor;duty.Waypoints.AddRange(route.Waypoints);
                // Resume on the nearest remaining section after a version change; never return to the source.
                int nearest=0,distance=int.MaxValue;
                for(int i=0;i<duty.Waypoints.Count;i++){int n=CrownBoardRules.Footprint(u).DistanceTo(duty.Waypoints[i]);if(n<=distance){distance=n;nearest=i;}}
                duty.WaypointIndex=nearest;
            }
        }
        private static bool DepartureAllowed(TaskContextCrownAi c,CrownFrontOperation batch,CrownAiFrontPolicyData policy)
        {
            var s=c.State;var source=Building(s,batch.Source);long assembled=0,planned=0;double power=0;
            // Training and rallying must finish for every confirmed slot. Guard knowledge and
            // the score graph may delay departure further, but cannot launch a partial formation.
            foreach(var route in batch.Routes)
            {
                var squad=Squad(s,s.CurrentPlayer,route.SquadId);if(squad==null || PendingPopulation(s,s.CurrentPlayer,squad.MobilizationId)>0)return false;
                if(!FormationFilled(s,s.CurrentPlayer,squad))return false;
                foreach(int id in squad.Members)if(!c.Friendly.Exists(u=>u.Id==id && u.Hp>0 && CrownFrontTopology.Gap(CrownBoardRules.Footprint(u),source)<=policy.AssemblyRadius))return false;
            }
            bool allRoutes=true,roles=true,hasCombat=false;
            foreach(var route in batch.Routes)
            {
                planned+=route.PlannedPopulation;var q=Squad(s,s.CurrentPlayer,route.SquadId);bool present=false;
                if(q==null){allRoutes=false;continue;}
                var counts=new int[q.Desired.Length];
                foreach(int id in q.Members)
                {
                    var u=c.Friendly.Find(x=>x.Id==id && x.Hp>0);if(u==null || CrownFrontTopology.Gap(CrownBoardRules.Footprint(u),source)>policy.AssemblyRadius)continue;
                    var d=CrownBoardRules.UnitData(u);assembled+=d.Supply;
                    bool combat=Array.Exists(d.AttackIds,key=>!new CrownAttackProfile(d,key).Definition.IsHealing);
                    if(combat){present=true;hasCombat=true;power+=CrownCombatPowerRules.Evaluate(d,u.Hp,u.Shield,CrownCombatRules.Armor(s,u));}
                    int slot=Array.IndexOf(q.CompositionUnits,u.UnitId);if(slot>=0)counts[slot]++;
                }
                allRoutes&=present;
            }
            Fact(c,"IsNeutral",KnownOwner(s,s.CurrentPlayer,batch.Target)==-1?1:0);Fact(c,"GuardKnown",batch.GuardKnown?1:0);
            Fact(c,"ObservedGuardPower",batch.ObservedGuardPower);Fact(c,"ActualCombatPower",power);Fact(c,"HasCombatUnit",hasCombat?1:0);
            Fact(c,"AssemblyPopulationRatio",planned>0?(double)assembled/planned:0);Fact(c,"RequiredRolesReady",roles?1:0);
            Fact(c,"AllRoutesHaveMembers",allRoutes?1:0);Fact(c,"RouteValid",1);
            c.SetBlackBoardDoubleValue("Front.Config.DepartureRatio",policy.DepartureRatio);c.SetBlackBoardDoubleValue("Front.Config.NeutralAttackPowerRatio",policy.NeutralPowerRatio);
            CrownAiScoring.Evaluate(c,policy.DepartureTask,"departure",batch.Id.ToString(),"Front.DepartAllowed");
            return c.GetBlackBoardDoubleValue("Front.DepartAllowed")>0;
        }
        private static void Launch(TaskContextCrownAi c,CrownFrontOperation batch,CrownAiFrontPolicyData policy)
        {
            var s=c.State;var army=s.Armies[s.CurrentPlayer];batch.Phase=ECrownOperationPhase.Attacking;batch.DepartedTurn=army.Info.OwnTurn;
            batch.ProductionBuildings.Clear();batch.ProductionAssigned=false;
            foreach(var route in batch.Routes)
            {
                var q=Squad(s,s.CurrentPlayer,route.SquadId);q.Phase=ECrownSquadPhase.Active;q.ReplenishmentClosed=true;
                // Orders and units still in the rear stay unassigned for the successor preparation.
                for(int i=q.Members.Count-1;i>=0;i--)
                {
                    var unit=c.Friendly.Find(u=>u.Id==q.Members[i]);
                    if(unit==null || CrownFrontTopology.Gap(CrownBoardRules.Footprint(unit),Building(s,batch.Source))>policy.AssemblyRadius)
                    {if(unit!=null){unit.Strategy.Clear();unit.SquadRole=ECrownSquadMemberRole.None;}q.Members.RemoveAt(i);}
                    else SetDuty(s,unit,batch,route,q);
                }
                foreach(var b in s.Buildings)if(b.Owner==s.CurrentPlayer && b.AiMobilizationId==q.MobilizationId){b.AiMobilizationId=0;b.AiObjective=null;}
                route.RealizedPopulation=Population(s,q);route.PlannedPopulation=route.RealizedPopulation;
            }
            // Released production can serve a successor during this same own turn.
            army.Ai.AiCampaign.PlanningTurn=-1;
        }
    }
}
