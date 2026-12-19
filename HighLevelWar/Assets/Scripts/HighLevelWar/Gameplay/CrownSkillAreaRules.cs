using System;
using UnityEngine;
namespace HighLevelWar
{
    /// <summary>Pure footprint-relative geometry shared by skill queries, previews and AI.</summary>
    public static class CrownSkillAreaRules
    {
        internal static bool ValidCross(CrownSkillCsvData skill)=>skill.CastCellBlackboard.GetLong("Shape",-1) is 0 or 2;
        internal static bool ValidDirection(CrownSkillCsvData skill)
        {
            var cells=skill.CastCellBlackboard;
            return cells.GetLong("Shape")==1 && cells.GetLong("AreaWidth")>=1 &&
                cells.GetLong("MinRange")>=1 && cells.GetLong("Range")>=cells.GetLong("MinRange");
        }
        internal static bool MatchesCastArea(CrownSkillCsvData skill)
        {
            var effect=skill.EffectBlackboard;
            return ValidCross(skill) && effect.GetLong("AreaRadius",-1)>=0 &&
                skill.CastCellBlackboard.GetLong("AreaRadius",-1)==effect.GetLong("AreaRadius") &&
                skill.CastCellBlackboard.GetLong("Shape")==effect.GetLong("Shape",-1);
        }

        // Use the same contact cell and exit edge for both the damage listener and tactical previews.
        internal static CrownCell NearestCell(CrownUnitFootprint actor,CrownUnitFootprint target)
        {
            var center=target.CellAt(0);
            int nearest=actor.DistanceTo(center);
            for(int i=1;i<target.Width*target.Height;i++)
            {
                var cell=target.CellAt(i);
                int distance=actor.DistanceTo(cell);
                if(distance<nearest){center=cell;nearest=distance;}
            }
            return center;
        }

        internal static CrownUnitFootprint BehindPrimary(CrownCell origin,CrownUnitFootprint primary,CrownCell contact,bool fan)
        {
            var direction=Cardinal(origin,contact);
            int radius=fan?1:0;
            if(direction.X!=0)
                return new CrownUnitFootprint(new CrownCell(direction.X>0?primary.Right+1:primary.Anchor.X-1,
                    contact.Y+radius),1,2*radius+1);
            return new CrownUnitFootprint(new CrownCell(contact.X-radius,direction.Y>0?primary.Bottom+1:primary.Top-1),
                2*radius+1,1);
        }

        internal static CrownCell Cardinal(CrownCell origin,CrownCell target)
        {
            int horizontal=target.X-origin.X,vertical=target.Y-origin.Y;
            return Math.Abs(horizontal)>=Math.Abs(vertical)
                ?new CrownCell(horizontal<0?-1:1,0)
                :new CrownCell(0,Math.Sign(vertical));
        }
        /// <summary>Odd dimensions have a centre cell; otherwise persist the lower-left cell (map Y grows down).</summary>
        public static CrownCell RecordedCell(CrownUnitFootprint area)
            =>(area.Width%2==1 && area.Height%2==1)
                ?new CrownCell(area.Anchor.X+area.Width/2,area.Anchor.Y-area.Height/2):area.Anchor;

        public static CrownUnitFootprint FromRecordedCell(CrownCell cell,int width,int height)
        {
            if(width<1 || height<1)throw new ArgumentOutOfRangeException();
            return new CrownUnitFootprint(width%2==1 && height%2==1
                ?new CrownCell(cell.X-width/2,cell.Y+height/2):cell,width,height);
        }

        public static CrownCell SnapCell(Vector2 pointer,int width,int height)
        {
            if(width<1 || height<1)throw new ArgumentOutOfRangeException();
            var anchor=new CrownCell(Mathf.FloorToInt(pointer.x-(width-1)*.5f+.5f),
                Mathf.FloorToInt(pointer.y+(height-1)*.5f+.5f));
            return RecordedCell(new CrownUnitFootprint(anchor,width,height));
        }

        /// <summary>Manhattan distance to the geometric centre, with an edge-adjacent fallback for multi-cell areas.
        /// The fallback does not bypass a configured minimum range above one; corner-only contact has gap two.</summary>
        public static bool InCastRange(CrownUnitFootprint origin,CrownUnitFootprint area,int minimum,int maximum)
        {
            var center=area.Center;
            float distance=Math.Max(0,Math.Max(origin.Anchor.X-center.x,center.x-origin.Right))+
                Math.Max(0,Math.Max(origin.Top-center.y,center.y-origin.Bottom));
            return distance>=minimum && distance<=maximum ||
                area.IsMultiCell && minimum<=1 && origin.DistanceTo(area)==1;
        }

        internal static bool IsNeighbor(CrownUnitFootprint origin, CrownUnitFootprint other, bool diagonals, int radius=1)
        {
            int distance=origin.DistanceTo(other);
            if (!diagonals) return distance>0 && distance<=radius;
            int horizontal = Math.Max(0, Math.Max(origin.Anchor.X - other.Right, other.Anchor.X - origin.Right));
            int vertical = Math.Max(0, Math.Max(origin.Top - other.Bottom, other.Top - origin.Bottom));
            return distance>0 && Math.Max(horizontal, vertical)<=radius;
        }

        internal static void QueryNeighbors(TaskContextCrownSkill context, CrownMapDefinition map, CrownCell center, bool diagonals,int radius)
        {
            var target = CrownBoardRules.UnitAt(context.State, center);
            var origin = target != null
                ? CrownBoardRules.Footprint(target)
                : new CrownUnitFootprint(center, 1, 1);
            for (int y = Math.Max(0, origin.Top - radius); y <= Math.Min(map.Height - 1, origin.Bottom + radius); y++)
            for (int x = Math.Max(0, origin.Anchor.X - radius); x <= Math.Min(map.Width - 1, origin.Right + radius); x++)
            {
                var cell = new CrownCell(x, y);
                if (IsNeighbor(origin, new CrownUnitFootprint(cell, 1, 1), diagonals,radius))
                    context.HintCells.Add(cell);
            }
        }

        public static CrownUnitFootprint Side(CrownUnitFootprint origin,int side,int width,int depth)
        {
            if(width<1 || depth<1 || side<0 || side>3)throw new ArgumentOutOfRangeException();
            int left=origin.Anchor.X+(int)Math.Floor((origin.Width-width)/2d);
            int top=origin.Top+(int)Math.Floor((origin.Height-width)/2d);
            return side switch
            {
                0=>new CrownUnitFootprint(new CrownCell(left,origin.Top-1),width,depth),
                1=>new CrownUnitFootprint(new CrownCell(origin.Right+1,top+width-1),depth,width),
                2=>new CrownUnitFootprint(new CrownCell(left,origin.Bottom+depth),width,depth),
                _=>new CrownUnitFootprint(new CrownCell(origin.Anchor.X-depth,top+width-1),depth,width)
            };
        }
        internal static void QuerySides(TaskContextCrownSkill context,int width,int depth)
        {
            var map=CrownBoardRules.Map(context.State);var origin=CrownBoardRules.Footprint(context.Unit);
            int laneDepth=checked((int)context.GetBlackBoardLongValue("AdjacentLaneDepth"));
            if(laneDepth>0)
            {
                // Each edge cell selects its own lane; traversal order drives the strike journal.
                for(int side=0;side<4;side++)
                {
                    int dx=side==1?1:side==3?-1:0,dy=side==0?-1:side==2?1:0;
                    for(int n=0;n<(dx==0?origin.Width:origin.Height);n++)
                    {
                        var entry=new CrownCell(dx==0?origin.Anchor.X+n:dx>0?origin.Right+1:origin.Anchor.X-1,
                            dy==0?origin.Top+n:dy>0?origin.Bottom+1:origin.Top-1);
                        if(!map.InBounds(entry))continue;
                        context.Cells.Add(entry);
                        if(!entry.Equals(context.Cell))continue;
                        for(int i=0;i<laneDepth;i++)
                        {
                            var cell=new CrownCell(entry.X+dx*i,entry.Y+dy*i);
                            if(!map.InBounds(cell))break;
                            context.HintCells.Add(cell);
                        }
                    }
                }
                if(context.CheckTargetCell && context.HintCells.Count==0)context.Problem=BbxCommon.LocApi.GetLocText("CROWN_SKILL_OUT_OF_RANGE");
                return;
            }
            bool selected=false;
            for(int side=0;side<4;side++)
            {
                var area=Side(origin,side,width,depth);
                bool active=!selected && area.Contains(context.Cell) && origin.DistanceTo(context.Cell)>=context.MinimumRange;
                if(active){selected=true;context.AimArea=area;}
                // Top-to-bottom/left-to-right is stable and does not consume the battle random stream.
                for(int y=Math.Max(0,area.Top);y<=Math.Min(map.Height-1,area.Bottom);y++)
                for(int x=Math.Max(0,area.Anchor.X);x<=Math.Min(map.Width-1,area.Right);x++)
                {
                    var cell=new CrownCell(x,y);
                    if(origin.DistanceTo(cell)>=context.MinimumRange && !context.Cells.Contains(cell))context.Cells.Add(cell);
                    if(active)context.HintCells.Add(cell);
                }
            }
            if(context.CheckTargetCell && !selected)context.Problem=BbxCommon.LocApi.GetLocText("CROWN_SKILL_OUT_OF_RANGE");
        }
    }
}
