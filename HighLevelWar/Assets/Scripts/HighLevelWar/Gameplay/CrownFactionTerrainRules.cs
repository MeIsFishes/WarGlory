using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Derived faction influence; never changes terrain movement, ownership or battle RNG.</summary>
    public static class CrownFactionTerrainRules
    {
        public static int Radius(int prosperity)
        {int points=Math.Clamp(prosperity,0,3);return 3+points+(points==3?1:0);}
        public static int Radius(CrownBuildingDefinition building,int faction,int prosperity)
            =>faction<0?3:building.Headquarters?7:Radius(prosperity);
        public static int Distance(CrownCell cell,CrownBuildingDefinition building)
        {
            int distance=cell.Distance(building.Anchor);
            foreach(var member in building.Members)distance=Math.Min(distance,cell.Distance(member));
            return distance;
        }
        public static void Fill(CrownMapDefinition map,IReadOnlyList<int> factions,IReadOnlyList<int> prosperity,int[] result)
            =>CrownTerritoryRules.Fill(map,factions,prosperity,Enum.GetValues(typeof(CrownFaction)).Length,result);
    }
}
