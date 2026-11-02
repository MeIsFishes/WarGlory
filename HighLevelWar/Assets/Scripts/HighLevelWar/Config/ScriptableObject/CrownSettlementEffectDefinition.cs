using System;

namespace HighLevelWar
{
    public enum ECrownSettlementEffectKind { Resource, Attribute }
    public enum ECrownSettlementResource { Food, Gold }
    public enum ECrownSettlementEffectOperation { Flat, Percent }

    [Serializable] public sealed class CrownSettlementUnitFilter
    {
        public ECrownUnitTag AllTags, AnyTags, ExcludedTags;
        public string[] IncludedUnitIds = Array.Empty<string>(), ExcludedUnitIds = Array.Empty<string>();

        public bool Matches(ICrownUnitStats unit)
            => unit != null && (unit.Tags & AllTags) == AllTags &&
               (AnyTags == 0 || (unit.Tags & AnyTags) != 0) && (unit.Tags & ExcludedTags) == 0 &&
               (IncludedUnitIds == null || IncludedUnitIds.Length == 0 || Array.IndexOf(IncludedUnitIds, unit.Id) >= 0) &&
               (ExcludedUnitIds == null || Array.IndexOf(ExcludedUnitIds, unit.Id) < 0);
    }

    [Serializable] public sealed class CrownSettlementEffectDefinition
    {
        public string Id;
        public ECrownSettlementEffectKind Kind;
        public ECrownSettlementResource Resource;
        public ECrownAttribute Attribute;
        public ECrownSettlementEffectOperation Operation;
        public double Amount;
        public CrownSettlementUnitFilter Filter = new();
    }
}
