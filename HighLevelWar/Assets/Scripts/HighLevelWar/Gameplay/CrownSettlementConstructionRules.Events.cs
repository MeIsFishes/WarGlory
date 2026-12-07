using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static partial class CrownSettlementConstructionRules
    {
        public static int ConstructionSlot(CrownBuildingDefinition definition,
            IReadOnlyList<CrownSettlementBuiltStage> completed, string routeId)
        {
            foreach(var built in completed) if(built.RouteId==routeId)return built.SlotIndex;
            int count=Template(definition).ConstructionRouteLimit;
            for(int slot=0;slot<count;slot++)
            {
                bool used=false;
                foreach(var built in completed)if(built.SlotIndex==slot){used=true;break;}
                if(!used)return slot;
            }
            throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_RoutesReached");
        }

        public static void CopyKnowledge(CrownSettlementKnowledge source,CrownSettlementKnowledge target)
        {
            if(ReferenceEquals(source,target))return;
            target.UsedBuilds=source.UsedBuilds;target.ConstructionStageId=source.ConstructionStageId;
            target.Defense=source.Defense;target.MaxDefense=source.MaxDefense;
            target.Completed.Clear();
            foreach(var built in source.Completed)target.Completed.Add(built.Copy());
        }

        public static void ReadKnowledge(CrownBuildingState source,CrownSettlementKnowledge target)
        {
            target.UsedBuilds=source.UsedBuilds;
            target.Defense=source.Defense;target.MaxDefense=source.MaxDefense;
            target.ConstructionStageId=source.Order==CrownOrderKind.Construction?source.ConstructionStageId:null;
            target.Completed.Clear();
            foreach(var built in source.CompletedConstruction)target.Completed.Add(built.Copy());
        }

        private static CrownSettlementPartSnapshot[] Parts(CrownBuildingDefinition definition,CrownBuildingState building,string plannedStage=null)
        {
            var parts=SimplePool<List<CrownSettlementPartSnapshot>>.Alloc();
            try
            {
                foreach(var built in building.CompletedConstruction)
                {
                    var stage=Stage(definition,built.StageId,out _)
                        ??throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_ConstructionState",building.Id);
                    parts.Add(new CrownSettlementPartSnapshot{VisualId=stage.VisualId,SlotIndex=built.SlotIndex});
                }
                if(plannedStage!=null || building.Order==CrownOrderKind.Construction)
                {
                    var stage=Stage(definition,plannedStage??building.ConstructionStageId,out var route)
                        ??throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_ConstructionState",building.Id);
                    int slot=ConstructionSlot(definition,building.CompletedConstruction,route.Id);
                    parts.Add(new CrownSettlementPartSnapshot{VisualId=stage.VisualId,SlotIndex=slot,ConstructionSite=true});
                }
                return parts.ToArray();
            }
            finally{parts.CollectToPool();}
        }

        private static CrownSettlementEventSnapshot Snapshot(CrownBattleState state,CrownBuildingDefinition definition,CrownBuildingState building,
            string stageName=null,string plannedStage=null)
        {
            var snapshot=new CrownSettlementEventSnapshot{BuildingId=definition.Id,BuildingName=LocApi.GetLocText(definition.Name),StageName=stageName,
                PreviousOwner=building.Owner,Before=Parts(definition,building,plannedStage)};
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            snapshot.RuleBefore=CrownRuleDiagnostics.Capture(state,building);
#endif
            return snapshot;
        }

        private static void Record(CrownBattleState state,CrownBuildingDefinition definition,CrownBuildingState building,
            CrownSettlementEventSnapshot snapshot,string kind,List<CrownBattleEvent> afterTurnEvents=null)
        {
            snapshot.After=Parts(definition,building);
            bool afterAction=kind==CrownSettlementPresentation.CompletedKind && state.PendingLog!=null;
            var entry=CrownBattleLog.Record(state,new CrownBattleEvent{Kind=kind,Player=snapshot.PreviousOwner,SubjectId=definition.Id,
                Cell=definition.Anchor,Settlement=snapshot},present:afterTurnEvents==null && !afterAction);
            afterTurnEvents?.Add(entry);
            CrownRuleDiagnostics.Settlement(state,building,snapshot,kind);
        }

        /// <summary>Called at a real loss transition, never simply because prosperity currently equals zero.</summary>
        public static bool Clear(CrownBattleState state,CrownBuildingState building,ECrownSettlementClearReason reason)
        {
            using var resources=CrownResourceRules.Batch(state);
            var definition=Definition(state,building);
            if(!Enum.IsDefined(typeof(ECrownSettlementClearReason),reason))throw new ArgumentOutOfRangeException(nameof(reason));
            ValidateState(state,building);
            bool hasConstruction=building.CompletedConstruction.Count>0 || building.Order==CrownOrderKind.Construction || building.UsedBuilds>0;
            if(!hasConstruction)return false;
            var snapshot=Snapshot(state,definition,building);snapshot.ClearReason=reason;
            CrownSettlementEffectRules.RemoveBuildingSources(state,building.Owner,building.Id);
            building.CompletedConstruction.Clear();building.UsedBuilds=0;CrownEconomyRules.ClearOrder(state,building);
            Record(state,definition,building,snapshot,"建筑拆除");
            CrownResourceRules.Changed(state);
            return true;
        }
    }
}
