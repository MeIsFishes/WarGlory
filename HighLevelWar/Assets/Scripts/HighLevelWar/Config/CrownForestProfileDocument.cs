using System;
using System.Collections.Generic;
using UnityEngine;

namespace HighLevelWar
{
    [Serializable] public sealed class CrownForestProfileDocument
    {
        public int Version=1;
        // First eight entries match the faction atlas; additional components provide their own sprite/UV.
        public CrownForestTreeProfile[] Trees=Array.Empty<CrownForestTreeProfile>();
        public void Validate()
        {
            if(Version!=1 || Trees==null || Trees.Length<8 || Trees.Length>256)throw new ArgumentException("A forest requires eight base trees and optional components");
            var ids=new HashSet<string>();
            for(int index=0;index<Trees.Length;index++)
            {
                var tree=Trees[index];
                if(tree==null || string.IsNullOrWhiteSpace(tree.Id) || !ids.Add(tree.Id) ||
                    !float.IsFinite(tree.Weight) || tree.Weight<0 || tree.Weight>100 ||
                    !float.IsFinite(tree.MinSize) || !float.IsFinite(tree.MaxSize) || tree.MinSize<.1f || tree.MaxSize<tree.MinSize || tree.MaxSize>4 ||
                    !float.IsFinite(tree.MinSpacing) || tree.MinSpacing<0 || tree.MinSpacing>4 ||
                    !float.IsFinite(tree.AnchorOffset.x) || !float.IsFinite(tree.AnchorOffset.y) ||
                    Mathf.Abs(tree.AnchorOffset.x)>2 || Mathf.Abs(tree.AnchorOffset.y)>2 || tree.RequiredCells==null || tree.SpacingRules==null)
                    throw new ArgumentException("Invalid forest tree profile");
                if(index>=8 && string.IsNullOrWhiteSpace(tree.SpriteKey))throw new ArgumentException("Additional forest components require a sprite: "+tree.Id);
                if(!string.IsNullOrEmpty(tree.SpriteKey))
                {
                    Rect uv=tree.SourceUv;
                    if(string.IsNullOrWhiteSpace(tree.SpriteKey) || tree.SpriteKey.IndexOfAny(new[]{'/','\\','.'})>=0 ||
                        !float.IsFinite(uv.x) || !float.IsFinite(uv.y) || !float.IsFinite(uv.width) || !float.IsFinite(uv.height) ||
                        uv.width<=0 || uv.height<=0 || uv.xMin<0 || uv.yMin<0 || uv.xMax>1 || uv.yMax>1)
                        throw new ArgumentException("Invalid forest component sprite or UV: "+tree.Id);
                }
                var partners=new HashSet<string>();
                foreach(var rule in tree.SpacingRules)
                    if(rule==null || string.IsNullOrWhiteSpace(rule.OtherId) || !partners.Add(rule.OtherId) ||
                        !float.IsFinite(rule.Distance) || rule.Distance<0 || rule.Distance>16)
                        throw new ArgumentException("Invalid component spacing rule: "+tree.Id);
                var offsets=new HashSet<Vector2Int>();
                foreach(var requirement in tree.RequiredCells)
                    if(requirement==null || !Enum.TryParse(requirement.Terrain,out CrownTerrain type) || !Enum.IsDefined(typeof(CrownTerrain),type) ||
                        Mathf.Abs(requirement.Offset.x)>8 || Mathf.Abs(requirement.Offset.y)>8 || !offsets.Add(requirement.Offset))
                        throw new ArgumentException("Invalid forest tree terrain requirement: "+tree.Id);
            }
            if(Array.TrueForAll(Trees,t=>t.Weight==0))throw new ArgumentException("At least one forest tree weight must be positive");
        }
    }
    [Serializable] public sealed class CrownForestTreeProfile
    {
        public string Id;
        public float Weight=1,MinSize=.66f,MaxSize=.78f,MinSpacing=.25f;
        public int Priority;
        public string SpriteKey;
        public CrownTextureRegion SourceUv=new(0,0,1,1);
        public Vector2 AnchorOffset;
        public CrownForestCellRequirement[] RequiredCells=Array.Empty<CrownForestCellRequirement>();
        public CrownForestSpacingRule[] SpacingRules=Array.Empty<CrownForestSpacingRule>();
        public float MaximumSpacing
        {
            get{float distance=MinSpacing;foreach(var rule in SpacingRules)distance=Mathf.Max(distance,rule.Distance);return distance;}
        }
        private bool TrySpacing(string otherId,out float distance)
        {
            bool wildcard=false;distance=0;
            foreach(var rule in SpacingRules)
            {
                if(rule.OtherId==otherId){distance=rule.Distance;return true;}
                if(rule.OtherId=="*"){distance=rule.Distance;wildcard=true;}
            }
            return wildcard;
        }
        public float SpacingTo(CrownForestTreeProfile other)
        {
            bool left=TrySpacing(other.Id,out float a),right=other.TrySpacing(Id,out float b);
            // Explicit pair rules replace fallback spacing, so a configured zero really permits contact.
            return left || right?Mathf.Max(left?a:0,right?b:0):Mathf.Max(MinSpacing,other.MinSpacing);
        }
    }
    [Serializable] public sealed class CrownForestSpacingRule
    {
        public string OtherId;
        public float Distance;
    }
    [Serializable] public sealed class CrownForestCellRequirement
    {
        public Vector2Int Offset;
        public string Terrain;
        public CrownTerrain Type=>Enum.Parse<CrownTerrain>(Terrain);
    }
}
