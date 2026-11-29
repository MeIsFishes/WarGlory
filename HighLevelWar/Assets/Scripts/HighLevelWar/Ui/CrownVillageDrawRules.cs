using System;
using UnityEngine;

namespace HighLevelWar
{
    public static class CrownVillageDrawRules
    {
        public static Material PreviewMaterial(CrownBuildingTemplate model, CrownMapPreviewMaterials source,bool whole=false)
        {
            var material=new Material(model.UseChromaMatte?source.VillageMatte:source.Village);
            material.name="Crown editor model: "+model.Id;
            CrownPlayerColors.ConfigureVillage(material,model);
            if(whole)material.SetInt("_GroundCutCount",0);
            CrownPlayerColors.ApplyVillage(material,CrownPlayerColors.Neutral,false);
            material.SetFloat("_AdaptRoad",0);
            return material;
        }
        public static int SortOrder(CrownBuildingDefinition village,int mapWidth)
        {
            int topRow=village.Anchor.Y;
            foreach(var cell in village.Members)topRow=Math.Min(topRow,cell.Y);
            // Use the row's reserved slot, before all units on the same row.
            return CrownSpriteOrder.Cell(-1,topRow,mapWidth);
        }

    }
}
