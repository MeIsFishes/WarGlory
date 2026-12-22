using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;
namespace HighLevelWar
{
    [Serializable] public sealed class CrownSettlementLayoutDocument
    {
        public int Version=2;
        public string LayoutId;
        public bool Placeholder,SharedGrassEdges,UseSharedTransitions;
        public float RoadWidth=.24f;
        public Vector2 DrawSize,DrawOffset;
        // Normalized from the top-left of the common draw rectangle. Visual shoreline only.
        public Vector2[] PierMouths=Array.Empty<Vector2>();
        public CrownWholeSettlementAppearance[] Models=Array.Empty<CrownWholeSettlementAppearance>();
        public CrownWholeSettlementAppearance[] UnoccupiedModels=Array.Empty<CrownWholeSettlementAppearance>();
        public CrownSettlementRoadNode[] RoadNodes=Array.Empty<CrownSettlementRoadNode>();
        public CrownSettlementRoadVariant[] FactionRoads=Array.Empty<CrownSettlementRoadVariant>();
        public bool HasModelRoads {get;private set;}
        public CrownSettlementRoadLink[] RoadLinks=Array.Empty<CrownSettlementRoadLink>();
        public CrownSettlementVectorPath[] RoadPaths=Array.Empty<CrownSettlementVectorPath>();
        public CrownWholeSettlementAppearance Find(CrownFaction faction,string state,bool occupied=true,string templateId=null,string terrainState=null)
        {
            if(!occupied)
            {
                foreach(var model in UnoccupiedModels)if(model.TemplateId==templateId)return model;
                foreach(var model in UnoccupiedModels)if(model.TemplateId=="*")return model;
                throw new ArgumentException("Missing unoccupied settlement: "+LayoutId+":"+templateId);
            }
            CrownWholeSettlementAppearance Match(CrownFaction owner)
            {
                CrownWholeSettlementAppearance standard=null;
                foreach(var model in Models)
                {
                    if(model.Faction!=owner||(!Placeholder && model.State!=state))continue;
                    if(string.IsNullOrEmpty(model.TerrainState))
                    {
                        if(string.IsNullOrEmpty(terrainState))return model;
                        standard??=model;
                    }
                    else if(model.TerrainState==terrainState)return model;
                }
                return standard;
            }
            var match=Match(faction);
            if(match!=null)return match;
            var shared=DataApi.GetData<CrownFactionCsvData>((int)faction)?.SettlementAppearanceFaction;
            if(shared.HasValue && Match(shared.Value) is { } inherited)return inherited;
            if(faction==CrownFaction.DesertNomads)return Find(CrownFaction.Empire,state);
            if(Models.Length>0)throw new ArgumentException("Missing faction settlement state: "+LayoutId+":"+faction+":"+state);
            return null;
        }
        public Vector2 Size(CrownBuildingTemplate model,CrownWholeSettlementAppearance appearance=null)=>appearance?.DrawSize.x>0?appearance.DrawSize:DrawSize.x>0?DrawSize:model.ModelSize;
        public Vector2 Offset(CrownBuildingTemplate model,CrownWholeSettlementAppearance appearance=null)=>appearance?.DrawSize.x>0?appearance.DrawOffset:DrawSize.x>0?DrawOffset:model.ModelOffset;
        public void Validate(string source)
        {
            if(Version!=2||string.IsNullOrWhiteSpace(LayoutId)||!float.IsFinite(RoadWidth)||RoadWidth<.08f||RoadWidth>.8f||Models==null||RoadNodes==null||RoadLinks==null||RoadPaths==null||!Finite(DrawSize)||!Finite(DrawOffset)||DrawSize.x<0||DrawSize.y<0||(DrawSize.x>0)!=(DrawSize.y>0))throw new ArgumentException("Invalid whole settlement JSON: "+source);
            PierMouths??=Array.Empty<Vector2>();
            foreach(var p in PierMouths)
                if(!Finite(p)||p.x<0||p.x>1||p.y<0||p.y>1)throw new ArgumentException("Invalid pier mouth: "+source);
            var ids=new HashSet<string>(StringComparer.Ordinal);
            foreach(var model in Models)
            {
                if(model==null||!ids.Add(model.Faction+":"+model.State+":"+model.TerrainState))throw new ArgumentException("Duplicate whole settlement state: "+source);
                model.Validate();
            }
            foreach(var model in Models)
                if(!string.IsNullOrEmpty(model.TerrainState) && !ids.Contains(model.Faction+":"+model.State+":"))
                    throw new ArgumentException("Terrain variant without default settlement: "+model.ModelSpriteKey);
            if(UnoccupiedModels==null)throw new ArgumentException("Invalid unoccupied settlement array: "+source);
            ids.Clear();
            foreach(var model in UnoccupiedModels)
            {
                if(model==null||string.IsNullOrWhiteSpace(model.TemplateId)||!ids.Add(model.TemplateId)||!string.IsNullOrWhiteSpace(model.ConstructionAnimationId))throw new ArgumentException("Invalid unoccupied settlement: "+source);
                model.Validate();
            }
            ids.Clear();
            foreach(var node in RoadNodes)if(node==null||string.IsNullOrWhiteSpace(node.NodeId)||!ids.Add(node.NodeId)||!Finite(node.Position))throw new ArgumentException("Invalid road node: "+source);
            FactionRoads??=Array.Empty<CrownSettlementRoadVariant>();
            void ValidateInterior(CrownSettlementRoadNode[] nodes)
            {
                var moved=new HashSet<string>(StringComparer.Ordinal);
                foreach(var point in nodes)
                    if(point==null||!moved.Add(point.NodeId)||!Finite(point.Position)||point.ConnectExternal||
                        !Array.Exists(RoadNodes,n=>n.NodeId==point.NodeId&&!n.ConnectExternal))
                        throw new ArgumentException("Invalid interior road node: "+source);
            }
            var variants=new HashSet<CrownFaction>();
            foreach(var variant in FactionRoads)
            {
                if(variant==null||!variants.Add(variant.Faction)||!Enum.IsDefined(typeof(CrownFaction),variant.Faction)||variant.Nodes==null)
                    throw new ArgumentException("Invalid faction road: "+source);
                ValidateInterior(variant.Nodes);
            }
            HasModelRoads=false;
            foreach(var model in Models)
                if(model.RoadNodes is {Length:>0})
                {
                    ValidateInterior(model.RoadNodes);
                    HasModelRoads=true;
                }
            var edges=new HashSet<string>(StringComparer.Ordinal);
            foreach(var edge in RoadLinks)if(edge==null||string.IsNullOrWhiteSpace(edge.Id)||!edges.Add(edge.Id)||!ids.Contains(edge.FromNodeId)||!ids.Contains(edge.ToNodeId)||edge.FromNodeId==edge.ToNodeId)throw new ArgumentException("Invalid road link: "+source);
            foreach(var path in RoadPaths){if(path==null||!edges.Add(path.Id))throw new ArgumentException("Invalid road path: "+source);path.Sample();}
        }
        public static bool Finite(Vector2 p)=>float.IsFinite(p.x)&&float.IsFinite(p.y);
    }
    [Serializable] public sealed class CrownWholeSettlementAppearance
    {
        public CrownFaction Faction;
        public string TemplateId="*";
        public string TerrainState;
        public bool AnnotatedGround;
        public string State="empty",ModelSpriteKey,ConstructionAnimationId,DemolitionAnimationId,CancelAnimationId;
        public bool MirrorX;
        public bool SolidAccents;
        // Missing in existing Version 2 JSON means the original local-subject overlay contract.
        public bool ConstructionFullFrame;
        public int TintPalette=2;
        public int ConstructionTintPalette;
        public Vector2 DrawSize,DrawOffset;
        // Interior overrides for this drawing. The shared exit stays fixed on the map.
        public CrownSettlementRoadNode[] RoadNodes;
        public float RoadWidth;
        public CrownTextureRegion ModelUv;
        public string ShadowKey;
        public Rect EffectiveModelUv=>ModelUv.width==0&&ModelUv.height==0?new Rect(0,0,1,1):ModelUv;
        public CrownTextureRegion ConstructionRegion=new(0,0,1,1);
        public CrownTextureRegion[] TintRegions=Array.Empty<CrownTextureRegion>();
        public void Validate()
        {
            if(RoadWidth!=0 && (RoadNodes is not {Length:>0} || !float.IsFinite(RoadWidth) || RoadWidth<.08f || RoadWidth>.8f))
                throw new ArgumentException("Invalid model road width: "+ModelSpriteKey);
            if(!Enum.IsDefined(typeof(CrownFaction),Faction)||string.IsNullOrWhiteSpace(State)||string.IsNullOrWhiteSpace(ModelSpriteKey)||TintRegions==null||TintRegions.Length==0||TintRegions.Length>8||TintPalette<1||TintPalette>4||ConstructionTintPalette<0||ConstructionTintPalette>4||!CrownSettlementLayoutDocument.Finite(DrawSize)||!CrownSettlementLayoutDocument.Finite(DrawOffset)||DrawSize.x<0||DrawSize.y<0||(DrawSize.x>0)!=(DrawSize.y>0))throw new ArgumentException("Invalid whole settlement appearance: "+ModelSpriteKey);
            foreach(Rect r in TintRegions)if(!float.IsFinite(r.x)||!float.IsFinite(r.y)||!float.IsFinite(r.width)||!float.IsFinite(r.height)||r.x<0||r.y<0||r.width<=0||r.height<=0||r.xMax>1.00001f||r.yMax>1.00001f)throw new ArgumentException("Invalid whole settlement dye region: "+ModelSpriteKey);
            Rect uv=EffectiveModelUv;
            if(!float.IsFinite(uv.x)||!float.IsFinite(uv.y)||!float.IsFinite(uv.width)||!float.IsFinite(uv.height)||
                uv.x<0||uv.y<0||uv.width<=0||uv.height<=0||uv.xMax>1.00001f||uv.yMax>1.00001f)
                throw new ArgumentException("Invalid whole settlement source region: "+ModelSpriteKey);
            if(ConstructionFullFrame && (Rect)ConstructionRegion!=new Rect(0,0,1,1))throw new ArgumentException("A complete construction frame requires the full canvas: "+ModelSpriteKey);
        }
    }
    [Serializable] public sealed class CrownSettlementRoadNode
    { public string NodeId;public Vector2 Position;public bool ConnectExternal; }
    [Serializable] public sealed class CrownSettlementRoadVariant
    {
        public CrownFaction Faction;
        public CrownSettlementRoadNode[] Nodes;
    }
    [Serializable] public sealed class CrownSettlementRoadLink
    { public string Id,FromNodeId,ToNodeId; }
    /// <summary>Vector road geometry. Coordinates are cells, Y down.</summary>
    [Serializable] public sealed class CrownSettlementVectorPath
    {
        public string Id;
        public Vector2 Start;
        public float Width=.24f;
        public bool Closed;
        public CrownSettlementVectorCommand[] Commands=Array.Empty<CrownSettlementVectorCommand>();
        public List<Vector2> Sample()
        {
            if(string.IsNullOrWhiteSpace(Id)||!CrownSettlementLayoutDocument.Finite(Start)||!float.IsFinite(Width)||Width<.08f||Width>.8f||Commands==null||Commands.Length==0||Commands.Length>128)throw new ArgumentException("Invalid vector road: "+Id);
            var result=new List<Vector2>{Start};var from=Start;
            foreach(var command in Commands)
            {
                if(command==null||!CrownSettlementLayoutDocument.Finite(command.To)||!CrownSettlementLayoutDocument.Finite(command.Control1)||!CrownSettlementLayoutDocument.Finite(command.Control2)||command.Kind!="L"&&command.Kind!="Q"&&command.Kind!="C")throw new ArgumentException("Invalid vector road command: "+Id);
                float length=Vector2.Distance(from,command.To);
                if(command.Kind=="Q")length=Vector2.Distance(from,command.Control1)+Vector2.Distance(command.Control1,command.To);
                if(command.Kind=="C")length=Vector2.Distance(from,command.Control1)+Vector2.Distance(command.Control1,command.Control2)+Vector2.Distance(command.Control2,command.To);
                if(!float.IsFinite(length)||length<.001f||length>40)throw new ArgumentException("Empty or excessive vector road: "+Id);
                int steps=command.Kind=="L"?1:Mathf.Max(2,Mathf.CeilToInt(length/.04f));
                if(result.Count+steps>2048)throw new ArgumentException("Too many vector road samples: "+Id);
                for(int i=1;i<=steps;i++)
                {
                    float t=(float)i/steps,u=1-t;
                    var point=command.Kind=="L"?command.To:command.Kind=="Q"?u*u*from+2*u*t*command.Control1+t*t*command.To:u*u*u*from+3*u*u*t*command.Control1+3*u*t*t*command.Control2+t*t*t*command.To;
                    result.Add(point);
                }
                from=command.To;
            }
            if(Closed&&(from-Start).sqrMagnitude>.000001f)result.Add(Start);
            return result;
        }
    }
    [Serializable] public sealed class CrownSettlementVectorCommand
    { public string Kind="L";public Vector2 To,Control1,Control2; }

    /// <summary>Plain JSON fields avoid Unity Rect's internal serializedVersion requirement.</summary>
    [Serializable] public struct CrownTextureRegion
    {
        public float x,y,width,height;
        public CrownTextureRegion(float x,float y,float width,float height){this.x=x;this.y=y;this.width=width;this.height=height;}
        public static implicit operator Rect(CrownTextureRegion value)=>new(value.x,value.y,value.width,value.height);
    }
}
