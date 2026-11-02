using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownMapAuthoringValidation
    {
        public static Dictionary<string,CrownUnitCsvData> ReadUnits()
        {
            Dictionary<string,CrownUnitCsvData> result=null;
            WithUnits(units=>result=units);
            return result;
        }
        public static void Validate(CrownMapCatalogData catalog)=>WithUnits(units=>
        {
            catalog.Validate();
            foreach(var map in catalog.Maps)
                if(map.Terrain.Exists(t=>t.Terrain==CrownTerrain.Water) && !HasCentralWideBridge(map,units["Empire_Catapult"]))
                    throw new ArgumentException("河流地图中央缺少连续双格宽桥或两岸2×2通路: "+map.Id);
        });

        // Check both crossing directions. The complete deck and both two-cell-deep
        // approaches must remain two cells wide, independently of unit footprint and decoration.
        public static bool HasCentralWideBridge(CrownMapDefinition map,CrownUnitCsvData siege)
        {
            for(int axis=0;axis<2;axis++)
            for(int y=0;y<map.Height-1;y++)for(int x=0;x<map.Width-1;x++)
            {
                int dx=axis==0?1:0,dy=1-dx;
                Func<int,bool> deck=step=>
                {
                    var a=new CrownCell(x+dx*step,y+dy*step);
                    var b=new CrownCell(a.X+dy,a.Y+dx);
                    return map.InBounds(a) && map.InBounds(b) && map.BaseTerrain(a)==CrownTerrain.Bridge && map.BaseTerrain(b)==CrownTerrain.Bridge;
                };
                if(!deck(0) || deck(-1))continue;
                int length=0;while(deck(length))length++;
                if(length<2)continue;
                float cx=x+(axis==0?(length-1)*.5f:.5f),cy=y+(axis==1?(length-1)*.5f:.5f);
                if(cx<(map.Width-1)/3f || cx>2*(map.Width-1)/3f || cy<(map.Height-1)/3f || cy>2*(map.Height-1)/3f)continue;
                bool clear=true;
                for(int step=-2;step<=length+1;step++)
                    for(int lane=0;lane<2;lane++)
                        if(CrownBoardRules.Cost(map,new CrownCell(x+dx*step+dy*lane,y+dy*step+dx*lane),siege.Movement)<0)clear=false;
                if(clear)return true;
            }
            return false;
        }
        private static void WithUnits(Action<Dictionary<string,CrownUnitCsvData>> action)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("请在编辑模式验证地图配置");
            var previous=new List<CrownUnitCsvData>();foreach(var unit in DataApi.GetEnumerator<CrownUnitCsvData>())previous.Add(unit);
            try
            {
                DataApi.ReleaseAllData<CrownUnitCsvData>();
                new CrownUnitCsvData().ReadFromString("CrownUnitCsvData",AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/Crown/Data/CrownUnitCsvData.csv").text);
                var units=new Dictionary<string,CrownUnitCsvData>();foreach(var unit in DataApi.GetEnumerator<CrownUnitCsvData>())units.Add(unit.Id,unit);
                action(units);
            }
            finally
            {
                DataApi.ReleaseAllData<CrownUnitCsvData>();foreach(var unit in previous)DataApi.SetData(unit.Id,unit);
            }
        }
    }
}
