using System;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Unit authoring shares map data, logical footprints and history with the rest of the editor.</summary>
    public static class CrownMapUnitEditingRules
    {
        public static CrownUnitPlacement At(CrownMapDefinition map,CrownCell cell)
        {
            foreach(var unit in map.Units)if(Contains(unit,cell))return unit;
            foreach(var building in map.Buildings)foreach(var unit in building.Guards)if(Contains(unit,cell))return unit;
            return null;
        }
        private static bool Contains(CrownUnitPlacement unit,CrownCell cell)
        {
            var data=DataApi.GetData<CrownUnitCsvData>(unit.UnitId);
            return data!=null && new CrownUnitFootprint(unit.Cell,data).Contains(cell);
        }
        public static int Count(CrownMapDefinition map,int? owner=null)
        {
            int count=0;
            foreach(var unit in map.Units)if(!owner.HasValue || unit.Owner==owner.Value)count++;
            foreach(var building in map.Buildings)foreach(var unit in building.Guards)
                if(!owner.HasValue || unit.Owner==owner.Value)count++;
            return count;
        }
        public static string PlacementProblem(CrownMapDefinition map,string id,int owner,CrownCell cell,CrownUnitPlacement ignore=null)
        {
            var data=DataApi.GetData<CrownUnitCsvData>(id);
            if(data==null)return BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnknownUnit",id);
            if(owner < -1 || owner>=map.MaxPlayers)return BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitOwnerInvalid");
            if(owner>=0 && Count(map,owner)-(ignore?.Owner==owner?1:0)>=30)return BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitArmyLimit");
            var footprint=new CrownUnitFootprint(cell,data);
            if(!footprint.InBounds(map))return BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitOutside");
            if(CrownBoardRules.FootprintCost(map,data,cell)<0)return BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitTerrainBlocked");
            foreach(var unit in map.Units)if(Overlaps(unit))return BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitOccupied");
            foreach(var building in map.Buildings)
            {
                foreach(var unit in building.Guards)if(Overlaps(unit))return BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitOccupied");
                if(building.Owner>=0 && building.Owner!=owner && footprint.Intersects(building))return BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitEnemySettlement");
            }
            return null;
            bool Overlaps(CrownUnitPlacement unit)
            {
                if(ReferenceEquals(unit,ignore))return false;
                var other=DataApi.GetData<CrownUnitCsvData>(unit.UnitId);
                return other!=null && footprint.Overlaps(new CrownUnitFootprint(unit.Cell,other));
            }
        }
        public static void Place(CrownMapEditorComponent session,string id,int owner,CrownCell cell)
        {
            Check(PlacementProblem(session.Draft,id,owner,cell));
            CrownMapEditingRules.Change(session,map=>map.Units.Add(new CrownUnitPlacement{UnitId=id,Owner=owner,Cell=cell}));
        }
        public static void Move(CrownMapEditorComponent session,CrownCell anchor,CrownCell destination)
        {
            var unit=Find(session.Draft,anchor);
            Check(PlacementProblem(session.Draft,unit.UnitId,unit.Owner,destination,unit));
            CrownMapEditingRules.Change(session,map=>
            {
                var target=Find(map,anchor);var parent=Parent(map,target);
                if(parent!=null && !new CrownUnitFootprint(destination,DataApi.GetData<CrownUnitCsvData>(target.UnitId)).Fits(parent))
                {parent.Guards.Remove(target);map.Units.Add(target);}
                target.Cell=destination;
            });
        }
        public static void Update(CrownMapEditorComponent session,CrownCell anchor,int owner,int hp,int shield)
        {
            var unit=Find(session.Draft,anchor);var data=DataApi.GetData<CrownUnitCsvData>(unit.UnitId);
            if((hp!=-1 && (hp<1 || hp>data.Hp)) || shield < -1 || shield>data.Shield)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitStatsInvalid",data.Hp,data.Shield));
            Check(PlacementProblem(session.Draft,unit.UnitId,owner,anchor,unit));
            CrownMapEditingRules.Change(session,map=>
            {
                var target=Find(map,anchor);var parent=Parent(map,target);
                if(parent!=null && owner!=parent.Owner){parent.Guards.Remove(target);map.Units.Add(target);}
                target.Owner=owner;target.Hp=hp;target.Shield=shield;
            });
        }
        public static void Delete(CrownMapEditorComponent session,CrownCell anchor)
        {
            Find(session.Draft,anchor);
            CrownMapEditingRules.Change(session,map=>
            {var unit=Find(map,anchor);var parent=Parent(map,unit);if(parent==null)map.Units.Remove(unit);else parent.Guards.Remove(unit);});
        }
        private static CrownUnitPlacement Find(CrownMapDefinition map,CrownCell anchor)
        {
            var unit=At(map,anchor);
            if(unit==null || !unit.Cell.Equals(anchor))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_UnitMissing"));
            return unit;
        }
        private static CrownBuildingDefinition Parent(CrownMapDefinition map,CrownUnitPlacement unit)
            =>map.Buildings.Find(b=>b.Guards.Contains(unit));
        private static void Check(string problem){if(problem!=null)throw new ArgumentException(problem);}
    }
}
