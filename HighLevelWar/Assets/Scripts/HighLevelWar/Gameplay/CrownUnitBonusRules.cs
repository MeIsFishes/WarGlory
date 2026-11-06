using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Building-backed loadouts. Buildings own assignments; army sources are their attribute projection.</summary>
    public static class CrownUnitBonusRules
    {
        public static string Icon(ECrownUnitBonusKind kind) => "Crown_Bonus_" + kind;
        public static string Name(ECrownUnitBonusKind kind) => BbxCommon.LocApi.GetLocText(kind switch
        {
            ECrownUnitBonusKind.Health => "CROWN_BONUS_Health",
            ECrownUnitBonusKind.Attack => "CROWN_BONUS_Attack",
            ECrownUnitBonusKind.Armor => "CROWN_BONUS_Armor",
            ECrownUnitBonusKind.Recruitment => "CROWN_BONUS_Recruitment",
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        });
        public static ECrownUnitBonusKind Kind(CrownBuildingDefinition definition)
            => definition?.SettlementMenu?.BonusKind ?? ECrownUnitBonusKind.None;

        public static void FillRoster(CrownFaction faction, List<CrownUnitCsvData> roster)
        {
            roster.Clear();
            foreach (string id in CrownFactionCsvData.Get(faction).UnitIds)
            {
                var unit = DataApi.GetData<CrownUnitCsvData>(id);
                if (unit != null && !unit.IsSummon && (unit.Tags & (ECrownUnitTag.Hero | ECrownUnitTag.Summon)) == 0)
                    roster.Add(unit);
            }
        }

        /// <summary>Called once by the battle load item, before any orders or units are created.</summary>
        public static void Initialize(CrownBattleState state)
        {
            var roster = SimplePool<List<CrownUnitCsvData>>.Alloc();
            try
            {
                foreach (var army in state.Armies)
                {
                    if (army.Progression.BonusCapacities.Count != 0) throw new InvalidOperationException("Bonus capacities already initialized");
                    FillRoster(army.Info.Faction, roster);
                    foreach (var unit in roster)
                        army.Progression.BonusCapacities.Add(new CrownUnitBonusCapacity
                        { UnitId = unit.Id, Capacity = unit.BonusCapacity < 0 ? unit.Tier == 3 ? 3 : 2 : unit.BonusCapacity });
                }
            }
            finally { roster.CollectToPool(); }
        }

        public static int Capacity(CrownBattleState state, int player, string unitId)
            => state.Armies[player].Progression.BonusCapacities.Find(entry => entry.UnitId == unitId)?.Capacity ?? 0;

        public static int Used(CrownBattleState state, int player, string unitId)
        {
            int used = 0;
            foreach (var building in state.Buildings)
                if (building.Owner == player && building.AssignedBonusUnitId == unitId) used++;
            return used;
        }

        public static CrownBuildingState Pending(CrownBattleState state, int player)
        {
            if (state == null || player < 0 || player >= state.Armies.Length) return null;
            foreach (var definition in CrownBoardRules.Map(state).Buildings)
            {
                if (Kind(definition) == ECrownUnitBonusKind.None) continue;
                var building = CrownBoardRules.Building(state, definition.Id);
                if (building?.Owner == player && building.CompletedConstruction.Count > 0 && string.IsNullOrEmpty(building.AssignedBonusUnitId))
                    return building;
            }
            return null;
        }

        public static int PendingCount(CrownBattleState state, int player)
        {
            int count = 0;
            foreach (var definition in CrownBoardRules.Map(state).Buildings)
            {
                var building = CrownBoardRules.Building(state, definition.Id);
                if (Kind(definition) != ECrownUnitBonusKind.None && building?.Owner == player &&
                    building.CompletedConstruction.Count > 0 && string.IsNullOrEmpty(building.AssignedBonusUnitId)) count++;
            }
            return count;
        }

        public static CrownSettlementStageDefinition CurrentStage(CrownBattleState state, CrownBuildingState building)
        {
            if (building == null || building.CompletedConstruction.Count == 0) return null;
            var definition = CrownSettlementConstructionRules.Definition(state, building);
            return CrownSettlementConstructionRules.Stage(definition, building.CompletedConstruction[0].StageId, out _);
        }

        public static bool HasKind(CrownBattleState state, int player, string unitId, ECrownUnitBonusKind kind)
        {
            foreach (var definition in CrownBoardRules.Map(state).Buildings)
            {
                if (Kind(definition) != kind) continue;
                var building = CrownBoardRules.Building(state, definition.Id);
                if (building?.Owner == player && building.AssignedBonusUnitId == unitId) return true;
            }
            return false;
        }

        public static string ConstructionProblem(CrownBattleState state, CrownBuildingState building, CrownSettlementStageDefinition stage)
        {
            var definition = CrownSettlementConstructionRules.Definition(state, building);
            if (Kind(definition) == ECrownUnitBonusKind.None || stage.Level > 1) return null;
            return CanComplete(state, building.Owner, null, null, Kind(definition)) ? null : BbxCommon.LocApi.GetLocText("CROWN_BONUS_NoCandidate");
        }

        public static bool RequiresConstructionSelection(CrownBattleState state,CrownBuildingState building,string stageId)
        {
            if(state==null || building==null || !state.Buildings.Contains(building))return false;
            var definition=CrownSettlementConstructionRules.Definition(state,building);
            return Kind(definition)!=ECrownUnitBonusKind.None && building.CompletedConstruction.Count==0 &&
                CrownSettlementConstructionRules.Stage(definition,stageId,out _)?.Level==1;
        }

        public static string CandidateProblem(CrownBattleState state, CrownBuildingState building, string unitId,string constructionStageId=null)
        {
            if (state == null || building == null || building.Owner < 0 || building.Owner >= state.Armies.Length ||
                !state.Buildings.Contains(building)) return BbxCommon.LocApi.GetLocText("CROWN_BONUS_InvalidSource");
            var definition = CrownSettlementConstructionRules.Definition(state, building);
            var kind = Kind(definition);
            if (kind == ECrownUnitBonusKind.None || (constructionStageId==null?building.CompletedConstruction.Count==0:
                !RequiresConstructionSelection(state,building,constructionStageId))) return BbxCommon.LocApi.GetLocText("CROWN_BONUS_InvalidSource");
            if (!string.IsNullOrEmpty(building.AssignedBonusUnitId)) return BbxCommon.LocApi.GetLocText("CROWN_BONUS_AlreadyAssigned");
            if (string.IsNullOrEmpty(unitId)) return BbxCommon.LocApi.GetLocText("CROWN_BONUS_InvalidUnit");
            var unit = DataApi.GetData<CrownUnitCsvData>(unitId);
            if (unit == null || unit.IsSummon || (unit.Tags & (ECrownUnitTag.Hero | ECrownUnitTag.Summon)) != 0 ||
                Array.IndexOf(CrownFactionCsvData.Get(state.Armies[building.Owner].Info.Faction).UnitIds, unitId) < 0)
                return BbxCommon.LocApi.GetLocText("CROWN_BONUS_InvalidUnit");
            if (unit.Tier > CrownEconomyRules.HeadquartersTier(state, building.Owner)) return BbxCommon.LocApi.GetLocText("CROWN_BONUS_Locked", unit.Tier);
            if (HasKind(state, building.Owner, unitId, kind)) return BbxCommon.LocApi.GetLocText("CROWN_BONUS_DuplicateKind");
            if (Used(state, building.Owner, unitId) >= Capacity(state, building.Owner, unitId)) return BbxCommon.LocApi.GetLocText("CROWN_BONUS_Full");
            return CanComplete(state, building.Owner, building, unitId, ECrownUnitBonusKind.None) ? null : BbxCommon.LocApi.GetLocText("CROWN_BONUS_Reserve");
        }

        public static string Assign(CrownBattleState state, CrownBuildingState building, string unitId)
        {
            if (state == null || state.Phase != CrownPhase.Ready || state.Winner != -2 ||
                building == null || building.Owner != state.CurrentPlayer || Pending(state, state.CurrentPlayer) != building)
                return BbxCommon.LocApi.GetLocText("CROWN_BONUS_InvalidSource");
            string problem = CandidateProblem(state, building, unitId);
            if (problem != null) return problem;
            var definition = CrownSettlementConstructionRules.Definition(state, building);
            building.AssignedBonusUnitId = unitId;
            try { CrownSettlementEffectRules.ReplaceBuildingSources(state, building, definition, building.CompletedConstruction); }
            catch { building.AssignedBonusUnitId = null; throw; }
            state.LastMessage = BbxCommon.LocApi.GetLocText("CROWN_BONUS_Assigned", DataApi.GetData<CrownUnitCsvData>(unitId).DisplayName, Name(Kind(definition)));
            return null;
        }

        public static CrownAction? AiAssignment(CrownBattleState state)
        {
            var building = Pending(state, state.CurrentPlayer);
            if (building == null) return null;
            var roster = SimplePool<List<CrownUnitCsvData>>.Alloc();
            try
            {
                FillRoster(state.Armies[state.CurrentPlayer].Info.Faction, roster);
                foreach (var unit in roster)
                    if (CandidateProblem(state, building, unit.Id) == null)
                        return new CrownAction { Kind = CrownActionKind.AssignUnitBonus, Player = state.CurrentPlayer,
                            Revision = state.Revision, Building = building.Id, RecruitId = unit.Id };
            }
            finally { roster.CollectToPool(); }
            throw new InvalidOperationException("An admitted bonus source has no legal assignment: " + building.Id);
        }

        // Four category supplies -> one edge per category/type pair -> remaining per-type capacity.
        // A full flow proves that every unfinished source can be assigned without choosing targets early.
        private static bool CanComplete(CrownBattleState state, int player, CrownBuildingState assigning, string target, ECrownUnitBonusKind extra)
        {
            var roster = SimplePool<List<CrownUnitCsvData>>.Alloc();
            var graph = ObjectPool<AssignmentFlow>.Alloc();
            try
            {
                FillRoster(state.Armies[player].Info.Faction, roster);
                int sink = roster.Count + 5;
                graph.Reset(sink + 1);
                int total = 0;
                foreach (var definition in CrownBoardRules.Map(state).Buildings)
                {
                    var kind = Kind(definition);
                    if (kind == ECrownUnitBonusKind.None) continue;
                    var building = CrownBoardRules.Building(state, definition.Id);
                    if (building?.Owner != player || building == assigning || !string.IsNullOrEmpty(building.AssignedBonusUnitId)) continue;
                    if (building.CompletedConstruction.Count == 0 && building.Order != CrownOrderKind.Construction) continue;
                    graph.Add(0, (int)kind, 1); total++;
                }
                if (extra != ECrownUnitBonusKind.None) { graph.Add(0, (int)extra, 1); total++; }
                var assigningKind = assigning == null ? ECrownUnitBonusKind.None : Kind(CrownSettlementConstructionRules.Definition(state, assigning));
                int tier = CrownEconomyRules.HeadquartersTier(state, player);
                for (int i = 0; i < roster.Count; i++)
                {
                    var unit = roster[i];
                    if (unit.Tier > tier) continue;
                    int remaining = Capacity(state, player, unit.Id) - Used(state, player, unit.Id) - (unit.Id == target ? 1 : 0);
                    if (remaining < 0) return false;
                    graph.Add(i + 5, sink, Math.Min(total, remaining));
                    for (int k = 1; k <= 4; k++)
                        if (!(unit.Id == target && assigningKind == (ECrownUnitBonusKind)k) && !HasKind(state, player, unit.Id, (ECrownUnitBonusKind)k))
                            graph.Add(k, i + 5, 1);
                }
                return graph.Maximum(0, sink) == total;
            }
            finally { graph.CollectToPool(); roster.CollectToPool(); }
        }

        private sealed class AssignmentFlow : PooledObject
        {
            public AssignmentFlow() { }
            private int[,] m_Capacity = new int[0, 0];
            private int[] m_Previous = Array.Empty<int>(), m_Queue = Array.Empty<int>();
            private int m_Count;
            public void Reset(int count)
            {
                m_Count = count;
                if (m_Previous.Length < count)
                { m_Capacity = new int[count, count]; m_Previous = new int[count]; m_Queue = new int[count]; }
                else Array.Clear(m_Capacity, 0, m_Capacity.Length);
            }
            public void Add(int from, int to, int amount) => m_Capacity[from, to] += amount;
            public int Maximum(int source, int sink)
            {
                int result = 0;
                while (true)
                {
                    for (int i = 0; i < m_Count; i++) m_Previous[i] = -1;
                    int head = 0, tail = 1; m_Queue[0] = source; m_Previous[source] = source;
                    while (head < tail && m_Previous[sink] < 0)
                    {
                        int from = m_Queue[head++];
                        for (int to = 0; to < m_Count; to++)
                            if (m_Previous[to] < 0 && m_Capacity[from, to] > 0)
                            { m_Previous[to] = from; m_Queue[tail++] = to; }
                    }
                    if (m_Previous[sink] < 0) return result;
                    int amount = int.MaxValue;
                    for (int to = sink; to != source; to = m_Previous[to]) amount = Math.Min(amount, m_Capacity[m_Previous[to], to]);
                    for (int to = sink; to != source; to = m_Previous[to])
                    { m_Capacity[m_Previous[to], to] -= amount; m_Capacity[to, m_Previous[to]] += amount; }
                    result += amount;
                }
            }
            protected override void OnCollect() { m_Count = 0; }
        }
    }
}
