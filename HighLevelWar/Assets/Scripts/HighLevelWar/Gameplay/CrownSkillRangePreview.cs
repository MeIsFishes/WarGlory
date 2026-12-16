using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    // Coordinates are relative to the right edge of the caster. No Task-owned lists escape the query.
    internal sealed class CrownSkillRangePreview
    {
        internal readonly List<CrownCell> Effects = new();
        internal int Range, Left, Top, Width, Height;

        internal void Build(CrownSkillCsvData skill, CrownUnitStats stats, CrownUnitState caster)
        {
            Effects.Clear();
            Width = Height = Range = 0;
            if (skill == null || skill.IsPassive || stats == null) return;
            var board = SimplePool<VirtualBoard>.Alloc();
            try
            {
                board.Project(this, skill, stats, caster);
                Left = Top = 0;
                int right = Range, bottom = 0;
                foreach (var cell in Effects)
                {
                    Left = Math.Min(Left, cell.X);
                    Top = Math.Min(Top, cell.Y);
                    right = Math.Max(right, cell.X);
                    bottom = Math.Max(bottom, cell.Y);
                }
                Width = right - Left + 1;
                Height = bottom - Top + 1;
            }
            finally
            {
                board.Reset();
                SimplePool<VirtualBoard>.Collect(board);
            }
        }

        // Reuse an isolated empty map and its navigation cache. Never move a real unit for a preview.
        private sealed class VirtualBoard
        {
            private readonly CrownBattleState state = new() { ActiveMap = new CrownMapDefinition() };
            private readonly CrownUnitState unit = new() { Id = 1, Hp = 1, Attributes = new CrownUnitStats(), AttributesReady = true };

            public VirtualBoard() => state.Units.Add(unit);

            internal void Reset()
            {
                unit.HeroUpgrades.Clear();
                unit.Attributes.Clear();
                unit.UnitId = null;
            }

            internal void Project(CrownSkillRangePreview result, CrownSkillCsvData skill, CrownUnitStats stats, CrownUnitState caster)
            {
                unit.UnitId = stats.Id;
                unit.Attributes.CopyFrom(stats);
                if (caster != null) unit.HeroUpgrades.AddRange(caster.HeroUpgrades);
                var map = state.ActiveMap;
                // Grow the scratch map if either the reach or the affected area touches an edge.
                for (int margin = 8; ; margin = checked(margin * 2))
                {
                    unit.Cell = new CrownCell(margin, margin + stats.FootprintHeight - 1);
                    map.Width = margin * 2 + stats.FootprintWidth;
                    map.Height = margin * 2 + stats.FootprintHeight;
                    var origin = new CrownCell(margin + stats.FootprintWidth - 1, margin + stats.FootprintHeight / 2);
                    var grid = CrownSkillRules.QueryCells(state, unit, skill, unit.Cell, false, cacheGrid: true);
                    try
                    {
                        bool self = skill.CastMode != ECrownSkillCastMode.Default || grid.TargetType == ECrownSkillTarget.Instant;
                        if (self) origin = unit.Cell;
                        int range = 0;
                        if (!self)
                        {
                            foreach (var cell in grid.Cells)
                                if (cell.Y == origin.Y) range = Math.Max(range, cell.X - origin.X);
                            // A filtered unit or forest may not exist on the empty board.
                            if (range == 0) range = grid.MaximumRange;
                        }
                        if (range >= margin) continue;
                        var aim = new CrownCell(origin.X + range, origin.Y);
                        int spread = (int)skill.CastCellBlackboard.GetLong("Spread");
                        if (spread > 0)
                        {
                            if (range + spread >= margin) continue;
                            for (int y = -spread; y <= spread; y++)
                            for (int x = -spread; x <= spread; x++)
                            {
                                var tile = SimplePool<CrownTerrainPlacement>.Alloc();
                                tile.Cell = new CrownCell(aim.X + x, aim.Y + y);
                                tile.Terrain = CrownTerrain.Forest;
                                map.Terrain.Add(tile);
                            }
                        }
                        var aimed = self ? grid : CrownSkillRules.QueryCells(state, unit, skill, aim, true, grid);
                        try
                        {
                            if (TouchesBoundary(aimed.HintCells, map)) continue;
                            // Directional scans select the adjacent cell, then report the unobstructed path.
                            if (aimed.GetBlackBoardDoubleValue("Charge.Valid") > 0 ||
                                aimed.GetBlackBoardDoubleValue("ContactCharge.Valid") > 0)
                                foreach (var cell in aimed.HintCells) range = Math.Max(range, cell.X - origin.X);
                            result.Range = range;
                            foreach (var cell in aimed.HintCells)
                                result.Effects.Add(new CrownCell(cell.X - origin.X, cell.Y - origin.Y));
                            // A toss needs a victim to calculate its landing. Show the selected grab edge instead.
                            if (CrownSkillTossRules.Enabled(skill))
                            {
                                var grab=CrownSkillTossRules.Grab(CrownBoardRules.Footprint(unit),1,skill);
                                for(int i=0;i<grab.Width*grab.Height;i++)
                                {
                                    var cell=grab.CellAt(i);
                                    result.Effects.Add(new CrownCell(cell.X-origin.X,cell.Y-origin.Y));
                                }
                            }
                            if (result.Effects.Count == 0) result.Effects.Add(new CrownCell(range, 0));
                            return;
                        }
                        finally { if (!self) aimed.CollectToPool(); }
                    }
                    finally
                    {
                        grid.CollectToPool();
                        foreach (var tile in map.Terrain) SimplePool<CrownTerrainPlacement>.Collect(tile);
                        map.Terrain.Clear();
                    }
                }
            }

            private static bool TouchesBoundary(List<CrownCell> cells, CrownMapDefinition map)
            {
                foreach (var cell in cells)
                    if (cell.X == 0 || cell.X == map.Width - 1 || cell.Y == 0 || cell.Y == map.Height - 1)
                        return true;
                return false;
            }
        }
    }
}
