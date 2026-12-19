using System;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Complete settlement transitions share the existing presentation timeline.</summary>
    public static class CrownSettlementPresentation
    {
        public const string ConstructionSiteKey = "Crown_Settlement_ConstructionSite";
        public const string SiteDemolitionId = "SettlementSiteDemolish";
        public const string CollapseSound = "Crown_Settlement_RubbleCollapse";
        public const float ModelSwapSeconds = 2.4f;
        public const float TransitionSeconds = 3.5f;
        internal const string CompletedKind = CrownEventKind.BuildCompleted;

        public static bool IsAnimated(CrownBattleEvent entry) =>
            (entry.Kind == CompletedKind || entry.Kind == CrownEventKind.Demolish || entry.Kind == CrownEventKind.BuildCancelled);

        public static float Duration(CrownBattleEvent entry,CrownBuildingDefinition definition)
        {
            if(!IsAnimated(entry))return 0;
            CrownSettlementTransitionCsvData.Require(definition,entry);
            return TransitionSeconds;
        }
    }
}
