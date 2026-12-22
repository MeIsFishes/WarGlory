using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    // Destinations depend on map geometry and template capabilities, never on fog, ownership or build order.
    public static class CrownPortRules
    {
        public static int Connections(CrownBattleState state,CrownBuildingDefinition site)
        {
            var info=CrownNavigationCache.For(state).MapInfo;
            info.PortConnections??=CountConnections(CrownBoardRules.Map(state),info);
            return info.PortConnections.TryGetValue(site.Id,out int count)?count:0;
        }

        public static int Rate(CrownSettlementStageDefinition stage)
            =>stage==null?0:DataApi.GetData<CrownSettlementVisualCsvData>(stage.VisualId)?.ConnectedPortGold??0;

        public static int Bonus(int rate,int count,int prosperity)
        {
            if(rate==0 || count==0)return 0;
            long percent=100L+(long)DataApi.GetData<CrownRulesData>().ProsperityIncomePercent*Math.Clamp(prosperity,0,3);
            return checked((int)(rate*(long)count*percent/100));
        }

        internal static bool IsPort(CrownBuildingDefinition site)
        {
            if(site.Headquarters || string.IsNullOrEmpty(site.SettlementTemplateId))return false;
            var template=DataApi.GetData<CrownSettlementTemplateCsvData>(site.SettlementTemplateId);
            if(template==null)return false;
            foreach(string id in template.ConstructionVisualIds)
                if(DataApi.GetData<CrownSettlementVisualCsvData>(id)?.ConnectedPortGold>0)return true;
            return false;
        }

        // A bridge tile only carries water if the deck spans an actual channel.
        // In particular two dry quays joined by a road bridge do not become ports of call.
        private static bool Channel(CrownMapRuntimeInfo info,int index)
        {
            bool Shore(int direction)
            {
                int next=info.Cells[index].Neighbor(direction);
                while(next>=0 && info.Cells[next].Terrain==CrownTerrain.Bridge)
                    next=info.Cells[next].Neighbor(direction);
                return next>=0 && info.Cells[next].Terrain is CrownTerrain.Water or CrownTerrain.Shoal;
            }
            return (Shore(0) && Shore(1)) || (Shore(2) && Shore(3));
        }

        // Flood each origin once from every shoreline. A bridge retains water below its deck.
        private static Dictionary<string,int> CountConnections(CrownMapDefinition map,CrownMapRuntimeInfo info)
        {
            var result=new Dictionary<string,int>();
            foreach(var site in map.Buildings)if(IsPort(site))result.Add(site.Id,0);
            if(result.Count<2)return result;
            var queue=SimplePool<List<int>>.Alloc();
            var seen=SimplePool<HashSet<int>>.Alloc();
            var destinations=SimplePool<HashSet<int>>.Alloc();
            try
            {
                for(int origin=0;origin<map.Buildings.Count;origin++)
                {
                    string id=map.Buildings[origin].Id;
                    if(!result.ContainsKey(id))continue;
                    queue.Clear();seen.Clear();destinations.Clear();
                    foreach(var cell in info.Settlements[origin].Cells)
                        queue.Add(cell.Y*info.Width+cell.X);
                    for(int head=0;head<queue.Count;head++)
                    {
                        int index=queue[head];
                        for(int d=0;d<4;d++)
                        {
                            int next=info.Cells[index].Neighbor(d);
                            if(next<0)continue;
                            ref var cell=ref info.Cells[next];
                            if(cell.Terrain is CrownTerrain.Water or CrownTerrain.Shoal or CrownTerrain.Bridge)
                            {
                                if(seen.Add(next) && (cell.Terrain!=CrownTerrain.Bridge || Channel(info,next)))
                                    queue.Add(next);
                            }
                            else if(info.Cells[index].SettlementIndex!=origin && cell.SettlementIndex>=0 &&
                                cell.SettlementIndex!=origin && result.ContainsKey(map.Buildings[cell.SettlementIndex].Id))
                                destinations.Add(cell.SettlementIndex);
                        }
                    }
                    result[id]=destinations.Count;
                }
                return result;
            }
            finally{queue.CollectToPool();seen.CollectToPool();destinations.CollectToPool();}
        }
    }
}
