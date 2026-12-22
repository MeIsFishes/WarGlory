using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    // Static derived data. Occupancy and ownership remain in the battle state.
    public struct CrownCellRuntimeInfo
    {
        public CrownCell Position;
        public CrownTerrain Terrain;
        public int SettlementIndex,NearestLandIndex;
        public int DrawOrder;
        public int[] OcclusionSettlements;
        public int Right,Left,Down,Up;
        public int Neighbor(int direction)=>direction==0?Right:direction==1?Left:direction==2?Down:Up;
    }

    public sealed class CrownCellNavigationLayer
    {
        public int MaximumCost=1;
        public int[] Costs,NearestAvailable,Regions;
        public readonly Dictionary<int,int[]> ArmyCosts9=new();
    }

    public sealed class CrownSettlementConnections
    {
        public int[] Distances,Order;
    }

    public sealed class CrownSettlementNavigationInfo
    {
        public string Id;
        public CrownCell[] Cells;
        // Strategic preparation has one walking field and one directed site-to-site row.
        public int[] GField;
        public CrownSettlementConnections Connections;
    }

    public sealed class CrownMapRuntimeInfo
    {
        public int Width,Height;
        public CrownCellRuntimeInfo[] Cells=Array.Empty<CrownCellRuntimeInfo>();
        public readonly List<CrownCellNavigationLayer> MovementLayers=new();
        public readonly List<CrownSettlementNavigationInfo> Settlements=new();
        internal Dictionary<string,int> PortConnections;
        public void PrepareDrawing()
        {
            var candidates=SimplePool<List<int>>.Alloc();
            try
            {
                for(int i=0;i<Cells.Length;i++)
                {
                    ref var cell=ref Cells[i];cell.DrawOrder=CrownSpriteOrder.UnitCell(i%Width,i/Width,Width);candidates.Clear();
                    for(int y=cell.Position.Y;y<=Math.Min(Height-1,cell.Position.Y+2);y++)
                    for(int x=Math.Max(0,cell.Position.X-2);x<=Math.Min(Width-1,cell.Position.X+2);x++)
                    {
                        int site=Cells[y*Width+x].SettlementIndex;
                        if(site>=0 && !candidates.Contains(site))candidates.Add(site);
                    }
                    cell.OcclusionSettlements=candidates.Count==0?Array.Empty<int>():candidates.ToArray();
                }
            }
            finally{candidates.Clear();candidates.CollectToPool();}
        }
    }
}
