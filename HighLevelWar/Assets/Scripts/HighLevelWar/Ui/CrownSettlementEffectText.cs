using System;
using System.Globalization;
using System.Text;
using BbxCommon;
namespace HighLevelWar
{
    // Presentation only: matching and numeric validation stay in the production rules.
    public static class CrownSettlementEffectText
    {
        public static string Property(CrownSettlementEffectDefinition effect)
        {
            if(effect==null)return BbxCommon.LocApi.GetLocText("CROWN_EFFECT_Missing");
            if(effect.Kind==ECrownSettlementEffectKind.Resource)
                return BbxCommon.LocApi.GetLocText(effect.Resource==ECrownSettlementResource.Food?"CROWN_EFFECT_Food":"CROWN_EFFECT_Gold");
            return Enum.IsDefined(typeof(ECrownAttribute),effect.Attribute) && effect.Attribute!=ECrownAttribute.Count?
                CrownAttributeRules.AttributeName(effect.Attribute):BbxCommon.LocApi.GetLocText("CROWN_EFFECT_Missing");
        }
        public static string Value(CrownSettlementEffectDefinition effect)
        {
            string amount=effect.Amount.ToString("G",CultureInfo.InvariantCulture);
            return effect.Kind==ECrownSettlementEffectKind.Resource?BbxCommon.LocApi.GetLocText("CROWN_EFFECT_IncomeValue",amount):
                effect.Operation==ECrownSettlementEffectOperation.Percent && effect.Amount<0?BbxCommon.LocApi.GetLocText("CROWN_EFFECT_PercentDecrease",(-effect.Amount).ToString("G",CultureInfo.InvariantCulture)):
                BbxCommon.LocApi.GetLocText(effect.Operation==ECrownSettlementEffectOperation.Percent?"CROWN_EFFECT_PercentValue":"CROWN_EFFECT_FlatValue",amount);
        }
        public static string Summary(CrownSettlementEffectDefinition effect)=>BbxCommon.LocApi.GetLocText("CROWN_EFFECT_SummaryFormat",Property(effect),Value(effect));
        public static string Projection(CrownSettlementEffectDefinition effect,CrownUnitStats before,CrownUnitStats after)
        {
            var text=SimplePool<StringBuilder>.Alloc();
            try
            {
                foreach(string id in before.AttackIds)
                {
                    var attack=DataApi.GetData<CrownAttackCsvData>(id);
                    if(attack==null)continue;
                    int? basis=effect.Attribute switch
                    {
                        ECrownAttribute.DamageMin when !attack.IsHealing=>attack.DamageMin,
                        ECrownAttribute.DamageMax when !attack.IsHealing=>attack.DamageMax,
                        ECrownAttribute.HealMin when attack.IsHealing=>attack.DamageMin,
                        ECrownAttribute.HealMax when attack.IsHealing=>attack.DamageMax,
                        ECrownAttribute.Strikes=>attack.Strikes,
                        ECrownAttribute.MinRange when !attack.IsHealing=>attack.MinRange,
                        ECrownAttribute.MaxRange when !attack.IsHealing=>attack.MaxRange,
                        ECrownAttribute.HealRange when attack.IsHealing=>attack.MaxRange,
                        ECrownAttribute.ScatterCount when attack.Scatter=>attack.ScatterCount,
                        _=>null
                    };
                    if(!basis.HasValue)continue;
                    int minimum=effect.Attribute is ECrownAttribute.Strikes or ECrownAttribute.MinRange or ECrownAttribute.MaxRange or ECrownAttribute.HealRange or ECrownAttribute.ScatterCount?1:0;
                    if(text.Length>0)text.AppendLine();
                    text.Append(BbxCommon.LocApi.GetLocText("CROWN_EFFECT_AttackProjection",attack.DisplayName,Property(effect),before.Attribute(effect.Attribute).Value(minimum,1,basis.Value,attack.Tags),
                        after.Attribute(effect.Attribute).Value(minimum,1,basis.Value,attack.Tags)));
                }
                if(text.Length==0)text.Append(BbxCommon.LocApi.GetLocText("CROWN_EFFECT_PropertyProjection",Property(effect),CrownAttributeRules.FinalValue(before,effect.Attribute),
                    CrownAttributeRules.FinalValue(after,effect.Attribute)));
                return text.ToString();
            }
            finally{text.CollectToPool();}
        }
        public static string Description(CrownSettlementEffectDefinition effect)
        {
            if(effect==null)return BbxCommon.LocApi.GetLocText("CROWN_EFFECT_Missing");
            string amount=effect.Amount.ToString("G",CultureInfo.InvariantCulture);
            if(effect.Kind==ECrownSettlementEffectKind.Resource)return BbxCommon.LocApi.GetLocText("CROWN_EFFECT_AutoIncome",Property(effect),amount);
            if(effect.Operation==ECrownSettlementEffectOperation.Percent && effect.Amount<0)
                return BbxCommon.LocApi.GetLocText("CROWN_EFFECT_AutoPercentDecrease",Property(effect),(-effect.Amount).ToString("G",CultureInfo.InvariantCulture),Filter(effect.Filter));
            return BbxCommon.LocApi.GetLocText(effect.Operation==ECrownSettlementEffectOperation.Percent?"CROWN_EFFECT_AutoPercent":"CROWN_EFFECT_AutoFlat",
                Property(effect),amount,Filter(effect.Filter));
        }
        public static string Filter(CrownSettlementUnitFilter filter)
        {
            if(filter==null)return BbxCommon.LocApi.GetLocText("CROWN_EFFECT_Missing");
            var text=SimplePool<StringBuilder>.Alloc();
            try
            {
                if(filter.AllTags!=0)text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EFFECT_SelectedAll",Tags(filter.AllTags)));
                if(filter.AnyTags!=0)text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EFFECT_SelectedAny",Tags(filter.AnyTags)));
                if(filter.ExcludedTags!=0)text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EFFECT_SelectedExcluded",Tags(filter.ExcludedTags)));
                if(filter.IncludedUnitIds?.Length>0)text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EFFECT_SelectedUnits",Units(filter.IncludedUnitIds)));
                if(filter.ExcludedUnitIds?.Length>0)text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EFFECT_ExcludedUnits",Units(filter.ExcludedUnitIds)));
                return text.Length==0?BbxCommon.LocApi.GetLocText("CROWN_EFFECT_AllOwned"):text.ToString().TrimEnd();
            }
            finally{text.CollectToPool();}
        }
        private static string Tags(ECrownUnitTag tags)=>tags==0?BbxCommon.LocApi.GetLocText("CROWN_EFFECT_None"):CrownAttributeRules.Tags(tags);
        private static string Units(string[] ids)
        {
            if(ids==null || ids.Length==0)return BbxCommon.LocApi.GetLocText("CROWN_EFFECT_None");
            var text=SimplePool<StringBuilder>.Alloc();
            try{foreach(string id in ids){if(text.Length>0)text.Append(" / ");text.Append(DataApi.GetData<CrownUnitCsvData>(id)?.DisplayName??id);}return text.ToString();}
            finally{text.CollectToPool();}
        }
    }
}
