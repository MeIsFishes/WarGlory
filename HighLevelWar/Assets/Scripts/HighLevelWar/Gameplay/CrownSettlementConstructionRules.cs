using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Settlement construction completes immediately, independently of production orders.</summary>
    public static partial class CrownSettlementConstructionRules
    {
        internal static CrownBuildingDefinition Definition(CrownBattleState state,CrownBuildingState building)
        {
            if(state==null || building==null || !state.Buildings.Contains(building))
                throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TargetMissing");
            return CrownBoardRules.Map(state).Buildings.Find(b=>b.Id==building.Id)
                ??throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TargetMissing");
        }

        internal static CrownSettlementTemplateCsvData Template(CrownBuildingDefinition definition)
            =>string.IsNullOrEmpty(definition.SettlementTemplateId)?null:
                DataApi.GetData<CrownSettlementTemplateCsvData>(definition.SettlementTemplateId);

        public static CrownSettlementStageDefinition Stage(CrownBuildingDefinition definition,string id,
            out CrownSettlementRouteDefinition route)
        {
            route=null;
            if(definition?.SettlementMenu?.Routes==null || string.IsNullOrEmpty(id))return null;
            foreach(var candidate in definition.SettlementMenu.Routes)
                foreach(var stage in candidate.Stages)
                    if(stage.Id==id){route=candidate;return stage;}
            return null;
        }

        public static int ReservedBuilds(CrownBuildingState building)=>building?.Order==CrownOrderKind.Construction?1:0;

        public static void ValidateState(CrownBattleState state,CrownBuildingState building)
        {
            var definition=Definition(state,building);var template=Template(definition);
            CrownSettlementMenuRules.ValidateStructure(definition.SettlementMenu,template);
            if(building.CompletedConstruction==null || building.UsedBuilds<0 ||
                building.Owner< -1 || building.Owner>=state.Armies.Length ||
                !Enum.IsDefined(typeof(CrownOrderKind),building.Order))
                throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_ConstructionState",building.Id);
            var routes=SimplePool<HashSet<string>>.Alloc();var slots=SimplePool<HashSet<int>>.Alloc();
            var groups=SimplePool<HashSet<string>>.Alloc();
            try
            {
                long used=0;
                foreach(var built in building.CompletedConstruction)
                {
                    if(built==null)throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_ConstructionState",building.Id);
                    var stage=Stage(definition,built.StageId,out var route);
                    if(stage==null || route.Id!=built.RouteId || !routes.Add(route.Id) || template==null ||
                        built.SlotIndex<0 || built.SlotIndex>=template.ConstructionRouteLimit || !slots.Add(built.SlotIndex) ||
                        !string.IsNullOrEmpty(route.MutexGroup) && !groups.Add(route.MutexGroup))
                        throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_ConstructionState",building.Id);
                    used+=stage.Level;
                }
                if(used!=building.UsedBuilds || routes.Count>(definition.SettlementMenu?.MaxRoutes??0) ||
                    used>(template?.BuildLimit??0) || building.Owner<0 && (used>0 || ReservedBuilds(building)>0))
                    throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_ConstructionState",building.Id);
                if(building.Order==CrownOrderKind.Construction)
                {
                    var stage=Stage(definition,building.ConstructionStageId,out var route);
                    string problem=Eligibility(definition,building,stage,route);
                    if(problem!=null || building.Remaining!=1 || building.SubmittedTurn<0 ||
                        building.SubmittedTurn>state.Armies[building.Owner].Info.OwnTurn ||
                        building.PaidFood!=stage.Food || building.PaidGold!=stage.Gold)
                        throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_ConstructionState",building.Id);
                }
                else if(!string.IsNullOrEmpty(building.ConstructionStageId))
                    throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_ConstructionState",building.Id);
                CrownSettlementEffectRules.ValidateBuildingSources(state,building,definition);
            }
            finally{routes.CollectToPool();slots.CollectToPool();groups.CollectToPool();}
        }

        internal static string Eligibility(CrownBuildingDefinition definition,CrownBuildingState building,
            CrownSettlementStageDefinition stage,CrownSettlementRouteDefinition route)
        {
            if(stage==null || route==null)return BbxCommon.LocApi.GetLocText("CROWN_CONSTRUCTION_StageMissing");
            var template=Template(definition);
            if(definition.Headquarters || template==null || template.BuildLimit<=building.UsedBuilds)
                return BbxCommon.LocApi.GetLocText("CROWN_CONSTRUCTION_AllowanceReached");
            var existing=building.CompletedConstruction.Find(b=>b.RouteId==route.Id);
            if(existing==null)
            {
                if(stage.Level!=1)return BbxCommon.LocApi.GetLocText("CROWN_CONSTRUCTION_PreviousRequired");
                if(building.CompletedConstruction.Count>=definition.SettlementMenu.MaxRoutes)
                    return BbxCommon.LocApi.GetLocText("CROWN_CONSTRUCTION_RoutesReached");
                foreach(var built in building.CompletedConstruction)
                {
                    Stage(definition,built.StageId,out var chosen);
                    if(!string.IsNullOrEmpty(route.MutexGroup) && chosen.MutexGroup==route.MutexGroup)
                        return BbxCommon.LocApi.GetLocText("CROWN_CONSTRUCTION_RouteLocked");
                }
            }
            else if(stage.PreviousStageId!=existing.StageId)
                return BbxCommon.LocApi.GetLocText("CROWN_CONSTRUCTION_PreviousRequired");
            return null;
        }

        public static List<string> Problems(CrownBattleState state,CrownBuildingState building,string stageId,bool includeResources=true)
        {
            var errors=new List<string>();
            if(state==null || building==null || building.Owner!=state.CurrentPlayer || building.Owner<0 ||
                building.Owner>=state.Armies.Length || !state.Buildings.Contains(building))
            {errors.Add(BbxCommon.LocApi.GetLocText("CROWN_CONSTRUCTION_NotOwner"));return errors;}
            if(state.Phase!=CrownPhase.Ready || state.Winner!=-2 || state.Armies[building.Owner].Info.Defeated)
            {errors.Add(LocApi.GetLocText("CROWN_TEXT_0005"));return errors;}
            if(building.Order==CrownOrderKind.Construction)
            {errors.Add(LocApi.GetLocText("CROWN_TEXT_0185"));return errors;}
            try
            {
                var definition=Definition(state,building);
                CrownSettlementMenuRules.ValidateMenu(definition,DataApi.GetData<CrownMapCatalogData>());
                ValidateState(state,building);
                var stage=Stage(definition,stageId,out var route);
                string problem=Eligibility(definition,building,stage,route);
                if(problem!=null){errors.Add(problem);return errors;}
                problem=CrownUnitBonusRules.ConstructionProblem(state,building,stage);
                if(problem!=null){errors.Add(problem);return errors;}
                // Authoritative ActiveMap is a frozen configuration. Recheck before paying, including cross-site effects.
                CrownSettlementCombinationRules.Validate(CrownBoardRules.Map(state));
                if(includeResources)
                {
                    var army=state.Armies[building.Owner];
                    if(army.Economy.Food<stage.Food)errors.Add(LocApi.GetLocText("CROWN_TEXT_0192"));
                    if(army.Economy.Gold<stage.Gold)errors.Add(LocApi.GetLocText("CROWN_TEXT_0193"));
                }
            }
            catch(ArgumentException error){errors.Add(error.Message);}
            catch(OverflowException){errors.Add(BbxCommon.LocApi.GetLocText("CROWN_CONSTRUCTION_CombinedIncome",building.Id));}
            return errors;
        }

        public static string Start(CrownBattleState state,CrownBuildingState building,string stageId,string bonusUnitId=null)
        {
            using var resources=CrownResourceRules.Batch(state);
            var problems=Problems(state,building,stageId);
            if(problems.Count>0)return string.Join("\n",problems);
            var definition=Definition(state,building);var stage=Stage(definition,stageId,out var route);var army=state.Armies[building.Owner];
            if(CrownUnitBonusRules.RequiresConstructionSelection(state,building,stageId))
            {
                string problem=string.IsNullOrEmpty(bonusUnitId)?LocApi.GetLocText("CROWN_BONUS_UI_Choose"):
                    CrownUnitBonusRules.CandidateProblem(state,building,bonusUnitId,stageId);
                if(problem!=null)return problem;
                building.AssignedBonusUnitId=bonusUnitId;
            }
            else if(!string.IsNullOrEmpty(bonusUnitId) && bonusUnitId!=building.AssignedBonusUnitId)
                return LocApi.GetLocText("CROWN_BONUS_AlreadyAssigned");
            army.Economy.Food-=stage.Food;army.Economy.Gold-=stage.Gold;
            Complete(state,definition,building,stage,route);
            return null;
        }

        public static string Cancel(CrownBattleState state,CrownBuildingState building)
        {
            using var resources=CrownResourceRules.Batch(state);
            if(state==null || building==null || !state.Buildings.Contains(building) || building.Owner!=state.CurrentPlayer ||
                building.Owner<0 || building.Owner>=state.Armies.Length ||
                building.Order!=CrownOrderKind.Construction)return LocApi.GetLocText("CROWN_TEXT_0006");
            if(state.Phase!=CrownPhase.Ready || state.Winner!=-2 || state.Armies[building.Owner].Info.Defeated)
                return LocApi.GetLocText("CROWN_TEXT_0005");
            ValidateState(state,building);
            var definition=Definition(state,building);var stage=Stage(definition,building.ConstructionStageId,out _);
            var snapshot=Snapshot(state,definition,building,stage?.Name);
            CrownEconomyRules.ClearOrder(state,building);
            Record(state,definition,building,snapshot,"取消建造");
            CrownResourceRules.Changed(state);
            return null;
        }

        public static void CompleteDue(CrownBattleState state)
        {
            using var resources=CrownResourceRules.Batch(state);
            foreach(var definition in CrownBoardRules.Map(state).Buildings)
            {
                var building=CrownBoardRules.Building(state,definition.Id);
                if(building==null || building.Owner!=state.CurrentPlayer || building.Order!=CrownOrderKind.Construction ||
                    building.SubmittedTurn>=state.Armies[building.Owner].Info.OwnTurn)continue;
                ValidateState(state,building);
                var stage=Stage(definition,building.ConstructionStageId,out var route);
                CrownEconomyRules.ClearOrder(state,building);
                Complete(state,definition,building,stage,route);
            }
        }

        private static void Complete(CrownBattleState state,CrownBuildingDefinition definition,CrownBuildingState building,
            CrownSettlementStageDefinition stage,CrownSettlementRouteDefinition route)
        {
            var snapshot=Snapshot(state,definition,building,stage.Name);
            var replacement=SimplePool<List<CrownSettlementBuiltStage>>.Alloc();
            try
            {
                int slot=ConstructionSlot(definition,building.CompletedConstruction,route.Id);
                foreach(var built in building.CompletedConstruction)
                    if(built.RouteId!=route.Id)replacement.Add(built.Copy());
                replacement.Add(new CrownSettlementBuiltStage{RouteId=route.Id,StageId=stage.Id,SlotIndex=slot});
                replacement.Sort((a,b)=>a.SlotIndex.CompareTo(b.SlotIndex));
                CrownSettlementEffectRules.ReplaceBuildingSources(state,building,definition,replacement);
                building.CompletedConstruction.Clear();building.CompletedConstruction.AddRange(replacement);
                building.UsedBuilds++;
                Record(state,definition,building,snapshot,"建筑完成");
                CrownResourceRules.Changed(state);
            }
            finally{replacement.CollectToPool();}
        }
    }
}
