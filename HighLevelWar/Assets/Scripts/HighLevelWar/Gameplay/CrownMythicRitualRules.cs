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
        public static bool HasMythic(CrownBattleState state,int player)
        {
            foreach(var unit in state.Units)if(unit.Owner==player && unit.Hp>0 && Candidate(unit.UnitId)!=null)return true;
            foreach(var building in state.Buildings)if(building.Owner==player && building.Order==CrownOrderKind.Ritual)return true;
            return false;
        }
        public static string Problem(CrownBattleState state,CrownBuildingState building,string unitId,bool reveal=false)
        {
            if(state==null || building==null || !state.Buildings.Contains(building) || building.Owner!=state.CurrentPlayer ||
                building.Owner<0 || building.Owner>=state.Armies.Length)return LocApi.GetLocText("CROWN_TEXT_0197");
            if(state.Armies[building.Owner].Info.Faction!=CrownFaction.Northern)return LocApi.GetLocText("CROWN_RITUAL_NORTHERN_ONLY");
            if(CrownTechnologyRules.Headquarters(state,building.Owner)!=building)return LocApi.GetLocText("CROWN_RITUAL_CAPITAL_ONLY");
            var ritual=Candidate(unitId);var definition=DataApi.GetData<CrownUnitCsvData>(unitId);
            if(ritual==null || definition==null)return LocApi.GetLocText("CROWN_SKILL_INVALID_TARGET");
            if(HasMythic(state,building.Owner))return LocApi.GetLocText("CROWN_RITUAL_UNIQUE");
            string error=CrownEconomyRules.BuildingError(state,building,true,reveal,!reveal);if(error!=null)return error;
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
            string error=Problem(state,building,unitId,true);if(error!=null)return error;
            var row=Candidate(unitId);var stats=CrownAttributeRules.ForPlayer(state,building.Owner,unitId);
            int cost=CrownEconomyRules.RecruitmentCost(state,building,stats).Food;
            state.Armies[building.Owner].Economy.Food-=cost;
            building.Order=CrownOrderKind.Ritual;building.UnitId=unitId;building.Remaining=row.Turns;
            building.SubmittedOwner=building.Owner;building.SubmittedTurn=state.Armies[building.Owner].Info.OwnTurn;
            building.PaidFood=cost;building.PaidGold=building.PaidTribute=0;building.PauseReason=null;
            CrownAiFiveLayers.PaidDevelopment(state,building.Owner);CrownResourceRules.Changed(state);
            return null;
        }
        public static string Cancel(CrownBattleState state,CrownBuildingState building)
        {
            if(building==null || building.Owner!=state.CurrentPlayer || building.Order!=CrownOrderKind.Ritual)return LocApi.GetLocText("CROWN_TEXT_0006");
            using var resources=CrownResourceRules.Batch(state);
            int refund=building.PaidFood/2;
            state.Armies[building.Owner].Economy.Food=(int)Math.Min(int.MaxValue,(long)state.Armies[building.Owner].Economy.Food+refund);
            CrownEconomyRules.ClearOrder(state,building);return null;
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
            foreach(var building in state.Buildings)
            {
                if(building.Owner!=state.CurrentPlayer || building.Order!=CrownOrderKind.Ritual)continue;
                building.PauseReason=CrownEconomyRules.Blocked(state,building,true)?LocApi.GetLocText("CROWN_RITUAL_BLOCKED"):null;
                if(building.PauseReason!=null || building.SubmittedTurn>=state.Armies[building.Owner].Info.OwnTurn)continue;
                if(building.Remaining>0)building.Remaining--;
            }
        }
        public static void DeployCompleted(CrownBattleState state)
        {
            Validate(state);
            foreach(var building in state.Buildings)
            {
                if(building.Owner!=state.CurrentPlayer || building.Order!=CrownOrderKind.Ritual || building.Remaining!=0)continue;
                if(CrownEconomyRules.Blocked(state,building,true))
                {building.PauseReason=LocApi.GetLocText("CROWN_RITUAL_BLOCKED");continue;}
                var stats=CrownAttributeRules.ForPlayer(state,building.Owner,building.UnitId);
                if(!CrownEconomyRules.LocalDeploymentCell(state,building,stats,out var cell))
                {building.PauseReason=LocApi.GetLocText("CROWN_RITUAL_WAITING");continue;}
                using var resources=CrownResourceRules.Batch(state);
                string id=building.UnitId;int owner=building.Owner;
                // Replace the reservation atomically, before publishing resource changes.
                CrownEconomyRules.ClearOrder(state,building);
                var produced=CrownEconomyRules.AddUnit(state,id,owner,cell,true);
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
