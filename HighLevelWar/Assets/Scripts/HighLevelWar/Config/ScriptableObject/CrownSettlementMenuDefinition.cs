using System;
using System.Collections.Generic;

namespace HighLevelWar
{
    public enum ECrownUnitBonusKind { None, Recruitment, Attack, Health, Armor }
    // These values belong to a map instance, not a separately registered global table.
    [Serializable] public sealed class CrownSettlementMenuDefinition
    {
        public ECrownUnitBonusKind BonusKind;
        public int MaxRoutes;
        public List<CrownSettlementRouteDefinition> Routes = new();
    }

    [Serializable] public sealed class CrownSettlementRouteDefinition
    {
        public string Id, MutexGroup;
        public List<CrownSettlementStageDefinition> Stages = new();
    }

    [Serializable] public sealed class CrownSettlementStageDefinition
    {
        public string Id, Name, Description, PreviousStageId, NextStageId, VisualId;
        public string DisplayName => BbxCommon.LocApi.GetLocText(Name);
        public string DescriptionText => BbxCommon.LocApi.GetLocText(Description);
        public int Level = 1, Food, Gold;
        public List<CrownSettlementEffectDefinition> Effects = new();
    }
}
