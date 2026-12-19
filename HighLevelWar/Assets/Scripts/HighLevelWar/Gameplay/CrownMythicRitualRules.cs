using System;
using BbxCommon;
namespace HighLevelWar
{
    /// <summary>Capital development orders are the only source of permanent northern mythic units.</summary>
    public static class CrownMythicRitualRules
    {
        public static CrownMythicRitualCsvData Candidate(string unitId)
        {
            foreach(var row in DataApi.GetEnumerator<CrownMythicRitualCsvData>())if(row.UnitId==unitId)return row;
            return null;
        }
        internal static bool Enabled(CrownFaction faction)=>CrownFactionCsvData.Get(faction).RitualIds.Length>0;
        internal static bool Supports(CrownFaction faction,string unitId)
        {
            foreach(var id in CrownFactionCsvData.Get(faction).RitualIds)
                if(Definition(id).UnitId==unitId)return true;
            return false;
        }
        internal static CrownMythicRitualCsvData Definition(string id)
            =>DataApi.GetData<CrownMythicRitualCsvData>(id)??throw new ArgumentException("Unknown ritual: "+id);

        public static bool HasMythic(CrownBattleState state,int player)
        {
            foreach(var unit in state.Units)if(unit.Owner==player && unit.Hp>0 && Candidate(unit.UnitId)!=null)return true;
            foreach(var building in state.Buildings)if(building.Owner==player && building.Order==CrownOrderKind.Ritual)return true;
            return false;
        }
        public const string StartedKind="仪式开始",InterruptedKind="仪式中断";
        public const float InterruptSeconds=.40f;
        public const string ClearHeadquartersKey="CROWN_RITUAL_CLEAR_HEADQUARTERS";
        public const string NoEntryKey="CROWN_RITUAL_NO_ENTRY";

        public static bool BlocksEntry(CrownBattleState state,int owner,CrownUnitFootprint footprint)
        {
            for(int i=0;i<state.Buildings.Count;i++)
            {
                var order=state.Buildings[i];
                if(order.Order==CrownOrderKind.Ritual && CrownTeamRules.SameTeam(state,owner,order.Owner) &&
                    footprint.Intersects(CrownBoardRules.Map(state).Buildings[i]))return true;
            }
            return false;
        }

        public static void InterruptOccupied(CrownBattleState state)
        {
            for(int i=0;i<state.Buildings.Count;i++)
            {
                var order=state.Buildings[i];
                if(order.Order!=CrownOrderKind.Ritual || order.SubmittedOwner!=order.Owner || order.Owner<0)continue;
                var home=CrownBoardRules.Map(state).Buildings[i];
                foreach(var unit in state.Units)
                {
                    if(unit.Hp<=0 || !CrownTeamRules.IsEnemy(state,order.Owner,unit.Owner) ||
                        !CrownBoardRules.Footprint(unit).Intersects(home))continue;
                    using var resources=CrownResourceRules.Batch(state);
                    RefundHalfAndClear(state,order);
                    CrownBattleLog.Add(state,new CrownBattleEvent{Kind=InterruptedKind,Actor=unit.Id,Target=-1,Player=order.Owner,Cell=home.Anchor});
                    break;
                }
            }
        }

        public static string Problem(CrownBattleState state,CrownBuildingState building,string unitId)
            =>Problem(state,building,unitId,out _);
        internal static string Problem(CrownBattleState state,CrownBuildingState building,string unitId,out bool clearHeadquarters)
        {
            clearHeadquarters=false;
            if(state==null || building==null || !state.Buildings.Contains(building) || building.Owner!=state.CurrentPlayer ||
                building.Owner<0 || building.Owner>=state.Armies.Length)return LocApi.GetLocText("CROWN_TEXT_0197");
            if(!Enabled(state.Armies[building.Owner].Info.Faction))return LocApi.GetLocText("CROWN_RITUAL_NORTHERN_ONLY");
            if(CrownTechnologyRules.Headquarters(state,building.Owner)!=building)return LocApi.GetLocText("CROWN_RITUAL_CAPITAL_ONLY");
            var ritual=Candidate(unitId);var definition=DataApi.GetData<CrownUnitCsvData>(unitId);
            if(ritual==null || definition==null || !Supports(state.Armies[building.Owner].Info.Faction,unitId))return LocApi.GetLocText("CROWN_SKILL_INVALID_TARGET");
            if(HasMythic(state,building.Owner))return LocApi.GetLocText("CROWN_RITUAL_UNIQUE");
            var home=CrownBoardRules.Map(state).Buildings[state.Buildings.IndexOf(building)];
            foreach(var unit in state.Units)
                if(unit.Hp>0 && CrownBoardRules.Footprint(unit).Intersects(home))
                {
                    clearHeadquarters=true;
                    return LocApi.GetLocText(ClearHeadquartersKey);
                }
            string error=CrownEconomyRules.BuildingError(state,building,true);if(error!=null)return error;
            if(building.Tier<definition.Tier)return LocApi.GetLocText("CROWN_TEXT_0198");
            var stats=CrownAttributeRules.ForPlayer(state,building.Owner,unitId);
            if(CrownEconomyRules.SupplyUsed(state,building.Owner)+stats.Supply>CrownEconomyRules.SupplyCapacity(state,building.Owner))return LocApi.GetLocText("CROWN_SUPPLY_INSUFFICIENT");
            CrownAiFiveLayers.RecruitResources(state,building.Owner,out long food,out _);
            if(food<CrownEconomyRules.RecruitmentCost(state,building,stats).Food)return LocApi.GetLocText("CROWN_TEXT_0200");
            return null;
        }
        public static string Start(CrownBattleState state,CrownBuildingState building,string unitId)
        {
            using var resources=CrownResourceRules.Batch(state);
            string error=Problem(state,building,unitId);if(error!=null)return error;
            var row=Candidate(unitId);var stats=CrownAttributeRules.ForPlayer(state,building.Owner,unitId);
            int cost=CrownEconomyRules.RecruitmentCost(state,building,stats).Food;
            state.Armies[building.Owner].Economy.Food-=cost;
            building.Order=CrownOrderKind.Ritual;building.UnitId=unitId;building.Remaining=row.Turns;
            building.SubmittedOwner=building.Owner;building.SubmittedTurn=state.Armies[building.Owner].Info.OwnTurn;
            building.PaidFood=cost;building.PaidGold=building.PaidTribute=0;building.PauseReason=null;
            CrownResourceRules.Changed(state);
            var home=CrownBoardRules.Map(state).Buildings[state.Buildings.IndexOf(building)];
            CrownBattleLog.Add(state,new CrownBattleEvent{Kind=StartedKind,Actor=-1,Target=-1,Player=building.Owner,Cell=home.Anchor});
            return null;
        }
        public static string Cancel(CrownBattleState state,CrownBuildingState building)
        {
            if(building==null || building.Owner!=state.CurrentPlayer || building.Order!=CrownOrderKind.Ritual)return LocApi.GetLocText("CROWN_TEXT_0006");
            using var resources=CrownResourceRules.Batch(state);
            RefundHalfAndClear(state,building);return null;
        }
        private static void RefundHalfAndClear(CrownBattleState state,CrownBuildingState building)
        {
            int refund=building.PaidFood/2;
            state.Armies[building.Owner].Economy.Food=(int)Math.Min(int.MaxValue,(long)state.Armies[building.Owner].Economy.Food+refund);
            CrownEconomyRules.ClearOrder(state,building);
        }
        public static void Validate(CrownBattleState state)
        {
            foreach(var building in state.Buildings)
                if(building.Order==CrownOrderKind.Ritual && (building.Owner!=building.SubmittedOwner || building.Owner<0 ||
                    CrownTechnologyRules.Headquarters(state,building.Owner)!=building))CrownEconomyRules.ClearOrder(state,building);
        }
        public static void Advance(CrownBattleState state)
        {
            Validate(state);
            InterruptOccupied(state);
            foreach(var building in state.Buildings)
            {
                if(building.Owner!=state.CurrentPlayer || building.Order!=CrownOrderKind.Ritual)continue;
                building.PauseReason=null;
                if(building.SubmittedTurn>=state.Armies[building.Owner].Info.OwnTurn)continue;
                if(building.Remaining>0)building.Remaining--;
            }
        }
        public static void DeployCompleted(CrownBattleState state)
        {
            Validate(state);
            InterruptOccupied(state);
            foreach(var building in state.Buildings)
            {
                if(building.Owner!=state.CurrentPlayer || building.Order!=CrownOrderKind.Ritual || building.Remaining!=0)continue;
                var stats=CrownAttributeRules.ForPlayer(state,building.Owner,building.UnitId);
                if(!CrownEconomyRules.LocalDeploymentCell(state,building,stats,out var cell))
                {building.PauseReason=LocApi.GetLocText("CROWN_RITUAL_WAITING");continue;}
                using var resources=CrownResourceRules.Batch(state);
                string id=building.UnitId;int owner=building.Owner;
                // Replace the reservation atomically, before publishing resource changes.
                CrownEconomyRules.ClearOrder(state,building);
                var produced=CrownEconomyRules.AddUnit(state,id,owner,cell,true);
                CrownSummonRules.RecordSpawn(state,produced,Candidate(id).Id);
                CrownAiFiveLayers.AttachProduced(state,building,produced);state.Armies[owner].Info.Recruited++;
                CrownResourceRules.Changed(state);
            }
        }
        public static string OrderLabel(CrownBuildingState building)
        {
            var ritual=Candidate(building.UnitId);int turns=ritual?.Turns??2;
            string progress=building.Remaining==0?LocApi.GetLocText("CROWN_RITUAL_WAITING"):
                LocApi.GetLocText("CROWN_RITUAL_PROGRESS",turns-building.Remaining,turns);
            return LocApi.GetLocText("CROWN_RITUAL_TITLE")+" · "+DataApi.GetData<CrownUnitCsvData>(building.UnitId)?.DisplayName+" · "+progress+
                (string.IsNullOrEmpty(building.PauseReason) || building.PauseReason==progress?"":" · "+building.PauseReason);
        }
    }
}
