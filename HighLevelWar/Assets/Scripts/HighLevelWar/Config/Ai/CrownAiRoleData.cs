using System;
using BbxCommon;

namespace HighLevelWar
{
    public sealed class CrownAiPointSettings
    {
        public bool MultiRoute = true;
        public int LocalRadius = 5, NeutralSlots = 2;
        public double Temperature = 20, RecruitTemperature = 20, DistancePenalty = .5, PointBase = 40, TargetBonus = 22, BoundaryPenalty = 20;
        public double AdjacentDirectionWeight = 12, StayBonus = 4, NeedReward = 12, ExcessPenalty = 12, RouteNeedBonus = 20, StageRatio = .22;
        public double AffordableGoldUnitBonus;
        public double NonCrossbowMilitiaPenaltyFromTierTwo;
        public double CrossbowMilitiaPenaltyFromTierThree;

        public double MilitiaRecruitPenalty(int headquartersTier, ECrownUnitTag tags)
        {
            if (headquartersTier < 2 || (tags & ECrownUnitTag.Militia) == 0)
                return 0;
            if ((tags & ECrownUnitTag.Crossbow) == 0)
                return NonCrossbowMilitiaPenaltyFromTierTwo;
            return headquartersTier >= 3 ? CrossbowMilitiaPenaltyFromTierThree : 0;
        }

        public string Problem()
        {
            if (LocalRadius < 1 || LocalRadius > 16 || NeutralSlots < 0 || NeutralSlots > 16)
                return "Invalid strategic point range or neutral slots";
            foreach (double value in new[]
            {
                Temperature,
                RecruitTemperature,
                DistancePenalty,
                PointBase,
                TargetBonus,
                BoundaryPenalty,
                AdjacentDirectionWeight,
                StayBonus,
                NeedReward,
                ExcessPenalty,
                RouteNeedBonus,
                AffordableGoldUnitBonus,
                NonCrossbowMilitiaPenaltyFromTierTwo,
                CrossbowMilitiaPenaltyFromTierThree,
                StageRatio
            }

            )
                if (!double.IsFinite(value) || value < 0)
                    return "Invalid strategic point score";
            return Temperature <= 0 || RecruitTemperature <= 0 || StageRatio > 1 ? "Invalid strategic point sampling or staging" : null;
        }
    }

    public sealed class CrownAiRoleData
    {
        public CrownAiPointSettings StrategicPoints = new();
        public string Id, PortraitKey;
        public string FrontPolicyId => FrontPolicy.Id;

        public CrownAiFrontPolicyData FrontPolicy;
        public CrownAiSquadData[] Squads;
        public CrownAiRosterEntry[] Roster;
        public CrownAiRosterData UnitRoster;
        public System.Collections.Generic.Dictionary<string, string> UnitBehaviors;
        public CrownAiBlackboard Parameters;
        public CrownAiTacticsDocument Tactics;
        public string JsonKey;
        public string CheatTask;
        public TaskBlackboardInjection CheatBlackboard;
        public System.Collections.Generic.Dictionary<string, string> ResearchScores;
        public System.Collections.Generic.Dictionary<string, double> ResearchPriorities;
        public int[] UpgradeTechnologyTargets =
        {
            3,
            4
        };
        public string UpgradeScoreTask, PointScoreTask, GarrisonCapacityTask;
        public string[] RecruitScoreTasks, UnitOverrideIds, UnitOverrideTasks;
        public double DevelopmentTemperature, PointTemperature, RecruitTemperature, HeadquartersWeight;
        public double DefenseVictoryRatio;
        public string BiographyKey;
        public string Biography { get => LocApi.GetLocText(BiographyKey); set => BiographyKey = value; }

        public string SummaryKey;
        public string Summary { get => LocApi.GetLocText(SummaryKey); set => SummaryKey = value; }

        public string RosterTextKey;
        public string RosterText { get => LocApi.GetLocText(RosterTextKey); set => RosterTextKey = value; }

        public string DisplayNameKey;
        public string DisplayName { get => LocApi.GetLocText(DisplayNameKey); set => DisplayNameKey = value; }

        public string ResourceTask, StrategyTask, UnitTask;
        public string[] AllowedUnits, ResearchOrder;
        public string DevelopmentTask, SquadTask, GrandStrategyTask;
        public TaskBlackboardInjection Blackboard;
        private static readonly string[] PersonalityInts =
        {
            "OpeningWeight",
            "ResearchTier1Weight",
            "ResearchTier2Weight",
            "ResearchTier3Weight",
            "Tier3Weight",
            "WaitWeight",
            "PeaceWeight",
            "ContestWeight",
            "ThreatWeight",
            "StrictSavingWeight",
            "PriorityDevelopmentWeight",
            "UpgradePaymentWeight",
            "RecruitPercent"
        };
        private static readonly string[] PersonalityDoubles =
        {
            "PostureEmergency",
            "PostureDefensive",
            "PostureOffensive",
            "PostureExpansion",
            "PressureMilitaryNear",
            "PressureMilitaryDeficit",
            "PressureMilitarySevere"
        };
        private static readonly string[] StrategicInts =
        {
            "ActiveObjectives",
            "SurplusDeficitHorizon",
            "PressureDevelopmentNear",
            "PressureDevelopmentDeficit",
            "PressureDevelopmentSevere"
        };
        private static readonly string[] PointDoubles =
        {
            "PointBase",
            "PointDistance",
            "PointHomeDistance",
            "PointFoodIncome",
            "PointGoldIncome",
            "PointFriendly",
            "PointEnemy",
            "PointNeutral",
            "PointBalanced",
            "PointDisadvantage",
            "PointAdvantage",
            "PointBusy",
            "PointSecured",
            "PointFriendlyPressure",
            "PointBalanceLower",
            "PointBalanceUpper",
            "PointPressureEnemyPower",
            "NeutralVillageFormationBonus",
            "CapturePowerRatio",
            "CaptureShortageBonus",
            "CaptureSufficientPenalty",
            "NeutralReinforcementBonus"
        };
        public string BlackboardProblem()
        {
            if (Blackboard == null)
                return "Missing AI personality blackboard: " + Id;
            bool Has(string name, ETaskBlackboardInjectionValueType type)
            {
                foreach (var entry in Blackboard.Entries)
                    if (entry.Key == "Personality." + name)
                        return entry.ValueType == type;
                return false;
            }

            foreach (string name in PersonalityInts)
                if (!Has(name, ETaskBlackboardInjectionValueType.Int))
                    return "Missing or non-int AI personality parameter: " + Id + "/" + name;
            foreach (string name in StrategicInts)
                if (!Has(name, ETaskBlackboardInjectionValueType.Int))
                    return "Missing or non-int AI strategic parameter: " + Id + "/" + name;
            foreach (string name in PersonalityDoubles)
                if (!Has(name, ETaskBlackboardInjectionValueType.Double))
                    return "Missing or non-double AI personality parameter: " + Id + "/" + name;
            foreach (string name in PointDoubles)
                if (!Has(name, ETaskBlackboardInjectionValueType.Double))
                    return "Missing or non-double AI point parameter: " + Id + "/" + name;
            if (!Has("AssemblyBudgetTurns", ETaskBlackboardInjectionValueType.Int) || !Has("MobilizationTemperature", ETaskBlackboardInjectionValueType.Double))
                return "Missing mobilization personality parameters: " + Id;
            foreach (var entry in Blackboard.Entries)
            {
                if (entry.Key == "Personality.AssemblyBudgetTurns" && entry.LongValue <= 0)
                    return "Invalid assembly forecast horizon: " + Id;
                if (entry.Key == "Personality.MobilizationTemperature" && (entry.DoubleValue <= 0 || double.IsNaN(entry.DoubleValue) || double.IsInfinity(entry.DoubleValue)))
                    return "Invalid mobilization temperature: " + Id;
                if (entry.Key == "Personality.WaitWeight" && entry.LongValue < 0)
                    return "Negative AI personality timing: " + Id + "/" + entry.Key;
                if ((entry.Key == "Personality.ActiveObjectives" || entry.Key == "Personality.SurplusDeficitHorizon") && entry.LongValue < 0)
                    return "Negative AI strategic parameter: " + Id + "/" + entry.Key;
                if ((entry.Key == "Personality.StrictSavingWeight" || entry.Key == "Personality.PriorityDevelopmentWeight" || entry.Key == "Personality.UpgradePaymentWeight" || entry.Key == "Personality.RecruitPercent") && (entry.LongValue < 0 || entry.LongValue > 100))
                    return "AI personality percentage out of range: " + Id + "/" + entry.Key;
            }

            return null;
        }

        public CrownFaction Faction;
        /// <summary>Menu rating only; never used for AI decisions.</summary>
        public int DifficultyStars;
        public int DisplayOrder, MaxBaseTier;
        public int DevelopmentIncomePercent;
        public int TierThreeUpgradeBaseBonus, TierThreeUpgradeBonusPerTurn;
        public int TargetFoodParts=3, TargetGoldParts=2;
        public int DevelopmentFundFoodPerTurn = 20, DevelopmentFundGoldPerTurn = 20;
        // Accept existing external role JSON when it is loaded by LitJson.
        public int TechnologyFundFoodPerTurn { set => DevelopmentFundFoodPerTurn = value; }
        public int TechnologyFundGoldPerTurn { set => DevelopmentFundGoldPerTurn = value; }
        public int MaxWaitTurns, StalledTurns, MaxFlanks;
        public int CautiousRiskPercent, AggressiveRiskPercent;
        public bool Enabled;
    }
}
