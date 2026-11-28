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
                case "Crown_Village_Rectangle6":
                    Points(p,.60f,.53f,.51f,.59f,.38f,.69f,.23f,.825f,.27f,.545f,.50f,.88f,.70f,.72f,.77f,.525f);
                    Links(p,0,1,1,2,2,3,2,4,2,5,2,6,6,7);p.Exits.AddRange(new[]{4,5,7});
                    
                    break;
                case "Crown_Village_CrossFarm5":
                    Points(p,.515f,.405f,.49f,.48f,.46f,.66f,.25f,.665f,.635f,.65f,.635f,.60f,.50f,.735f,.515f,.94f);
                    Links(p,0,1,1,2,2,3,2,4,4,5,2,6,6,7);p.Exits.AddRange(new[]{0,3,5,7});
                    
                    FarmGround(p);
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
