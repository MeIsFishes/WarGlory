using System;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    [CreateAssetMenu(fileName = "CrownHeroProgressionData", menuName = "HighLevelWar/Hero Progression")]
    public sealed class CrownHeroProgressionData : BbxScriptableObject
    {
        public int InitialLevel = 1, MaxLevel = 5;
        public int[] ExperienceThresholds = { 100, 200, 300, 400 };
        public int DeathRadius = 5;
        public double FoodCoefficient = .07, GoldCoefficient = .14;
        public int InitialPoints = 1, PointsPerLevel = 1;
        public double HpGrowth = .1, DamageGrowth = .1;

        public void Validate()
        {
            if (InitialLevel != 1 || MaxLevel != 5 || ExperienceThresholds == null ||
                ExperienceThresholds.Length != MaxLevel - InitialLevel || DeathRadius < 0 ||
                InitialPoints < 0 || PointsPerLevel < 0 || !ValidRate(FoodCoefficient) ||
                !ValidRate(GoldCoefficient) || !ValidRate(HpGrowth) || !ValidRate(DamageGrowth) ||
                1 + (MaxLevel - InitialLevel) * HpGrowth > 100 ||
                1 + (MaxLevel - InitialLevel) * DamageGrowth > 100)
                throw new ArgumentException("Invalid hero progression configuration.");
            foreach (int threshold in ExperienceThresholds)
                if (threshold <= 0) throw new ArgumentException("Hero experience thresholds must be positive.");
            checked { _ = InitialPoints + (MaxLevel - InitialLevel) * PointsPerLevel; }
        }

        public int NextThreshold(int level)
        {
            if (level < InitialLevel || level > MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));
            return level == MaxLevel ? 0 : ExperienceThresholds[level - InitialLevel];
        }

        public int TotalPoints(int level)
        {
            if (level < InitialLevel || level > MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));
            return checked(InitialPoints + (level - InitialLevel) * PointsPerLevel);
        }

        private static bool ValidRate(double value) => !double.IsNaN(value) && !double.IsInfinity(value) && value >= 0 && value <= 1_000_000;

        protected override void OnLoad()
        {
            Validate();
            DataApi.SetData(this);
        }

        protected override void OnUnload() => DataApi.ReleaseData<CrownHeroProgressionData>();
    }
}
