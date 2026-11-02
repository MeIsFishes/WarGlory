using System;
using System.Collections.Generic;

namespace HighLevelWar
{
    /// <summary>Shared authoring validation; all destinations are checked before mutation.</summary>
    public static class CrownBuildingPlacementRules
    {
        public static CrownBuildingDefinition Place(CrownMapCatalogData catalog,CrownMapDefinition map,string templateId,CrownCell center,string id,int owner=-1,bool spawnPoint=false)
        {
            if(string.IsNullOrWhiteSpace(id) || map.Buildings.Exists(b=>b.Id==id))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_InvalidBuildingId"));
            var template=catalog.Template(templateId);
            if(template==null)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnknownModel", templateId));
            if(template.Headquarters)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_SpawnVillageRequired"));
            if(spawnPoint && (owner<0 || owner>=map.MaxPlayers || map.Buildings.Exists(b=>(b.SpawnPoint || b.Headquarters) && b.Owner==owner)))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_InvalidSpawnOwner"));
            var building=new CrownBuildingDefinition{Id=id,Name=template.Name,Anchor=center,Owner=owner,SpawnPoint=spawnPoint,Tier=1,Food=50,Gold=10};
            ApplyTemplate(catalog,map,building,templateId);
            map.Buildings.Add(building);
            return building;
        }
        public static void ApplyTemplate(CrownMapCatalogData catalog,CrownMapDefinition map,CrownBuildingDefinition building,string templateId)
        {
            var template=catalog.Template(templateId);
            if(template==null)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnknownModel", templateId));
            template.Validate();
            if(building.SpawnPoint && (template.Headquarters || template.Footprint.Count!=4 || !template.Footprint.Contains(new CrownCell(1,0)) || !template.Footprint.Contains(new CrownCell(0,1)) || !template.Footprint.Contains(new CrownCell(1,1))))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_SpawnShapeRequired"));
            if(template.Headquarters!=building.Headquarters)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_DifferentBuildingKind"));
            var cells=new List<CrownCell>(template.Footprint.Count-1);
            foreach(var p in template.Footprint)
            {
                var cell=new CrownCell(building.Anchor.X+p.X,building.Anchor.Y+p.Y);
                CheckCell(map,building,cell);
                if(!cell.Equals(building.Anchor))cells.Add(cell);
            }
            foreach(var guard in building.Guards)
                if(!guard.Cell.Equals(building.Anchor) && !cells.Contains(guard.Cell))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_GuardOutsideNewShape"));
            if(building.TemplateId!=templateId)building.SettlementTemplateId=null;
            building.TemplateId=templateId;
            if(template.Headquarters)building.Tier=template.Tier;
            building.Members=cells;
            building.Decorations.RemoveAll(d=>!building.Contains(d.Cell));
        }
        public static void CheckCell(CrownMapDefinition map,CrownBuildingDefinition building,CrownCell cell)
        {
            if(!map.InBounds(cell))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_CellOutside", cell));
            if(map.Buildings.Exists(b=>b!=building && b.Contains(cell)))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_BuildingOverlap", cell));
            var terrain=map.BaseTerrain(cell);
            if(terrain!=CrownTerrain.Plain && terrain!=CrownTerrain.Road)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_BuildingTerrain", cell));
        }
        public static void Translate(CrownMapCatalogData catalog,CrownMapDefinition map,CrownBuildingDefinition building,CrownCell center, Func<string, CrownUnitCsvData> resolveUnit)
        {
            catalog.ValidateTemplateInstance(building);
            int dx=center.X-building.Anchor.X,dy=center.Y-building.Anchor.Y;
            CheckCell(map,building,center);
            foreach(var cell in building.Members)CheckCell(map,building,new CrownCell(cell.X+dx,cell.Y+dy));
            if(building.Guards.Count>0 && resolveUnit==null)throw new ArgumentNullException(nameof(resolveUnit));
            var movedCells=new HashSet<CrownCell>();
            foreach(var guard in building.Guards)
            {
                var destination=new CrownCell(guard.Cell.X+dx,guard.Cell.Y+dy);
                var data=resolveUnit(guard.UnitId);
                if(data==null)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnknownUnit", guard.UnitId));
                var footprint=new CrownUnitFootprint(destination,data);
                if(CrownBoardRules.FootprintCost(map,data,destination)<0)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_GuardDestination", destination));
                bool Overlaps(CrownUnitPlacement other)
                {
                    var otherData=resolveUnit(other.UnitId);
                    if(otherData==null)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnknownUnit", other.UnitId));
                    return footprint.Overlaps(new CrownUnitFootprint(other.Cell,otherData));
                }
                if(map.Units.Exists(Overlaps) || map.Buildings.Exists(b=>b!=building && b.Guards.Exists(Overlaps)))
                    throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitDestinationOverlap", destination));
                for(int i=0;i<footprint.Width*footprint.Height;i++)if(!movedCells.Add(footprint.CellAt(i)))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitDestinationOverlap", destination));
            }
            var ids=new List<string>(building.Decorations.Count);
            foreach(var d in building.Decorations)ids.Add(MatchingArt(catalog,map,d,new CrownCell(d.Cell.X+dx,d.Cell.Y+dy)));
            building.Anchor=center;
            for(int i=0;i<building.Members.Count;i++){var c=building.Members[i];building.Members[i]=new CrownCell(c.X+dx,c.Y+dy);}
            foreach(var guard in building.Guards)guard.Cell=new CrownCell(guard.Cell.X+dx,guard.Cell.Y+dy);
            for(int i=0;i<building.Decorations.Count;i++)
            {
                var d=building.Decorations[i];d.Cell=new CrownCell(d.Cell.X+dx,d.Cell.Y+dy);d.ArtId=ids[i];
            }
        }
        public static string MatchingArt(CrownMapCatalogData catalog,CrownMapDefinition map,CrownBuildingDecoration decoration,CrownCell cell)
        {
            var source=catalog.TerrainArt.Find(a=>a.Id==decoration.ArtId);
            if(source==null || !source.BuildingOnly)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnknownDecoration", decoration.ArtId));
            var target=catalog.TerrainArt.Find(a=>a.BuildingOnly && a.Terrain==map.BaseTerrain(cell) && a.SpriteKey==source.SpriteKey && a.QuarterTurns==source.QuarterTurns);
            if(target==null)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_DecorationDestination", cell));
            return target.Id;
        }
    }
}
