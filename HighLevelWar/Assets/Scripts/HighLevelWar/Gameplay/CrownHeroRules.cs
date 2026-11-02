using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static partial class CrownHeroRules
    {
        public const int RecruitmentGold = 120;
        public const int Supply = 5;
        public static CrownHeroCsvData Definition(string unitId)
        {
            if (string.IsNullOrEmpty(unitId)) return null;
            foreach (var hero in DataApi.GetEnumerator<CrownHeroCsvData>())
                if (hero.UnitId == unitId) return hero;
            return null;
        }
        public static bool IsHero(ICrownUnitStats unit) => unit != null && (unit.Tags & ECrownUnitTag.Hero) != 0;
        public static List<CrownHeroCsvData> Roster(CrownFaction faction)
        {
            var result = new List<CrownHeroCsvData>();
            foreach (var hero in DataApi.GetEnumerator<CrownHeroCsvData>()) if (hero.Faction == faction) result.Add(hero);
            result.Sort((left, right) => string.CompareOrdinal(left.Id, right.Id));
            return result;
        }
        public static bool OwnedOrPending(CrownBattleState state, int owner, string unitId, CrownBuildingState excludeOrder = null)
        {
            foreach (var unit in state.Units) if (unit.Owner == owner && unit.UnitId == unitId && unit.Hp > 0) return true;
            foreach (var building in state.Buildings)
                if (!ReferenceEquals(building, excludeOrder) && building.Owner == owner && building.Order == CrownOrderKind.Recruit &&
                    building.UnitId == unitId && CrownEconomyRules.PendingUnits(building) > 0) return true;
            return false;
        }
        public static string RecruitProblem(CrownBattleState state, CrownBuildingState building, string unitId, bool deployment = false)
        {
            var hero = Definition(unitId);
            if (hero == null) return null;
            if (state == null || building == null || building.Owner < 0 || building.Owner >= state.Armies.Length ||
                !state.Buildings.Contains(building)) return LocApi.GetLocText("CROWN_TEXT_0197");
            var definition = CrownBoardRules.Map(state).Buildings.Find(row => row.Id == building.Id);
            if (definition?.Headquarters != true) return LocApi.GetLocText("CROWN_HERO_HEADQUARTERS_ONLY");
            if (state.Armies[building.Owner].Info.Faction != hero.Faction) return LocApi.GetLocText("CROWN_TEXT_0181");
            if (OwnedOrPending(state, building.Owner, unitId, deployment ? building : null)) return LocApi.GetLocText("CROWN_HERO_ALREADY_OWNED");
            return null;
        }
        public static void Initialize(CrownUnitState unit)
        {
            unit.HeroUpgrades.Clear();
            unit.HeroLevel = unit.HeroExperience = unit.HeroUpgradePoints = 0;
            var hero = Definition(unit.UnitId);
            if (hero == null) return;
            var progression = DataApi.GetData<CrownHeroProgressionData>();
            unit.HeroLevel = progression.InitialLevel; unit.HeroUpgradePoints = progression.InitialPoints;
            unit.AttributeSources.Add(new CrownAttributeSource
            {
                Id = "hero:identity", Description = hero.DisplayName, UnitId = unit.UnitId
            });
        }
        public static void ValidateCatalog()
        {
            var unitIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var hero in DataApi.GetEnumerator<CrownHeroCsvData>())
            {
                hero.Validate();
                var unit = DataApi.GetData<CrownUnitCsvData>(hero.UnitId);
                if (!unitIds.Add(hero.UnitId) || !IsHero(unit) || !unit.SupportsFaction(hero.Faction) ||
                    unit.Food != 0 || unit.Gold != RecruitmentGold || unit.Supply < 0 ||
                    unit.ProductionCount != 1 || unit.Tier != 1)
                    throw new ArgumentException("Invalid hero unit link or fixed recruitment: " + hero.Id);
                var allowed = new HashSet<string>(hero.UpgradeIds, StringComparer.Ordinal);
                foreach (var id in hero.UpgradeIds)
                {
                    var upgrade = DataApi.GetData<CrownHeroUpgradeCsvData>(id) ?? throw new ArgumentException("Missing hero upgrade: " + id);
                    string taskProblem = upgrade.Responses.Validate();
                    if (taskProblem != null) throw new ArgumentException("Invalid hero upgrade task: " + id + " / " + taskProblem);
                    upgrade.Source(hero.UnitId);
                    foreach (var prerequisite in upgrade.PrerequisiteIds)
                        if (!allowed.Contains(prerequisite)) throw new ArgumentException("Hero prerequisite outside option set: " + id);
                    foreach(var disabled in upgrade.DisabledUpgradeIds)
                        if(!allowed.Contains(disabled) || Array.IndexOf(upgrade.PrerequisiteIds,disabled)>=0)
                            throw new ArgumentException("Disabled hero upgrade outside option set or prerequisite: "+id+" / "+disabled);
                    Visit(id, new HashSet<string>(StringComparer.Ordinal));
                }
            }
            void Visit(string id, HashSet<string> path)
            {
                if (!path.Add(id)) throw new ArgumentException("Cyclic hero upgrades: " + id);
                var upgrade = DataApi.GetData<CrownHeroUpgradeCsvData>(id) ?? throw new ArgumentException("Missing hero upgrade: " + id);
                foreach (var prerequisite in upgrade.PrerequisiteIds) Visit(prerequisite, path);
                path.Remove(id);
            }
        }
    }
}
