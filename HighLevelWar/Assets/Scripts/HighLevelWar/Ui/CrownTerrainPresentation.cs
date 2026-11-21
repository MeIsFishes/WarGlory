using UnityEngine;

namespace HighLevelWar
{
    /// <summary>Derived rendering data only. Terrain rules remain in the map catalog.</summary>
    public static class CrownTerrainPresentation
    {
        public static void ConfigureVillageRoad(Material material,CrownBuildingTemplate template,
            Material terrain,CrownCell anchor,CrownMapDefinition map)
        {
            // Grass fringes use exported alpha; road adaptation still shares the terrain coordinates.
            bool enabled=template.Roads?.Enabled!=true && terrain!=null && map!=null && template.UseMapGround && template.RoadGroundRegions?.Count>0;
            material.SetFloat("_AdaptRoad",enabled?1:0);
            if(!enabled)return;
            material.SetTexture("_WetCells",terrain.GetTexture("_WetCells"));
            material.SetTexture("_BuildingRoads",terrain.GetTexture("_BuildingRoads"));
            material.SetVector("_MapSize",terrain.GetVector("_MapSize"));
            material.SetTexture("_RoadDirtTex",terrain.GetTexture("_RoadDirtTex"));
            material.SetTexture("_RoadGravelTex",terrain.GetTexture("_RoadGravelTex"));
            material.SetTexture("_RoadCobbleTex",terrain.GetTexture("_RoadCobbleTex"));
            material.SetVector("_VillageMapRect",new Vector4(anchor.X+.5f+template.ModelOffset.x-template.ModelSize.x*.5f,
                map.Height-.5f-anchor.Y-template.ModelOffset.y-template.ModelSize.y*.5f,template.ModelSize.x,template.ModelSize.y));
            for(int i=0;i<8;i++)
            {
                var r=i<template.RoadGroundRegions.Count?template.RoadGroundRegions[i]:Rect.zero;
                material.SetVector("_RoadGround"+i,new Vector4(r.xMin,r.yMin,r.xMax,r.yMax));
            }
        }
    }
}
