using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static class CrownEconomyRules
    {
        public static string SupplyText(long supply)=>supply.ToString("0",System.Globalization.CultureInfo.InvariantCulture);
        public static long SupplyCapacity(CrownBattleState s,int player)
            =>CrownResourceRules.CanRead(s)?s.Armies[player].Economy.Resources.Value.SupplyCapacity:CalculateSupplyCapacity(s,player);
        internal static long CalculateSupplyCapacity(CrownBattleState s,int player)
        {
            long capacity=0;var rules=DataApi.GetData<CrownRulesData>();
            foreach(var definition in CrownBoardRules.Map(s).Buildings)
            {
                var building=CrownBoardRules.Building(s,definition.Id);
                if(building?.Owner!=player)continue;
                capacity+=(definition.Headquarters?rules.HeadquartersSupply[Math.Clamp(building.Tier,1,3)-1]:Math.Max(0,definition.SupplyCapacity));
            }
            return capacity;
        }
        public static long SupplyUsed(CrownBattleState s,int player)
            =>CrownResourceRules.CanRead(s)?s.Armies[player].Economy.Resources.Value.SupplyUsed:CalculateSupplyUsed(s,player);
        internal static long CalculateSupplyUsed(CrownBattleState s,int player)
        {
            long used=0;
            foreach(var unit in s.Units)if(unit.Owner==player && unit.Hp>0)used+=CrownBoardRules.UnitData(unit).Supply;
            foreach(var building in s.Buildings)
                if(building.Owner==player && building.Order==CrownOrderKind.Recruit)
                    used+=(long)PendingUnits(building)*CrownAttributeRules.ForPlayer(s,player,building.UnitId).Supply;
                else if(building.Owner==player && building.Order==CrownOrderKind.Ritual)
                    used+=CrownAttributeRules.ForPlayer(s,player,building.UnitId).Supply;
            return used;
        }
        public static bool SupplyAllowed(CrownBattleState s,int player,ICrownUnitStats unit)
            =>SupplyUsed(s,player)+(long)unit.Supply*unit.ProductionCount<=SupplyCapacity(s,player);
        internal static int ScaleCost(int cost,double multiplier)
            =>checked((int)Math.Ceiling(cost*(decimal)multiplier));

        public static (int Food,int Gold) RecruitmentCost(CrownBattleState state,CrownBuildingState building,ICrownUnitStats unit)
        {
            double multiplier=CapitalRecruitmentMultiplier(state,building);
            return (ScaleCost(unit.Food,multiplier),ScaleCost(unit.Gold,multiplier));
        }
        private static double CapitalRecruitmentMultiplier(CrownBattleState state,CrownBuildingState building)
        {
            if(building==null || building.Owner<0)return 1;
            var modifier=CrownTechnologyRules.Capability(state,building.Owner,null,"CapitalRecruitmentCost");
            if(!modifier.HasValue || CrownTechnologyRules.Headquarters(state,building.Owner)!=building)return 1;
            int count=0;
            foreach(var site in state.Buildings)
                if(site.Owner==building.Owner && site.Prosperity>=3 &&
                    CrownBoardRules.Map(state).Buildings.Find(def=>def.Id==site.Id)?.Headquarters==false)count++;
            return (double)(1-Math.Min(modifier.Value.EffectAmount/100m,count*(decimal)modifier.Value.EffectMultiplier));
        }
        public static bool RecruitmentLimitReached(CrownBattleState state,CrownBuildingState building)
        {
            if(building==null || !building.RecruitmentUsedThisTurn)return false;
            return building.SecondRecruitmentUsedThisTurn || building.Owner<0 || building.Prosperity<3 ||
                CrownBoardRules.Map(state).Buildings.Find(def=>def.Id==building.Id)?.Headquarters!=false ||
                (CrownTechnologyRules.Capability(state,building.Owner,null,"SettlementRecruitmentLimit")?.ProductionCount??1)<2;
        }
        public static int GoldUpkeep(CrownBattleState state,int player,CrownUnitCsvData unit)
            =>ScaleCost(unit.GoldUpkeep,CrownTechnologyRules.Capability(state,player,unit,"GoldUpkeep")?.EffectMultiplier??1);

        public static int RecruitTurns(ICrownUnitStats unit) => 0;
        public static int RecruitTributeCost(CrownBattleState state,CrownBuildingState building,string unitId)
        {
            int basis=DataApi.GetData<CrownUnitCsvData>(unitId)?.Tribute??0;
            if(basis==0)return 0;
            if(state==null || building==null || building.Owner<0 || building.Owner>=state.Armies.Length)throw new ArgumentException("Recruitment location required for tribute cost.");
            var faction=CrownFactionCsvData.Get(state.Armies[building.Owner].Info.Faction);
            return CrownTechnologyRules.Headquarters(state,building.Owner)==building?ScaleCost(basis,CapitalRecruitmentMultiplier(state,building)):
                checked((int)(((long)basis*faction.OutsideTributePercent+99)/100));
        }
        public static int FoodIncome(CrownBuildingDefinition building,int tier,int prosperity=0)
            => BaseIncome(building,tier,prosperity).Food;
        public static int GoldIncome(CrownBuildingDefinition building,int tier,int prosperity=0)
            => BaseIncome(building,tier,prosperity).Gold;
        internal static BuildingYield HeadquartersIncome(int tier)
        {
            var r=DataApi.GetData<CrownRulesData>();long levels=Math.Max(0L,(long)tier-1);
            return new BuildingYield(checked((int)(r.HeadquartersFood+levels*r.HeadquartersFoodPerTier)),
                checked((int)(r.HeadquartersGold+levels*r.HeadquartersGoldPerTier)));
        }
        private static BuildingYield BaseIncome(CrownBuildingDefinition building,int tier,int prosperity)
        {
            if(building.Headquarters)return HeadquartersIncome(tier);
            var r=DataApi.GetData<CrownRulesData>();long percent=100L+(long)r.ProsperityIncomePercent*Math.Clamp(prosperity,0,3);
            return new BuildingYield(checked((int)(checked(building.Food*percent)/100)),checked((int)(checked(building.Gold*percent)/100)));
        }
        public static List<string> RecruitProblems(CrownBattleState s,CrownBuildingState b,ICrownUnitStats d,bool includeResources=true,bool choosePlacement=false)
            =>RecruitProblems(s,b,d,out _,includeResources,choosePlacement);

        internal static List<string> RecruitProblems(CrownBattleState s,CrownBuildingState b,ICrownUnitStats d,
            out string playerNoticeKey,bool includeResources=true,bool choosePlacement=false)
        {
            playerNoticeKey=null;
            var errors=new System.Collections.Generic.List<string>();
            if(b==null || b.Owner!=s.CurrentPlayer || d==null){errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0180"));return errors;}
            d=CrownAttributeRules.ForPlayer(s,b.Owner,d.Id);
            if(CrownMythicRitualRules.Candidate(d.Id)!=null)errors.Add(LocApi.GetLocText("CROWN_RITUAL_ONLY"));
            var heroProblem=CrownHeroRules.RecruitProblem(s,b,d.Id);
            if(heroProblem!=null)errors.Add(heroProblem);
            var a=s.Armies[b.Owner];
            if(Array.IndexOf(CrownFactionCsvData.Get(a.Info.Faction).UnitIds,d.Id)<0)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0181"));
            if(a.Info.Control==CrownPlayerControl.RoleAi && !CrownAiRecruitment.CanRecruit(s,b.Owner,d.Id))errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0182"));
            if(b.Order==CrownOrderKind.Recruit)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0185"));
            if(RecruitmentLimitReached(s,b))
            {
                errors.Add(LocApi.GetLocText("CROWN_RECRUIT_TURN_LIMIT"));
                playerNoticeKey="CROWN_PLAYER_NOTICE_RECRUIT_USED";
            }
            var def=CrownBoardRules.Map(s).Buildings.Find(x=>x.Id==b.Id);
            if(HeadquartersTier(s,b.Owner)<d.Tier)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0187")+d.Tier+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0188"));
            if(!RecruitmentEnabled(def))errors.Add(LocApi.GetLocText("CROWN_RECRUIT_DISABLED"));
            bool supplyMissing=!SupplyAllowed(s,b.Owner,d);
            if(supplyMissing)errors.Add(LocApi.GetLocText("CROWN_SUPPLY_INSUFFICIENT"));
            if(choosePlacement? !CollectRecruitPlacements(s,b,def,d,null) : !RecruitCellAvailable(s,b,d,true))
                errors.Add(LocApi.GetLocText("CROWN_TEXT_0191"));
            CrownAiFiveLayers.RecruitResources(s,b.Owner,out long recruitFood,out long recruitGold);
            int problemsBeforeCosts=errors.Count;
            var cost=RecruitmentCost(s,b,d);
            if(includeResources && recruitFood<cost.Food)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0192"));if(includeResources && recruitGold<cost.Gold)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0193"));
            if(includeResources && a.Economy.Tribute<RecruitTributeCost(s,b,d.Id))errors.Add(LocApi.GetLocText("CROWN_TRIBUTE_INSUFFICIENT"));
            if(problemsBeforeCosts==(supplyMissing?1:0) && (supplyMissing || errors.Count>problemsBeforeCosts))
                playerNoticeKey="CROWN_PLAYER_NOTICE_RESOURCES";
            return errors;
        }
        public static int HeadquartersTier(CrownBattleState s,int player)
        {
            foreach(var def in CrownBoardRules.Map(s).Buildings)
                if(def.Headquarters && CrownBoardRules.Building(s,def.Id).Owner==player) return CrownBoardRules.Building(s,def.Id).Tier;
            return 0;
        }
        public static bool RecruitmentEnabled(CrownBuildingDefinition definition)
            =>definition!=null && (definition.Headquarters || string.IsNullOrEmpty(definition.SettlementTemplateId) ||
                DataApi.GetData<CrownSettlementTemplateCsvData>(definition.SettlementTemplateId)?.RecruitmentEnabled!=false);
        public static bool Blocked(CrownBattleState s,CrownBuildingState b,bool reveal,bool knownOnly=false)
        {
            var def=CrownBoardRules.Map(s).Buildings.Find(d=>d.Id==b.Id); bool blocked=false;
            foreach(var u in s.Units)
            {
                if(!CrownTeamRules.IsEnemy(s,u.Owner,b.Owner) || u.Hp<=0 || !CrownBoardRules.Footprint(u).Intersects(def) || knownOnly && !CrownBoardRules.UnitVisible(s,b.Owner,u)) continue;
                blocked=true;
                if(reveal && b.Owner>=0 && !s.Intel[b.Owner].RevealedUnits.Contains(u.Id)) s.Intel[b.Owner].RevealedUnits.Add(u.Id);
            }
            return blocked;
        }
        public static int LivingUnits(CrownBattleState s,int player)
        {int count=0;foreach(var unit in s.Units)if(unit.Owner==player && unit.Hp>0)count++;return count;}
        public static int PendingUnits(CrownBuildingState building)=>building.Order==CrownOrderKind.Recruit?Math.Max(1,building.ProductionRemaining):0;
        public static int ReservedUnits(CrownBattleState s,int player)
        {int count=LivingUnits(s,player);foreach(var building in s.Buildings)if(building.Owner==player)count+=PendingUnits(building);return count;}
        public static string BuildingError(CrownBattleState s,CrownBuildingState b,bool occupiedSlot,bool reveal,bool knownOnly=false)
        {
            if(b==null || b.Owner!=s.CurrentPlayer) return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0197");
            if(occupiedSlot && b.Order!=CrownOrderKind.None) return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0185");
            if(Blocked(s,b,reveal,knownOnly)) return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0186");
            return null;
        }
        public static string Recruit(CrownBattleState s,CrownBuildingState b,string id,CrownCell? destination=null)
        {
            using var resources=CrownResourceRules.Batch(s);
            if(b==null || b.Owner!=s.CurrentPlayer) return LocApi.GetLocText("CROWN_TEXT_0197");
            if(b.Order==CrownOrderKind.Recruit)return LocApi.GetLocText("CROWN_TEXT_0185");
            if(RecruitmentLimitReached(s,b))return LocApi.GetLocText("CROWN_RECRUIT_TURN_LIMIT");
            var d=CrownAttributeRules.ForPlayer(s,b.Owner,id); var a=s.Armies[b.Owner];
            if(CrownMythicRitualRules.Candidate(id)!=null)return LocApi.GetLocText("CROWN_RITUAL_ONLY");
            if(DataApi.GetData<CrownUnitCsvData>(id)?.IsSummon==true)return LocApi.GetLocText("CROWN_CHANNEL_BUSY");
            var heroProblem=CrownHeroRules.RecruitProblem(s,b,id);if(heroProblem!=null)return heroProblem;
            if(d==null || Array.IndexOf(CrownFactionCsvData.Get(a.Info.Faction).UnitIds,d.Id)<0) return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0181");
            if(a.Info.Control==CrownPlayerControl.RoleAi && !CrownAiRecruitment.CanRecruit(s,b.Owner,id))return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0182");
            if(HeadquartersTier(s,b.Owner)<d.Tier) return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0198");
            var definition=CrownBoardRules.Map(s).Buildings.Find(def=>def.Id==b.Id);
            if(!RecruitmentEnabled(definition))return LocApi.GetLocText("CROWN_RECRUIT_DISABLED");
            int count=d.ProductionCount;
            if(!SupplyAllowed(s,b.Owner,d))return LocApi.GetLocText("CROWN_SUPPLY_INSUFFICIENT");
            if(!destination.HasValue && !RecruitCellAvailable(s,b,d,false))return LocApi.GetLocText("CROWN_TEXT_0191");
            CrownAiFiveLayers.RecruitResources(s,b.Owner,out long recruitFood,out long recruitGold);
            var cost=RecruitmentCost(s,b,d);
            if(recruitFood<cost.Food || recruitGold<cost.Gold) return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0200");
            int tribute=RecruitTributeCost(s,b,id);
            if(a.Economy.Tribute<tribute)return LocApi.GetLocText("CROWN_TRIBUTE_INSUFFICIENT");
            // Plan the complete batch before paying; recruitment never borrows or overwrites a development order.
            var cells=SimplePool<List<CrownCell>>.Alloc();
            try
            {
                if(destination.HasValue)
                {
                    var anchor=destination.Value;
                    string placementError=SelectedSpawnError(s,b,definition,d,anchor);
                    if(placementError!=null)return placementError;
                    cells.Add(anchor);
                    if(!CompleteRecruitPlacement(s,b,definition,d,false,cells))return LocApi.GetLocText("CROWN_TEXT_0191");
                }
                else
                {
                    for(int i=0;i<count;i++)
                    {
                        if(!DeploymentCell(s,b,out var cell,false,d,cells))return LocApi.GetLocText("CROWN_TEXT_0191");
                        cells.Add(cell);
                    }
                }
                a.Economy.Food-=cost.Food;a.Economy.Gold-=cost.Gold;a.Economy.Tribute-=tribute;
                CrownAiFiveLayers.Paid(s,b,d);
                b.SecondRecruitmentUsedThisTurn=b.RecruitmentUsedThisTurn;
                b.RecruitmentUsedThisTurn=true;
                foreach(var cell in cells)
                {
                    var produced=AddUnit(s,id,b.Owner,cell,true);
                    CrownAiFiveLayers.AttachProduced(s,b,produced);a.Info.Recruited++;
                    CrownPresentation.RecordRecruitment(s,produced,definition.Name);
                }
            }
            finally{cells.Clear();cells.CollectToPool();}
            CrownResourceRules.Changed(s);
            return null;
        }
        public static string UpgradeProblem(CrownBattleState s,CrownBuildingState b,bool reveal=false)
            =>UpgradeProblem(s,b,out _,reveal);

        internal static string UpgradeProblem(CrownBattleState s,CrownBuildingState b,out bool resourcesMissing,bool reveal=false)
        {
            resourcesMissing=false;
            if(s==null || b==null || b.Owner<0 || b.Owner>=s.Armies.Length || !s.Buildings.Contains(b))return LocApi.GetLocText("CROWN_TEXT_0197");
            string error=BuildingError(s,b,true,reveal,!reveal); if(error!=null) return error;
            var def=CrownBoardRules.Map(s).Buildings.Find(d=>d.Id==b.Id);
            if(def==null || !def.Headquarters) return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0201");
            if(b.Tier<1 || b.Tier>=3) return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0202");
            if(s.Armies[b.Owner].Info.Control==CrownPlayerControl.RoleAi && b.Tier>=(CrownSetupRules.Role(s.Armies[b.Owner].Info.RoleId)?.MaxBaseTier??0))return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0203");
            var r=DataApi.GetData<CrownRulesData>(); var a=s.Armies[b.Owner]; int i=b.Tier-1;
            resourcesMissing=a.Economy.Food<r.UpgradeFood[i] || a.Economy.Gold<r.UpgradeGold[i];
            if(resourcesMissing)return LocApi.GetLocText("CROWN_TEXT_0200");
            return null;
        }
        public static string Upgrade(CrownBattleState s,CrownBuildingState b)
        {
            using var resources=CrownResourceRules.Batch(s);
            string error=UpgradeProblem(s,b,true);if(error!=null)return error;
            var r=DataApi.GetData<CrownRulesData>();var a=s.Armies[b.Owner];int i=b.Tier-1;
            a.Economy.Food-=r.UpgradeFood[i]; a.Economy.Gold-=r.UpgradeGold[i];
            CompleteUpgrade(s,b);
            CrownAiFiveLayers.PaidDevelopment(s,b.Owner,r.UpgradeFood[i],r.UpgradeGold[i]);
            CrownResourceRules.Changed(s);return null;
        }
        private static void CompleteUpgrade(CrownBattleState state,CrownBuildingState building)
        {
            building.Tier++;
            if(building.Tier==2) building.TierTwoStartOwnTurn=Math.Max(1,state.Armies[building.Owner].Info.OwnTurn);
            if(building.Order==CrownOrderKind.Upgrade)ClearOrder(state,building);
            var definition=CrownBoardRules.Map(state).Buildings.Find(d=>d.Id==building.Id);
            int maximum=CrownSettlementDefenseRules.ConfiguredMaximum(state,definition,building);
            building.Defense=building.Defense>0 || building.MaxDefense==0
                ?(int)Math.Clamp(building.Defense+(long)maximum-building.MaxDefense,0,maximum)
                :0;
            building.MaxDefense=maximum;
            CrownBattleLog.Add(state,new CrownBattleEvent{Kind="主城升级",Player=building.Owner,SubjectId=building.Id,
                Cell=definition.Anchor,HpAfter=building.Tier});
        }
        public static void ClearOrder(CrownBattleState s,CrownBuildingState b)
        {
            b.Order=CrownOrderKind.None; b.UnitId=b.PauseReason=b.ConstructionStageId=null;
            b.SubmittedTurn=b.Remaining=b.PaidFood=b.PaidGold=b.PaidTribute=b.ProductionTotal=b.ProductionRemaining=0;
            b.SubmittedOwner=-1;
            b.AiMobilizationId=0;
            b.AiObjective=null;b.AiObjectiveKind=ECrownStrategicTask.None;
            CrownResourceRules.Changed(s);
        }
        public static string Deploy(CrownBattleState s,CrownBuildingState b,CrownCell cell)
        {
            using var resources=CrownResourceRules.Batch(s);
            // Accepted production retains its reserved deployment when capacity subsequently falls.
            if(b==null || b.Owner!=s.CurrentPlayer) return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0197");
            if(b.Order!=CrownOrderKind.Recruit || b.Remaining!=0) return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0204");
            var heroProblem=CrownHeroRules.RecruitProblem(s,b,b.UnitId,true);if(heroProblem!=null)return heroProblem;
            if(!DeploymentCell(s,b,out cell))
            {
                // An observer may have proposed a cell occupied by a hidden unit.
                // Expose that failed footprint so the same decision is not retried forever.
                if(DeploymentCell(s,b,out var observed,true))
                {
                    var footprint=new CrownUnitFootprint(observed,DataApi.GetData<CrownUnitCsvData>(b.UnitId));
                    foreach(var other in s.Units)
                        if(other.Hp>0 && CrownTeamRules.IsEnemy(s,other.Owner,b.Owner) && footprint.Overlaps(CrownBoardRules.Footprint(other)) && !s.Intel[b.Owner].RevealedUnits.Contains(other.Id))
                            s.Intel[b.Owner].RevealedUnits.Add(other.Id);
                }
                return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0206");
            }
            var produced=AddUnit(s,b.UnitId,b.Owner,cell,true);CrownAiFiveLayers.AttachProduced(s,b,produced);s.Armies[b.Owner].Info.Recruited++;
            var definition=CrownBoardRules.Map(s).Buildings.Find(site=>site.Id==b.Id);
            CrownPresentation.RecordRecruitment(s,produced,definition.Name);
            b.ProductionRemaining--;b.PauseReason=null;
            if(b.ProductionRemaining==0)ClearOrder(s,b);
            CrownResourceRules.Changed(s);
            return null;
        }
        private static bool RecruitCellAvailable(CrownBattleState s,CrownBuildingState b,ICrownUnitStats data,bool knownOnly)
        {
            var def=CrownBoardRules.Map(s).Buildings.Find(x=>x.Id==b.Id);
            for(int i=-1;i<def.Members.Count;i++)
                if(new CrownUnitFootprint(i<0?def.Anchor:def.Members[i],data).Fits(def) && SpawnFootprintError(s,b,data,i<0?def.Anchor:def.Members[i],knownOnly)==null)return true;
            if(data.FootprintWidth>1 || data.FootprintHeight>1)return DeploymentCell(s,b,out _,knownOnly,data);
            if(!knownOnly)
            {
                // Reveal an actual failed placement's hidden blocker, not during UI/AI queries.
                for(int i=-1;i<def.Members.Count;i++)
                {
                    var cell=i<0?def.Anchor:def.Members[i];
                    if(CrownBoardRules.FootprintCost(s,data,cell)<0)continue;
                    RevealSpawnBlockers(s,b,data,cell);
                }
            }
            return false;
        }
        private static void RevealSpawnBlockers(CrownBattleState s,CrownBuildingState b,ICrownUnitStats data,CrownCell cell)
        {
            var footprint=new CrownUnitFootprint(cell,data);
            foreach(var other in s.Units)
                if(other.Hp>0 && CrownTeamRules.IsEnemy(s,other.Owner,b.Owner) && footprint.Overlaps(CrownBoardRules.Footprint(other)) &&
                    !s.Intel[b.Owner].RevealedUnits.Contains(other.Id))
                    s.Intel[b.Owner].RevealedUnits.Add(other.Id);
        }
        public static bool CollectRecruitPlacements(CrownBattleState s,CrownBuildingState b,CrownBuildingDefinition definition,
            ICrownUnitStats data,HashSet<CrownCell> anchors)
        {
            if(definition==null)return false;
            bool found=false;
            var plan=SimplePool<List<CrownCell>>.Alloc();
            try
            {
                for(int i=-1;i<definition.Members.Count;i++)
                {
                    var cell=i<0?definition.Anchor:definition.Members[i];
                    for(int y=0;y<data.FootprintHeight;y++)for(int x=0;x<data.FootprintWidth;x++)
                    {
                        var anchor=new CrownCell(cell.X-x,cell.Y+y);
                        if(anchors!=null && anchors.Contains(anchor) || SpawnFootprintError(s,b,data,anchor,true)!=null)continue;
                        plan.Clear();plan.Add(anchor);
                        if(!CompleteRecruitPlacement(s,b,definition,data,true,plan))continue;
                        if(anchors==null)return true;
                        anchors.Add(anchor);found=true;
                    }
                }
                return found;
            }
            finally{plan.Clear();plan.CollectToPool();}
        }
        private static bool CompleteRecruitPlacement(CrownBattleState s,CrownBuildingState b,CrownBuildingDefinition definition,
            ICrownUnitStats data,bool knownOnly,List<CrownCell> plan)
        {
            for(int i=-1;i<definition.Members.Count && plan.Count<data.ProductionCount;i++)
            {
                var cell=i<0?definition.Anchor:definition.Members[i];
                for(int y=0;y<data.FootprintHeight && plan.Count<data.ProductionCount;y++)
                    for(int x=0;x<data.FootprintWidth && plan.Count<data.ProductionCount;x++)
                    {
                        var anchor=new CrownCell(cell.X-x,cell.Y+y);
                        if(SpawnFootprintError(s,b,data,anchor,knownOnly,plan)==null)plan.Add(anchor);
                    }
            }
            return plan.Count==data.ProductionCount;
        }
        public static bool DeploymentCell(CrownBattleState s,CrownBuildingState b,out CrownCell result,bool knownOnly=false,ICrownUnitStats unitData=null,IReadOnlyList<CrownCell> reservedCells=null)
        {
            var map=CrownBoardRules.Map(s);var def=map.Buildings.Find(d=>d.Id==b.Id);
            var data=unitData??DataApi.GetData<CrownUnitCsvData>(b.UnitId);
            var home=map.Buildings.Find(d=>d.Headquarters && d.Owner==b.Owner);
            var origin=home?.Anchor??def.Anchor;
            result=default;if(data==null)return false;
            var center=def.Anchor;bool found=false,hasCenter=false;
            for(int i=-1;i<def.Members.Count;i++)
            {
                var cell=i<0?def.Anchor:def.Members[i];
                if(CrownBoardRules.FootprintCost(s,data,cell)<0)continue;
                if(!hasCenter || Farther(cell,center,origin)){center=cell;hasCenter=true;}
                if(!new CrownUnitFootprint(cell,data).Fits(def) || SpawnFootprintError(s,b,data,cell,knownOnly,reservedCells)!=null)continue;
                if(!found || Farther(cell,result,origin)){result=cell;found=true;}
            }
            if(found)return true;
            if(!hasCenter)
            {
                long best=long.MaxValue;
                for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
                {var at=new CrownCell(x,y);if(CrownBoardRules.FootprintCost(s,data,at)<0)continue;
                 int gap=new CrownUnitFootprint(at,data).DistanceTo(def.Anchor);if(gap<best){center=at;best=gap;hasCenter=true;}}
                if(!hasCenter)return false;
            }
            // A valid submitted order keeps its deployment opportunity. Search outward
            // from the far side of the village, through walkable terrain, ring by ring.
            var pending=SimplePool<Queue<CrownCell>>.Alloc();var visited=SimplePool<HashSet<CrownCell>>.Alloc();
            pending.Clear();visited.Clear();pending.Enqueue(center);visited.Add(center);
            try
            {
                while(pending.Count>0)
                {
                    int ring=pending.Count;
                    for(int i=0;i<ring;i++)
                    {
                        var cell=pending.Dequeue();
                        if(SpawnFootprintError(s,b,data,cell,knownOnly,reservedCells)==null && (!found || Farther(cell,result,origin)))
                        {result=cell;found=true;}
                        for(int n=0;n<4;n++)
                        {
                            var next=CrownBoardRules.Neighbor(cell,n);
                            if(!map.InBounds(next) || visited.Contains(next) || CrownBoardRules.FootprintCost(s,data,next)<0)continue;
                            visited.Add(next);pending.Enqueue(next);
                        }
                    }
                    if(found)return true;
                }
                return false;
            }
            finally{pending.Clear();pending.CollectToPool();visited.Clear();visited.CollectToPool();}
        }
        private static bool Farther(CrownCell candidate,CrownCell current,CrownCell origin)
        {
            int distance=candidate.Distance(origin),previous=current.Distance(origin);
            return distance>previous || distance==previous && (candidate.Y<current.Y || candidate.Y==current.Y && candidate.X<current.X);
        }
        public static void DeployCompleted(CrownBattleState s)
        {
            using var resources=CrownResourceRules.Batch(s);
            CrownMythicRitualRules.DeployCompleted(s);
            foreach(var b in s.Buildings)
            {
                if(b.Owner!=s.CurrentPlayer || b.Order!=CrownOrderKind.Recruit || b.Remaining!=0)continue;
                int remaining=b.ProductionRemaining;
                for(int attempt=0;attempt<remaining && b.Order==CrownOrderKind.Recruit;attempt++)
                {b.PauseReason=Deploy(s,b,default);if(b.PauseReason!=null)break;}
            }
        }
        public static string DeployFootprintError(CrownBattleState s,CrownBuildingState b,CrownCell cell,bool knownOnly=false)
            =>SpawnFootprintError(s,b,DataApi.GetData<CrownUnitCsvData>(b.UnitId),cell,knownOnly);
        internal static string SelectedSpawnError(CrownBattleState state,CrownBuildingState building,CrownBuildingDefinition definition,ICrownUnitStats stats,CrownCell anchor)
        {
            if(definition==null || !new CrownUnitFootprint(anchor,stats).Intersects(definition))return LocApi.GetLocText("CROWN_TEXT_0191");
            string error=SpawnFootprintError(state,building,stats,anchor,false);
            if(error!=null && SpawnFootprintError(state,building,stats,anchor,true)==null)RevealSpawnBlockers(state,building,stats,anchor);
            return error;
        }
        private static string SpawnFootprintError(CrownBattleState s,CrownBuildingState b,ICrownUnitStats data,CrownCell cell,bool knownOnly,IReadOnlyList<CrownCell> reservedCells=null,bool ritualDeployment=false)
        {
            if(data==null || CrownBoardRules.FootprintCost(s,data,cell)<0)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0207");
            var footprint=new CrownUnitFootprint(cell,data);
            if(!ritualDeployment && CrownMythicRitualRules.BlocksEntry(s,b.Owner,footprint))return LocApi.GetLocText(CrownMythicRitualRules.NoEntryKey);
            if(reservedCells!=null)foreach(var reserved in reservedCells)
                if(footprint.Overlaps(new CrownUnitFootprint(reserved,data)))return LocApi.GetLocText("CROWN_TEXT_0209");
            foreach(var building in CrownBoardRules.Map(s).Buildings)
                if(building.Id!=b.Id && footprint.Intersects(building))return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0208");
            foreach(var other in s.Units)
                if(other.Hp>0 && footprint.Overlaps(CrownBoardRules.Footprint(other)) && (!knownOnly || other.Owner==b.Owner || CrownBoardRules.UnitVisible(s,b.Owner,other)))return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0209");
            return null;
        }
        public static bool LocalDeploymentCell(CrownBattleState state,CrownBuildingState building,ICrownUnitStats data,out CrownCell result,
            bool knownOnly=false,bool ritualDeployment=true)
        {
            result=default;if(data==null)return false;
            var map=CrownBoardRules.Map(state);var home=map.Buildings.Find(x=>x.Id==building.Id);if(home==null)return false;
            for(int i=-1;i<home.Members.Count;i++)
            {
                var cell=i<0?home.Anchor:home.Members[i];
                if(!new CrownUnitFootprint(cell,data).Fits(home) || SpawnFootprintError(state,building,data,cell,knownOnly,ritualDeployment:ritualDeployment)!=null)continue;
                result=cell;return true;
            }
            return false;
        }
        public static CrownUnitState AddUnit(CrownBattleState s,string id,int owner,CrownCell cell,bool acted,int hp=-1,int shield=-1,CrownUnitStartupData startup=null)
        {
            using var resources=CrownResourceRules.Batch(s);
            var d=DataApi.GetData<CrownUnitCsvData>(id)??throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0064")+id);
            var u=ObjectPool<CrownUnitState>.Alloc(); u.Id=s.NextUnitId++; u.UnitId=id; u.Owner=owner;u.Cell=cell;
            try
            {
                // Identity initialization precedes owned-technology filtering and final stat binding.
                CrownBuffRules.Dispatch(s,CrownCombatEventKind.UnitCreating,u);
                CrownHeroRules.Initialize(u);
                if(startup!=null)CrownHeroRules.ApplyStartup(u,startup);
                foreach(string skillId in d.SkillIds)CrownSkillRules.Grant(u,skillId);
                CrownTechnologyRules.ApplyOwnedToUnit(s,u);
                CrownAttributeRules.Bind(s,u); var stats=CrownBoardRules.UnitData(u);
                foreach(string upgradeId in u.HeroUpgrades)
                {
                    var context=TaskApi.CreateContext<TaskContextCrownTechnology>();
                    try
                    {
                        context.State=s;context.Player=owner;context.Unit=u;context.Mode=ECrownTechnologyMode.Spawn;
                        DataApi.GetData<CrownHeroUpgradeCsvData>(upgradeId).Responses.Run(ECrownTaskResponse.Attributes,context);
                    }
                    finally{context.CollectToPool();}
                }
                // Spawn responses may change the maximum; initialize SP only after every modifier.
                stats=CrownBoardRules.UnitData(u);
                var birthSpMode=startup?.BirthSpMode??CrownBirthSpMode.Default;
                if(!Enum.IsDefined(typeof(CrownBirthSpMode),birthSpMode))throw new ArgumentException("Invalid birth SP mode.");
                bool zeroSp=birthSpMode==CrownBirthSpMode.Zero || birthSpMode==CrownBirthSpMode.Default && d.StartWithZeroSp;
                u.Sp=zeroSp?0:stats.SpMax;
                int granted=CrownHeroRules.ModifierAmount(u,"InitialShield");
                int maximumShield=checked(stats.Shield+granted);
                u.GrantedShieldCapacity=granted;
                if(startup!=null && CrownHeroRules.Definition(id)!=null && (hp>stats.Hp || shield>maximumShield))
                    throw new ArgumentException("Initial hero HP or shield exceeds the configured final maximum.");
                u.Hp=hp<0?stats.Hp:Math.Min(hp,stats.Hp);u.Shield=shield<0?maximumShield:Math.Min(shield,maximumShield);
                u.GrantedShieldRemaining=Math.Max(0,u.Shield-stats.Shield);u.Acted=acted;s.Units.Add(u);
            }
            catch { u.CollectToPool();throw; }
            CrownUnitChanges.Notify(s,CrownUnitChangeKind.Spawned,u);
            CrownBuffRules.Dispatch(s,CrownCombatEventKind.UnitSpawned,u);CrownFormationRules.Refresh(s);CrownResourceRules.Changed(s);return u;
        }
        public static void BeginTurn(CrownBattleState s)
        {
            if(s.PendingLog!=null){SettleTurnStart(s,null);return;}
            var completions=SimplePool<List<CrownBattleEvent>>.Alloc();
            try
            {
                SettleTurnStart(s,completions);
                foreach(var entry in completions)CrownBattleLog.Present(s,entry);
            }
            finally{completions.Clear();completions.CollectToPool();}
        }

        private static void SettleTurnStart(CrownBattleState s,List<CrownBattleEvent> completions)
        {
            using var resources=CrownResourceRules.Batch(s);
            int p=s.CurrentPlayer; var a=s.Armies[p]; var r=DataApi.GetData<CrownRulesData>();
            a.Info.OwnTurn++; a.Info.AbilityUsed=false;
            s.PointScenario?.ResetAttackCounts(s);
            // Settle existing holdings before capture so newly captured villages start at zero prosperity.
            CrownActionRules.SettleVillageProsperity(s,p);
            CrownSettlementDefenseRules.Recover(s,p);
            CrownActionRules.SettleVillageCapture(s);
            foreach(var building in s.Buildings)
                if(building.Owner==p)building.RecruitmentUsedThisTurn=building.SecondRecruitmentUsedThisTurn=false;
            // Credit holdings first, then pay existing allies before turn-start recovery effects.
            var settlement=SettleResources(s,p,true,settleRepairs:false,grantIncome:a.Info.OwnTurn>1);
            a.Economy.Food=settlement.Food;a.Economy.Gold=settlement.Gold;a.Economy.Tribute=settlement.Tribute;
            CrownDelayedAreaRules.OwnTurnStarted(s);
            foreach(var unit in s.Units)if(unit.Owner==p)CrownTemporaryShieldRules.Expire(s,unit);
            CrownBuffRules.Dispatch(s,CrownCombatEventKind.OwnTurnStarted,player:p);
            CrownFormationRules.Refresh(s);
            foreach(var intel in s.Intel)intel.RevealedUnits.Clear();
            foreach(var u in s.Units)
            {
                if(u.Healed || u.Owner==p)CrownUnitChanges.Detail(u);
                u.Healed=false;
                if(u.Owner!=p || u.Hp<=0)continue;
                var stats=CrownBoardRules.UnitData(u);
                u.TemporaryArmor=0;u.TemporaryMove=0;u.Shield=checked(stats.Shield+u.GrantedShieldRemaining);
                int regeneration=(int)Math.Min(int.MaxValue,(long)stats.Regeneration+CrownBoardRules.AreaRegeneration(s,u));
                if(regeneration>0 && u.Hp<stats.Hp)
                    CrownHealingRules.ApplySingle(s,u,u,regeneration,regeneration:true);
            }
            // Repair only after recovery; never credit income or charge upkeep a second time.
            if(a.Info.OwnTurn>1)
            {
                var repair=SettleResources(s,p,true,settleIncomeAndUpkeep:false);
                settlement.Food=repair.Food;settlement.Gold=repair.Gold;
                settlement.RepairFood=repair.RepairFood;settlement.RepairGold=repair.RepairGold;
            }
            a.Economy.IncomeFood=settlement.IncomeFood;a.Economy.IncomeGold=settlement.IncomeGold;
            a.Economy.Food=settlement.Food;a.Economy.Gold=settlement.Gold;
            a.Economy.IncomeTribute=settlement.IncomeTribute;a.Economy.Tribute=settlement.Tribute;
            CrownSettlementConstructionRules.CompleteDue(s,completions);
            // Upgrade orders from older battles still settle before research and recruit deployment.
            for(int phase=0;phase<2;phase++)
            {
                if(phase==1)CrownTechnologyRules.Advance(s,p);
                foreach(var b in s.Buildings)
                {
                    var kind=phase==0?CrownOrderKind.Upgrade:CrownOrderKind.Recruit;
                    if(b.Owner!=p || b.Order!=kind)continue;
                    b.PauseReason=kind==CrownOrderKind.Upgrade && Blocked(s,b,true)?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0211"):null;
                    if(b.PauseReason!=null || b.Remaining==0 || b.SubmittedTurn>=a.Info.OwnTurn)continue;
                    b.Remaining--;
                    if(b.Remaining==0 && b.Order==CrownOrderKind.Upgrade)CompleteUpgrade(s,b);
                }
            }
            a.Ai.AiPlan.SavedFood+=settlement.DevelopmentFood;
            a.Ai.AiPlan.SavedGold+=settlement.DevelopmentGold;
            CrownAiFiveLayers.ReserveDevelopment(s);
            CrownChannelRules.CompletePrayers(s);
            foreach(var u in s.Units)if(u.Owner==p && u.Hp>0){u.Acted=false;u.Moved=false;u.MovementSpent=0;if(a.Info.OwnTurn>1 && u.Channel?.Kind!=ECrownChannelKind.Prayer && u.SpRecoveryBlockedOwnTurn!=a.Info.OwnTurn)CrownSkillRules.Restore(u,CrownBoardRules.UnitData(u).SpRecovery);}
            CrownMythicRitualRules.Advance(s);
            DeployCompleted(s);
            CrownBoardRules.UpdateVisibility(s);
            CrownSummonRules.OwnTurnStarted(s);
            CrownSettlementEffectRules.FireBuildingShots(s);
            CrownBoardRules.UpdateVisibility(s);
            bool local=CrownObserver.IsLocal(s,s.CurrentPlayer);
            if(local)s.HumanPlayer=s.CurrentPlayer;
            s.Phase=CrownPhase.Ready;
            s.LastMessage=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0212")+a.Economy.IncomeFood+"/"+a.Economy.IncomeGold;
            CrownResourceRules.Changed(s);
        }
        public struct SettlementPreview
        {
            public int IncomeFood,IncomeGold,IncomeTribute,RepairFood,RepairGold,Food,Gold,Tribute;
            public int UpkeepGold,PaidUpkeepGold,DevelopmentFood,DevelopmentGold;
        }
        public readonly struct BuildingYield
        {
            public readonly int Food,Gold,Tribute;
            public BuildingYield(int food,int gold,int tribute=0){Food=food;Gold=gold;Tribute=tribute;}
        }
        // One callback carries both resources. Forecasts use identical math without committing state.
        public static BuildingYield BuildingIncome(CrownBattleState state,int player,CrownBuildingDefinition building,int tier,int prosperity,bool preview=true,bool clearConstruction=false)
        {
            var current=state?.Buildings.Find(b=>b.Id==building.Id);
            return BuildingIncomeWithStages(state,player,building,tier,prosperity,current?.Owner==player && !clearConstruction?current.CompletedConstruction:null,preview);
        }

        internal static BuildingYield BuildingIncomeWithStages(CrownBattleState state,int player,CrownBuildingDefinition building,int tier,int prosperity,
            IReadOnlyList<CrownSettlementBuiltStage> completed,bool preview=true)
        {
            bool tribute=player>=0 && CrownFactionCsvData.Get(state.Armies[player].Info.Faction).UsesTribute;
            var income=ProjectBuildingIncome(building,tier,prosperity,building.Headquarters || player<0?null:Technologies(state.Armies[player]),state,player,preview,tribute);
            var extra=CrownSettlementEffectRules.Income(player,building,completed,preview);
            var total=ApplyVillageIncomeSources(state,player,building,prosperity,
                new BuildingYield(checked(income.Food+extra.Food),checked(income.Gold+extra.Gold)),preview);
            return WithTribute(state,player,prosperity,total,!building.Headquarters);
        }

        public static BuildingYield KnownBuildingIncome(CrownBattleState state,int observer,CrownBuildingDefinition building,
            int? projectedOwner=null,int? projectedProsperity=null,bool clearConstruction=false)
        {
            int index=CrownBoardRules.Map(state).Buildings.IndexOf(building);
            var intel=state.Intel[observer];int owner=projectedOwner??intel.BuildingOwners[index];
            int tier=Math.Max(1,intel.HeadquartersTiers[index]),prosperity=Math.Max(0,projectedProsperity??intel.Prosperity[index]);
            // No live enemy technology, construction, or ownership is consulted through stale intelligence.
            bool tribute=owner>=0 && CrownFactionCsvData.Get(state.Armies[owner].Info.Faction).UsesTribute;
            var income=ProjectBuildingIncome(building,tier,prosperity,owner==observer?Technologies(state.Armies[observer]):null,state,owner,true,tribute);
            var extra=CrownSettlementEffectRules.Income(owner,building,!clearConstruction && index<intel.Settlements.Count?intel.Settlements[index].Completed:null);
            var total=new BuildingYield(checked(income.Food+extra.Food),checked(income.Gold+extra.Gold));
            total=owner==observer?ApplyVillageIncomeSources(state,owner,building,prosperity,total,true):total;
            return WithTribute(state,owner,prosperity,total,!building.Headquarters && owner==observer);
        }

        public static BuildingYield NextTurnBuildingIncome(CrownBattleState state,int player,CrownBuildingDefinition building)
        {
            var projected=CrownActionRules.NextHolding(state,building,player,state.Fog);
            if(projected.Owner!=player)return default;
            return state.Fog?KnownBuildingIncome(state,player,building,projected.Owner,projected.Prosperity,projected.ClearConstruction):
                BuildingIncome(state,player,building,CrownBoardRules.Building(state,building.Id).Tier,projected.Prosperity,true,projected.ClearConstruction);
        }

        private static BuildingYield WithTribute(CrownBattleState state,int player,int prosperity,BuildingYield income,bool applyTechnology)
        {
            if(player<0)return income;
            if(applyTechnology && prosperity>=3)
            {
                double production=CrownTechnologyRules.Capability(state,player,null,"FullProsperityIncome")?.EffectMultiplier??1;
                income=new BuildingYield(checked((int)Math.Floor(income.Food*(decimal)production)),checked((int)Math.Floor(income.Gold*(decimal)production)));
            }
            var faction=CrownFactionCsvData.Get(state.Armies[player].Info.Faction);
            if(!faction.UsesTribute)return income;
            long contribution=checked((long)income.Food*faction.TributeFoodPercent+(long)income.Gold*faction.TributeGoldPercent);
            double multiplier=applyTechnology?CrownTechnologyRules.Capability(state,player,null,"TributeIncome")?.EffectMultiplier??1:1;
            int tribute=checked((int)Math.Floor(Math.Clamp(prosperity,0,3)*contribution*(decimal)multiplier/100));
            return new BuildingYield(income.Food,income.Gold,tribute);
        }

        public static void SetVillageIncomeSource(CrownBattleState state,int player,CrownVillageIncomeSource source)
        {
            if(state==null || player<0 || player>=state.Armies.Length || string.IsNullOrWhiteSpace(source.Id) || !source.Valid)
                throw new ArgumentException("Invalid permanent village income source");
            var sources=state.Armies[player].Economy.VillageIncomeSources??=new List<CrownVillageIncomeSource>();
            int index=sources.FindIndex(item=>item.Id==source.Id);
            if(index<0)sources.Add(source);else sources[index]=source;
            CrownResourceRules.Changed(state);
        }
        private static BuildingYield ApplyVillageIncomeSources(CrownBattleState state,int player,CrownBuildingDefinition building,int prosperity,BuildingYield income,bool preview)
        {
            if(state==null || player<0 || building.Headquarters)return income;
            var sources=state.Armies[player].Economy.VillageIncomeSources;
            if(sources==null || sources.Count==0)return income;
            var context=TaskApi.CreateContext<TaskContextCrownVillageIncome>();
            try
            {
                context.State=state;context.Player=player;context.Building=building;context.Prosperity=Math.Clamp(prosperity,0,3);
                context.Food=income.Food;context.Gold=income.Gold;context.IsPreview=preview;
                foreach(var source in sources)if(!source.Apply(context))throw new InvalidOperationException("Invalid village income source: "+source.Id);
                return FinalVillageIncome(context);
            }
            finally{context.CollectToPool();}
        }
        private static BuildingYield FinalVillageIncome(TaskContextCrownVillageIncome context)
            =>new(checked((int)Math.Floor(context.Food*context.FoodMultiplier)+context.FoodBonus),
                checked((int)Math.Floor(context.Gold*context.GoldMultiplier)+context.GoldBonus));

        // Publication and runtime execute the same read-only income response, without a synthetic battle.
        internal static BuildingYield ProjectBuildingIncome(CrownBuildingDefinition building,int tier,int prosperity,
            IEnumerable<CrownTechnologyCsvData> technologies,CrownBattleState state=null,int player=-1,bool preview=true,bool suppressProsperity=false)
        {
            var income=BaseIncome(building,tier,suppressProsperity?0:prosperity);
            if(building.Headquarters || technologies==null)return income;
            var context=TaskApi.CreateContext<TaskContextCrownVillageIncome>();
            try
            {
                context.State=state;context.Player=player;context.Building=building;context.Prosperity=Math.Clamp(prosperity,0,3);
                context.Food=income.Food;context.Gold=income.Gold;context.IsPreview=preview;
                foreach(var technology in technologies)
                    technology.Responses.Run(ECrownTaskResponse.VillageIncome,context);
                return FinalVillageIncome(context);
            }
            finally{context.CollectToPool();}
        }
        private static IEnumerable<CrownTechnologyCsvData> Technologies(CrownArmyState army)
        {
            foreach(var id in army.Progression.CompletedTechnologies)
                yield return DataApi.GetData<CrownTechnologyCsvData>(id)
                    ??throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0214")+id);
        }
        internal static BuildingYield ProjectGlobalIncome(IEnumerable<CrownTechnologyCsvData> technologies,int player=-1,bool preview=true)
        {
            var context=TaskApi.CreateContext<TaskContextCrownGlobalIncome>();
            try
            {
                context.Player=player;context.IsPreview=preview;
                foreach(var technology in technologies)technology.Responses.Run(ECrownTaskResponse.GlobalIncome,context);
                return new BuildingYield(context.Food,context.Gold);
            }
            finally{context.CollectToPool();}
        }
        public static double BuildingIncomeValue(CrownBattleState state,int observer,CrownBuildingDefinition building)
        {
            var income=KnownBuildingIncome(state,observer,building);
            return (double)income.Food+2d*income.Gold+2d*income.Tribute;
        }
        // Forecast assumes no further actions. It never advances orders, vision, or RNG.
        public static SettlementPreview PreviewNextTurn(CrownBattleState s,int player)
            =>CrownResourceRules.CanRead(s)?s.Armies[player].Economy.Resources.Value.Forecast:CalculateNextTurn(s,player);
        internal static SettlementPreview CalculateNextTurn(CrownBattleState s,int player)=>SettleResources(s,player,false);
        private static SettlementPreview SettleResources(CrownBattleState s,int player,bool applyRepairs,
            bool settleIncomeAndUpkeep=true,bool settleRepairs=true,bool grantIncome=true)
        {
            var a=s.Armies[player];var map=CrownBoardRules.Map(s);var r=DataApi.GetData<CrownRulesData>();
            var result=new SettlementPreview{Food=a.Economy.Food,Gold=a.Economy.Gold,Tribute=a.Economy.Tribute};
            var ordered=SimplePool<System.Collections.Generic.List<CrownUnitState>>.Alloc();
            var repairs=SimplePool<List<(CrownUnitState Unit,int Hp)>>.Alloc();
            var unpaid=SimplePool<HashSet<int>>.Alloc();
            try
            {
                long incomeFood=0,incomeGold=0,incomeTribute=0;
                foreach(var u in s.Units)
                {
                    if(u.Owner!=player || u.Hp<=0)continue;
                    ordered.Add(u);
                }
                for(int i=0;i<s.Buildings.Count;i++)
                {
                    var b=s.Buildings[i];
                    int owner=!applyRepairs && s.Fog?s.Intel[player].BuildingOwners[i]:b.Owner;
                    if((applyRepairs && owner!=player) || !settleIncomeAndUpkeep || !grantIncome)continue;
                    int tier=!applyRepairs && s.Fog?s.Intel[player].HeadquartersTiers[i]:b.Tier;
                    var def=map.Buildings.Find(d=>d.Id==b.Id);int prosperity=!applyRepairs && s.Fog && i<s.Intel[player].Prosperity.Count?s.Intel[player].Prosperity[i]:b.Prosperity;
                    var income=!applyRepairs?NextTurnBuildingIncome(s,player,def):BuildingIncome(s,player,def,tier,prosperity,false);
                    incomeFood=checked(incomeFood+income.Food);incomeGold=checked(incomeGold+income.Gold);
                    incomeTribute=checked(incomeTribute+income.Tribute);
                }
                var global=settleIncomeAndUpkeep && grantIncome?ProjectGlobalIncome(Technologies(a),player,!applyRepairs):default;
                // Invalid income must fail before any repairs or army balances are committed.
                result.IncomeFood=checked((int)(incomeFood+global.Food));result.IncomeGold=checked((int)(incomeGold+global.Gold));
                result.IncomeFood=Credit(ref result.Food,result.IncomeFood);result.IncomeGold=Credit(ref result.Gold,result.IncomeGold);
                if (grantIncome && settleIncomeAndUpkeep && a.Info.Control==CrownPlayerControl.RoleAi)
                {
                    int percent=CrownSetupRules.Role(a.Info.RoleId)?.DevelopmentIncomePercent??0;
                    int level=UnityEngine.Mathf.Clamp(a.Info.AiResourceLevel,0,CrownSetupRules.MaxAiResourceLevel);
                    int bonusFood=(int)((long)result.IncomeFood*level/10);
                    int bonusGold=(int)((long)result.IncomeGold*level/10);
                    incomeTribute+=incomeTribute*level/10;
                    result.DevelopmentFood=Credit(ref result.Food,(int)((long)result.IncomeFood*percent/100));
                    result.DevelopmentGold=Credit(ref result.Gold,(int)((long)result.IncomeGold*percent/100));
                    result.IncomeFood+=result.DevelopmentFood;
                    result.IncomeGold+=result.DevelopmentGold;
                    result.IncomeFood+=Credit(ref result.Food,bonusFood);
                    result.IncomeGold+=Credit(ref result.Gold,bonusGold);
                }
                result.IncomeTribute=Credit(ref result.Tribute,checked((int)Math.Min(int.MaxValue,incomeTribute)));
                // Id is assigned on joining the army and remains stable throughout the battle.
                ordered.Sort((x,y)=>x.Id.CompareTo(y.Id));
                if(settleIncomeAndUpkeep)foreach(var unit in ordered)
                {
                    int upkeep=GoldUpkeep(s,player,DataApi.GetData<CrownUnitCsvData>(unit.UnitId));
                    if(upkeep==0)continue;
                    result.UpkeepGold=checked(result.UpkeepGold+upkeep);
                    if(result.Gold>=upkeep)
                    {
                        result.Gold-=upkeep;result.PaidUpkeepGold=checked(result.PaidUpkeepGold+upkeep);
                        if(applyRepairs)unit.Buffs.RemoveAll(b=>b.Kind==CrownBuffKind.Arrears);
                    }
                    else
                    {
                        unpaid.Add(unit.Id);
                        if(applyRepairs)
                        {
                            unit.Hp=UnpaidHp(unit,r);
                            CrownBuffRules.Apply(unit,CrownBuffKind.Arrears,int.MaxValue);
                        }
                    }
                }
                if(!settleRepairs)return result;
                // Preserve the established repair priority, independent of upkeep payment order.
                ordered.Sort((x,y)=>x.Cell.Y!=y.Cell.Y?x.Cell.Y.CompareTo(y.Cell.Y):x.Cell.X.CompareTo(y.Cell.X));
                foreach(var u in ordered)
                {
                    var repairBuilding=map.Buildings.Find(b=>CrownBoardRules.Footprint(u).Intersects(b) &&
                        (applyRepairs?CrownBoardRules.Building(s,b.Id).Owner:CrownActionRules.NextHolding(s,b,player,s.Fog).Owner)==player);
                    if(repairBuilding==null)continue;
                    var d=CrownBoardRules.UnitData(u);long limit=((long)d.Hp*r.RepairPercent+99)/100;
                    int food=(int)(((long)d.Food+d.Hp-1)/d.Hp),gold=(int)(((long)d.Gold+d.Hp-1)/d.Hp),hp=u.Hp;
                    if(!applyRepairs && unpaid.Contains(u.Id))hp=UnpaidHp(u,r);
                    if(!applyRepairs)hp=CrownDelayedAreaRules.NextTurnHp(s,u,hp);
                    if(!applyRepairs)hp=(int)Math.Min(d.Hp,(long)hp+d.Regeneration+CrownBoardRules.AreaRegeneration(s,u,true));
                    long count=Math.Max(0,Math.Min(limit,(long)d.Hp-hp));
                    if(food>0)count=Math.Min(count,result.Food/food);
                    if(gold>0)count=Math.Min(count,result.Gold/gold);
                    int spentFood=checked((int)(count*food)),spentGold=checked((int)(count*gold));
                    hp+=checked((int)count);result.Food-=spentFood;result.Gold-=spentGold;
                    result.RepairFood+=spentFood;result.RepairGold+=spentGold;
                    if(applyRepairs)repairs.Add((u,hp));
                }
                foreach(var repair in repairs)repair.Unit.Hp=repair.Hp;
                return result;
            }
            finally {ordered.Clear();ordered.CollectToPool();repairs.Clear();repairs.CollectToPool();unpaid.Clear();unpaid.CollectToPool();}
        }
        private static int Credit(ref int balance,int income)
        {int before=balance;balance=(int)Math.Min(int.MaxValue,(long)balance+income);return balance-before;}
        private static int UnpaidHp(CrownUnitState unit,CrownRulesData rules)
        {
            long loss=((long)CrownBoardRules.UnitData(unit).Hp*rules.UpkeepHpLossPercent+99)/100;
            return (int)Math.Max(1,(long)unit.Hp-loss);
        }
    }
    public readonly struct CrownResourceTotals : IEquatable<CrownResourceTotals>
    {
        public readonly int Food,Gold,Tribute,SupplyUsed,SupplyCapacity;
        public readonly CrownEconomyRules.SettlementPreview Forecast;
        public int NetFood=>Forecast.IncomeFood-Forecast.RepairFood;
        public int NetGold=>Forecast.IncomeGold-Forecast.RepairGold-Forecast.UpkeepGold;
        public int NetTribute=>Forecast.IncomeTribute;
        public CrownResourceTotals(int food,int gold,int used,int capacity,CrownEconomyRules.SettlementPreview forecast,int tribute=0)
        {Food=food;Gold=gold;Tribute=tribute;SupplyUsed=used;SupplyCapacity=capacity;Forecast=forecast;}
        public bool Equals(CrownResourceTotals other)=>Food==other.Food && Gold==other.Gold && Tribute==other.Tribute &&
            SupplyUsed==other.SupplyUsed && SupplyCapacity==other.SupplyCapacity &&
            Forecast.Food==other.Forecast.Food && Forecast.Gold==other.Forecast.Gold &&
            Forecast.IncomeFood==other.Forecast.IncomeFood && Forecast.IncomeGold==other.Forecast.IncomeGold &&
            Forecast.RepairFood==other.Forecast.RepairFood && Forecast.RepairGold==other.Forecast.RepairGold &&
            Forecast.Tribute==other.Forecast.Tribute && Forecast.IncomeTribute==other.Forecast.IncomeTribute &&
            Forecast.UpkeepGold==other.Forecast.UpkeepGold && Forecast.PaidUpkeepGold==other.Forecast.PaidUpkeepGold;
        public override bool Equals(object obj)=>obj is CrownResourceTotals other && Equals(other);
        public override int GetHashCode()=>HashCode.Combine(Food,Gold,Tribute,SupplyUsed,SupplyCapacity);
    }

    /// <summary>Publishes committed resources only from gameplay changes, independently of presentation refreshes.</summary>
    public static class CrownResourceRules
    {
        public readonly struct ChangeBatch : IDisposable
        {
            private readonly CrownBattleState state;
            internal ChangeBatch(CrownBattleState state){this.state=state;if(state!=null)state.ResourceBatchDepth++;}
            public void Dispose()
            {
                if(state==null)return;
                state.ResourceBatchDepth--;
                if(state.ResourceBatchDepth==0)Flush(state);
            }
        }
        public static ChangeBatch Batch(CrownBattleState state)=>new(state);
        internal static bool CanRead(CrownBattleState state)=>state.ResourcesInitialized && !state.ResourcesDirty && state.ResourceBatchDepth==0;
        public static void Initialize(CrownBattleState state)
        {
            state.ResourcesInitialized=true;
            Changed(state);
        }
        public static void Changed(CrownBattleState state)
        {
            if(state==null || !state.ResourcesInitialized)return;
            state.ResourcesDirty=true;
            if(state.ResourceBatchDepth==0)Flush(state);
        }
        private static void Flush(CrownBattleState state)
        {
            if(!state.ResourcesInitialized)return;
            if(state.ResourcesDirty)
            {
                // Finish the complete rule transaction before listeners can read any player's resources.
                var values=SimplePool<List<CrownResourceTotals>>.Alloc();
                try
                {
                    for(int p=0;p<state.Armies.Length;p++)
                    {
                        var army=state.Armies[p];
                        values.Add(new CrownResourceTotals(army.Economy.Food,army.Economy.Gold,
                            checked((int)CrownEconomyRules.CalculateSupplyUsed(state,p)),
                            checked((int)CrownEconomyRules.CalculateSupplyCapacity(state,p)),
                            CrownEconomyRules.CalculateNextTurn(state,p),army.Economy.Tribute));
                    }
                    for(int p=0;p<values.Count;p++)state.Armies[p].Economy.Resources.SetValue(values[p]);
                    state.ResourcesDirty=false;
                }
                finally{values.Clear();values.CollectToPool();}
            }
            UpdateObserver(state);
        }
        public static void UpdateObserver(CrownBattleState state)
        {
            if(state?.ResourcesInitialized==true)state.ResourceObserver.SetValue(CrownObserver.PanelPlayer(state));
        }
        public static void Release(CrownBattleState state)
        {
            if(state==null)return;
            state.ResourcesInitialized=false;state.ResourcesDirty=false;state.ResourceBatchDepth=0;
            state.ResourceObserver.MakeInvalid();
            foreach(var army in state.Armies)army.Economy.Resources.MakeInvalid();
        }
    }

}
