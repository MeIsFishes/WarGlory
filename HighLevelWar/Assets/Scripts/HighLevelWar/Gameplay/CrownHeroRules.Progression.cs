using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public static partial class CrownHeroRules
    {
        private readonly struct DeathFact
        {
            public readonly CrownUnitFootprint Footprint;
            public readonly int Experience;
            public DeathFact(CrownUnitState unit)
            {
                Footprint = CrownBoardRules.Footprint(unit);
                Experience = DeathExperience(DataApi.GetData<CrownUnitCsvData>(unit.UnitId));
            }
        }

        public static int DeathExperience(CrownUnitCsvData unit)
        {
            if (unit == null || unit.ProductionCount < 1) throw new ArgumentException("Missing death cost basis.");
            if (unit.KillExperience.HasValue)
            {
                if(unit.KillExperience.Value<0)throw new ArgumentException("Negative kill experience.");
                return unit.KillExperience.Value;
            }
            var data = DataApi.GetData<CrownHeroProgressionData>();
            decimal total = ((decimal)unit.Food * (decimal)data.FoodCoefficient +
                (decimal)unit.Gold * (decimal)data.GoldCoefficient) / unit.ProductionCount;
            return (int)Math.Min(int.MaxValue, decimal.Floor(total));
        }

        // Called only at the authoritative overall combat/skill settlement boundary.
        // Capture costs and occupancy before any dead pooled unit is released.
        internal static void SettleDeathExperience(CrownBattleState state)
        {
            var deaths = SimplePool<List<DeathFact>>.Alloc();
            try
            {
                foreach (var unit in state.Units)
                    if (unit.Hp <= 0) deaths.Add(new DeathFact(unit));
                if (deaths.Count == 0) return;
                int radius = DataApi.GetData<CrownHeroProgressionData>().DeathRadius;
                foreach (var hero in state.Units)
                {
                    if (hero.Hp <= 0 || Definition(hero.UnitId) == null) continue;
                    long experience = 0;
                    var footprint = CrownBoardRules.Footprint(hero);
                    foreach (var death in deaths)
                        if (footprint.DistanceTo(death.Footprint) <= radius) experience += death.Experience;
                    if (experience > 0)
                    {
                        int oldLevel=hero.HeroLevel,oldPoints=hero.HeroUpgradePoints;
                        GrantExperience(hero, experience);
                        if(hero.Owner==CrownObserver.Player(state) && oldLevel<DataApi.GetData<CrownHeroProgressionData>().MaxLevel)
                        {
                            string message=LocApi.GetLocText("CROWN_HERO_XP_GAIN",Definition(hero.UnitId).DisplayName,experience);
                            if(hero.HeroLevel>oldLevel)message+=" · "+LocApi.GetLocText("CROWN_HERO_LEVEL_UP_SHORT",
                                hero.HeroLevel,hero.HeroUpgradePoints-oldPoints);
                            state.HeroFeedbackMessage=string.IsNullOrEmpty(state.HeroFeedbackMessage)?message:state.HeroFeedbackMessage+"\n"+message;
                        }
                    }
                }
            }
            finally { deaths.CollectToPool(); }
        }

        internal static void GrantExperience(CrownUnitState hero, long amount)
        {
            if (hero == null || hero.Hp <= 0 || Definition(hero.UnitId) == null || amount <= 0) return;
            var data = DataApi.GetData<CrownHeroProgressionData>();
            if (hero.HeroLevel == data.MaxLevel) return;
            int oldLevel = hero.HeroLevel, level = oldLevel, gainedPoints = 0;
            long remaining = checked(amount + hero.HeroExperience);
            while (level < data.MaxLevel && remaining >= data.NextThreshold(level))
            {
                remaining -= data.NextThreshold(level);
                level++;
                gainedPoints = checked(gainedPoints + data.PointsPerLevel);
            }
            int points = checked(hero.HeroUpgradePoints + gainedPoints);
            if (level != oldLevel)
            {
                hero.HeroLevel=level;ApplyLevelSource(hero, level, true);
                CrownSkillRules.RefreshLevelPassives(hero);
            }
            hero.HeroLevel = level;
            hero.AttributesReady = false;
            hero.HeroExperience = level == data.MaxLevel ? 0 : checked((int)remaining);
            hero.HeroUpgradePoints = points;
            // Deliberately omit the dead unit's identity, owner and position under fog.
            Debug.Log("[CrownFlow] hero-progress unit=" + hero.Id + " xp=" + amount + " oldLevel=" + oldLevel +
                " level=" + level + " progress=" + hero.HeroExperience + " points=" + points);
        }

        private static void ApplyLevelSource(CrownUnitState hero, int level, bool fillAddedHp)
        {
            int shield = hero.Shield;
            CrownAttributeRules.SetTemporary(hero, LevelSource(hero.UnitId, level), fillAddedHp);
            hero.Shield = shield;
        }

        private static CrownAttributeSource LevelSource(string unitId, int level)
        {
            var hero = Definition(unitId) ?? throw new ArgumentException("Missing hero: " + unitId);
            var data = DataApi.GetData<CrownHeroProgressionData>();
            data.NextThreshold(level); // Validate the level before indexing model arrays.
            int steps = level - data.InitialLevel;
            return new CrownAttributeSource
            {
                Id = "hero:level", Description = LocApi.GetLocText("CROWN_HERO_LEVEL_SOURCE", level),
                UnitId = unitId, Layer = ECrownAttributeLayer.HeroBase,
                Changes = new List<CrownAttributeChange>
                {
                    new() { Attribute = ECrownAttribute.Hp, Multiplier = 1 + steps * data.HpGrowth },
                    new() { Attribute = ECrownAttribute.DamageMin, Multiplier = 1 + steps * data.DamageGrowth },
                    new() { Attribute = ECrownAttribute.DamageMax, Multiplier = 1 + steps * data.DamageGrowth }
                }
            };
        }

        internal static void CopyProgression(CrownUnitState source, CrownUnitState target)
        {
            CrownChannelRules.Copy(source,target);
            target.GrantedShieldRemaining=source.GrantedShieldRemaining;
            target.GrantedShieldCapacity=source.GrantedShieldCapacity;
            target.TemporaryShield=source.TemporaryShield;target.TemporaryShieldExpiresOnOwnTurn=source.TemporaryShieldExpiresOnOwnTurn;
            target.HeroLevel = source.HeroLevel;target.Facing=source.Facing;
            target.HeroExperience = source.HeroExperience;
            target.HeroUpgradePoints = source.HeroUpgradePoints;
            target.HeroUpgrades.Clear();
            target.HeroUpgrades.AddRange(source.HeroUpgrades);
        }
    }
}
