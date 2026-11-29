using System;
using UnityEngine;
namespace HighLevelWar
{
    /// <summary>Rectangular occupancy. Anchor is the lower-left cell; map Y grows downwards.</summary>
    public readonly struct CrownUnitFootprint
    {
        public readonly CrownCell Anchor;
        public readonly int Width,Height;
        public int Right => Anchor.X+Width-1;
        public int Top => Anchor.Y-Height+1;
        public int Bottom => Anchor.Y;
        public bool IsMultiCell => Width>1 || Height>1;
        public Vector2 Center => new(Anchor.X+(Width-1)*.5f,Anchor.Y-(Height-1)*.5f);
        public CrownUnitFootprint(CrownCell anchor,int width=1,int height=1)
        {Anchor=anchor;Width=Math.Max(1,width);Height=Math.Max(1,height);}
        public CrownUnitFootprint(CrownCell anchor,ICrownUnitStats data):this(anchor,data?.FootprintWidth??1,data?.FootprintHeight??1){}
        public CrownCell CellAt(int index)=>new(Anchor.X+index%Width,Anchor.Y-index/Width);
        public bool Contains(CrownCell cell) => cell.X>=Anchor.X && cell.X<=Right && cell.Y>=Top && cell.Y<=Bottom;
        public bool InBounds(CrownMapDefinition map) => map.InBounds(Anchor) && map.InBounds(new CrownCell(Right,Top));
        public bool Overlaps(CrownUnitFootprint other) => Anchor.X<=other.Right && Right>=other.Anchor.X && Top<=other.Bottom && Bottom>=other.Top;
        public int DistanceTo(CrownCell cell) => Math.Max(0,Math.Max(Anchor.X-cell.X,cell.X-Right))+Math.Max(0,Math.Max(Top-cell.Y,cell.Y-Bottom));
        public int DistanceTo(CrownUnitFootprint other) => Math.Max(0,Math.Max(Anchor.X-other.Right,other.Anchor.X-Right))+Math.Max(0,Math.Max(Top-other.Bottom,other.Top-Bottom));
        public bool Intersects(CrownBuildingDefinition building)
            => DistanceTo(building) == 0;
        public int DistanceTo(CrownBuildingDefinition building)
        {
            int distance = DistanceTo(building.Anchor);
            foreach (var cell in building.Members)
            {
                if (distance == 0) break;
                distance = Math.Min(distance, DistanceTo(cell));
            }
            return distance;
        }
        public bool Fits(CrownBuildingDefinition building)
        {for(int i=0;i<Width*Height;i++)if(!building.Contains(CellAt(i)))return false;return true;}
        public bool Intersects(System.Collections.Generic.ISet<CrownCell> cells)
        {if(cells==null)return false;for(int i=0;i<Width*Height;i++)if(cells.Contains(CellAt(i)))return true;return false;}
    }
}
