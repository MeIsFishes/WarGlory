using System;
using System.Collections.Generic;

namespace HighLevelWar.Editor
{
    /// <summary>Editor mutations validate the complete destination before changing authored data.</summary>
    public static class CrownBuildingEditing
    {
        private static void RequireLegacy(CrownBuildingDefinition building)
        {
            if(!string.IsNullOrEmpty(building.TemplateId))throw new ArgumentException("模板村庄请整体移动或替换模型模板，不能单独修改占地");
        }
        public static CrownBuildingDefinition Place(CrownMapCatalogData catalog,CrownMapDefinition map,string templateId,CrownCell center,string id,int owner=-1,bool spawnPoint=false)
            => CrownBuildingPlacementRules.Place(catalog,map,templateId,center,id,owner,spawnPoint);
        public static void ApplyTemplate(CrownMapCatalogData catalog,CrownMapDefinition map,CrownBuildingDefinition building,string templateId)
            => CrownBuildingPlacementRules.ApplyTemplate(catalog,map,building,templateId);
        public static void CheckCell(CrownMapDefinition map,CrownBuildingDefinition building,CrownCell cell)
            => CrownBuildingPlacementRules.CheckCell(map,building,cell);
        public static void AddMember(CrownMapDefinition map,CrownBuildingDefinition building,CrownCell cell)
        {
            RequireLegacy(building);
            CheckCell(map,building,cell);
            if(!building.Contains(cell))building.Members.Add(cell);
        }
        public static void RemoveMember(CrownBuildingDefinition building,CrownCell cell)
        {
            RequireLegacy(building);
            if(building.Anchor.Equals(cell))throw new ArgumentException("不能删除锚点，请先更换锚点");
            if(building.Guards.Exists(u=>u.Cell.Equals(cell)))throw new ArgumentException("请先移动该格守军");
            building.Members.Remove(cell);
            building.Decorations.RemoveAll(d=>d.Cell.Equals(cell));
        }
        public static void SetAnchor(CrownMapCatalogData catalog,CrownMapDefinition map,CrownBuildingDefinition building,CrownCell center)
        {
            RequireLegacy(building);
            if(building.Anchor.Equals(center))return;
            CheckCell(map,building,center);
            if(building.Members.Contains(center))throw new ArgumentException("锚点不能与附属格重复，请先移除该附属格");
            if(building.Guards.Exists(u=>u.Cell.Equals(building.Anchor)))throw new ArgumentException("请先移动旧锚点守军");
            var decoration=building.Decorations.Find(d=>d.Cell.Equals(building.Anchor));
            string id=decoration==null?null:MatchingArt(catalog,map,decoration,center);
            building.Anchor=center;
            if(decoration!=null){decoration.Cell=center;decoration.ArtId=id;}
        }
        public static void Translate(CrownMapCatalogData catalog,CrownMapDefinition map,CrownBuildingDefinition building,CrownCell center)
        {
            var units=building.Guards.Count>0?CrownMapAuthoringValidation.ReadUnits():null;
            CrownBuildingPlacementRules.Translate(catalog,map,building,center,
                id=>units!=null && units.TryGetValue(id,out var data)?data:null);
        }
        private static string MatchingArt(CrownMapCatalogData catalog,CrownMapDefinition map,CrownBuildingDecoration decoration,CrownCell cell)
            => CrownBuildingPlacementRules.MatchingArt(catalog,map,decoration,cell);
    }
}
