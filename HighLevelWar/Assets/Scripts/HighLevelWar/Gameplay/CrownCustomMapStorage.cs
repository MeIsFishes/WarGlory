using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public static class CrownUserFiles
    {
        public static string Root
        {
            get
            {
                string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                return Path.Combine(string.IsNullOrEmpty(local)?Application.persistentDataPath:local,"BbxStudio","Crown");
            }
        }
    }

    [Serializable]
    public sealed class CrownCustomMapDocument
    {
        public int Version = 1;
        public CrownMapDefinition Map;
    }

    public sealed class CrownMapFile
    {
        public string Id, Name, Problem;
        public bool Published;
    }

    /// <summary>Draft and published snapshots are separate files; a failed write preserves the old version.</summary>
    public sealed class CrownCustomMapStorage
    {
        private readonly string m_Root;

        public CrownCustomMapStorage(string directory = null)
        {
            m_Root = Path.GetFullPath(directory ?? Path.Combine(CrownUserFiles.Root, "CustomMaps"));
            if(directory==null)ImportLegacyMaps(Path.Combine(Application.persistentDataPath,"CustomMaps"));
        }

        private void ImportLegacyMaps(string legacyDirectory)
        {
            string legacy=Path.GetFullPath(legacyDirectory);
            if(string.Equals(legacy,m_Root,StringComparison.OrdinalIgnoreCase))return;
            string marker=Path.Combine(m_Root,"legacy-imported");
            if(File.Exists(marker) || !Directory.Exists(legacy))return;
            try
            {
                Directory.CreateDirectory(m_Root);
                foreach(string category in new[]{"Drafts","Published"})
                {
                    string source=Path.Combine(legacy,category),destination=Path.Combine(m_Root,category);
                    if(!Directory.Exists(source))continue;
                    Directory.CreateDirectory(destination);
                    foreach(string file in Directory.EnumerateFiles(source,"*.json",SearchOption.TopDirectoryOnly))
                    {
                        string target=Path.Combine(destination,Path.GetFileName(file));
                        if(File.Exists(target))continue;
                        // Publish only a complete copy; interrupted migration is retried on the next open.
                        string temporary=target+"."+Guid.NewGuid().ToString("N")+".tmp";
                        try{File.Copy(file,temporary);File.Move(temporary,target);}
                        finally{if(File.Exists(temporary))File.Delete(temporary);}
                    }
                }
                File.WriteAllText(marker,"1");
            }
            catch(Exception error) when(error is IOException || error is UnauthorizedAccessException)
            {Debug.LogWarning("Cannot import legacy Crown maps: "+error.Message);}
        }

        public void SaveDraft(CrownMapDefinition map) => Write(map, false);

        public CrownMapDefinition Publish(CrownMapDefinition draft, CrownMapCatalogData catalog)
        {
            var published = BuildPublishedMap(draft, catalog);
            Write(published, true);
            return published;
        }

        public static CrownMapDefinition BuildPublishedMap(CrownMapDefinition draft, CrownMapCatalogData catalog)
        {
            var problems = SimplePool<List<CrownMapProblem>>.Alloc();
            try
            {
                var published = InspectPublishedMap(draft, catalog, problems);
                CrownMapValidation.ThrowIfAny(problems);
                return published;
            }
            finally { problems.CollectToPool(); }
        }

        public static CrownMapDefinition InspectPublishedMap(CrownMapDefinition draft, CrownMapCatalogData catalog, List<CrownMapProblem> problems)
        {
            if (draft == null || !draft.IsCustom || draft.Terrain == null || draft.Buildings == null || draft.Units == null)
            { problems.Add(new CrownMapProblem("CROWN_EDITOR_IncompleteContent")); return null; }
            if (string.IsNullOrWhiteSpace(draft.Name)) problems.Add(new CrownMapProblem("CROWN_EDITOR_MapNameRequired"));
            try { CheckId(draft.Id); }
            catch (ArgumentException error) { problems.Add(new CrownMapProblem("CROWN_EDITOR_ValidationStructure", null, null, error.Message)); }
            try { CrownMapEditingRules.ValidateEditable(draft, catalog); }
            catch (ArgumentException error)
            {
                problems.Add(new CrownMapProblem("CROWN_EDITOR_ValidationStructure", null, null, error.Message));
                if (catalog != null) catalog.CollectMapProblems(draft, problems, authoredTemplates: true);
                return null;
            }
            if (catalog == null) { problems.Add(new CrownMapProblem("CROWN_EDITOR_CatalogMissing")); return null; }
            var published = CrownMapEditingRules.Clone(draft);
            CrownMapEditingRules.ImportSettlementTemplates(published);
            try { CrownMapEditingRules.NormalizeSpawns(published); }
            catch (ArgumentException)
            {
                var owners = SimplePool<HashSet<int>>.Alloc();
                try
                {
                    foreach (var building in published.Buildings)
                        if ((building.SpawnPoint || building.Headquarters) && (building.Owner < 0 || !owners.Add(building.Owner)))
                            problems.Add(new CrownMapProblem("CROWN_EDITOR_InvalidSpawnOwner", building.Anchor, building.Id));
                }
                finally { owners.CollectToPool(); }
                catalog.CollectMapProblems(published, problems, authoredTemplates: true);
                return null;
            }
            if (published.MaxPlayers >= 2 && published.MaxPlayers <= CrownSetupRules.MaximumPlayers)
                EnsureStartingUnits(published, problems);
            catalog.CollectMapProblems(published, problems, authoredTemplates: true);
            return published;
        }

        private static void EnsureStartingUnits(CrownMapDefinition map, List<CrownMapProblem> problems)
        {
            // Preserve the authored starting composition and fill only missing owner units.
            var occupied = new HashSet<CrownCell>();
            var counts = new int[map.MaxPlayers];
            void Track(CrownUnitPlacement placement)
            {
                var unit = DataApi.GetData<CrownUnitCsvData>(placement.UnitId);
                if (unit == null) throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnknownUnit", placement.UnitId));
                var footprint = new CrownUnitFootprint(placement.Cell,unit);
                 for(int i=0;i<footprint.Width*footprint.Height;i++)occupied.Add(footprint.CellAt(i));
                if (placement.Owner >= 0 && placement.Owner < counts.Length) counts[placement.Owner]++;
            }
            foreach (var placement in map.Units) Track(placement);
            foreach (var building in map.Buildings) foreach (var placement in building.Guards) Track(placement);
            var starter = DataApi.GetData<CrownUnitCsvData>("Empire_Spearman");
            if (starter == null) throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnknownUnit", "Empire_Spearman"));
            foreach (var building in map.Buildings)
            {
                if (!building.SpawnPoint) continue;
                var candidates = new List<CrownCell> { building.Anchor }; candidates.AddRange(building.Members);
                foreach (var cell in candidates)
                {
                    if (counts[building.Owner] >= 2) break;
                    var footprint = new CrownUnitFootprint(cell,starter);
                    bool free = CrownBoardRules.FootprintCost(map, starter, cell) >= 0;
                     free &= footprint.Fits(building) && !footprint.Intersects(occupied);
                    if (!free) continue;
                    var placement = new CrownUnitPlacement { UnitId = starter.Id, Owner = building.Owner, Cell = cell };
                    building.Guards.Add(placement); Track(placement);
                }
                if (counts[building.Owner] < 2) problems.Add(new CrownMapProblem("CROWN_EDITOR_StartingSpace", building.Anchor, building.Id, BbxCommon.LocApi.GetLocText(building.Name)));
            }
        }

        public CrownMapDefinition Load(string id, bool published)
        {
            string path = FilePath(id, published);
            string text = File.ReadAllText(path, Encoding.UTF8);
            CrownCustomMapDocument document;
            try { document = JsonUtility.FromJson<CrownCustomMapDocument>(text); }
            catch (ArgumentException error) { throw new InvalidDataException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_FileUnreadable", id), error); }
            if (document == null || document.Version != 1)
                throw new InvalidDataException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_FileVersion", id));
            CheckDocumentMap(document.Map);
            if (document.Map.Id != id) throw new InvalidDataException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_FileIdMismatch", id));
            if (published)
            {
                var catalog = DataApi.GetData<CrownMapCatalogData>()
                    ?? throw new InvalidDataException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_CatalogMissing"));
                catalog.ValidateMap(document.Map);
            }
            return document.Map;
        }

        public List<CrownMapFile> List(bool published)
        {
            var result = new List<CrownMapFile>();
            string directory = Path.Combine(m_Root, published ? "Published" : "Drafts");
            if (!Directory.Exists(directory)) return result;
            foreach (string path in Directory.EnumerateFiles(directory, "*.json", SearchOption.TopDirectoryOnly))
            {
                string id = Path.GetFileNameWithoutExtension(path);
                var entry = new CrownMapFile { Id = id, Name = id, Published = published };
                try { entry.Name = Load(id, published).Name; }
                catch (Exception error) when (error is IOException || error is InvalidDataException || error is UnauthorizedAccessException || error is ArgumentException)
                { entry.Problem = error.Message; }
                result.Add(entry);
            }
            result.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
            return result;
        }

        private void Write(CrownMapDefinition map, bool published)
        {
            CheckDocumentMap(map);
            string destination = FilePath(map.Id, published);
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            string temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new CrownCustomMapDocument { Map = map }, true));
                using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    file.Write(bytes, 0, bytes.Length);
                    file.Flush(true);
                }
                if (File.Exists(destination)) File.Replace(temporary, destination, null);
                else File.Move(temporary, destination);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        private string FilePath(string id, bool published)
        {
            CheckId(id);
            return Path.Combine(m_Root, published ? "Published" : "Drafts", id + ".json");
        }

        private static void CheckId(string id)
        {
            if (string.IsNullOrEmpty(id) || !id.StartsWith("custom-", StringComparison.Ordinal) || id.Length > 80)
                throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_InvalidMapId"));
            foreach (char character in id)
                if (character != '-' && (character < 'a' || character > 'z') && (character < '0' || character > '9'))
                    throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_InvalidMapIdCharacters"));
        }

        private static void CheckDocumentMap(CrownMapDefinition map)
        {
            if (map == null || !map.IsCustom || map.Terrain == null || map.Buildings == null || map.Units == null)
                throw new InvalidDataException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_IncompleteContent"));
            if (string.IsNullOrWhiteSpace(map.Name)) throw new InvalidDataException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_MapNameRequired"));
            CheckId(map.Id);
            CrownMapEditingRules.CheckSize(map.Width, map.Height);
            var cells = new HashSet<CrownCell>();
            foreach (var tile in map.Terrain)
                if (tile == null || !map.InBounds(tile.Cell) || !Enum.IsDefined(typeof(CrownTerrain), tile.Terrain) || !cells.Add(tile.Cell))
                    throw new InvalidDataException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_InvalidTerrain"));
            foreach (var building in map.Buildings)
                if (building == null || building.Members == null || building.Guards == null || building.Decorations == null)
                    throw new InvalidDataException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_IncompleteSettlement"));
            CrownMapEditingRules.ValidateEditable(map, DataApi.GetData<CrownMapCatalogData>());
        }
    }
}
