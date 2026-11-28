using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public static partial class CrownHeroRules
    {
        public static bool UpgradesConflict(CrownHeroUpgradeCsvData left,CrownHeroUpgradeCsvData right)
            =>left!=null && right!=null && left.Id!=right.Id &&
                (Array.IndexOf(left.DisabledUpgradeIds,right.Id)>=0 || Array.IndexOf(right.DisabledUpgradeIds,left.Id)>=0);

        public static CrownHeroUpgradeCsvData UpgradeBlockedBy(CrownUnitState unit,string optionId)
        {
            if(unit==null)return null;
            var option=DataApi.GetData<CrownHeroUpgradeCsvData>(optionId);
            foreach(string owned in unit.HeroUpgrades)
            {
                var other=DataApi.GetData<CrownHeroUpgradeCsvData>(owned);
                if(UpgradesConflict(option,other))return other;
            }
            return null;
        }

        public static void ValidateUpgradeSelection(IEnumerable<string> choices)
        {
            var selected=SimplePool<List<CrownHeroUpgradeCsvData>>.Alloc();selected.Clear();
            try
            {
                foreach(string id in choices)
                {
                    var option=DataApi.GetData<CrownHeroUpgradeCsvData>(id) ?? throw new ArgumentException("Missing hero upgrade: "+id);
                    foreach(var other in selected)
                        if(UpgradesConflict(option,other))throw new ArgumentException("Conflicting hero upgrades: "+id+" / "+other.Id);
                    if(!string.IsNullOrEmpty(option.GroupId))
                    {
                        int count=0;foreach(var other in selected)if(other.GroupId==option.GroupId)count++;
                        if(count>=option.GroupCapacity)throw new ArgumentException("Hero upgrade group is full: "+option.GroupId);
                    }
                    selected.Add(option);
                }
            }
            finally{selected.Clear();selected.CollectToPool();}
        }

        public static string UpgradeProblem(CrownBattleState state, CrownUnitState unit, string optionId)
        {
            var hero = unit == null ? null : Definition(unit.UnitId);
            var option = string.IsNullOrEmpty(optionId) ? null : DataApi.GetData<CrownHeroUpgradeCsvData>(optionId);
            if (state == null || unit == null || unit.Hp <= 0 || !state.Units.Contains(unit) || hero == null ||
                option == null || Array.IndexOf(hero.UpgradeIds, optionId) < 0)
                return LocApi.GetLocText("CROWN_HERO_UPGRADE_INVALID");
            var battle = EcsApi.GetSingletonRawComponent<CrownBattleComponent>();
            if (state.Phase != CrownPhase.Ready || state.Winner != -2 || !CrownObserver.CanControl(state) ||
                unit.Owner != state.CurrentPlayer || ReferenceEquals(battle?.State, state) &&
                (battle.UiBlockers > 0 || battle.Movements.Count > 0))
                return LocApi.GetLocText("CROWN_HERO_READ_ONLY");
            if (unit.HeroUpgrades.Contains(optionId)) return LocApi.GetLocText("CROWN_HERO_UPGRADE_LEARNED");
            var blockedBy=UpgradeBlockedBy(unit,optionId);
            if(blockedBy!=null)return LocApi.GetLocText("CROWN_HERO_UPGRADE_LOCKED_BY",blockedBy.DisplayName);
            if(GroupFull(unit,option))return LocApi.GetLocText("CROWN_HERO_UPGRADE_GROUP_FULL",option.GroupCapacity);
            foreach (string prerequisite in option.PrerequisiteIds)
                if (!unit.HeroUpgrades.Contains(prerequisite))
                    return LocApi.GetLocText("CROWN_HERO_UPGRADE_NEEDS", DataApi.GetData<CrownHeroUpgradeCsvData>(prerequisite).DisplayName);
            return unit.HeroUpgradePoints < option.PointCost ? LocApi.GetLocText("CROWN_HERO_UPGRADE_NO_POINTS") : null;
        }

        public static bool GroupFull(CrownUnitState unit,CrownHeroUpgradeCsvData option)
        {
            if(unit==null || option==null || string.IsNullOrEmpty(option.GroupId))return false;
            int count=0;foreach(var id in unit.HeroUpgrades)
                if(DataApi.GetData<CrownHeroUpgradeCsvData>(id)?.GroupId==option.GroupId)count++;
            return count>=option.GroupCapacity;
        }

        internal static string BuyUpgrade(CrownBattleState state, CrownUnitState unit, string optionId)
        {
            string problem = UpgradeProblem(state, unit, optionId);
            if (problem != null) return problem;
            var option = DataApi.GetData<CrownHeroUpgradeCsvData>(optionId);
            var source = option.Source(unit.UnitId);
            CrownAttributeRules.SetTemporary(unit, source, true);
            unit.HeroUpgradePoints -= option.PointCost;
            unit.HeroUpgrades.Add(optionId);
            unit.AttributesReady = false;
            var skillContext=TaskApi.CreateContext<TaskContextCrownTechnology>();
            try
            {
                skillContext.State=state;skillContext.Player=unit.Owner;skillContext.Unit=unit;skillContext.Mode=ECrownTechnologyMode.Spawn;
                option.Responses.Run(ECrownTaskResponse.Attributes,skillContext);
            }
            finally{skillContext.CollectToPool();}
            int initialShield=ModifierAmount(unit,"InitialShield");
            // A one-time shield grant belongs to the purchased option, not the recurring shield maximum.
            if(initialShield>0 && option.Responses.Has(ECrownTaskResponse.UnitModifiers))
            {
                var modifier=TaskApi.CreateContext<TaskContextCrownModifier>();
                try
                {
                    modifier.Unit=CrownBoardRules.UnitData(unit);modifier.Requested="InitialShield";modifier.DisplayName=option.DisplayName;
                    option.Responses.Run(ECrownTaskResponse.UnitModifiers,modifier);
                    if(modifier.Result.HasValue)
                    {
                        int grant=modifier.Result.Value.EffectAmount;
                        unit.GrantedShieldRemaining=checked(unit.GrantedShieldRemaining+grant);
                        unit.GrantedShieldCapacity=checked(unit.GrantedShieldCapacity+grant);
                        unit.Shield=checked(unit.Shield+grant);
                    }
                }
                finally{modifier.CollectToPool();}
            }
            CrownSummonRules.RefreshConstruction(state,unit);
            state.LastMessage = LocApi.GetLocText("CROWN_HERO_UPGRADE_COMPLETED", option.DisplayName);
            state.HeroFeedbackMessage=state.LastMessage;
            Debug.Log("[CrownFlow] hero-upgrade unit=" + unit.Id + " option=" + optionId + " points=" + unit.HeroUpgradePoints);
            return null;
        }

        internal static void ApplyStartup(CrownUnitState unit, CrownUnitStartupData startup)
        {
            var definition = Definition(unit.UnitId);
            string[] choices = startup.HeroUpgradeIds ?? Array.Empty<string>();
            if (definition == null)
            {
                if (startup.HeroLevel != 1 || startup.HeroExperience != 0 || choices.Length != 0)
                    throw new ArgumentException("Ordinary units cannot have hero startup state.");
                return;
            }
            var data = DataApi.GetData<CrownHeroProgressionData>();
            int threshold = data.NextThreshold(startup.HeroLevel);
            if (startup.HeroExperience < 0 || threshold == 0 && startup.HeroExperience != 0 ||
                threshold > 0 && startup.HeroExperience >= threshold)
                throw new ArgumentException("Hero startup experience must be current-level progress.");
            var selected = new HashSet<string>(StringComparer.Ordinal);
            ValidateUpgradeSelection(choices);
            var sources = SimplePool<List<CrownAttributeSource>>.Alloc();
            try
            {
                int points = data.TotalPoints(startup.HeroLevel);
                foreach (string id in choices)
                {
                    if (string.IsNullOrEmpty(id) || !selected.Add(id) || Array.IndexOf(definition.UpgradeIds, id) < 0)
                        throw new ArgumentException("Invalid or duplicate initial hero upgrade.");
                    var option = DataApi.GetData<CrownHeroUpgradeCsvData>(id);
                    points = checked(points - option.PointCost);
                    sources.Add(option.Source(unit.UnitId));
                }
                if (points < 0) throw new ArgumentException("Initial hero upgrades exceed earned points.");
                foreach (string id in choices)
                    foreach (string prerequisite in DataApi.GetData<CrownHeroUpgradeCsvData>(id).PrerequisiteIds)
                        if (!selected.Contains(prerequisite)) throw new ArgumentException("Initial hero upgrade prerequisite is missing.");
                unit.AttributeSources.AddRange(sources);
                unit.HeroLevel = startup.HeroLevel;
                unit.HeroExperience = startup.HeroExperience;
                unit.HeroUpgradePoints = points;
                unit.HeroUpgrades.AddRange(choices);
            }
            finally { sources.CollectToPool(); }
        }
    }
}
