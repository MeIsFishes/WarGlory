using System;
using System.Collections.Generic;
using UnityEngine;

namespace HighLevelWar
{
    [Serializable] public sealed class CrownFactionTerrainDocument
    {
        public int Version=1;
        public string Faction;
        // Optional, backward-compatible presentation controls; old documents have no edge dressing.
        public float BorderWidth,BorderOpacity,SnowCover;
        public string BorderSpriteKey;
        public CrownForestTemplateDocument Forest;
        public CrownForestTemplateDocument Meadow;
        // Unity creates an empty inline object when old JSON omits this optional section.
        public CrownForestTemplateDocument ForestTemplates=>Forest?.Templates==null || Forest.Templates.Length==0?null:Forest;
        public CrownForestTemplateDocument MeadowTemplates=>Meadow?.Templates==null || Meadow.Templates.Length==0?null:Meadow;
        public CrownFactionTerrainTexture[] Textures=Array.Empty<CrownFactionTerrainTexture>();
        public CrownFactionTerrainTexture ResolveTexture(CrownTerrain type,CrownFactionTerrainDocument neutral=null)
        {
            if(!Enum.IsDefined(typeof(CrownTerrain),type))throw new ArgumentOutOfRangeException(nameof(type));
            // Forest identity belongs to the complete authored template, including its UV layout.
            if(type==CrownTerrain.Forest && ForestTemplates!=null)
                return new CrownFactionTerrainTexture{Terrain=type.ToString(),SpriteKey=ForestTemplates.AtlasSpriteKey};
            var configured=Array.Find(Textures,t=>t.Type==type);
            return configured??neutral?.ResolveTexture(type)??throw new ArgumentException("Missing neutral terrain texture: "+type);
        }
        public void Validate(CrownFaction faction)
            =>Validate(faction.ToString());
        public void Validate(string faction)
        {
            if(Version!=1 || Faction!=faction || Textures==null)throw new ArgumentException("Invalid faction terrain document: "+faction);
            ForestTemplates?.Validate();
            MeadowTemplates?.Validate();
            foreach(float value in new[]{BorderWidth,BorderOpacity,SnowCover})
                if(!float.IsFinite(value) || value<0 || value>1)throw new ArgumentException("Invalid faction edge style: "+faction);
            if(!string.IsNullOrEmpty(BorderSpriteKey) && BorderSpriteKey.IndexOfAny(new[]{'/','\\','.'})>=0)
                throw new ArgumentException("Invalid faction border texture: "+faction);
            var types=new HashSet<CrownTerrain>();
            foreach(var texture in Textures)
            {
                if(texture==null || !Enum.TryParse(texture.Terrain,out CrownTerrain type) || !Enum.IsDefined(typeof(CrownTerrain),type) ||
                    !types.Add(type) || string.IsNullOrWhiteSpace(texture.SpriteKey) || texture.SpriteKey.IndexOfAny(new[]{'/','\\','.'})>=0)
                    throw new ArgumentException("Invalid or duplicate faction terrain texture: "+faction);
                if(float.IsNaN(texture.FieldScale) || float.IsInfinity(texture.FieldScale) || texture.FieldScale<.25f || texture.FieldScale>4 ||
                    (type==CrownTerrain.Forest || type==CrownTerrain.Hill || type==CrownTerrain.Mountain) && texture.FieldScale!=1)
                    throw new ArgumentException("Invalid faction terrain field scale: "+faction+"/"+texture.Terrain);
                if(type==CrownTerrain.Forest && faction!="Neutral" &&
                    (ForestTemplates==null || texture.SpriteKey!=ForestTemplates.AtlasSpriteKey))
                    throw new ArgumentException("Forest texture must match its authored template atlas: "+faction);
            }
            if(faction=="Neutral")
                foreach(CrownTerrain type in Enum.GetValues(typeof(CrownTerrain)))ResolveTexture(type);
        }
    }
    [Serializable] public sealed class CrownFactionTerrainTexture
    {
        public string Terrain,SpriteKey;
        public float FieldScale=1;
        public CrownTerrain Type=>Enum.Parse<CrownTerrain>(Terrain);
    }
}
