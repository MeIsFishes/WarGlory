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
        public CrownForestPlantModel[] Models=Array.Empty<CrownForestPlantModel>();
        public CrownForestTemplate[] Templates=Array.Empty<CrownForestTemplate>();
        public bool HasIndividualModels=>Version==2;
        public void Validate()
        {
            if((Version!=1 && Version!=2) || string.IsNullOrWhiteSpace(AtlasSpriteKey) || AtlasSpriteKey.IndexOfAny(new[]{'/','\\','.'})>=0 ||
                Templates==null || Templates.Length<8 || Templates.Length>64 || !float.IsFinite(OutlinePixels) || OutlinePixels<0 || OutlinePixels>16)
                throw new ArgumentException("A terrain template set needs an atlas and 8 to 64 templates");
            var ids=new HashSet<string>();bool positive=false;
            if(HasIndividualModels)
            {
                if(Models==null || Models.Length==0)throw new ArgumentException("Missing forest plant models");
                foreach(var model in Models)
                    if(model==null || string.IsNullOrWhiteSpace(model.Id) || !ids.Add(model.Id) ||
                        !ValidUv(model.SourceUv) || !float.IsFinite(model.Size.x) || !float.IsFinite(model.Size.y) ||
                        model.Size.x<=0 || model.Size.x>1.4f || model.Size.y<=0 || model.Size.y>1.4f || !InsideCell(model.Root))
                        throw new ArgumentException("Invalid forest plant model");
                ids.Clear();
            }
            if(!float.IsFinite(EmptyProbability) || EmptyProbability<0 || EmptyProbability>1)
                throw new ArgumentException("Invalid terrain template empty probability");
            foreach(var template in Templates)
            {
                if(template==null || string.IsNullOrWhiteSpace(template.Id) || !ids.Add(template.Id) ||
                    !float.IsFinite(template.Weight) || template.Weight<0 || template.Weight>100 || template.RequiredCells==null)
                    throw new ArgumentException("Invalid forest template identity, weight or requirements");
                if(!float.IsFinite(template.RoadsideOffset) || template.RoadsideOffset<0 || template.RoadsideOffset>.4f)
                    throw new ArgumentException("Invalid road decoration offset: "+template.Id);
                positive|=template.Weight>0;
                if(HasIndividualModels)
                {
                    if(template.Plants==null || template.Plants.Length==0)
                        throw new ArgumentException("A forest template must place at least one plant: "+template.Id);
                    var roots=new HashSet<Vector2>();
                    foreach(var plant in template.Plants)
                        if(plant==null || (uint)plant.Model>=(uint)Models.Length || !InsideCell(plant.Root) || !roots.Add(plant.Root))
                            throw new ArgumentException("Invalid or duplicate forest plant placement: "+template.Id);
                }
                Rect uv=template.SourceUv;
                if(!ValidUv(uv))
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
        private static bool InsideCell(Vector2 p)=>p.x>=0 && p.x<=1 && p.y>=0 && p.y<=1;
        private static bool ValidUv(Rect uv)=>uv.width>0 && uv.height>0 && uv.xMin>=0 && uv.yMin>=0 && uv.xMax<=1 && uv.yMax<=1;
    }
    [Serializable] public sealed class CrownForestPlantModel
    {
        public string Id;
        // Flat decorations can share a grove without projecting a tree shadow.
        public bool NoShadow;
        public CrownTextureRegion SourceUv;
        public Vector2 Size;
        // Root contact within the sprite rectangle, measured from the top left.
        public Vector2 Root;
    }
    [Serializable] public sealed class CrownForestPlantPlacement
    {
        public int Model;
        // Fixed contact position within the map cell, measured from the top left.
        public Vector2 Root;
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
        public float RoadsideOffset;
        public CrownForestPlantPlacement[] Plants=Array.Empty<CrownForestPlantPlacement>();
        public CrownForestCellRequirement[] RequiredCells=Array.Empty<CrownForestCellRequirement>();
    }
    [Serializable] public sealed class CrownForestCellRequirement
    {
        public Vector2Int Offset;
        public string Terrain;
        public CrownTerrain Type=>Enum.Parse<CrownTerrain>(Terrain);
    }
}
