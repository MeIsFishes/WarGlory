using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public sealed class CrownHeroCsvData : CsvDataBase<CrownHeroCsvData>
    {
        public string Id, UnitId, NameKey, TitleKey, DescriptionKey, PortraitKey;
        public CrownFaction Faction;
        public string[] UpgradeIds = Array.Empty<string>();
        public string Name => LocApi.GetLocText(NameKey);
        public string Title => LocApi.GetLocText(TitleKey);
        public string DisplayName => LocApi.GetLocText("CROWN_HERO_IDENTITY", Name, Title);
        public string Description => LocApi.GetLocText(DescriptionKey);
        public override string GetDataGroup() => "Crown";
        public override string[] GetTableNames() => new[] { "CrownHeroCsvData" };
        public override EDataLoad GetDataLoadType() => EDataLoad.Override;
        protected override void ReadLine()
        {
            Id = GetStringFromKey(nameof(Id));
            UnitId = GetStringFromKey(nameof(UnitId));
            Faction = ParseEnumFromKey<CrownFaction>(nameof(Faction));
            NameKey = GetStringFromKey(nameof(NameKey));
            TitleKey = GetStringFromKey(nameof(TitleKey));
            DescriptionKey = GetStringFromKey(nameof(DescriptionKey));
            PortraitKey = GetStringFromKey(nameof(PortraitKey));
            UpgradeIds = Split(GetStringFromKey(nameof(UpgradeIds)));
            Validate();
            DataApi.SetData(Id, this);
        }
        private static string[] Split(string value) => value.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(UnitId) ||
                !Enum.IsDefined(typeof(CrownFaction), Faction) || string.IsNullOrWhiteSpace(NameKey) ||
                string.IsNullOrWhiteSpace(TitleKey) || string.IsNullOrWhiteSpace(DescriptionKey) ||
                string.IsNullOrWhiteSpace(PortraitKey))
                throw new ArgumentException("Invalid hero identity: " + Id);
            ValidateKeys(UpgradeIds);
        }
        private void ValidateKeys(string[] keys)
        {
            var unique = new HashSet<string>(StringComparer.Ordinal);
            foreach (var key in keys)
                if (string.IsNullOrWhiteSpace(key) || !unique.Add(key)) throw new ArgumentException("Invalid hero resource or upgrade list: " + Id);
        }
    }
}
