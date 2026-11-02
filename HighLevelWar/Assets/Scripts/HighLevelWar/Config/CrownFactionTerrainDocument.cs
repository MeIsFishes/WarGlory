using System;
using System.Collections.Generic;
using UnityEngine;

namespace HighLevelWar
{
    [Serializable] public sealed class CrownFactionTerrainDocument
    {
        public int Version=1;
        public string Faction;
        public float ForestScale=1;
        public float GrassDetailOpacity=1;
        public CrownForestProfileDocument Forest;
        // Unity creates an empty inline object when old JSON omits this optional section.
        public CrownForestProfileDocument ForestProfile=>Forest?.Trees==null || Forest.Trees.Length==0?null:Forest;
        public CrownFactionTerrainTexture[] Textures=Array.Empty<CrownFactionTerrainTexture>();
        public void Validate(CrownFaction faction)
        {
            if(Version!=1 || Faction!=faction.ToString() || Textures==null)throw new ArgumentException("Invalid faction terrain document: "+faction);
            // Keep the authored faction multiplier within its supported art budget.
            if(float.IsNaN(ForestScale) || float.IsInfinity(ForestScale) || ForestScale<.5f || ForestScale>1.5f)
                throw new ArgumentException("Invalid faction forest scale: "+faction);
            if(!float.IsFinite(GrassDetailOpacity) || GrassDetailOpacity<0 || GrassDetailOpacity>1)
                throw new ArgumentException("Invalid faction grass detail opacity: "+faction);
            ForestProfile?.Validate();
            var types=new HashSet<CrownTerrain>();
            foreach(var texture in Textures)
            {
                if(texture==null || !Enum.TryParse(texture.Terrain,out CrownTerrain type) || !Enum.IsDefined(typeof(CrownTerrain),type) ||
                    !types.Add(type) || string.IsNullOrWhiteSpace(texture.SpriteKey) || texture.SpriteKey.IndexOfAny(new[]{'/','\\','.'})>=0)
                    throw new ArgumentException("Invalid or duplicate faction terrain texture: "+faction);
                if(float.IsNaN(texture.FieldScale) || float.IsInfinity(texture.FieldScale) || texture.FieldScale<.25f || texture.FieldScale>4 ||
                    (type==CrownTerrain.Forest || type==CrownTerrain.Hill || type==CrownTerrain.Mountain) && texture.FieldScale!=1)
                    throw new ArgumentException("Invalid faction terrain field scale: "+faction+"/"+texture.Terrain);
            }
        }
    }
    [Serializable] public sealed class CrownFactionTerrainTexture
    {
        public string Terrain,SpriteKey;
        public float FieldScale=1;
        public CrownTerrain Type=>Enum.Parse<CrownTerrain>(Terrain);
    }
}
