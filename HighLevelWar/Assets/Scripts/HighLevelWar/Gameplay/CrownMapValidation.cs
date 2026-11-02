using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public sealed class CrownMapProblem
    {
        public readonly string LocKey, BuildingId;
        public readonly object[] Arguments;
        public readonly CrownCell? Cell;
        public string Message => BbxCommon.LocApi.GetLocText(LocKey, Arguments);
        public CrownMapProblem(string locKey, CrownCell? cell = null, string buildingId = null, params object[] arguments)
        { LocKey = locKey; Cell = cell; BuildingId = buildingId; Arguments = arguments; }
    }

    /// <summary>One shared domain validator for runtime maps and authoring diagnostics.</summary>
    public static class CrownMapValidation
    {
        public static void ThrowIfAny(IReadOnlyList<CrownMapProblem> problems)
        {
            if (problems.Count == 0) return;
            var text = SimplePool<System.Text.StringBuilder>.Alloc();
            try
            {
                foreach (var problem in problems) text.AppendLine(problem.Message);
                throw new ArgumentException(text.ToString().TrimEnd());
            }
            finally { text.CollectToPool(); }
        }

        public static void CollectCore(CrownMapDefinition map, List<CrownMapProblem> problems, bool checkUnits)
        {
            void Add(string locKey, CrownCell? cell = null, CrownBuildingDefinition building = null, params object[] args)
                => problems.Add(new CrownMapProblem(locKey, cell, building?.Id, args));
            if (map == null) { Add("CROWN_EDITOR_IncompleteContent"); return; }
            if (string.IsNullOrWhiteSpace(map.Id) || map.Width < 4 || map.Height < 4 || map.InitialFood < 0 || map.InitialGold < 0)
                Add("CROWN_EDITOR_ValidationMapSettings");
            if (map.MaxPlayers < 2 || map.MaxPlayers > CrownSetupRules.MaximumPlayers) Add("CROWN_EDITOR_PublishSpawnCount");
            if (map.Terrain == null || map.Buildings == null || map.Units == null) { Add("CROWN_EDITOR_IncompleteContent"); return; }
            var ids = SimplePool<HashSet<string>>.Alloc();
            var cells = SimplePool<HashSet<CrownCell>>.Alloc();
            var occupied = SimplePool<HashSet<CrownCell>>.Alloc();
            var terrainCells = SimplePool<HashSet<CrownCell>>.Alloc();
            var hq = new int[CrownSetupRules.MaximumPlayers];
            var armies = new int[CrownSetupRules.MaximumPlayers];
            try
            {
                foreach (var tile in map.Terrain)
                {
                    if (tile == null) { Add("CROWN_EDITOR_InvalidTerrain"); continue; }
                    if (!map.InBounds(tile.Cell) || !Enum.IsDefined(typeof(CrownTerrain), tile.Terrain) || !terrainCells.Add(tile.Cell))
                        Add("CROWN_EDITOR_InvalidTerrain", tile.Cell);
                }
                foreach (var building in map.Buildings)
                {
                    if (building == null) { Add("CROWN_EDITOR_IncompleteSettlement"); continue; }
                    if (string.IsNullOrWhiteSpace(building.Id) || !ids.Add(building.Id) || building.Owner < -1 || building.Owner >= map.MaxPlayers ||
                        building.Headquarters && (building.Tier < 1 || building.Tier > 3) || building.Food < 0 || building.Gold < 0 || building.Members == null || building.Guards == null)
                        Add("CROWN_EDITOR_ValidationSettlement", building.Anchor, building, LocApi.GetLocText(building.Name));
                    if (building.Members == null || building.Guards == null) continue;
                    if (building.Headquarters || building.SpawnPoint)
                    {
                        if (building.Owner < 0) Add("CROWN_EDITOR_ValidationSpawnOwner", building.Anchor, building);
                        if (building.Members.Count != 3 || !building.Contains(new CrownCell(building.Anchor.X + 1, building.Anchor.Y)) ||
                            !building.Contains(new CrownCell(building.Anchor.X, building.Anchor.Y + 1)) || !building.Contains(new CrownCell(building.Anchor.X + 1, building.Anchor.Y + 1)))
                            Add("CROWN_EDITOR_PublishSpawnShape", building.Anchor, building, LocApi.GetLocText(building.Name));
                        if (building.Owner >= 0 && building.Owner < hq.Length) hq[building.Owner]++;
                    }
                    CheckMember(building.Anchor, building);
                    foreach (var cell in building.Members) CheckMember(cell, building);
                    foreach (var guard in building.Guards)
                    {
                        if (guard == null || !building.Contains(guard.Cell) || guard.Owner != building.Owner)
                            Add("CROWN_EDITOR_ValidationGuard", guard?.Cell ?? building.Anchor, building, LocApi.GetLocText(building.Name));
                        CheckUnit(guard, building);
                    }
                }
                foreach (var unit in map.Units) CheckUnit(unit, null);
                for (int player = 0; player < Math.Min(map.MaxPlayers, hq.Length); player++)
                {
                    var spawn = map.Buildings.Find(b => b != null && (b.SpawnPoint || b.Headquarters) && b.Owner == player);
                    if (hq[player] != 1) Add("CROWN_EDITOR_ValidationPlayerSpawn", spawn?.Anchor, spawn, player + 1);
                    if (armies[player] < 2 || armies[player] > 30) Add("CROWN_EDITOR_ValidationPlayerArmy", spawn?.Anchor, spawn, player + 1);
                }
            }
            finally { ids.CollectToPool(); cells.CollectToPool(); occupied.CollectToPool(); terrainCells.CollectToPool(); }

            void CheckMember(CrownCell cell, CrownBuildingDefinition building)
            {
                if (!map.InBounds(cell) || !cells.Add(cell) || (map.BaseTerrain(cell) != CrownTerrain.Plain && map.BaseTerrain(cell) != CrownTerrain.Road))
                {
                    var display = CrownMapEditingRules.DisplayCell(map, cell);
                    Add("CROWN_EDITOR_ValidationSettlementCell", cell, building, LocApi.GetLocText(building.Name), display.X, display.Y);
                }
            }
            void CheckUnit(CrownUnitPlacement unit, CrownBuildingDefinition parent)
            {
                if (unit == null) { Add("CROWN_EDITOR_InvalidUnit", parent?.Anchor, parent); return; }
                if (!map.InBounds(unit.Cell) || unit.Owner < -1 || unit.Owner >= map.MaxPlayers || string.IsNullOrEmpty(unit.UnitId))
                    Add("CROWN_EDITOR_InvalidUnit", unit.Cell, parent);
                if (unit.Owner >= 0 && unit.Owner < armies.Length) armies[unit.Owner]++;
                var data = checkUnits && !string.IsNullOrEmpty(unit.UnitId) ? DataApi.GetData<CrownUnitCsvData>(unit.UnitId) : null;
                string name = data == null ? BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnknownUnit", unit.UnitId) : data.DisplayName;
                var footprint = new CrownUnitFootprint(unit.Cell,data);
                for(int i=0;i<footprint.Width*footprint.Height;i++)
                {
                    var cell = footprint.CellAt(i); var display = CrownMapEditingRules.DisplayCell(map, cell);
                    if (!map.InBounds(cell) || !occupied.Add(cell)) Add("CROWN_EDITOR_ValidationUnitOverlap", cell, parent, name, display.X, display.Y);
                    foreach (var building in map.Buildings)
                        if (building?.Members != null && building.Owner >= 0 && building.Owner != unit.Owner && building.Contains(cell))
                            Add("CROWN_EDITOR_ValidationUnitEnemy", cell, parent ?? building, name, LocApi.GetLocText(building.Name));
                }
                if (!checkUnits) return;
                if (data == null || unit.Hp == 0 || unit.Hp < -1 || unit.Hp > data.Hp || unit.Shield < -1 || unit.Shield > data.Shield)
                    Add("CROWN_EDITOR_ValidationUnitStats", unit.Cell, parent, name);
                if (data != null && CrownBoardRules.FootprintCost(map, data, unit.Cell) < 0)
                    Add("CROWN_EDITOR_ValidationUnitTerrain", unit.Cell, parent, name);
            }
        }
    }
}
