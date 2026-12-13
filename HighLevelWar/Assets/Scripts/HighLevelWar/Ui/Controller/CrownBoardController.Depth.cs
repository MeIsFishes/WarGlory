using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private CrownMapRuntimeInfo drawingMap;
        private int terrainTileCount,forestBake=-1,forestTintRevision;
        private readonly List<(CrownForestTemplatePlacement Placement,int Mask)> forestLayers=new();
        private readonly Dictionary<(CrownCell Cell,string Atlas,Rect Uv,Rect Bounds,float Outline,bool NoShadow),int> forestGroups=new();
        private readonly List<(CrownTileController Tile,CrownCell Cell,int Mask)> fadingForests=new();
        private readonly Dictionary<int,RectTransform> forestRows=new();
        private void RefreshForestDrawings(CrownMapDefinition map)
        {
            var forests=component.Terrain.Forests;
            var factions=component.Terrain.Factions;
            if(forestBake==forests.BakeCount && (factions.IsTransitioning || fadingForests.Count==0))
            {
                if(forestTintRevision!=factions.TintRevision)
                {
                    for(int i=0;i<forestLayers.Count;i++)
                    {
                        var layer=forestLayers[i];
                        var cell=layer.Placement.Cell;
                        m_View.Tiles.GetItem<CrownTileController>(terrainTileCount+i)
                            .SetForestColor(factions.DrawingTint(cell),factions.DrawingWeight(cell,layer.Mask));
                    }
                    forestTintRevision=factions.TintRevision;
                }
                else foreach(var layer in fadingForests)
                    layer.Tile.SetForestColor(factions.DrawingTint(layer.Cell),factions.DrawingWeight(layer.Cell,layer.Mask));
                return;
            }

            forestGroups.Clear();
            fadingForests.Clear();
            int retained=0;
            if(forestBake>=0 && factions.IsTransitioning)
            {
                // A second capture can start while more than one previous palette is visible.
                for(int i=0;i<forestLayers.Count;i++)
                {
                    var layer=forestLayers[i];
                    var cell=layer.Placement.Cell;
                    int mask=layer.Mask & ~(1<<(1+factions.FactionAt(cell)));
                    if(mask!=0 && factions.DrawingWeight(cell,mask)>0)
                        forestLayers[retained++]=(layer.Placement,mask);
                }
            }
            forestLayers.RemoveRange(retained,forestLayers.Count-retained);
            for(int i=0;i<retained;i++)forestGroups.Add(Key(forestLayers[i].Placement),i);
            foreach(var placement in forests.Drawings)
            {
                var key=Key(placement);
                int mask=1<<(1+factions.FactionAt(placement.Cell));
                if(forestGroups.TryGetValue(key,out int index))
                    forestLayers[index]=(placement,forestLayers[index].Mask|mask);
                else
                {
                    forestGroups.Add(key,forestLayers.Count);
                    forestLayers.Add((placement,mask));
                }
            }

            forestLayers.Sort((a,b)=>
            {
                int order=CrownForestTemplatePlacement.CompareDepth(a.Placement,b.Placement);
                return order!=0?order:a.Mask.CompareTo(b.Mask);
            });
            int count=terrainTileCount,row=-1,orderInRow=0;
            RectTransform rowRoot=null;
            foreach(var layer in forestLayers)
            {
                var placement=layer.Placement;
                if(placement.Cell.Y!=row)
                {
                    row=placement.Cell.Y;
                    rowRoot=ForestRow(row,map.Width);
                    orderInRow=0;
                }
                if(count>=m_View.Tiles.ItemWrapper.Count)m_View.Tiles.AddItem<CrownTileController>();
                var tile=m_View.Tiles.GetItem<CrownTileController>(count++);
                tile.BindForest(placement,map,forests.DrawingMaterial(placement),forests.DrawingSprite(placement),rowRoot,orderInRow++);
                float opacity=factions.DrawingWeight(placement.Cell,layer.Mask);
                tile.SetForestColor(factions.DrawingTint(placement.Cell),opacity);
                int target=1<<(1+factions.FactionAt(placement.Cell));
                if(factions.IsTransitioning && opacity!=((target&layer.Mask)!=0?1f:0f))
                    fadingForests.Add((tile,placement.Cell,layer.Mask));
            }
            static (CrownCell,string,Rect,Rect,float,bool) Key(CrownForestTemplatePlacement p)=>
                (p.Cell,p.AtlasSpriteKey,p.SourceUv,p.DrawRect,p.OutlinePixels,p.NoShadow);
            while(m_View.Tiles.ItemWrapper.Count>count)m_View.Tiles.RemoveItem(m_View.Tiles.ItemWrapper.Count-1);
            forestBake=forests.BakeCount;forestTintRevision=factions.TintRevision;
        }
        private RectTransform ForestRow(int row,int width)
        {
            if(forestRows.TryGetValue(row,out var root))return root;
            var parent=(RectTransform)m_View.Tiles.transform;
            var group=new GameObject("Forest row "+row,typeof(RectTransform),typeof(SortingGroup));
            root=(RectTransform)group.transform;
            root.SetParent(parent,false);
            root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.pivot=parent.pivot;
            root.offsetMin=Vector2.zero;root.offsetMax=Vector2.zero;
            // The row keeps its existing slot between units of the preceding row and its own units.
            group.GetComponent<SortingGroup>().sortingOrder=CrownSpriteOrder.ForestCell(0,row,width);
            forestRows.Add(row,root);
            return root;
        }
        private void ReleaseForestRows()
        {
            foreach(var root in forestRows.Values)
            {
                if(root==null)continue;
                while(root.childCount>0)root.GetChild(0).SetParent(m_View.Tiles.transform,false);
                if(Application.isPlaying)Destroy(root.gameObject);else DestroyImmediate(root.gameObject);
            }
            forestRows.Clear();forestLayers.Clear();forestGroups.Clear();fadingForests.Clear();forestBake=-1;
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
                village.Controller.SetDrawOrder(village.DrawOrder);
            foreach(var part in settlementDrawings)
                part.Controller.SetDrawOrder(CrownSpriteOrder.Effects-1);
            staticDepthDirty=false;
#if UNITY_EDITOR
            DepthRebuilds++;
#endif
        }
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
        private bool CandidateOccludes(int index,int unitOrder,Rect bounds)
        {
#if UNITY_EDITOR
            OccluderChecks++;
#endif
            var model=villageByBuilding[index];return model!=null && model.DrawOrder>unitOrder && model.IsModelVisible && model.DrawingRect.Overlaps(bounds);
        }
        private void RefreshLocalOcclusion(CrownUnitController drawing)
        {
            if(drawingMap==null || !unitCells.TryGetValue(drawing.DrawnUnitId,out var location))return;
            bool covered=false;var bounds=drawing.DrawingRect;int unitOrder=drawingMap.Cells[location.Index].DrawOrder;
            if(location.Width==1 && location.Height==1)
            {
                foreach(int index in drawingMap.Cells[location.Index].OcclusionSettlements)
                    if(CandidateOccludes(index,unitOrder,bounds)){covered=true;break;}
            }
            else
            {
                localOccluders.Clear();int x=location.Index%drawingMap.Width,y=location.Index/drawingMap.Width;
                for(int dy=0;dy<location.Height && y-dy>=0;dy++)
                for(int dx=0;dx<location.Width && x+dx<drawingMap.Width;dx++)
                    foreach(int index in drawingMap.Cells[(y-dy)*drawingMap.Width+x+dx].OcclusionSettlements)localOccluders.Add(index);
                foreach(int index in localOccluders)if(CandidateOccludes(index,unitOrder,bounds)){covered=true;break;}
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
            ReleaseForestRows();
            if(drawingMap==null)return;
            foreach(var village in villageByBuilding)if(village!=null)village.RenderingChanged=null;
            drawingMap=null;cellDrawings=null;villageByBuilding=null;
            unitCells.Clear();buildingByVillage.Clear();affectedDrawings.Clear();
        }
    }
}
