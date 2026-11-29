using System;
using BbxCommon;

namespace HighLevelWar
{
    public enum ECrownRecruitCondition { Emergency, Peaceful, CapturerShortage, FrontlineShortage, UnitShortage, Tier, BelowTarget, ArmorTarget, SiegeTarget, MinimumPhase, DevelopmentPhase, RecruitmentPhase, SquadShortage, SquadMinimumShortage, CandidateIsUnit, ProspectiveRatioAtMost }
    public enum ECrownResourcePhase { Emergency, Minimum, Development, Recruitment }
    public enum ECrownResourceOperation { Invalid, Research, Save, Plan, ResetPlan, FinalizeBudget }
    public enum ECrownRecruitSelection { ExactUnit, BudgetedDemand }
    public enum ECrownRecruitScope { CurrentBuilding, AllBuildings, ThreatenedBuildings }
    public enum ECrownRecruitGroup { Any, Frontline, Ranged }

    /// <summary>One observed production decision. Trees propose; normal economy commands pay and commit.</summary>
    public static class CrownAiRecruitment
    {
        internal static double ScoreCandidate(TaskContextCrownAi c,CrownAiRosterEntry entry,ICrownUnitStats unit,long availableGold,string stage,string candidate)
        {
            var state = c.State;
            var role = CrownSetupRules.Role(state.Armies[state.CurrentPlayer].Info.RoleId);
            int tier = CrownEconomyRules.HeadquartersTier(state, state.CurrentPlayer);
            double penalty = role.StrategicPoints.MilitiaRecruitPenalty(tier, unit.Tags);
            c.SetBlackBoardDoubleValue("Recruit.Fact.BaseScore",entry.RecruitBias * entry.RecruitBaseMultiplier + entry.AffordableRecruitAdjustment(tier) - penalty);
            c.SetBlackBoardDoubleValue("Recruit.Fact.GoldBonus",entry.GoldBonus);
            c.SetBlackBoardDoubleValue("Recruit.Fact.GoldAffordable",unit.Gold>0 && availableGold>=unit.Gold?1:0);
            double enemyPower=0,infantryPower=0;
            foreach(var enemy in c.Enemies)
            {
                if(enemy.Owner<0 || enemy.Hp<=0 || !CrownTeamRules.IsEnemy(c.State,enemy.Owner,c.State.CurrentPlayer) || !double.IsFinite(enemy.CombatPower) || enemy.CombatPower<=0)continue;
                enemyPower+=enemy.CombatPower;
                if((enemy.Tags&ECrownUnitTag.Infantry)!=0)infantryPower+=enemy.CombatPower;
            }
            c.SetBlackBoardDoubleValue("Recruit.Fact.EnemyPower",enemyPower);
            c.SetBlackBoardDoubleValue("Recruit.Fact.EnemyInfantryPower",infantryPower);
            c.SetBlackBoardDoubleValue("Recruit.Fact.EnemyInfantryShare",enemyPower>0?infantryPower/enemyPower:0);
            c.SetBlackBoardDoubleValue("Recruit.Fact.EnemyInfantryBonus",entry.EnemyInfantryBonus);
            c.SetBlackBoardDoubleValue("Recruit.Fact.EnemyInfantryThreshold",entry.EnemyInfantryThreshold);
            return CrownAiScoring.Evaluate(c,entry.RecruitScoreTask,stage,candidate);
        }
        // Capturing is available to every unit; frontline duty is a combat role.
        internal static bool IsFrontline(ICrownUnitStats d)
            =>!d.Healer && !d.Indirect && d.Strikes>0 && d.MaxRange==1;

        public static string InitialInfantry(CrownAiRoleData role)
        {
            if(role?.AllowedUnits==null)return null;
            foreach(string id in role.AllowedUnits)
            {
                var d=DataApi.GetData<CrownUnitCsvData>(id);
                if(d!=null && d.SupportsFaction(role.Faction) && d.Tier==1 && IsFrontline(d) && d.Movement==CrownMovement.Foot)return id;
            }
            return null;
        }
        public static bool Allowed(CrownArmyState army,string unitId)
        {
            var role=CrownSetupRules.Role(army.Info.RoleId);
            return role!=null && role.Enabled && role.AllowedUnits!=null && Array.IndexOf(role.AllowedUnits,unitId)>=0;
        }
        public static bool CanControl(CrownArmyState army,string unitId)
        {
            var role=CrownSetupRules.Role(army.Info.RoleId);
            var unit=DataApi.GetData<CrownUnitCsvData>(unitId);
            return role!=null && role.Enabled && unit!=null && unit.SupportsFaction(role.Faction) && role.Tactics?.Unit(unitId)!=null;
        }
        public static bool CanRecruit(CrownBattleState s,int player,string unitId)
        {
            var army=s.Armies[player];
            if(!Allowed(army,unitId))return false;
            var entry=CrownSetupRules.Role(army.Info.RoleId).UnitRoster.Unit(unitId);
            int tier=CrownEconomyRules.HeadquartersTier(s,player);
            if(entry==null || tier<1 || tier>entry.MaxRecruitTier)return false;
            var definition=DataApi.GetData<CrownUnitCsvData>(unitId);
            if(definition.Tribute>army.Economy.Tribute)return false;
            if(definition.GoldUpkeep>0)
            {
                var forecast=CrownEconomyRules.PreviewNextTurn(s,player);
                long available=(long)army.Economy.Gold+forecast.IncomeGold-forecast.UpkeepGold-forecast.RepairGold-
                    CrownAttributeRules.ForPlayer(s,player,unitId).Gold;
                if(available<definition.GoldUpkeep)return false;
            }
            return true;
        }
        private static bool ProspectiveRatioAtMost(TaskContextCrownAi c,string unitId,string groupIds,int percent)
        {
            if(percent<0 || string.IsNullOrWhiteSpace(unitId) || DataApi.GetData<CrownUnitCsvData>(unitId)==null || string.IsNullOrWhiteSpace(groupIds))
                throw new ArgumentException("Production ratio requires a valid unit, group and nonnegative percentage");
            var ids=SimplePool<System.Collections.Generic.HashSet<string>>.Alloc();ids.Clear();
            try
            {
                foreach(string raw in groupIds.Split(';'))
                {
                    string id=raw.Trim();if(DataApi.GetData<CrownUnitCsvData>(id)==null)throw new ArgumentException("Unknown production ratio group unit: "+id);
                    ids.Add(id);
                }
                var s=c.State;int player=s.CurrentPlayer;long numerator=0,denominator=0;
                foreach(var u in s.Units)if(u.Owner==player && u.Hp>0)Count(u.UnitId,1);
                foreach(var b in s.Buildings)if(b.Owner==player && b.Order==CrownOrderKind.Recruit)Count(b.UnitId,CrownEconomyRules.PendingUnits(b));
                Count(unitId,CrownAttributeRules.ForPlayer(s,player,unitId).ProductionCount);
                // Decimal preserves the exact comparison even for large configured percentages.
                return (decimal)numerator*100<=(decimal)denominator*percent;
                void Count(string id,int count){if(id==unitId)numerator+=count;if(ids.Contains(id))denominator+=count;}
            }
            finally{ids.Clear();ids.CollectToPool();}
        }
        private static bool CandidateAllowed(TaskContextCrownAi c,string id)
        {
            if(string.IsNullOrEmpty(c.RecruitCandidateTask))return true;
            string previous=c.RecruitCandidateId;c.RecruitCandidateId=id;
            try
            {
                var result=TaskApi.RunImmediate(c.RecruitCandidateTask,c);
                if(result!=ETaskRunState.Succeeded && result!=ETaskRunState.Failed)throw new InvalidOperationException("Recruit candidate tree must finish synchronously");
                return result==ETaskRunState.Succeeded;
            }
            finally{c.RecruitCandidateId=previous;}
        }
        internal static CrownAction? Choose(TaskContextCrownAi c)
        {
            var s=c.State;var army=s.Armies[s.CurrentPlayer];
            c.ProductionRole=CrownSetupRules.Role(army.Info.RoleId);
            if(c.ProductionRole==null || string.IsNullOrEmpty(c.ProductionRole.ResourceTask))throw new InvalidOperationException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0034")+army.Info.RoleId);
            var researchProblem=ResearchProblem(c.ProductionRole);if(researchProblem!=null)throw new InvalidOperationException(researchProblem);
            c.SavingResources=false;c.HasProductionResult=false;
            c.ProductionCounts.Clear();c.ProductionTotal=c.ProductionCapturers=c.ProductionFrontline=0;
            c.LivingUnits=c.LivingFrontline=c.LivingRanged=0;
            foreach(var u in c.Friendly)if(u.Hp>0)
            {
                var stats=CrownBoardRules.UnitData(u);Count(c,stats,true);
            }
            foreach(var b in s.Buildings)if(b.Owner==s.CurrentPlayer && b.Order==CrownOrderKind.Recruit)
                for(int i=0;i<Math.Max(1,b.ProductionRemaining);i++)Count(c,CrownAttributeRules.ForPlayer(s,b.Owner,b.UnitId),false);
            c.ProductionBuilding=CrownTechnologyRules.Headquarters(s,s.CurrentPlayer);
            var status=TaskApi.RunImmediate(c.ProductionRole.ResourceTask,c);
            return status==ETaskRunState.Succeeded && c.HasProductionResult?c.ProductionResult:CrownAiMobilization.Produce(c);
        }
        private static void Count(TaskContextCrownAi c,ICrownUnitStats d,bool living)
        {
            if(d==null)throw new InvalidOperationException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0035"));
            c.ProductionCounts.TryGetValue(d.Id,out int count);c.ProductionCounts[d.Id]=count+1;c.ProductionTotal++;
            bool front=IsFrontline(d);
            c.ProductionCapturers++;if(front)c.ProductionFrontline++;
            if(!living)return;
            c.LivingUnits++;if(front)c.LivingFrontline++;if(d.MaxRange>1)c.LivingRanged++;
        }
        internal static bool FullyVisible(CrownBattleState s,CrownUnitFootprint footprint)
        {
            for(int i=0;i<footprint.Width*footprint.Height;i++)if(!CrownBoardRules.CellVisible(s,s.CurrentPlayer,footprint.CellAt(i)))return false;
            return true;
        }
        private static bool Manageable(TaskContextCrownAi c,CrownBuildingState b,bool requireIdle=true)
        {
            var s=c.State;if(b.Owner!=s.CurrentPlayer || requireIdle && b.Order!=CrownOrderKind.None)return false;
            var def=CrownBoardRules.Map(s).Buildings.Find(x=>x.Id==b.Id);
            return CrownBoardRules.CellVisible(s,s.CurrentPlayer,def.Anchor) && !def.Members.Exists(cell=>!CrownBoardRules.CellVisible(s,s.CurrentPlayer,cell)) && !c.Enemies.Exists(e=>e.Footprint.Intersects(def));
        }
        private static bool Threatened(TaskContextCrownAi c,CrownBuildingDefinition def)
            =>CrownAiThreatPlanning.Threatened(c,def.Id);
        private static bool Budget(TaskContextCrownAi c,int food,int gold)
        {
            var a=c.State.Armies[c.State.CurrentPlayer];var campaign=a.Ai.AiCampaign;
            long reservedFood=campaign==null?0:Math.Max(0,campaign.NeutralFood-campaign.NeutralSpentFood),reservedGold=campaign==null?0:Math.Max(0,campaign.NeutralGold-campaign.NeutralSpentGold);
            return a.Economy.Food-food>=reservedFood && a.Economy.Gold-gold>=reservedGold;
        }
        internal static void DevelopmentReserve(TaskContextCrownAi c,out int food,out int gold,out int incomeFood,out int incomeGold)
        {
            var p=c.Development;
            food=p.ReserveFood;gold=p.ReserveGold;incomeFood=p.IncomeFood;incomeGold=p.IncomeGold;
        }
        internal static bool CommittedSupplyAllowed(TaskContextCrownAi c,ICrownUnitStats d)
            =>CrownEconomyRules.SupplyAllowed(c.State,c.State.CurrentPlayer,d);
        private static int Number(TaskContextCrownAi c,string id)=>id!=null && c.ProductionCounts.TryGetValue(id,out int value)?value:0;
        internal static bool Condition(TaskContextCrownAi c,ECrownRecruitCondition condition,string id,string group,int threshold)
        {
            switch(condition)
            {
                case ECrownRecruitCondition.CandidateIsUnit:
                    if(string.IsNullOrEmpty(id) || DataApi.GetData<CrownUnitCsvData>(id)==null || string.IsNullOrEmpty(c.RecruitCandidateId))
                        throw new ArgumentException("CandidateIsUnit requires a valid unit and an active recruit candidate scope");
                    return c.RecruitCandidateId==id;
                case ECrownRecruitCondition.ProspectiveRatioAtMost:return ProspectiveRatioAtMost(c,id,group,threshold);
                case ECrownRecruitCondition.SquadShortage:return CrownAiSquads.Shortage(c,id,false)>0;
                case ECrownRecruitCondition.SquadMinimumShortage:return CrownAiSquads.Shortage(c,id,true)>0;
                case ECrownRecruitCondition.Emergency:return c.EmergencyProduction;
                case ECrownRecruitCondition.Peaceful:return !c.EmergencyProduction;
                case ECrownRecruitCondition.MinimumPhase:return c.ResourcePhase==ECrownResourcePhase.Minimum;
                case ECrownRecruitCondition.DevelopmentPhase:return c.ResourcePhase==ECrownResourcePhase.Development;
                case ECrownRecruitCondition.RecruitmentPhase:return c.ResourcePhase==ECrownResourcePhase.Recruitment;
                case ECrownRecruitCondition.CapturerShortage:return c.ProductionCapturers<threshold;
                case ECrownRecruitCondition.FrontlineShortage:return c.ProductionFrontline<threshold;
                case ECrownRecruitCondition.UnitShortage:return Number(c,id)<threshold;
                case ECrownRecruitCondition.Tier:return CrownEconomyRules.HeadquartersTier(c.State,c.State.CurrentPlayer)==threshold;
                case ECrownRecruitCondition.BelowTarget:
                    int total=c.ProductionTotal;
                    if(!string.IsNullOrEmpty(group)){total=0;foreach(var key in group.Split(';'))total+=Number(c,key);}
                    return threshold>0 && threshold<=100 && Number(c,id)*100<threshold*total;
                case ECrownRecruitCondition.ArmorTarget:return ArmorTarget(c);
                case ECrownRecruitCondition.SiegeTarget:return SiegeTarget(c);
                default:return false;
            }
        }
        private static bool ArmorTarget(TaskContextCrownAi c)
        {
            if(c.ProductionFrontline<2)return false;
            return Number(c,"Republic_WarhammerInfantry")==0 || c.Enemies.Exists(e=>e.EffectiveArmor>=3 && c.Friendly.Exists(u=>u.Hp>0 && CrownBoardRules.Footprint(u).DistanceTo(e.Footprint.Anchor)<=6));
        }
        private static bool SiegeTarget(TaskContextCrownAi c)
        {
            var s=c.State;var d=DataApi.GetData<CrownUnitCsvData>("Republic_Ballista");if(d==null || c.LivingFrontline<2)return false;
            var map=CrownBoardRules.Map(s);
            foreach(var enemy in c.Enemies)
            {
                if(enemy.EffectiveArmor<2 && !enemy.Indirect)continue;
                foreach(var front in c.Friendly)
                {
                    if(front.Hp<=0 || !IsFrontline(CrownBoardRules.UnitData(front)))continue;
                    if(CrownBoardRules.Footprint(front).DistanceTo(enemy.Footprint.Anchor)>d.MaxRange)continue;
                    for(int y=Math.Max(0,front.Cell.Y-2);y<=Math.Min(map.Height-1,front.Cell.Y+2);y++)
                    for(int x=Math.Max(0,front.Cell.X-2);x<=Math.Min(map.Width-1,front.Cell.X+2);x++)
                    {
                        var cell=new CrownCell(x,y);var footprint=new CrownUnitFootprint(cell,d);int distance=footprint.DistanceTo(enemy.Footprint);
                        if(distance<d.MinRange || distance>d.MaxRange || !FullyVisible(s,footprint) || CrownBoardRules.FootprintCost(s,d,cell)<0)continue;
                        if(c.Enemies.Exists(e=>e.Footprint.Overlaps(footprint)) || c.TeamSupport.Exists(u=>u.Hp>0 && CrownBoardRules.Footprint(u).Overlaps(footprint)))continue;
                        return true;
                    }
                }
            }
            return false;
        }
        internal static bool Recruit(TaskContextCrownAi c,string id)
        {
            var s=c.State;var b=c.ProductionBuilding;var a=s.Armies[s.CurrentPlayer];
            if(string.IsNullOrEmpty(id) || !Allowed(a,id) || b==null || !Manageable(c,b,false))return false;
            var d=CrownAttributeRules.ForPlayer(s,s.CurrentPlayer,id);
            if(d==null || CrownEconomyRules.RecruitProblems(s,b,d).Count>0)return false;
            if(!CandidateAllowed(c,id))return false;
            CrownAiRecruitEvaluation trace=null;
            if(c.ProductionTrace!=null)
            {
                trace=new CrownAiRecruitEvaluation{Building=b.Id,UnitId=id,
                    ExistingSupply=CrownEconomyRules.SupplyUsed(s,s.CurrentPlayer),
                    RequiredSupply=CrownEconomyRules.SupplyUsed(s,s.CurrentPlayer)+(long)d.Supply*d.ProductionCount,
                    RemainingFood=a.Economy.Food-d.Food,RemainingGold=a.Economy.Gold-d.Gold,
                    SupplyAllowed=CrownEconomyRules.SupplyAllowed(s,s.CurrentPlayer,d),ReserveAllowed=Budget(c,d.Food,d.Gold)};
                c.ProductionTrace.Add(trace);
            }
            var policy=a.Ai.AiCampaign!=null && a.Ai.AiCampaign.BudgetTurn==a.Info.OwnTurn?a.Ai.AiCampaign:null;
            if(!CrownAiGrandStrategy.WithinQuota(a,d.Food,d.Gold) || !Budget(c,d.Food,d.Gold))return false;
            CrownAiGrandStrategy.DevelopmentCash(c,out long developmentFood,out long developmentGold);
            if(policy?.ReleaseDevelopmentReserve==true)developmentFood=developmentGold=0;
            if((long)a.Economy.Food-d.Food<developmentFood || (long)a.Economy.Gold-d.Gold<developmentGold)return false;
            if(CrownAiSquads.Shortage(c,id,false)<=0)return false;
            int turns=CrownEconomyRules.RecruitTurns(d);
            var def=CrownBoardRules.Map(s).Buildings.Find(x=>x.Id==b.Id);var safety=CrownAiPlanner.CompletionSupported(c,def,turns);
            if(trace!=null){trace.SafetyChecked=true;trace.CompletionSupported=safety.supported;trace.CompletionTurns=turns;trace.ThreatArrivalTurns=safety.arrival;}
            if(!safety.supported || c.EmergencyProduction && safety.arrival<turns)return false;
            c.ProductionResult=new CrownAction{Kind=CrownActionKind.Recruit,Player=s.CurrentPlayer,Revision=s.Revision,Building=b.Id,RecruitId=id};c.HasProductionResult=true;return true;
        }
        internal static bool RecruitScoped(TaskContextCrownAi c,ECrownRecruitScope scope,ECrownRecruitGroup group)
        {
            var previous=c.ProductionBuilding;var previousGroup=c.RecruitGroup;bool previousEmergency=c.EmergencyProduction;
            c.RecruitGroup=group;CrownAction best=default;double score=double.MinValue;bool found=false;
            try
            {
                foreach(var b in c.State.Buildings)
                {
                    if(scope==ECrownRecruitScope.CurrentBuilding && b!=previous || !Manageable(c,b,false))continue;
                    var def=CrownBoardRules.Map(c.State).Buildings.Find(x=>x.Id==b.Id);
                    if(scope==ECrownRecruitScope.ThreatenedBuildings && !Threatened(c,def))continue;
                    c.ProductionBuilding=b;c.EmergencyProduction=scope==ECrownRecruitScope.ThreatenedBuildings;
                    if(!RecruitByBudget(c))continue;
                    if(c.RecruitScore>score){score=c.RecruitScore;best=c.ProductionResult;found=true;}
                }
                c.HasProductionResult=found;c.ProductionResult=best;return found;
            }
            finally{c.ProductionBuilding=previous;c.RecruitGroup=previousGroup;c.EmergencyProduction=previousEmergency;}
        }
        internal static bool RecruitByBudget(TaskContextCrownAi c)
        {
            var a=c.State.Armies[c.State.CurrentPlayer];CrownAction best=default;double bestScore=double.MinValue;bool found=false;
            CrownAiGrandStrategy.DevelopmentCash(c,out long reserveFood,out long reserveGold);
            double food=Math.Max(1,(long)a.Economy.Food-reserveFood),gold=Math.Max(1,(long)a.Economy.Gold-reserveGold);
            double supply=Math.Max(1,CrownEconomyRules.SupplyCapacity(c.State,c.State.CurrentPlayer)-CrownEconomyRules.SupplyUsed(c.State,c.State.CurrentPlayer));
            foreach(string id in c.ProductionRole.AllowedUnits)
            {
                var d=CrownAttributeRules.ForPlayer(c.State,c.State.CurrentPlayer,id);
                if(d==null)continue;
                if(c.RecruitGroup==ECrownRecruitGroup.Frontline && !IsFrontline(d) || c.RecruitGroup==ECrownRecruitGroup.Ranged && d.MaxRange<=1)continue;
                c.HasProductionResult=false;
                if(!Recruit(c,id))continue;
                int count=d.ProductionCount;
                double burden=d.Food/food+d.Gold/gold+(double)d.Supply*count/supply;
                double score=Math.Min(count,CrownAiSquads.Shortage(c,id,false))/(1+burden);
                if(score>bestScore){bestScore=score;best=c.ProductionResult;found=true;}
            }
            c.HasProductionResult=found;c.ProductionResult=best;c.RecruitScore=bestScore;return found;
        }
        internal static bool Upgrade(TaskContextCrownAi c)
        {
            if(!Development(c,out var technology,out int food,out int gold) || technology!=null || !Budget(c,food,gold))return false;
            var s=c.State;var b=c.ProductionBuilding;
            c.ProductionResult=new CrownAction{Kind=CrownActionKind.Upgrade,Player=s.CurrentPlayer,Revision=s.Revision,Building=b.Id};c.HasProductionResult=true;return true;
        }

        public static string ResearchProblem(CrownAiRoleData role)
        {
            if(role.ResearchOrder==null)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0036");
            if(string.IsNullOrWhiteSpace(role.GrandStrategyTask))return "Missing AI planning trees: "+role.Id;
            var seen=SimplePool<System.Collections.Generic.HashSet<string>>.Alloc();
            try
            {
                foreach(string id in role.ResearchOrder)
                {
                    var t=DataApi.GetData<CrownTechnologyCsvData>(id);
                    if(!seen.Add(id) || t==null || t.Placeholder || t.Faction!=role.Faction || t.Tier>role.MaxBaseTier)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0037")+id;
                    if(string.IsNullOrWhiteSpace(role.ResearchScores[id]) || ResourceApi.LoadTextAsset(role.ResearchScores[id])==null)return "Missing technology score tree: "+id;
                    bool relevant=t.Responses.Has(ECrownTaskResponse.GlobalIncome);
                    foreach(string unitId in role.AllowedUnits)
                    {
                        if(relevant)break;
                        relevant=t.Applies(CrownAttributeRules.InnateStats(DataApi.GetData<CrownUnitCsvData>(unitId)));
                    }
                    if(!relevant)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0038")+id;
                }
                return null;
            }
            finally{seen.Clear();seen.CollectToPool();}
        }
        // A null technology means the next investment is the headquarters upgrade.
        // Affordability is intentionally separate: Save evaluates exactly this same target.
        private static bool Development(TaskContextCrownAi c,out CrownTechnologyCsvData technology,out int food,out int gold)
        {
            technology=null;food=gold=0;
            var s=c.State;var b=c.ProductionBuilding;var a=s.Armies[s.CurrentPlayer];
            var plan=c.Development;
            if(s.Phase!=CrownPhase.Ready || s.Winner!=-2 || a.Info.Defeated || a.Info.Control==CrownPlayerControl.Closed ||
                b==null || b!=CrownTechnologyRules.Headquarters(s,s.CurrentPlayer) ||
                !Manageable(c,b,plan.Upgrade))return false;
            if(!plan.Pending || plan.Technology==null && !plan.Upgrade)return false;
            if(plan.Technology!=null && CrownTechnologyRules.Problems(s,s.CurrentPlayer,plan.Technology).Count>0)return false;
            if(plan.Upgrade && b.Tier>=c.ProductionRole.MaxBaseTier)return false;
            technology=plan.Technology;food=plan.Food;gold=plan.Gold;
            var def=CrownBoardRules.Map(s).Buildings.Find(x=>x.Id==b.Id);
            return CrownAiPlanner.CompletionSupported(c,def,plan.Turns).supported;
        }
        internal static bool Resource(TaskContextCrownAi c,ECrownResourceOperation operation)
        {
            if(operation==ECrownResourceOperation.Plan)return TaskApi.RunImmediate(CrownSetupRules.Role(c.State.Armies[c.State.CurrentPlayer].Info.RoleId).DevelopmentTask,c)==ETaskRunState.Succeeded;
            if(operation==ECrownResourceOperation.ResetPlan){c.Development=CrownAiDevelopment.Observe(c);return true;}
            if(operation==ECrownResourceOperation.FinalizeBudget){CrownAiDevelopment.FinalizeBudget(c);return true;}
            if(operation==ECrownResourceOperation.Invalid || !Development(c,out var technology,out int food,out int gold))return false;
            var s=c.State;var a=s.Armies[s.CurrentPlayer];
            if(operation==ECrownResourceOperation.Research)
            {
                // Planning uses observed blockers in Manageable. Start performs the full
                // authoritative validation when this proposed command is submitted.
                if(technology==null || !Budget(c,food,gold))return false;
                c.ProductionResult=new CrownAction{Kind=CrownActionKind.Research,Player=s.CurrentPlayer,Revision=s.Revision,Building=c.ProductionBuilding.Id,TechnologyId=technology.Id};
                c.HasProductionResult=true;return true;
            }
            if(operation!=ECrownResourceOperation.Save || Budget(c,food,gold))return false;
            long requiredFood=food,requiredGold=gold;
            if(a.Economy.Food<requiredFood && a.Economy.IncomeFood<=0 || a.Economy.Gold<requiredGold && a.Economy.IncomeGold<=0)return false;
            c.SavingResources=true;
            UnityEngine.Debug.Log("[CrownFlow] ai-save player="+s.CurrentPlayer+" target="+(technology==null?"upgrade":technology.Id)+" required="+requiredFood+"/"+requiredGold);
            return true;
        }
    }

    [TaskComment("角色生产：观察条件、数量及含订单编成比例")]
    public sealed class TaskConditionCrownRecruit : TaskConditionBase
    {
        public ECrownRecruitCondition Condition;
        public string UnitId,GroupIds;
        public int Threshold;
        public bool Invert;
        public enum EField { Condition,UnitId,GroupIds,Threshold,Invert }
        protected override void RegisterFields()
        {
            RegisterField(EField.Condition,Condition,(f,c)=>Condition=ReadEnum<ECrownRecruitCondition>(f,c));
            RegisterField(EField.UnitId,UnitId,(f,c)=>UnitId=ReadString(f,c));
            RegisterField(EField.GroupIds,GroupIds,(f,c)=>GroupIds=ReadString(f,c));
            RegisterField(EField.Threshold,Threshold,(f,c)=>Threshold=ReadInt(f,c));
            RegisterField(EField.Invert,Invert,(f,c)=>Invert=ReadBool(f,c));
        }
        protected override EConditionState OnConditionUpdate(float deltaTime)=>(CrownAiRecruitment.Condition((TaskContextCrownAi)TaskContext,Condition,UnitId,GroupIds,Threshold)!=Invert)?EConditionState.Succeeded:EConditionState.Failed;
        protected override void OnConditionCollect(){Condition=default;UnitId=GroupIds=null;Threshold=0;Invert=false;}
    }
    [TaskComment("角色生产：仅尝试指定兵种，成功只输出候选")]
    public sealed class TaskOnceCrownRecruitUnit : TaskOnceBase
    {
        public string UnitId;
        public string CandidateTask;
        public ECrownRecruitSelection Selection;
        public ECrownRecruitScope Scope;
        public ECrownRecruitGroup Group;
        public enum EField { UnitId, Selection,Scope,Group,CandidateTask }
        protected override void RegisterFields()
        {
            RegisterField(EField.UnitId,UnitId,(f,c)=>UnitId=ReadString(f,c));
            RegisterField(EField.Selection,Selection,(f,c)=>Selection=ReadEnum<ECrownRecruitSelection>(f,c));
            RegisterField(EField.Scope,Scope,(f,c)=>Scope=ReadEnum<ECrownRecruitScope>(f,c));
            RegisterField(EField.Group,Group,(f,c)=>Group=ReadEnum<ECrownRecruitGroup>(f,c));
            RegisterField(EField.CandidateTask,CandidateTask,(f,c)=>CandidateTask=ReadString(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownAi)TaskContext;string previous=c.RecruitCandidateTask;c.RecruitCandidateTask=CandidateTask;
            try{return (Selection==ECrownRecruitSelection.BudgetedDemand?CrownAiRecruitment.RecruitScoped(c,Scope,Group):CrownAiRecruitment.Recruit(c,UnitId))?EOnceState.Succeeded:EOnceState.Failed;}
            finally{c.RecruitCandidateTask=previous;}
        }
        protected override void OnTaskCollect(){UnitId=CandidateTask=null;Selection=default;Scope=default;Group=default;}
    }
    [TaskComment("角色生产：满足军力、经济、安全与角色上限时提议升级")]
    public sealed class TaskOnceCrownUpgrade : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields(){ }
        protected override EOnceState OnExecute()=>CrownAiRecruitment.Upgrade((TaskContextCrownAi)TaskContext)?EOnceState.Succeeded:EOnceState.Failed;
    }
    [TaskComment("角色资源管理：规划发展目标与预算、提出研发或储蓄，不执行经济命令")]
    public sealed class TaskOnceCrownResource : TaskOnceBase
    {
        public ECrownResourceOperation Operation;
        public enum EField { Operation }
        protected override void RegisterFields()=>RegisterField(EField.Operation,Operation,(f,c)=>Operation=ReadEnum<ECrownResourceOperation>(f,c));
        protected override EOnceState OnExecute()=>CrownAiRecruitment.Resource((TaskContextCrownAi)TaskContext,Operation)?EOnceState.Succeeded:EOnceState.Failed;
        protected override void OnTaskCollect()=>Operation=default;
    }
}
