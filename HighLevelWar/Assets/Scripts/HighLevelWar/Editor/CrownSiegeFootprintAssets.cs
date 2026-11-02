using System;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownSiegeFootprintAssets
    {
        public static string Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>("Assets/Resources/Crown/Data/CrownMapCatalogData.asset");
            var map=catalog.Find("twin-crossings");
            if(map==null)throw new InvalidOperationException("Missing river map");
            Undo.RecordObject(catalog,"Add central two-lane bridge");
            // Two river columns, two adjacent crossing lanes, and two-cell bank approaches.
            for(int y=8;y<=9;y++)for(int x=9;x<=14;x++)
                catalog.PaintTerrain(map,new CrownCell(x,y),x==11 || x==12?CrownTerrain.Bridge:CrownTerrain.Road,null);
            catalog.Validate(false);
            EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
            return "Central two-lane bridge retained; both siege units occupy one cell.";
        }
    }
}
