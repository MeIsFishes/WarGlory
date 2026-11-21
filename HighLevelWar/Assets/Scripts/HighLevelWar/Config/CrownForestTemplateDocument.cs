using System;
using System.Collections.Generic;
using UnityEngine;

namespace HighLevelWar
{
    [Serializable] public sealed class CrownForestTemplateDocument
    {
        public int Version=1;
        public string AtlasSpriteKey;
        public float OutlinePixels;
        public float EmptyProbability;
        public CrownForestTemplate[] Templates=Array.Empty<CrownForestTemplate>();
        public void Validate()
        {
            if(Version!=1 || string.IsNullOrWhiteSpace(AtlasSpriteKey) || AtlasSpriteKey.IndexOfAny(new[]{'/','\\','.'})>=0 ||
                Templates==null || Templates.Length<8 || Templates.Length>64 || !float.IsFinite(OutlinePixels) || OutlinePixels<0 || OutlinePixels>16)
                throw new ArgumentException("A forest needs an atlas and 8 to 64 whole-cell templates");
            var ids=new HashSet<string>();bool positive=false;
            if(!float.IsFinite(EmptyProbability) || EmptyProbability<0 || EmptyProbability>1)
                throw new ArgumentException("Invalid terrain template empty probability");
            foreach(var template in Templates)
            {
                if(template==null || string.IsNullOrWhiteSpace(template.Id) || !ids.Add(template.Id) ||
                    !float.IsFinite(template.Weight) || template.Weight<0 || template.Weight>100 || template.RequiredCells==null)
                    throw new ArgumentException("Invalid forest template identity, weight or requirements");
                positive|=template.Weight>0;
                Rect uv=template.SourceUv;
                if(!float.IsFinite(uv.x) || !float.IsFinite(uv.y) || !float.IsFinite(uv.width) || !float.IsFinite(uv.height) ||
                    uv.width<=0 || uv.height<=0 || uv.xMin<0 || uv.yMin<0 || uv.xMax>1 || uv.yMax>1)
                    throw new ArgumentException("Invalid forest template UV: "+template.Id);
                Rect content=template.ContentBounds;
                if(!float.IsFinite(content.x) || !float.IsFinite(content.y) || !float.IsFinite(content.width) || !float.IsFinite(content.height) ||
                    content.width<=0 || content.height<=0 || content.xMin<0 || content.yMin<0 || content.xMax>1 || content.yMax>1)
                    throw new ArgumentException("Invalid forest template silhouette bounds: "+template.Id);
                var size=template.DrawSize;var offset=template.DrawOffset;
                if(!float.IsFinite(size.x) || !float.IsFinite(size.y) || !float.IsFinite(offset.x) || !float.IsFinite(offset.y) ||
                    size.x<.5f || size.y<.5f || offset.x<-.4f || offset.y<-.4f || offset.x+size.x>1.4f || offset.y+size.y>1.4f)
                    throw new ArgumentException("Forest template must stay within 0.4 cell of its tile: "+template.Id);
                var offsets=new HashSet<Vector2Int>();
                foreach(var requirement in template.RequiredCells)
                    if(requirement==null || !Enum.TryParse(requirement.Terrain,out CrownTerrain type) || !Enum.IsDefined(typeof(CrownTerrain),type) ||
                        Mathf.Abs(requirement.Offset.x)>8 || Mathf.Abs(requirement.Offset.y)>8 || !offsets.Add(requirement.Offset))
                        throw new ArgumentException("Invalid forest template terrain requirement: "+template.Id);
            }
            if(!positive)throw new ArgumentException("At least one forest template weight must be positive");
        }
    }
    [Serializable] public sealed class CrownForestTemplate
    {
        // IDs identify whole groves across faction atlases; shared-edge neighbours may not reuse one.
        public string Id;
        public float Weight=1;
        public bool AllowBoundary=true;
        public CrownTextureRegion SourceUv=new(0,0,1,1);
        // Visible silhouette inside the atlas cell; local coordinates grow right and downward.
        public CrownTextureRegion ContentBounds=new(0,0,1,1);
        public Vector2 DrawSize=Vector2.one;
        public Vector2 DrawOffset;
        public CrownForestCellRequirement[] RequiredCells=Array.Empty<CrownForestCellRequirement>();
    }
    [Serializable] public sealed class CrownForestCellRequirement
    {
        public Vector2Int Offset;
        public string Terrain;
        public CrownTerrain Type=>Enum.Parse<CrownTerrain>(Terrain);
    }
}
