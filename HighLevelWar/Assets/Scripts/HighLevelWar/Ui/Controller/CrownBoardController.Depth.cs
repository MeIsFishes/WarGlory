using System;
using System.Collections.Generic;
using UnityEngine;

namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private CrownMapRuntimeInfo drawingMap;
        private int terrainTileCount,forestBake=-1;
        private void RefreshForestDrawings(CrownMapDefinition map)
        {
            var forests=component.Terrain.Forests;
            if(forestBake==forests.BakeCount)return;
            int count=terrainTileCount;
            foreach(var placement in forests.Placements)
            {
                if(count>=m_View.Tiles.ItemWrapper.Count)m_View.Tiles.AddItem<CrownTileController>();
                m_View.Tiles.GetItem<CrownTileController>(count++).BindForest(placement,map,forests.DrawingMaterial(placement));
            }
            while(m_View.Tiles.ItemWrapper.Count>count)m_View.Tiles.RemoveItem(m_View.Tiles.ItemWrapper.Count-1);
            forestBake=forests.BakeCount;
        }
        private struct UnitCellLocation {public int Index,Width,Height;}
        private readonly Dictionary<int,UnitCellLocation> unitCells=new();
        private readonly HashSet<int> localOccluders=new();
        private HashSet<int>[] cellDrawings;
        private CrownVillageController[] villageByBuilding;
        private readonly Dictionary<CrownVillageController,int> buildingByVillage=new();
        private readonly HashSet<int> affectedDrawings=new();
#if UNITY_EDITOR
        internal int DepthRebuilds,HaloEligibilityChecks,CellTransfers,OccluderChecks;
#endif
        private void EnsureDrawingMap()
        {
            if(drawingMap!=null || component?.State==null)return;
            drawingMap=CrownNavigationCache.For(component.State).MapInfo;
            cellDrawings=new HashSet<int>[drawingMap.Cells.Length];
            villageByBuilding=new CrownVillageController[drawingMap.Settlements.Count];buildingByVillage.Clear();
            foreach(var village in villageDrawings)
            {
                villageByBuilding[village.BuildingIndex]=village.Controller;buildingByVillage[village.Controller]=village.BuildingIndex;
                village.Controller.RenderingChanged=OnSettlementDrawingChanged;
            }
            staticDepthDirty=true;ArrangeStaticDepth();
        }
        private void ArrangeStaticDepth()
        {
            if(drawingMap==null)return;
            foreach(var village in villageDrawings)
                village.Controller.SetDrawOrder(CrownSpriteOrder.Cell(village.SortCell.X,village.SortCell.Y,drawingMap.Width));
            foreach(var part in settlementDrawings)
            {
                if(part.Controller.DrawRoot.parent==m_View.UnitLayer)
                    part.Controller.SetDrawOrder(StaticCellOrder(part.GroundCell));
                else part.Controller.SetDrawOrder(CrownSpriteOrder.Effects-1);
                part.Site.SetDrawOrder(StaticCellOrder(part.SiteGroundCell));
            }
            staticDepthDirty=false;
#if UNITY_EDITOR
            DepthRebuilds++;
#endif
        }
        private int StaticCellOrder(Vector2 cell)=>CrownSpriteOrder.Cell(
            Mathf.Clamp(Mathf.FloorToInt(cell.x),0,drawingMap.Width-1),
            Mathf.Clamp(Mathf.CeilToInt(cell.y),0,drawingMap.Height-1),drawingMap.Width);
        private void OnUnitDepthChanged(CrownUnitController drawing)
        {
            int id=drawing.DrawnUnitId;if(id<0)return;EnsureDrawingMap();if(drawingMap==null)return;
            var position=drawing.DrawRoot.anchoredPosition;
            int x=Mathf.Clamp(Mathf.FloorToInt(position.x/48+drawingMap.Width*.5f-(drawing.FootprintWidth-1)*.5f),0,drawingMap.Width-1);
            int y=Mathf.Clamp(Mathf.FloorToInt(drawingMap.Height*.5f-position.y/48+(drawing.FootprintHeight-1)*.5f),0,drawingMap.Height-1);
            int index=y*drawingMap.Width+x;
            if(unitCells.TryGetValue(id,out var previous) && previous.Index==index && previous.Width==drawing.FootprintWidth && previous.Height==drawing.FootprintHeight){RefreshLocalOcclusion(drawing);return;}
            ForgetUnitCell(id);var location=new UnitCellLocation{Index=index,Width=drawing.FootprintWidth,Height=drawing.FootprintHeight};
            unitCells[id]=location;RegisterUnitCells(id,location,true);
            int order=drawingMap.Cells[index].DrawOrder;
            drawing.SetDrawOrder(order);
            RefreshLocalOcclusion(drawing);
#if UNITY_EDITOR
            CellTransfers++;
#endif
        }
        private void RegisterUnitCells(int id,UnitCellLocation location,bool add)
        {
            int x=location.Index%drawingMap.Width,y=location.Index/drawingMap.Width;
            for(int dy=0;dy<location.Height && y-dy>=0;dy++)
            for(int dx=0;dx<location.Width && x+dx<drawingMap.Width;dx++)
            {
                int cell=(y-dy)*drawingMap.Width+x+dx;
                if(add)(cellDrawings[cell]??=new HashSet<int>()).Add(id);else cellDrawings[cell]?.Remove(id);
            }
        }
        private void ForgetUnitCell(int id)
        {if(unitCells.TryGetValue(id,out var previous)){RegisterUnitCells(id,previous,false);unitCells.Remove(id);}}
        private void ForgetUnitDrawing(CrownUnitController drawing)
        {ForgetUnitCell(drawing.DrawnUnitId);}
        private bool CandidateOccludes(int index,Rect bounds)
        {
#if UNITY_EDITOR
            OccluderChecks++;
#endif
            var model=villageByBuilding[index];return model!=null && model.IsModelVisible && model.DrawingRect.Overlaps(bounds);
        }
        private void RefreshLocalOcclusion(CrownUnitController drawing)
        {
            if(drawingMap==null || !unitCells.TryGetValue(drawing.DrawnUnitId,out var location))return;
            bool covered=false;var bounds=drawing.DrawingRect;
            if(location.Width==1 && location.Height==1)
            {
                foreach(int index in drawingMap.Cells[location.Index].OcclusionSettlements)
                    if(CandidateOccludes(index,bounds)){covered=true;break;}
            }
            else
            {
                localOccluders.Clear();int x=location.Index%drawingMap.Width,y=location.Index/drawingMap.Width;
                for(int dy=0;dy<location.Height && y-dy>=0;dy++)
                for(int dx=0;dx<location.Width && x+dx<drawingMap.Width;dx++)
                    foreach(int index in drawingMap.Cells[(y-dy)*drawingMap.Width+x+dx].OcclusionSettlements)localOccluders.Add(index);
                foreach(int index in localOccluders)if(CandidateOccludes(index,bounds)){covered=true;break;}
            }
            drawing.SetBuildingOcclusion(covered);
        }
        private void OnSettlementDrawingChanged(CrownVillageController village)
        {
            if(drawingMap==null || !buildingByVillage.TryGetValue(village,out int building))return;
            affectedDrawings.Clear();
            // Reverse of the same 3-row x 5-column cell query; no scan over all drawn units.
            foreach(var cell in drawingMap.Settlements[building].Cells)
            for(int y=Math.Max(0,cell.Y-2);y<=cell.Y && y<drawingMap.Height;y++)
            for(int x=Math.Max(0,cell.X-2);x<=Math.Min(drawingMap.Width-1,cell.X+2);x++)
            {
                var units=cellDrawings[y*drawingMap.Width+x];if(units!=null)foreach(int id in units)affectedDrawings.Add(id);
            }
            foreach(int id in affectedDrawings)if(unitDrawings.TryGetValue(id,out var drawing))RefreshLocalOcclusion(drawing);
        }
        private void ReleaseDrawingMap()
        {
            if(drawingMap==null)return;
            foreach(var village in villageByBuilding)if(village!=null)village.RenderingChanged=null;
            drawingMap=null;cellDrawings=null;villageByBuilding=null;
            unitCells.Clear();buildingByVillage.Clear();affectedDrawings.Clear();
        }
    }
}
