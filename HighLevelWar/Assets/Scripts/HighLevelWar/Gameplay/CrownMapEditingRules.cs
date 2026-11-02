using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    /// <summary>Reusable, per-stroke authoring feedback; never creates an extra history transaction.</summary>
    public sealed class CrownMapStrokeResult
    {
        private readonly HashSet<CrownCell> m_Visited = new();
        private readonly Dictionary<string, int> m_Problems = new();
        private readonly List<KeyValuePair<CrownCell, string>> m_Rejections = new();
        public int Changed { get; private set; }
        public int Unchanged { get; private set; }
        public int Rejected { get; private set; }
        public IReadOnlyDictionary<string, int> Problems => m_Problems;
        public IReadOnlyList<KeyValuePair<CrownCell, string>> Rejections => m_Rejections;
        public string Summary => BbxCommon.LocApi.GetLocText("CROWN_EDITOR_StrokeResult", Changed, Unchanged, Rejected);
        public void Clear()
        { m_Visited.Clear(); m_Problems.Clear(); m_Rejections.Clear(); Changed = Unchanged = Rejected = 0; }
        public void Paint(CrownMapEditorComponent session, CrownMapCatalogData catalog, CrownCell cell, CrownTerrain terrain)
        {
            if (!m_Visited.Add(cell)) return;
            var before = session.Draft.InBounds(cell) ? session.Draft.BaseTerrain(cell) : CrownTerrain.Plain;
            string problem = CrownMapEditingRules.Paint(session, catalog, cell, terrain);
            if (problem != null)
            {
                Rejected++; m_Problems.TryGetValue(problem, out int count); m_Problems[problem] = count + 1;
                m_Rejections.Add(new KeyValuePair<CrownCell, string>(cell, problem));
            }
            else if (before == session.Draft.BaseTerrain(cell)) Unchanged++;
            else Changed++;
        }
    }

    /// <summary>Authoring transactions; terrain writes use the existing catalog operation.</summary>
    public static class CrownMapEditingRules
    {
        public static string TerrainLocKey(CrownTerrain terrain) => terrain switch
        {
            CrownTerrain.Plain => "CROWN_EDITOR_Terrain0",
            CrownTerrain.Road => "CROWN_EDITOR_Terrain1",
            CrownTerrain.Forest => "CROWN_EDITOR_Terrain2",
            CrownTerrain.Hill => "CROWN_EDITOR_Terrain3",
            CrownTerrain.Mountain => "CROWN_EDITOR_Terrain4",
            CrownTerrain.Shoal => "CROWN_EDITOR_Terrain5",
            CrownTerrain.Water => "CROWN_EDITOR_Terrain6",
            CrownTerrain.Bridge => "CROWN_EDITOR_Terrain7",
            _ => throw new ArgumentOutOfRangeException(nameof(terrain))
        };

        public const int MinimumSize = 8, MaximumSize = 128, HistoryLimit = 100;

        public static CrownMapDefinition Clone(CrownMapDefinition map)
            => JsonUtility.FromJson<CrownMapDefinition>(JsonUtility.ToJson(map));

        public static CrownMapDefinition CreateMap()
            => new() { Id = NewId(), Name = BbxCommon.LocApi.GetLocText("CROWN_EDITOR_Untitled"), IsCustom = true, MaxPlayers = 0 };

        public static string NewId() => "custom-" + Guid.NewGuid().ToString("N");

        public static CrownCell DisplayCell(CrownMapDefinition map, CrownCell cell)
            => new(cell.X, map.Height - 1 - cell.Y);

        public static void Open(CrownMapEditorComponent session, CrownMapDefinition source, bool copy)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            var candidate = Clone(source);
            ValidateEditable(candidate, DataApi.GetData<CrownMapCatalogData>(), false);
            ImportSettlementTemplates(candidate);
            ValidateEditable(candidate, DataApi.GetData<CrownMapCatalogData>());
            if (copy || !source.IsCustom)
            {
                candidate.Id = NewId();
                candidate.Name = LocApi.GetLocText(source.Name) + " " + BbxCommon.LocApi.GetLocText("CROWN_EDITOR_Copy");
            }
            candidate.IsCustom = true;
            session.Draft = candidate;
            session.Undo.Clear();
            session.Redo.Clear();
            session.TransactionBefore = null;
            session.SavedSnapshot = copy || !source.IsCustom ? null : JsonUtility.ToJson(session.Draft);
            session.SelectedBuildingId = session.SelectedTemplateId = session.MovingBuildingId = null;
            session.SelectedModelId=null;
            session.SelectedUnitId=null;session.HasSelectedUnit=session.MovingUnit=false;
            if(session.Tool==ECrownMapEditorTool.Unit || session.Tool==ECrownMapEditorTool.Settlement)
                session.Tool=ECrownMapEditorTool.Select;
            session.UnitOwner=-1;
            session.HasSelectedCell = false;
            session.Notice = null;
            Notify(session, true);
        }

        /// <summary>Minimum safe authoring structure; deliberately does not require publication validity.</summary>
        public static void ValidateEditable(CrownMapDefinition map, CrownMapCatalogData catalog, bool checkModels = true)
        {
            if (map == null || map.Terrain == null || map.Buildings == null || map.Units == null)
                throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_IncompleteContent"));
            CheckSize(map.Width, map.Height);
            var cells = SimplePool<HashSet<CrownCell>>.Alloc();
            var ids = SimplePool<HashSet<string>>.Alloc();
            try
            {
                foreach (var tile in map.Terrain)
                    if (tile == null || !map.InBounds(tile.Cell) || !Enum.IsDefined(typeof(CrownTerrain), tile.Terrain) || !cells.Add(tile.Cell))
                        throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_InvalidTerrain"));
                foreach (var building in map.Buildings)
                {
                    if (building == null || string.IsNullOrWhiteSpace(building.Id) || !ids.Add(building.Id) ||
                        building.Members == null || building.Guards == null || building.Decorations == null ||
                        building.Owner < -1 || building.Owner >= CrownSetupRules.MaximumPlayers)
                        throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_IncompleteSettlement"));
                    cells.Clear();
                    if (!map.InBounds(building.Anchor)) throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_InvalidFootprint", building.Id));
                    cells.Add(building.Anchor);
                    foreach (var cell in building.Members)
                        if (!map.InBounds(cell) || !cells.Add(cell)) throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_InvalidFootprint", building.Id));
                    foreach (var decoration in building.Decorations)
                        if (decoration == null || !building.Contains(decoration.Cell) || string.IsNullOrWhiteSpace(decoration.ArtId))
                            throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_InvalidDecoration", building.Id));
                    foreach (var guard in building.Guards) CheckUnit(guard);
                    if (!checkModels) continue;
                    if (catalog == null || catalog.Template(building.TemplateId) == null)
                        throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnknownModel", building.TemplateId));
                    catalog.ValidateTemplateInstance(building);
                    if (!string.IsNullOrEmpty(building.SettlementTemplateId))
                    {
                        var row = DataApi.GetData<CrownSettlementTemplateCsvData>(building.SettlementTemplateId);
                        if (row == null || !row.AllowsModel(building.TemplateId))
                            throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnknownModel", building.SettlementTemplateId));
                    }
                }
                foreach (var unit in map.Units) CheckUnit(unit);
            }
            finally { cells.CollectToPool(); ids.CollectToPool(); }
            void CheckUnit(CrownUnitPlacement unit)
            {
                if (unit == null || string.IsNullOrWhiteSpace(unit.UnitId) || !map.InBounds(unit.Cell) ||
                    unit.Owner < -1 || unit.Owner >= CrownSetupRules.MaximumPlayers)
                    throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_InvalidUnit"));
                var data = DataApi.GetData<CrownUnitCsvData>(unit.UnitId);
                if (data == null) throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnknownUnit", unit.UnitId));
                var footprint = new CrownUnitFootprint(unit.Cell,data);
                
                    if (!footprint.InBounds(map)) throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_InvalidUnit"));
            }
        }

        public static bool IsDirty(CrownMapEditorComponent session)
            => session.Draft != null && JsonUtility.ToJson(session.Draft) != session.SavedSnapshot;

        public static void ImportSettlementTemplates(CrownMapDefinition map)
        {
            foreach (var building in map.Buildings)
            {
                if (building.Headquarters)
                {
                    building.Headquarters = false; building.SpawnPoint = true; building.Tier = 1;
                    building.TemplateId = "village-spawn-4"; building.SettlementTemplateId = null;
                }
                if (!string.IsNullOrEmpty(building.SettlementTemplateId)) continue;
                // The shipped legacy model IDs explicitly designate their default gameplay row.
                // Shared-model variants must save their own gameplay ID, never choose an arbitrary matching row.
                var row = string.IsNullOrEmpty(building.TemplateId) ? null : DataApi.GetData<CrownSettlementTemplateCsvData>(building.TemplateId);
                if (row != null && row.Placeable && row.ModelId == building.TemplateId) building.SettlementTemplateId = row.Id;
            }
        }

        public static string PlaceSettlement(CrownMapEditorComponent session, CrownMapCatalogData catalog,
            string templateId, CrownCell anchor, bool spawn = false, string modelId = null)
        {
            var template = DataApi.GetData<CrownSettlementTemplateCsvData>(templateId);
            if (template == null || !template.Placeable) throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_InvalidTemplate", templateId));
            modelId??=template.ModelId;
            if(!template.AllowsModel(modelId))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_ModelMismatch",modelId));
            string problem = template.Problem(catalog);
            if (problem != null) throw new ArgumentException(problem);
            string id = "settlement-" + Guid.NewGuid().ToString("N");
            Change(session, map =>
            {
                if (spawn && (!IsSpawnShape(catalog.Template(modelId)) || map.Buildings.FindAll(b => b.SpawnPoint || b.Headquarters).Count >= 8))
                    throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_SpawnShape"));
                NormalizeSpawns(map);
                var building = CrownBuildingPlacementRules.Place(catalog, map, modelId, anchor, id);
                building.SettlementTemplateId = template.Id;
                building.Name = template.Name; building.Food = template.DefaultFood; building.Gold = template.DefaultGold;
                if (spawn) { building.SpawnPoint = true; building.Owner = map.MaxPlayers; NormalizeSpawns(map); }
            });
            return id;
        }

        public static void SetSettlementVariant(CrownMapEditorComponent session,CrownMapCatalogData catalog,string buildingId,string modelId)
        {
            Change(session,map=>
            {
                var building=map.Buildings.Find(b=>b.Id==buildingId)??throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_InvalidBuildingId"));
                var template=DataApi.GetData<CrownSettlementTemplateCsvData>(building.SettlementTemplateId);
                if(template==null || !template.AllowsModel(modelId))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_ModelMismatch",modelId));
                CrownBuildingPlacementRules.ApplyTemplate(catalog,map,building,modelId);
                building.SettlementTemplateId=template.Id;
            });
        }

        public static void MarkSaved(CrownMapEditorComponent session)
        {
            session.SavedSnapshot = JsonUtility.ToJson(session.Draft);
            Notify(session, false);
        }

        public static void Begin(CrownMapEditorComponent session)
        {
            if (session.Draft == null) throw new InvalidOperationException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_NoMap"));
            session.TransactionBefore ??= JsonUtility.ToJson(session.Draft);
        }

        public static bool Commit(CrownMapEditorComponent session)
        {
            string before = session.TransactionBefore;
            session.TransactionBefore = null;
            if (before == null || before == JsonUtility.ToJson(session.Draft)) return false;
            session.Undo.Add(before);
            if (session.Undo.Count > HistoryLimit) session.Undo.RemoveAt(0);
            session.Redo.Clear();
            Notify(session, true);
            return true;
        }

        public static void Change(CrownMapEditorComponent session, Action<CrownMapDefinition> operation)
        {
            Commit(session);
            Begin(session);
            string before = session.TransactionBefore;
            try { operation(session.Draft); }
            catch
            {
                session.Draft = JsonUtility.FromJson<CrownMapDefinition>(before);
                session.TransactionBefore = null;
                Notify(session, true);
                throw;
            }
            Commit(session);
        }

        public static string Paint(CrownMapEditorComponent session, CrownMapCatalogData catalog,
            CrownCell cell, CrownTerrain terrain)
        {
            if (!session.Draft.InBounds(cell)) return BbxCommon.LocApi.GetLocText("CROWN_EDITOR_CellOutside", cell);
            if (session.Draft.BaseTerrain(cell) == terrain) return null;
            Begin(session);
            try
            {
                catalog.PaintTerrain(session.Draft, cell, terrain);
                Notify(session, true);
                return null;
            }
            catch (ArgumentException error) { return error.Message; }
        }

        public static bool Undo(CrownMapEditorComponent session)
        {
            Commit(session);
            return Restore(session, session.Undo, session.Redo);
        }

        public static bool Redo(CrownMapEditorComponent session)
        {
            Commit(session);
            return Restore(session, session.Redo, session.Undo);
        }

        private static bool Restore(CrownMapEditorComponent session, List<string> source, List<string> destination)
        {
            if (source.Count == 0) return false;
            destination.Add(JsonUtility.ToJson(session.Draft));
            session.Draft = JsonUtility.FromJson<CrownMapDefinition>(source[source.Count - 1]);
            source.RemoveAt(source.Count - 1);
            if (session.Draft.Buildings.Find(b => b.Id == session.SelectedBuildingId) == null)
                session.SelectedBuildingId = null;
            session.HasSelectedCell &= session.Draft.InBounds(session.SelectedCell);
            Notify(session, true);
            return true;
        }

        public static List<CrownBuildingDefinition> CropPreview(CrownMapDefinition map, int width, int height)
        {
            CheckSize(width, height);
            int delta = height - map.Height;
            var removed = new List<CrownBuildingDefinition>();
            foreach (var building in map.Buildings)
            {
                bool outside = Outside(building.Anchor, width, height, delta);
                foreach (var cell in building.Members) outside |= Outside(cell, width, height, delta);
                if (outside) removed.Add(building);
            }
            return removed;
        }

        public static string CropDescription(CrownMapDefinition map, int width, int height)
        {
            var removed = CropPreview(map, width, height);
            var text = SimplePool<System.Text.StringBuilder>.Alloc();
            try
            {
                text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_CropSize", map.Width, map.Height, width, height));
                int delta = height - map.Height;
                var survivingOwners = new HashSet<int>();
                foreach (var building in map.Buildings)
                    if ((building.SpawnPoint || building.Headquarters) && !removed.Contains(building))
                        survivingOwners.Add(building.Owner);
                bool LosesOwner(CrownUnitPlacement unit) => unit.Owner >= 0 && !survivingOwners.Contains(unit.Owner);
                foreach (CrownTerrain terrain in Enum.GetValues(typeof(CrownTerrain)))
                {
                    int count = 0;
                    foreach (var tile in map.Terrain)
                        if (tile.Terrain == terrain && Outside(tile.Cell, width, height, delta)) count++;
                    if (count > 0) text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_CropTerrain", BbxCommon.LocApi.GetLocText(TerrainLocKey(terrain)), count));
                }
                text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_CropSettlements", removed.Count));
                foreach (var building in removed)
                {
                    text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_CropSettlement", LocApi.GetLocText(building.Name)));
                    var anchor = DisplayCell(map, building.Anchor);
                    text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_CropFootprint", anchor.X, anchor.Y, building.Members.Count + 1));
                    foreach (var cell in building.Members)
                    {
                        var display = DisplayCell(map, cell);
                        text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_CropMember", display.X, display.Y));
                    }
                    text.AppendLine(BbxCommon.LocApi.GetLocText(building.SpawnPoint || building.Headquarters ? "CROWN_EDITOR_CropSpawn" : "CROWN_EDITOR_CropNoSpawn", building.Owner + 1));
                    text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_CropIncome", building.Food, building.Gold));
                    var template = DataApi.GetData<CrownSettlementTemplateCsvData>(building.SettlementTemplateId);
                    text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_CropMenu", template?.BuildLimit ?? 0, building.SettlementMenu?.MaxRoutes ?? 0));
                    if (building.SettlementMenu?.Routes != null)
                        foreach (var route in building.SettlementMenu.Routes)
                        {
                            if (route?.Stages == null) continue;
                            var exclusive = SimplePool<System.Text.StringBuilder>.Alloc();
                            try
                            {
                                if (!string.IsNullOrEmpty(route.MutexGroup)) foreach (var other in building.SettlementMenu.Routes)
                                    if (other != route && other?.MutexGroup == route.MutexGroup && other.Stages?.Count > 0)
                                    { if (exclusive.Length > 0) exclusive.Append(" / "); exclusive.Append(other.Stages[0]?.Name); }
                                text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_CropRoute", route.Stages.Count > 0 ? route.Stages[0]?.Name : BbxCommon.LocApi.GetLocText("CROWN_EDITOR_None"),
                                    exclusive.Length == 0 ? BbxCommon.LocApi.GetLocText("CROWN_EDITOR_None") : exclusive.ToString()));
                            }
                            finally { exclusive.CollectToPool(); }
                            foreach (var stage in route.Stages)
                            {
                                if (stage == null) continue;
                                text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_CropStage", stage.Name, stage.Level, stage.Food, stage.Gold));
                                if (!string.IsNullOrEmpty(stage.Description)) text.AppendLine(stage.Description);
                                if (stage.Effects != null) foreach (var effect in stage.Effects) text.AppendLine(CrownSettlementEffectText.Description(effect));
                            }
                        }
                    text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_CropGuards", building.Guards.Count, building.Decorations.Count));
                    foreach (var guard in building.Guards) AppendUnit(guard);
                    foreach (var decoration in building.Decorations)
                    {
                        var display = DisplayCell(map, decoration.Cell);
                        text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_CropDecoration", decoration.ArtId, display.X, display.Y));
                    }
                    text.AppendLine();
                }
                foreach (var unit in map.Units)
                    if (OutsideUnit(unit, width, height, delta) || LosesOwner(unit))
                    {
                        if (LosesOwner(unit)) text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_CropPlayerUnit", unit.Owner + 1));
                        AppendUnit(unit);
                    }
                foreach (var building in map.Buildings)
                {
                    if (removed.Contains(building)) continue;
                    if (building.Owner >= 0 && !survivingOwners.Contains(building.Owner))
                        text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_CropNeutralSettlement", LocApi.GetLocText(building.Name), building.Owner + 1));
                    foreach (var guard in building.Guards)
                        if (LosesOwner(guard))
                        {
                            text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_CropPlayerUnit", guard.Owner + 1));
                            AppendUnit(guard);
                        }
                }
                return text.ToString();
                void AppendUnit(CrownUnitPlacement unit)
                {
                    var display = DisplayCell(map, unit.Cell);
                    string owner = unit.Owner < 0 ? BbxCommon.LocApi.GetLocText("CROWN_EDITOR_NeutralOwner") : BbxCommon.LocApi.GetLocText("CROWN_EDITOR_CropPlayer", unit.Owner + 1);
                    var data = DataApi.GetData<CrownUnitCsvData>(unit.UnitId);
                    text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_CropUnit", data?.DisplayName ?? unit.UnitId, owner,
                        display.X, display.Y, unit.Hp < 0 ? data?.Hp ?? 0 : unit.Hp, unit.Shield < 0 ? data?.Shield ?? 0 : unit.Shield));
                }
            }
            finally { text.CollectToPool(); }
        }

        public static void Resize(CrownMapEditorComponent session, int width, int height)
        {
            CheckSize(width, height);
            Change(session, map =>
            {
                int delta = height - map.Height;
                var removed = CropPreview(map, width, height);
                foreach (var building in removed) map.Buildings.Remove(building);
                map.Terrain.RemoveAll(t => Outside(t.Cell, width, height, delta));
                foreach (var terrain in map.Terrain) terrain.Cell = Shift(terrain.Cell, delta);
                map.Units.RemoveAll(u => OutsideUnit(u, width, height, delta));
                foreach (var unit in map.Units) unit.Cell = Shift(unit.Cell, delta);
                foreach (var building in map.Buildings)
                {
                    building.Anchor = Shift(building.Anchor, delta);
                    for (int i = 0; i < building.Members.Count; i++) building.Members[i] = Shift(building.Members[i], delta);
                    foreach (var guard in building.Guards) guard.Cell = Shift(guard.Cell, delta);
                    foreach (var decoration in building.Decorations) decoration.Cell = Shift(decoration.Cell, delta);
                }
                map.Width = width;
                map.Height = height;
                NormalizeSpawns(map);
            });
            session.HasSelectedCell = false;
            if (session.Draft.Buildings.Find(b => b.Id == session.SelectedBuildingId) == null)
                session.SelectedBuildingId = null;
        }

        public static void MoveSettlement(CrownMapEditorComponent session, CrownMapCatalogData catalog,
            string buildingId, CrownCell anchor)
            => Change(session, map => CrownBuildingPlacementRules.Translate(catalog, map, FindBuilding(map, buildingId),
                anchor, id => DataApi.GetData<CrownUnitCsvData>(id)));

        public static void UpdateSettlement(CrownMapEditorComponent session, string buildingId,
            string name, int food, int gold)
        {
            name = name?.Trim();
            if (string.IsNullOrEmpty(name)) throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_SettlementNameRequired"));
            if (food < 0 || gold < 0) throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_NegativeIncome"));
            Change(session, map =>
            {
                var building = FindBuilding(map, buildingId);
                building.Name = name; building.Food = food; building.Gold = gold;
            });
        }

        public static void DeleteSettlement(CrownMapEditorComponent session, string buildingId)
        {
            Change(session, map =>
            {
                map.Buildings.Remove(FindBuilding(map, buildingId));
                NormalizeSpawns(map);
            });
            if (session.SelectedBuildingId == buildingId) session.SelectedBuildingId = null;
        }

        public static bool IsSpawnShape(CrownBuildingTemplate model)
            => model != null && !model.Headquarters && model.Footprint.Count == 4 &&
                model.Footprint.Contains(new CrownCell(0, 0)) && model.Footprint.Contains(new CrownCell(1, 0)) &&
                model.Footprint.Contains(new CrownCell(0, 1)) && model.Footprint.Contains(new CrownCell(1, 1));

        public static void SetSpawn(CrownMapEditorComponent session, CrownMapCatalogData catalog,
            string buildingId, bool enabled)
            => Change(session, map =>
            {
                var building = FindBuilding(map, buildingId);
                if (building.Headquarters) throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_SpawnVillageRequired"));
                if (building.SpawnPoint == enabled) return;
                if (enabled)
                {
                    catalog.ValidateTemplateInstance(building);
                    if (!IsSpawnShape(catalog.Template(building.TemplateId)))
                        throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_SpawnShapeRequired"));
                    var existing = map.Buildings.FindAll(b => b.SpawnPoint || b.Headquarters);
                    if (existing.Count >= 8) throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_SpawnLimit"));
                    NormalizeSpawns(map);
                    building.Owner = existing.Count;
                    building.SpawnPoint = true;
                }
                else { building.SpawnPoint = false; building.Owner = -1; }
                NormalizeSpawns(map);
            });

        public static void ReorderSpawn(CrownMapEditorComponent session, string buildingId, int index)
            => Change(session, map =>
            {
                var building = FindBuilding(map, buildingId);
                var ordered = OrderedSpawns(map);
                if (!ordered.Contains(building)) throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_NotSpawn"));
                if (index < 0 || index >= ordered.Count) throw new ArgumentOutOfRangeException(nameof(index));
                ordered.Remove(building); ordered.Insert(index, building);
                ApplySpawnOrder(map, ordered);
            });

        private static CrownBuildingDefinition FindBuilding(CrownMapDefinition map, string id)
            => map.Buildings.Find(b => b.Id == id) ?? throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_SettlementMissing", id));

        private static List<CrownBuildingDefinition> OrderedSpawns(CrownMapDefinition map)
        {
            var spawns = map.Buildings.FindAll(b => b.SpawnPoint || b.Headquarters);
            spawns.Sort((a, b) => { int owner = a.Owner.CompareTo(b.Owner); return owner != 0 ? owner : string.CompareOrdinal(a.Id, b.Id); });
            return spawns;
        }

        public static void NormalizeSpawns(CrownMapDefinition map) => ApplySpawnOrder(map, OrderedSpawns(map));

        private static void ApplySpawnOrder(CrownMapDefinition map, List<CrownBuildingDefinition> spawns)
        {
            // Build the entire old->new mapping before touching any owner (including guards outside spawn buildings).
            var slots = new Dictionary<int, int>();
            for (int i = 0; i < spawns.Count; i++)
            {
                int old = spawns[i].Owner;
                if (old < 0 || slots.ContainsKey(old)) throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_InvalidSpawnOwner"));
                slots.Add(old, i);
            }
            void Remap(List<CrownUnitPlacement> units)
            {
                units.RemoveAll(u => u.Owner >= 0 && !slots.ContainsKey(u.Owner));
                foreach (var unit in units) if (unit.Owner >= 0) unit.Owner = slots[unit.Owner];
            }
            Remap(map.Units);
            foreach (var building in map.Buildings)
            {
                Remap(building.Guards);
                if (building.Owner >= 0)
                    building.Owner = slots.TryGetValue(building.Owner, out int owner) ? owner : -1;
            }
            map.MaxPlayers = spawns.Count;
        }

        public static void CheckSize(int width, int height)
        {
            if (width < MinimumSize || height < MinimumSize || width > MaximumSize || height > MaximumSize)
                throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_SizeBounds", MinimumSize, MaximumSize));
        }

        private static CrownCell Shift(CrownCell cell, int delta) => new(cell.X, cell.Y + delta);
        private static bool Outside(CrownCell cell, int width, int height, int delta)
            => cell.X < 0 || cell.X >= width || cell.Y + delta < 0 || cell.Y + delta >= height;
        private static bool OutsideUnit(CrownUnitPlacement unit, int width, int height, int delta)
        {
            var footprint=new CrownUnitFootprint(unit.Cell,DataApi.GetData<CrownUnitCsvData>(unit.UnitId));
            return Outside(footprint.Anchor,width,height,delta) || Outside(new CrownCell(footprint.Right,footprint.Top),width,height,delta);
        }

        public static void Notify(CrownMapEditorComponent session, bool mapChanged)
        {
            if (mapChanged)
            {
                session.MapRevision++;
                CrownSettlementMenuRules.Close(session);
            }
            session.Changed.SetValue(session.Changed.Value + 1);
        }
    }
}
