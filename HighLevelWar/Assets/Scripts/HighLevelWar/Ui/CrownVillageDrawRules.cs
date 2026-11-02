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
        public static CrownCell SortAnchor(CrownBuildingDefinition village)
        {
            var front=village.Anchor;
            foreach(var cell in village.Members)
                // Map Y increases downward: only units entirely above this row go behind the village.
                if(cell.Y<front.Y || cell.Y==front.Y && cell.X>front.X)front=cell;
            return front;
        }

    }
}
