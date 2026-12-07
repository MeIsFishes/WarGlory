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
        public CrownFactionRoadStyle RoadStyle;
        public CrownForestTemplateDocument Forest;
        public CrownForestTemplateDocument Meadow;
        public CrownForestTemplateDocument RoadDecorations;
        // Unity creates an empty inline object when old JSON omits this optional section.
        public CrownForestTemplateDocument ForestTemplates=>Forest?.Templates==null || Forest.Templates.Length==0?null:Forest;
        public CrownForestTemplateDocument MeadowTemplates=>Meadow?.Templates==null || Meadow.Templates.Length==0?null:Meadow;
        public CrownForestTemplateDocument RoadDecorationTemplates=>RoadDecorations?.Templates==null || RoadDecorations.Templates.Length==0?null:RoadDecorations;
        public bool SuppressMeadow=>Meadow?.EmptyProbability==1;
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
            var roadDecorations=RoadDecorationTemplates;
            if(roadDecorations!=null)
            {
                roadDecorations.Validate();
                if(roadDecorations.HasIndividualModels)
                    throw new ArgumentException("Road decorations use whole-cell templates: "+faction);
                foreach(var template in roadDecorations.Templates)
                    if(template.ContentBounds.width*template.DrawSize.x>.97f || template.ContentBounds.height*template.DrawSize.y>.97f)
                        throw new ArgumentException("Road decoration must fit inside a road cell: "+template.Id);
            }
            RoadStyle?.Validate(faction);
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
    [Serializable] public sealed class CrownFactionRoadStyle
    {
        // Widths and the full blend distance are in map cells. Zero width uses the legacy road.
        public float MaxWidth,WideMaxWidth,TransitionLength,WheelRuts;
        public float GroundCompaction,EdgeWidth,EdgeDepth;
        public float EdgeVariation,SandVerge;
        internal static readonly Vector4 DefaultParameters=new(.45f,1.10f,0,0);
        internal Vector4 Parameters=>new(
            MaxWidth>0?MaxWidth:DefaultParameters.x,WideMaxWidth>0?WideMaxWidth:DefaultParameters.y,
            WheelRuts,TransitionLength>0?TransitionLength:(MaxWidth>0 || WideMaxWidth>0 || WheelRuts>0 ||
                GroundCompaction>0 || EdgeVariation>0 || SandVerge>0?2:0));
        internal Vector4 CompactionParameters=>new(
            GroundCompaction,GroundCompaction*EdgeWidth,GroundCompaction*EdgeDepth,EdgeVariation);

        internal void Validate(string faction)
        {
            if(!Valid(MaxWidth,.22f,1) || !Valid(WideMaxWidth,.80f,2) ||
                !Valid(TransitionLength,.25f,6) || !Valid(WheelRuts,0,1) || !Valid(GroundCompaction,0,1) ||
                !Valid(EdgeWidth,.02f,.20f) || !Valid(EdgeDepth,0,.10f) || EdgeDepth>0 && EdgeWidth==0 ||
                !Valid(EdgeVariation,0,.08f) || !Valid(SandVerge,0,1) ||
                MaxWidth>0 && WideMaxWidth>0 && WideMaxWidth<MaxWidth)
                throw new ArgumentException("Invalid faction road style: "+faction);
        }
        private static bool Valid(float value,float min,float max)=>value==0 || value>=min && value<=max;
    }
    [Serializable] public sealed class CrownFactionTerrainTexture
    {
        public string Terrain,SpriteKey;
        public float FieldScale=1;
        public CrownTerrain Type=>Enum.Parse<CrownTerrain>(Terrain);
    }
}
