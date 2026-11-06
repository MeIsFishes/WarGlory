using System;
namespace HighLevelWar
{
    /// <summary>Pure footprint-relative geometry shared by skill queries, previews and AI.</summary>
    public static class CrownSkillAreaRules
    {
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
            bool selected=false;
            for(int side=0;side<4;side++)
            {
                var area=Side(origin,side,width,depth);bool active=!selected && area.Contains(context.Cell);
                if(active)selected=true;
                // Top-to-bottom/left-to-right is stable and does not consume the battle random stream.
                for(int y=Math.Max(0,area.Top);y<=Math.Min(map.Height-1,area.Bottom);y++)
                for(int x=Math.Max(0,area.Anchor.X);x<=Math.Min(map.Width-1,area.Right);x++)
                {
                    var cell=new CrownCell(x,y);
                    if(CrownBoardRules.CellVisible(context.State,context.Unit.Owner,cell) && !context.Cells.Contains(cell))context.Cells.Add(cell);
                    if(active)context.HintCells.Add(cell);
                }
            }
            if(context.CheckTargetCell && !selected)context.Problem=BbxCommon.LocApi.GetLocText("CROWN_SKILL_OUT_OF_RANGE");
        }
    }
}
