using System;
using System.Collections.Generic;
using UnityEngine;

namespace HighLevelWar
{
    [Serializable] public sealed class CrownRoadLink { public int From,To; }
    [Serializable] public sealed class CrownGroundCutout { public List<Vector2> Points=new(); }
    [Serializable] public sealed class CrownRoadStroke { public List<Vector2> Points=new();public float Width=.24f; }

    /// <summary>Model-local UV authoring, bottom-left origin. Independent of rule occupancy.</summary>
    [Serializable] public sealed class CrownBuildingRoadProfile
    {
        public List<Vector2> Points=new();
        public List<CrownRoadLink> Links=new();
        public List<int> Exits=new();
        public List<CrownGroundCutout> GroundCutouts=new();
        public List<CrownRoadStroke> Strokes=new();
        public float Width=.24f;
        public bool Enabled=>Points!=null && Points.Count>0 || Strokes!=null && Strokes.Count>0;
        public const int MaxCutEdges=128;

        public void Validate(string id)
        {
            if(!Enabled)return;
            if(Points==null||Strokes==null)throw new ArgumentException("Missing road collections: "+id);
            foreach(var stroke in Strokes)
            {
                if(stroke?.Points==null||stroke.Points.Count<2||stroke.Points.Count>2048||!float.IsFinite(stroke.Width)||stroke.Width<.08f||stroke.Width>.8f)throw new ArgumentException("Invalid vector road stroke: "+id);
                foreach(var point in stroke.Points)if(!Valid(point))throw new ArgumentException("Vector road outside model: "+id);
            }
            if(!float.IsFinite(Width) || Width<.08f || Width>.8f || Links==null || Exits==null || GroundCutouts==null)
                throw new ArgumentException("Invalid building roads: "+id);
            foreach(var p in Points)if(!Valid(p))throw new ArgumentException("Road point outside model: "+id);
            foreach(var e in Links)if(e==null || e.From<0 || e.To<0 || e.From>=Points.Count || e.To>=Points.Count || e.From==e.To)
                throw new ArgumentException("Invalid road link: "+id);
            foreach(int e in Exits)if(e<0 || e>=Points.Count)throw new ArgumentException("Invalid road exit: "+id);
            var reached=new HashSet<int>();if(Points.Count>0)reached.Add(0);bool changed=true;
            while(changed){changed=false;foreach(var e in Links)if(reached.Contains(e.From) || reached.Contains(e.To)){changed|=reached.Add(e.From);changed|=reached.Add(e.To);}}
            if(reached.Count!=Points.Count)throw new ArgumentException("Disconnected model road graph: "+id);
            int edges=0;
            foreach(var polygon in GroundCutouts)
            {
                if(polygon?.Points==null || polygon.Points.Count<3)throw new ArgumentException("Invalid ground cutout: "+id);
                foreach(var p in polygon.Points)if(!Valid(p))throw new ArgumentException("Ground cutout outside model: "+id);
                edges+=polygon.Points.Count;
            }
            if(edges>MaxCutEdges)throw new ArgumentException("Too many ground cutout edges: "+id);
        }
        private static bool Valid(Vector2 p)=>float.IsFinite(p.x) && float.IsFinite(p.y) && p.x>=0 && p.x<=1 && p.y>=0 && p.y<=1;
        public Vector2 MapPoint(CrownBuildingTemplate model,CrownCell anchor,Vector2 uv)
            =>new Vector2(anchor.X+.5f+model.ModelOffset.x+(uv.x-.5f)*model.ModelSize.x,
                anchor.Y+.5f+model.ModelOffset.y+(.5f-uv.y)*model.ModelSize.y);

        private static readonly Vector4[] cutEdges=new Vector4[MaxCutEdges];
        public static void BindArchitecture(Material material,CrownBuildingTemplate model)
        {
            int count=0;var profile=model.Roads;
            if(profile?.Enabled==true)foreach(var polygon in profile.GroundCutouts)
            {
                var points=polygon.Points;float area=0;
                for(int i=0;i<points.Count;i++){var a=points[i];var b=points[(i+1)%points.Count];area+=a.x*b.y-b.x*a.y;}
                for(int i=0;i<points.Count;i++)
                {
                    var a=points[i];var b=points[(i+1)%points.Count];
                    var edge=area>=0?new Vector4(a.x,a.y,b.x,b.y):new Vector4(b.x,b.y,a.x,a.y);
                    // UVs are in [0,1]; +2 marks the last edge without another shader array.
                    if(i==points.Count-1)edge.w+=2;
                    cutEdges[count++]=edge;
                }
            }
            material.SetInt("_GroundCutCount",count);
            material.SetVectorArray("_GroundCutEdges",cutEdges);
        }
    }
}
