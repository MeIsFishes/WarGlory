using System;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Complete settlement transitions share the existing presentation timeline.</summary>
    public static class CrownSettlementPresentation
    {
        public const string ConstructionSiteKey = "Crown_Settlement_ConstructionSite";
        public const string SiteDemolitionId = "SettlementSiteDemolish";

        public static bool IsAnimated(CrownBattleEvent entry) =>
            (entry.Kind == "建筑完成" || entry.Kind == "建筑拆除" || entry.Kind == "取消建造");

        public static float Duration(CrownBattleEvent entry,CrownBuildingDefinition definition)
            =>!IsAnimated(entry)?0:CrownSettlementTransitionCsvData.Require(definition,entry).Duration;
    }
}
