using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>The authoring picker lists real attributes and explicitly unavailable probability mechanisms.</summary>
    public sealed class CrownSettlementAttributeInfo
    {
        public const int MaximumAttackCount=64;
        public readonly ECrownAttribute? Attribute;
        public readonly int Minimum;
        public readonly string UnitKey, UnavailableNameKey;
        public bool Available => Attribute.HasValue;
        public bool Integer => Available;
        public int Maximum => Attribute==ECrownAttribute.Strikes ? MaximumAttackCount : Available && Attribute!=ECrownAttribute.ArmorPenetration ? int.MaxValue : 100;
        public string Name => Attribute.HasValue ? CrownAttributeRules.AttributeName(Attribute.Value) : LocApi.GetLocText(UnavailableNameKey);
        public string Unit => LocApi.GetLocText(UnitKey);
        public string UnavailableReason => Available ? null : LocApi.GetLocText("CROWN_CONSTRUCTION_ProbabilityUnavailable");

        private CrownSettlementAttributeInfo(ECrownAttribute attribute)
        {
            Attribute = attribute;
            Minimum = attribute is ECrownAttribute.Hp or ECrownAttribute.Strikes or ECrownAttribute.MinRange or
                ECrownAttribute.MaxRange or ECrownAttribute.HealRange or ECrownAttribute.ScatterCount or ECrownAttribute.ProductionCount ? 1 : 0;
            UnitKey = attribute switch
            {
                ECrownAttribute.Move or ECrownAttribute.MinRange or ECrownAttribute.MaxRange or
                    ECrownAttribute.HealRange => "CROWN_CONSTRUCTION_UnitCells",
                ECrownAttribute.Food or ECrownAttribute.Gold or ECrownAttribute.Supply => "CROWN_CONSTRUCTION_UnitResource",
                ECrownAttribute.Strikes or ECrownAttribute.ScatterCount or ECrownAttribute.ProductionCount => "CROWN_CONSTRUCTION_UnitCount",
                ECrownAttribute.ArmorPenetration => "CROWN_CONSTRUCTION_UnitPercentagePoints",
                _ => "CROWN_CONSTRUCTION_UnitPoints"
            };
        }
        private CrownSettlementAttributeInfo(string nameKey)
        {
            UnavailableNameKey = nameKey;
            UnitKey = "CROWN_CONSTRUCTION_UnitPercentagePoints";
        }
        public static IReadOnlyList<CrownSettlementAttributeInfo> Catalog { get; } = CreateCatalog();
        private static IReadOnlyList<CrownSettlementAttributeInfo> CreateCatalog()
        {
            var result = new List<CrownSettlementAttributeInfo>();
            foreach (ECrownAttribute attribute in Enum.GetValues(typeof(ECrownAttribute)))
                if (attribute != ECrownAttribute.Count) result.Add(new CrownSettlementAttributeInfo(attribute));
            result.Add(new CrownSettlementAttributeInfo("CROWN_CONSTRUCTION_HitChance"));
            result.Add(new CrownSettlementAttributeInfo("CROWN_CONSTRUCTION_CriticalChance"));
            return result.AsReadOnly();
        }
    }
}
