using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static class CrownUiText
    {
        public static void FillRoster(CrownFaction faction, List<CrownUnitCsvData> roster)
        {
            roster.Clear();
            foreach (string id in CrownFactionCsvData.Get(faction).UnitIds)
            {
                var unit = DataApi.GetData<CrownUnitCsvData>(id);
                if (unit != null && !unit.IsSummon && (unit.Tags & (ECrownUnitTag.Hero | ECrownUnitTag.Summon)) == 0)
                    roster.Add(unit);
            }
        }

        public static string BaseName(CrownFaction faction,int tier)=>tier<1 || tier>3?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0634"):CrownHeadquartersCsvData.Get(faction,tier).DisplayName;
        public static void SortRoster(System.Collections.Generic.List<CrownUnitCsvData> roster,CrownFaction faction)
        {
            if(roster.Count==0)return;
            var order=CrownFactionCsvData.Get(faction).UnitIds;
            roster.Sort((a,b)=>a.Tier!=b.Tier?a.Tier.CompareTo(b.Tier):System.Array.IndexOf(order,a.Id).CompareTo(System.Array.IndexOf(order,b.Id)));
        }
        private static readonly string[] TerrainNames={"CROWN_TEXT_0801","CROWN_TEXT_0802","CROWN_TEXT_0803","CROWN_TEXT_0804","CROWN_TEXT_0805","CROWN_TEXT_0806","CROWN_TEXT_0807","CROWN_TEXT_0808"};
        public static string Terrain(CrownTerrain terrain)=>BbxCommon.LocApi.GetLocText(TerrainNames[(int)terrain]);
        public static string Range(ICrownUnitStats d)=>d.Strikes<=0?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0809"):d.MinRange==d.MaxRange?d.MinRange.ToString():d.MinRange+"—"+d.MaxRange;

    }
}
