using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    /// <summary>Initial authored model annotations. Coordinates below are top-left normalized artwork coordinates.</summary>
    public static class CrownBuildingRoadAssets
    {
        public static string Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>("Assets/Resources/Crown/Data/CrownMapCatalogData.asset");
            var pending=new Dictionary<CrownBuildingTemplate,CrownBuildingRoadProfile>();
            foreach(var model in catalog.BuildingTemplates)
            {
                // Preserve subsequent manual authoring; validate before committing any changes.
                if(model.Roads?.Enabled==true){model.Validate();continue;}
                var profile=Create(model);profile.Validate(model.Id);pending.Add(model,profile);
            }
            Undo.RecordObject(catalog,"Author building road profiles");
            foreach(var entry in pending)entry.Key.Roads=entry.Value;
            EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssetIfDirty(catalog);
            return "Building road profiles="+catalog.BuildingTemplates.Count;
        }
        private static CrownBuildingRoadProfile Create(CrownBuildingTemplate model)
        {
            var p=new CrownBuildingRoadProfile();
            switch(model.SpriteKey)
            {
                case "Crown_Village_Square2":
                    Points(p,.52f,.625f, .50f,.73f, .50f,.94f, .34f,.79f, .64f,.80f);
                    Links(p,0,1,1,2,1,3,1,4);p.Exits.Add(2);
                    
                    Cut(p,.13f,.61f,.43f,.61f,.44f,.63f,.59f,.63f,.62f,.60f,.86f,.61f,.90f,.66f,.86f,.72f,.81f,.73f,.78f,.69f,.71f,.68f,.69f,.72f,.66f,.73f,.65f,.77f,.75f,.80f,.85f,.81f,.88f,.84f,.60f,.83f,.60f,.96f,.39f,.96f,.39f,.83f,.28f,.81f,.32f,.77f,.32f,.71f,.27f,.63f,.18f,.65f,.13f,.67f);
                    break;
                case "Crown_Village_Rectangle6":
                    Points(p,.60f,.53f,.51f,.59f,.38f,.69f,.23f,.825f,.27f,.545f,.50f,.88f,.70f,.72f,.77f,.525f);
                    Links(p,0,1,1,2,2,3,2,4,2,5,2,6,6,7);p.Exits.AddRange(new[]{4,5,7});
                    
                    break;
                case "Crown_Village_CrossFarm5":
                    Points(p,.515f,.405f,.49f,.48f,.46f,.66f,.25f,.665f,.635f,.65f,.635f,.60f,.50f,.735f,.515f,.94f);
                    Links(p,0,1,1,2,2,3,2,4,4,5,2,6,6,7);p.Exits.AddRange(new[]{0,3,5,7});
                    
                    FarmGround(p);
                    break;
                case "Crown_Village_Cross5":
                    Points(p,.50f,.555f,.46f,.59f,.43f,.82f,.19f,.80f,.79f,.83f,.54f,.90f,.62f,.82f);
                    Links(p,0,1,1,2,2,3,2,6,6,5,5,4);p.Exits.AddRange(new[]{0,3,4,5});
                    
                    break;
                case "Crown_Village_CrossMarket5":
                    Points(p,.49f,.415f,.50f,.445f,.48f,.63f,.53f,.70f,.50f,.94f,.315f,.65f,.69f,.65f);
                    Links(p,0,1,1,2,2,3,3,4,2,5,3,6);p.Exits.AddRange(new[]{0,5,6,4});
                    
                    // Separate ground polygons preserve stalls and the central pump.
                    Cut(p,.39f,.407f,.55f,.407f,.64f,.445f,.64f,.465f,.525f,.465f,.49f,.54f,.47f,.46f,.355f,.46f);
                    Cut(p,.47f,.46f,.525f,.46f,.525f,.625f,.48f,.625f);
                    Cut(p,.30f,.64f,.48f,.64f,.48f,.675f,.52f,.68f,.535f,.63f,.68f,.64f,.66f,.685f,.55f,.72f,.53f,.80f,.55f,.94f,.53f,.975f,.47f,.975f,.435f,.94f,.42f,.84f,.435f,.74f,.39f,.707f,.30f,.69f);
                    break;
                case "Crown_Village_CornerNW":
                    Points(p,.345f,.49f,.47f,.53f,.67f,.49f,.49f,.82f,.20f,.815f,.28f,.965f);
                    Links(p,0,1,1,2,1,3,3,4,4,5);p.Exits.Add(5);
                    

                    Cut(p,.10f,.49f,.29f,.49f,.34f,.50f,.39f,.49f,.46f,.51f,.62f,.48f,.64f,.49f,.69f,.49f,.71f,.50f,.85f,.51f,.94f,.525f,.90f,.55f,.61f,.555f,.61f,.51f,.49f,.51f,.49f,.557f,.54f,.56f,.525f,.81f,.45f,.875f,.07f,.875f,.10f,.81f,.17f,.808f,.20f,.812f,.28f,.812f,.32f,.826f,.39f,.813f,.44f,.797f,.445f,.64f,.40f,.60f,.36f,.57f,.32f,.52f,.20f,.517f);
                    break;
                case "Crown_Village_CornerSE":
                    Points(p,.84f,.555f,.66f,.635f,.65f,.855f,.21f,.855f,.64f,.955f,.83f,.81f);
                    Links(p,0,1,1,2,2,3,2,4,2,5);p.Exits.Add(4);
                    
                    Cut(p,.54f,.54f,.64f,.54f,.73f,.565f,.78f,.55f,.87f,.55f,.93f,.58f,.97f,.595f,.86f,.61f,.81f,.69f,.82f,.79f,.85f,.805f,.86f,.85f,.80f,.86f,.80f,.94f,.54f,.96f,.55f,.875f,.47f,.87f,.42f,.875f,.33f,.85f,.35f,.835f,.47f,.81f,.49f,.74f,.49f,.68f,.44f,.62f);
                    break;
                case "Crown_Village_CornerNE":
                    Points(p,.425f,.615f,.53f,.645f,.57f,.705f,.59f,.855f,.74f,.91f,.855f,.855f);
                    Links(p,0,1,1,2,2,3,3,4,4,5);p.Exits.Add(4);
                    
                    Cut(p,.24f,.614f,.46f,.612f,.50f,.636f,.53f,.65f,.58f,.65f,.60f,.67f,.63f,.68f,.61f,.73f,.60f,.82f,.64f,.85f,.84f,.855f,.89f,.85f,.87f,.89f,.80f,.90f,.80f,.94f,.67f,.94f,.66f,.90f,.57f,.862f,.55f,.85f,.55f,.79f,.55f,.73f,.58f,.69f,.54f,.667f,.51f,.656f,.48f,.641f,.28f,.64f);
                    break;
                case "Crown_Village_L3":
                    Points(p,.23f,.485f,.50f,.49f,.51f,.80f,.24f,.81f,.72f,.75f,.51f,.94f);
                    Links(p,0,1,1,2,2,3,2,4,2,5);p.Exits.Add(5);
                    
                    break;
                case "Crown_Village_FarmSquare2":
                    Points(p,.33f,.45f,.43f,.505f,.51f,.535f,.77f,.52f,.45f,.70f,.49f,.94f,.31f,.67f);
                    Links(p,0,1,1,2,2,3,2,4,4,5,4,6);p.Exits.Add(5);
                    
                    break;
                default:
                    if(!model.Headquarters)throw new InvalidOperationException("Missing authored roads for "+model.SpriteKey);
                    float door=model.Tier==3?.977f:model.Tier==2?.905f:.88f;
                    float center=model.Faction==CrownFaction.Empire && model.Tier==2?.44f:.50f;
                    Points(p,center,.65f,center,.76f,center,door,center,Mathf.Min(.997f,door+.065f));
                    Links(p,0,1,1,2,2,3);p.Exits.Add(3);p.Width=.30f;
                    if(model.Tier==1)
                    {
                        Cut(p,.32f,.655f,.425f,.628f,.47f,.625f,.52f,.644f,.59f,.656f,.60f,.682f,.34f,.677f);
                        Cut(p,.405f,.868f,.57f,.875f,.575f,.90f,.515f,.935f,.385f,.917f,.36f,.89f);
                    }
                    // Raised stairs, foundations and interior parapet walkways are architecture, not map ground.
                    break;
            }
            return p;
        }
        // Update only the farm ground annotations; preserve manually edited path nodes/links.
        public static string RepairFarmGround()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>("Assets/Resources/Crown/Data/CrownMapCatalogData.asset");
            Undo.RecordObject(catalog,"Remove farm village baked roads");int changed=0;
            foreach(var model in catalog.BuildingTemplates)
            {
                if(model.SpriteKey!="Crown_Village_CrossFarm5")continue;
                model.Roads.GroundCutouts.Clear();FarmGround(model.Roads);model.Validate();changed++;
            }
            EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssetIfDirty(catalog);
            return "Farm ground profiles repaired="+changed;
        }
        private static void FarmGround(CrownBuildingRoadProfile p)
        {
            // Follow architecture rather than the old lane edge: remove the full baked
            // dirt shoulder as well as the centre. The well, carts and crops are islands.
            Cut(p,.37f,.391f,.423f,.388f,.434f,.398f,.475f,.397f,.477f,.384f,.539f,.384f,.542f,.407f,.574f,.419f,.637f,.398f,.671f,.409f,.644f,.457f,.628f,.496f,.583f,.515f,.577f,.505f,.505f,.499f,.467f,.532f,.445f,.518f,.433f,.473f,.399f,.452f);
            Cut(p,.47f,.48f,.60f,.48f,.60f,.496f,.50f,.493f,.488f,.53f,.47f,.533f);
            Cut(p,.442f,.504f,.499f,.497f,.501f,.543f,.481f,.549f,.482f,.601f,.502f,.621f,.484f,.638f,.435f,.655f,.412f,.651f,.432f,.61f,.439f,.569f);
            Cut(p,.585f,.503f,.631f,.487f,.657f,.522f,.650f,.576f,.639f,.607f,.666f,.633f,.652f,.657f,.594f,.647f,.565f,.630f,.586f,.610f,.595f,.58f,.586f,.552f);
            Cut(p,.167f,.633f,.177f,.634f,.201f,.634f,.221f,.628f,.275f,.627f,.281f,.642f,.318f,.645f,.347f,.657f,.411f,.65f,.464f,.625f,.485f,.618f,.508f,.63f,.562f,.626f,.603f,.627f,.661f,.630f,.665f,.674f,.627f,.691f,.567f,.70f,.538f,.744f,.483f,.752f,.44f,.706f,.342f,.689f,.255f,.678f,.191f,.674f,.156f,.65f);
            Cut(p,.483f,.698f,.54f,.713f,.557f,.750f,.554f,.796f,.525f,.843f,.519f,.875f,.53f,.901f,.602f,.925f,.576f,.984f,.415f,.986f,.373f,.941f,.399f,.87f,.465f,.84f,.463f,.797f,.481f,.769f);
        }
        private static void Points(CrownBuildingRoadProfile p,params float[] xy){for(int i=0;i<xy.Length;i+=2)p.Points.Add(new Vector2(xy[i],1-xy[i+1]));}
        private static void Links(CrownBuildingRoadProfile p,params int[] edges){for(int i=0;i<edges.Length;i+=2)p.Links.Add(new CrownRoadLink{From=edges[i],To=edges[i+1]});}
        private static void Cut(CrownBuildingRoadProfile p,params float[] xy)
        {var polygon=new CrownGroundCutout();for(int i=0;i<xy.Length;i+=2)polygon.Points.Add(new Vector2(xy[i],1-xy[i+1]));p.GroundCutouts.Add(polygon);}
    }
}
