using System;
using System.Collections.Generic;
using UnityEngine;

namespace HighLevelWar
{
    /// <summary>Derived road field owned by CrownTerrainLayout. Rebuilt only when a displayed model changes.</summary>
    public sealed class CrownBuildingRoadLayout : IDisposable
    {
        public readonly struct Segment
        {
            public readonly Vector2 A,B;
            public readonly float RadiusA,RadiusB,RoadBlendA,RoadBlendB;
            public Segment(Vector2 a,Vector2 b,float ra,float rb,float roadBlendA=0,float roadBlendB=0)
            {A=a;B=b;RadiusA=ra;RadiusB=rb;RoadBlendA=roadBlendA;RoadBlendB=roadBlendB;}
        }
        private readonly CrownMapDefinition map;
        private readonly CrownBuildingTemplate[] models;
        private readonly List<(int index,CrownBuildingTemplate template,CrownSettlementLayoutCsvData layout)> factionRoads=new();
        private readonly List<Segment> segments=new();
        private readonly Color32[] pixels,frames;
        private byte[] mergeA,mergeB;
        private int[] mergeQueue;
        private readonly float scaleX,scaleY;
        private bool dirty;
        public int Revision {get;private set;}
        public IReadOnlyList<Segment> Segments=>segments;
        public Texture2D Texture {get;private set;}
        public Texture2D FrameTexture {get;private set;}
        public int ConnectedExits {get;private set;}
        public int ConnectedRoadCells {get;private set;}
        private readonly List<CrownCell> unconnected=new();
        public IReadOnlyList<CrownCell> UnconnectedCells=>unconnected;
        public int UnconnectedRoads=>unconnected.Count;

        internal CrownBuildingRoadLayout(CrownMapDefinition source,CrownMapCatalogData catalog,CrownFactionTerrainLayout factions)
        {
            map=source;models=new CrownBuildingTemplate[map.Buildings.Count];
            for(int i=0;i<models.Length;i++)
            {
                var building=map.Buildings[i];
                var template=catalog.Template(building.TemplateId);
                var layout=CrownSettlementLayoutCsvData.Find(map.Id,building.TemplateId);
                if(!building.Headquarters && layout?.Document.HasModelRoads==true)
                {
                    var faction=factions.PreviewFaction(building.Owner);
                    var appearance=layout.Document.Find(faction,"empty",building.Owner>=0,template.Id);
                    models[i]=layout.RoadModel(template,building.Owner>=0?faction:null,appearance);
                }
                else if(!building.Headquarters && layout!=null && layout.Document.FactionRoads.Length>0)
                {
                    factionRoads.Add((i,template,layout));
                    models[i]=layout.RoadModel(template,building.Owner>=0?factions.PreviewFaction(building.Owner):null);
                }
                else models[i]=layout?.RoadModel(template)??template;
            }
            int resolution=Mathf.Min(32,Mathf.Max(1,2048/Mathf.Max(map.Width,map.Height)));
            bool empty=models.Length==0 && !map.Terrain.Exists(p=>p!=null && p.Terrain==CrownTerrain.Bridge);
            int width=empty?1:map.Width*resolution,height=empty?1:map.Height*resolution;
            scaleX=(float)width/map.Width;scaleY=(float)height/map.Height;
            pixels=new Color32[width*height];frames=new Color32[pixels.Length];
            Texture=CreateTexture("Crown building roads",width,height);
            FrameTexture=CreateTexture("Crown building road directions",width,height);
            dirty=true;try{Apply();}catch{Dispose();throw;}
        }
        private static Texture2D CreateTexture(string name,int width,int height)
            =>new Texture2D(width,height,TextureFormat.RGBA32,false,true)
            {name=name,hideFlags=HideFlags.DontSave,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
        public void SetModel(int index,CrownBuildingTemplate model,CrownWholeSettlementAppearance appearance=null)
        {
            model=CrownSettlementLayoutCsvData.Find(map.Id,model.Id)?.RoadModel(model,appearance?.Faction,appearance)??model;
            if(Texture==null)throw new ObjectDisposedException(nameof(CrownBuildingRoadLayout));
            if(models[index]==model)return;
            models[index]=model;dirty=true;
        }
        public void UpdateOwners(CrownBattleState shown)
        {
            foreach(var (index,template,layout) in factionRoads)
            {
                int owner=shown.Buildings[index].Owner;
                var model=layout.RoadModel(template,owner>=0?shown.Armies[owner].Info.Faction:null);
                if(models[index]==model)continue;
                models[index]=model;
                dirty=true;
            }
        }
        public void Apply()
        {
            if(!dirty)return;
            Array.Clear(pixels,0,pixels.Length);Array.Clear(frames,0,frames.Length);
            segments.Clear();ConnectedExits=0;ConnectedRoadCells=0;unconnected.Clear();
            for(int i=0;i<models.Length;i++)
            {
                var building=map.Buildings[i];
                var model=models[i];
                if(model.Roads?.Enabled!=true && model.UseMapGround && model.RoadGroundRegions?.Count>0)continue;
                SuppressCell(building.Anchor);foreach(var cell in building.Members)SuppressCell(cell);
            }
            for(int i=0;i<models.Length;i++)Build(i);
            BuildBridgeApproaches();
            foreach(var segment in segments)Raster(segment);
            MergeJunctions();
            Texture.SetPixels32(pixels);Texture.Apply(false,false);
            FrameTexture.SetPixels32(frames);FrameTexture.Apply(false,false);dirty=false;Revision++;
        }
        private void BuildBridgeApproaches()
        {
            foreach(var placement in map.Terrain)
            {
                if(placement==null || placement.Terrain!=CrownTerrain.Bridge || map.BaseTerrain(placement.Cell)!=CrownTerrain.Bridge)continue;
                var origin=placement.Cell;
                foreach(var normal in Directions)
                {
                    var tangent=new CrownCell(-normal.Y,normal.X);
                    bool Face(int offset)
                    {
                        var cell=new CrownCell(origin.X+tangent.X*offset,origin.Y+tangent.Y*offset);
                        return map.InBounds(cell) && map.BaseTerrain(cell)==CrownTerrain.Bridge &&
                            map.BaseTerrain(new CrownCell(cell.X+normal.X,cell.Y+normal.Y))!=CrownTerrain.Bridge;
                    }
                    if(!Face(0) || Face(-1))continue; // One strip for the entire contiguous bridge frontage.
                    int count=1;while(Face(count))count++;
                    CrownCell Land(int offset,int depth=1)=>new(origin.X+tangent.X*offset+normal.X*depth,origin.Y+tangent.Y*offset+normal.Y*depth);
                    bool Road(int offset)=>ExternalRoad(Land(offset)) && map.BaseTerrain(Land(offset))==CrownTerrain.Road;
                    int chosen=-1;float distance=float.MaxValue;
                    for(int n=0;n<count;n++)if(Road(n) && Mathf.Abs(n-(count-1)*.5f)<distance)
                    {chosen=n;distance=Mathf.Abs(n-(count-1)*.5f);}
                    if(chosen<0)continue;
                    var across=new Vector2(tangent.X,tangent.Y);var forward=new Vector2(normal.X,normal.Y);
                    var face=new Vector2(origin.X+.5f,origin.Y+.5f)+forward*.5f+across*((count-1)*.5f);
                    var seed=Land(chosen);
                    var landing=RoadLanding(new Vector2(seed.X+.5f,seed.Y+.5f),face,out float lanes);
                    float shift=Vector2.Dot(landing-face,across);
                    float endRadius=lanes*.5f-(lanes>1?.40f:.26f);
                    float length=map.InBounds(Land(chosen,2)) && map.BaseTerrain(Land(chosen,2))==CrownTerrain.Road?1.5f:.75f;
                    var previous=face;float previousRadius=count*.5f;
                    for(int n=1;n<=12;n++)
                    {
                        float t=n/12f,blend=Mathf.SmoothStep(0,1,t);
                        var point=face+forward*(length*t)+across*(shift*blend);
                        float radius=Mathf.Lerp(count*.5f,endRadius,blend);
                        segments.Add(new Segment(previous,point,previousRadius,radius,1,1));
                        previous=point;previousRadius=radius;
                    }
                }
            }
        }
        private void SuppressCell(CrownCell cell)
        {
            int x0=Mathf.Max(0,Mathf.FloorToInt(cell.X*scaleX)),x1=Mathf.Min(Texture.width,Mathf.CeilToInt((cell.X+1)*scaleX));
            int y0=Mathf.Max(0,Mathf.FloorToInt(cell.Y*scaleY)),y1=Mathf.Min(Texture.height,Mathf.CeilToInt((cell.Y+1)*scaleY));
            for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++)pixels[(Texture.height-1-y)*Texture.width+x].g=255;
        }
        private bool ExternalRoad(CrownCell cell)
        {
            if(!map.InBounds(cell))return false;
            var type=map.BaseTerrain(cell);
            if(type!=CrownTerrain.Road && type!=CrownTerrain.Bridge)return false;
            int x=Mathf.Clamp(Mathf.FloorToInt((cell.X+.5f)*scaleX),0,Texture.width-1);
            int y=Mathf.Clamp(Texture.height-1-Mathf.FloorToInt((cell.Y+.5f)*scaleY),0,Texture.height-1);
            return pixels[y*Texture.width+x].g==0;
        }
        private void Build(int index)
        {
            var model=models[index];var p=model.Roads;if(p?.Enabled!=true)return;
            var b=map.Buildings[index];float radius=p.Width*.5f;
            int internalStart=segments.Count;
            var usedExits=new HashSet<int>();
            var points=new Vector2[p.Points.Count];
            for(int n=0;n<points.Length;n++)points[n]=p.MapPoint(model,b.Anchor,p.Points[n]);
            var approaches=new Vector2[points.Length];
            foreach(int exit in p.Exits)
            {
                var direction=Vector2.zero;
                foreach(var link in p.Links)
                    if(link.From==exit || link.To==exit){direction=points[exit]-points[link.From==exit?link.To:link.From];break;}
                approaches[exit]=points[exit];
                for(float distance=.5f;direction.sqrMagnitude>.00001f && distance>=.12f;distance-=.125f)
                {
                    var q=points[exit]+direction.normalized*distance;
                    var cell=new CrownCell(Mathf.FloorToInt(q.x),Mathf.FloorToInt(q.y));
                    if(map.InBounds(cell) && (map.BaseTerrain(cell)==CrownTerrain.Plain || map.BaseTerrain(cell)==CrownTerrain.Road) && !InsideBuilding(q,b))
                    {approaches[exit]=q;break;}
                }
            }
            foreach(var link in p.Links)
            {
                // Ground paths may pass beneath architecture; the model handles occlusion.
                segments.Add(new Segment(points[link.From],points[link.To],radius,radius));
            }
            foreach(var stroke in p.Strokes)
                for(int n=1;n<stroke.Points.Count;n++)segments.Add(new Segment(p.MapPoint(model,b.Anchor,stroke.Points[n-1]),p.MapPoint(model,b.Anchor,stroke.Points[n]),stroke.Width*.5f,stroke.Width*.5f));
            var neighbours=new HashSet<CrownCell>();
            AddNeighbours(b.Anchor);foreach(var cell in b.Members)AddNeighbours(cell);
            var ordered=new List<CrownCell>(neighbours);ordered.Sort((a,c)=>a.Y!=c.Y?a.Y.CompareTo(c.Y):a.X.CompareTo(c.X));
            var remaining=new HashSet<CrownCell>(neighbours);
            foreach(var seed in ordered)
            {
                if(!remaining.Remove(seed))continue;
                // A connected road frontage already forms one traversable surface.
                // Join it once, instead of fanning a separate spoke into every tile.
                var frontage=new List<CrownCell>{seed};
                for(int n=0;n<frontage.Count;n++)for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)
                {
                    if(dx==0 && dy==0)continue;
                    var current=frontage[n];
                    var next=new CrownCell(current.X+dx,current.Y+dy);
                    if(!remaining.Contains(next))continue;
                    // The two faces of a corner share a frontage only when an
                    // actual exterior road tile connects them around the footprint.
                    if(dx!=0 && dy!=0 && !RoadCorner(new CrownCell(next.X,current.Y)) &&
                        !RoadCorner(new CrownCell(current.X,next.Y)))continue;
                    if(remaining.Remove(next))frontage.Add(next);
                }
                frontage.Sort((a,c)=>a.Y!=c.Y?a.Y.CompareTo(c.Y):a.X.CompareTo(c.X));
                List<Vector2> best=null;float length=float.MaxValue;int chosenExit=-1;
                // Prefer centreline landings. Terrain-constrained groups may need a shoulder.
                foreach(var offset in LandingOffsets)
                {
                    foreach(var cell in frontage)foreach(int exit in p.Exits)
                    {
                        var target=new Vector2(cell.X+.5f,cell.Y+.5f)+offset;
                        var path=Route(approaches[exit],target,b,model,cell);
                        if(path==null)continue;
                        if(approaches[exit]!=points[exit])path.Insert(0,points[exit]);
                        float distance=0;for(int n=1;n<path.Count;n++)distance+=Vector2.Distance(path[n-1],path[n]);
                        if(distance<length){best=path;length=distance;chosenExit=exit;}
                    }
                    if(best!=null)break;
                }
                if(best==null){unconnected.AddRange(frontage);continue;}
                var landing=RoadLanding(best[best.Count-1],points[chosenExit],out float roadWidth);
                if(roadWidth>1)
                {
                    // Meet the centre of a broad surface, rather than stopping at
                    // the centre of its nearest lane and leaving a narrow neck.
                    var cell=new CrownCell(Mathf.FloorToInt(landing.x),Mathf.FloorToInt(landing.y));
                    var centered=Route(approaches[chosenExit],landing,b,model,cell);
                    if(centered!=null)
                    {if(approaches[chosenExit]!=points[chosenExit])centered.Insert(0,points[chosenExit]);best=centered;}
                }
                usedExits.Add(chosenExit);
                ConnectedExits++;ConnectedRoadCells+=frontage.Count;
                float matchedLength=AlignRoadLanding(best);
                AddConnection(RoundConnection(best,b),radius,roadWidth,matchedLength);
            }
            // Unused trails at the edge of the artwork taper away. Door branches retain
            // their width; they terminate at architecture rather than in open grass.
            for(int n=0;n<p.Links.Count;n++)
            {
                var link=p.Links[n];var line=segments[internalStart+n];
                segments[internalStart+n]=new Segment(line.A,line.B,FreeTip(link.From)?0:radius,FreeTip(link.To)?0:radius);
            }
            bool FreeTip(int node)
            {
                if(!p.Exits.Contains(node) || usedExits.Contains(node))return false;
                var uv=p.Points[node];if(uv.x>.12f && uv.x<.88f && uv.y>.12f && uv.y<.88f)return false;
                int degree=0;foreach(var link in p.Links)if(link.From==node || link.To==node)degree++;
                return degree==1;
            }
            bool RoadCorner(CrownCell cell)
            {
                return ExternalRoad(cell);
            }
            void AddNeighbours(CrownCell cell)
            {
                foreach(var d in Directions)
                {
                    var next=new CrownCell(cell.X+d.X,cell.Y+d.Y);
                    if(!map.InBounds(next) || b.Contains(next))continue;
                    if(ExternalRoad(next))neighbours.Add(next);
                }
            }
        }
        private Vector2 RoadLanding(Vector2 target,Vector2 start,out float width)
        {
            int x=Mathf.FloorToInt(target.x),y=Mathf.FloorToInt(target.y);
            int left=x,right=x,top=y,bottom=y;
            while(Road(left-1,y))left--;while(Road(right+1,y))right++;
            while(Road(x,top-1))top--;while(Road(x,bottom+1))bottom++;
            int horizontal=right-left+1,vertical=bottom-top+1;
            bool acrossX=horizontal<vertical || horizontal==vertical && Mathf.Abs(target.x-start.x)>Mathf.Abs(target.y-start.y);
            // At a crossing the through road is not the width of the side street.
            // As in wideRoadAmount, adjacent lanes need a shared 2x2 road block.
            if(acrossX)
            {
                int lo=x,hi=x;
                while(lo>left && Adjacent(lo-1,lo))lo--;
                while(hi<right && Adjacent(hi,hi+1))hi++;
                left=lo;right=hi;
            }
            else
            {
                int lo=y,hi=y;
                while(lo>top && Adjacent(lo-1,lo))lo--;
                while(hi<bottom && Adjacent(hi,hi+1))hi++;
                top=lo;bottom=hi;
            }
            width=acrossX?right-left+1:bottom-top+1;
            bool Adjacent(int a,int b)=>acrossX
                ? (Road(a,y-1) && Road(b,y-1)) || (Road(a,y+1) && Road(b,y+1))
                : (Road(x-1,a) && Road(x-1,b)) || (Road(x+1,a) && Road(x+1,b));
            if(width<=1)return target;
            // Project the entrance onto the road's centreline. Both shoulders then
            // converge on the gate instead of skewing toward the first nearby tile.
            return acrossX?new Vector2((left+right+1)*.5f,Mathf.Clamp(start.y,top+.5f,bottom+.5f)):
                new Vector2(Mathf.Clamp(start.x,left+.5f,right+.5f),(top+bottom+1)*.5f);

            bool Road(int cx,int cy)
            {
                return ExternalRoad(new CrownCell(cx,cy));
            }
        }
        private float AlignRoadLanding(List<Vector2> path)
        {
            if(path.Count<2)return 0;
            var end=path[path.Count-1];
            var cell=new CrownCell(Mathf.FloorToInt(end.x),Mathf.FloorToInt(end.y));
            var incoming=(end-path[path.Count-2]).normalized;
            float score=0;var direction=Vector2.zero;
            foreach(var d in Directions)
            {
                if(!ExternalRoad(new CrownCell(cell.X+d.X,cell.Y+d.Y)))continue;
                var candidate=new Vector2(d.X,d.Y);float alignment=Vector2.Dot(incoming,candidate);
                if(alignment>score){score=alignment;direction=candidate;}
            }
            if(direction==Vector2.zero)return 0;
            // Extend into the existing road so its former endpoint becomes an
            // interior corner. Rounding then meets the road along its direction.
            var landing=end+direction*.9f;
            for(int n=0;n<=16;n++)
            {
                var q=Vector2.Lerp(end,landing,n/16f);
                if(!ExternalRoad(new CrownCell(Mathf.FloorToInt(q.x),Mathf.FloorToInt(q.y))))return 0;
            }
            path.Add(landing);
            return Vector2.Distance(end,landing);
        }
        private static bool InsideBuilding(Vector2 q,CrownBuildingDefinition building)
        {
            var cell=new CrownCell(Mathf.FloorToInt(q.x),Mathf.FloorToInt(q.y));
            if(!building.Contains(cell))return false;
            // Keep external approaches out of the building/courtyard centre, but
            // retain a narrow rim for doors close to the shore or footprint edge.
            var f=q-new Vector2(cell.X,cell.Y);float depth=1;
            if(!building.Contains(new CrownCell(cell.X-1,cell.Y)))depth=Mathf.Min(depth,f.x);
            if(!building.Contains(new CrownCell(cell.X+1,cell.Y)))depth=Mathf.Min(depth,1-f.x);
            if(!building.Contains(new CrownCell(cell.X,cell.Y-1)))depth=Mathf.Min(depth,f.y);
            if(!building.Contains(new CrownCell(cell.X,cell.Y+1)))depth=Mathf.Min(depth,1-f.y);
            return depth>.22f;
        }
        private List<Vector2> RoundConnection(List<Vector2> path,CrownBuildingDefinition building)
        {
            if(path.Count<3)return path;
            var result=new List<Vector2>{path[0]};
            for(int i=1;i<path.Count-1;i++)
            {
                var corner=path[i];var incoming=corner-path[i-1];var outgoing=path[i+1]-corner;
                if(incoming.sqrMagnitude<.000001f || outgoing.sqrMagnitude<.000001f)continue;
                float cut=Mathf.Min(.8f,Mathf.Min(incoming.magnitude,outgoing.magnitude)*.48f);
                bool rounded=false;
                for(int attempt=0;attempt<4 && !rounded;attempt++,cut*=.5f)
                {
                    var from=corner-incoming.normalized*cut;var to=corner+outgoing.normalized*cut;
                    bool clear=true;
                    for(int n=0;n<=8;n++)
                    {
                        float t=n/8f;var q=(1-t)*(1-t)*from+2*(1-t)*t*corner+t*t*to;
                        var cell=new CrownCell(Mathf.FloorToInt(q.x),Mathf.FloorToInt(q.y));
                        if(!map.InBounds(cell) || InsideBuilding(q,building) ||
                            map.BaseTerrain(cell)!=CrownTerrain.Plain && map.BaseTerrain(cell)!=CrownTerrain.Road && map.BaseTerrain(cell)!=CrownTerrain.Bridge)
                        {clear=false;break;}
                    }
                    if(!clear)continue;
                    result.Add(from);
                    for(int n=1;n<=8;n++){float t=n/8f;result.Add((1-t)*(1-t)*from+2*(1-t)*t*corner+t*t*to);}
                    rounded=true;
                }
                if(!rounded)result.Add(corner);
            }
            result.Add(path[path.Count-1]);return result;
        }
        private void AddConnection(List<Vector2> path,float radius,float roadWidth,float matchedLength)
        {
            float length=0;for(int n=1;n<path.Count;n++)length+=Vector2.Distance(path[n-1],path[n]);
            // Retain the gate's authored width. Only the approach widens, with a
            // bounded slope and inset shoulders matching the external road field.
            float target=roadWidth*.5f-(roadWidth>1?.40f:.26f);
            float end=radius+Mathf.Clamp(target-radius,-length*.35f,length*.35f);
            // Finish matching inside the external road, rather than at the final
            // cap. Width and edge style use the same smooth progress along the path.
            float transitionEnd=Mathf.Max(.001f,length-matchedLength*.5f);
            float approach=Mathf.Min(transitionEnd,Mathf.Max(2f,Mathf.Abs(end-radius)*4));
            float travelled=0;
            for(int n=1;n<path.Count;n++)
            {
                var a=path[n-1];var b=path[n];float distance=Vector2.Distance(a,b);
                if(distance<.00001f)continue;
                int steps=Mathf.Max(1,Mathf.CeilToInt(distance*8));
                for(int step=1;step<=steps;step++)
                {
                    float from=(step-1f)/steps,to=step/(float)steps;
                    segments.Add(new Segment(Vector2.Lerp(a,b,from),Vector2.Lerp(a,b,to),
                        Radius(travelled+distance*from),Radius(travelled+distance*to),
                        Blend(travelled+distance*from),Blend(travelled+distance*to)));
                }
                travelled+=distance;
            }
            float Blend(float distance)=>Mathf.SmoothStep(0,1,(distance-transitionEnd+approach)/approach);
            float Radius(float distance)=>Mathf.Lerp(radius,end,Blend(distance));
        }
        private static readonly Vector2[] LandingOffsets={Vector2.zero,new(-.25f,0),new(.25f,0),new(0,-.25f),new(0,.25f),new(-.2f,-.2f),new(.2f,-.2f),new(-.2f,.2f),new(.2f,.2f)};
        private static readonly CrownCell[] Directions={new(-1,0),new(1,0),new(0,-1),new(0,1)};
        // Small local search only at load/model change; routing never modifies rule terrain.
        private List<Vector2> Route(Vector2 start,Vector2 end,CrownBuildingDefinition building,CrownBuildingTemplate model,CrownCell target)
        {
            if(Visible(start,end))return new List<Vector2>{start,end};
            const int density=8;
            var center=new Vector2(building.Anchor.X+.5f+model.ModelOffset.x,building.Anchor.Y+.5f+model.ModelOffset.y);
            Vector2 min=Vector2.Min(center-model.ModelSize*.5f,Vector2.Min(start,end))-Vector2.one*.6f;
            Vector2 max=Vector2.Max(center+model.ModelSize*.5f,Vector2.Max(start,end))+Vector2.one*.6f;
            min=new Vector2(Mathf.Max(0,Mathf.Floor(min.x*density)/density),Mathf.Max(0,Mathf.Floor(min.y*density)/density));
            max=Vector2.Min(max,new Vector2(map.Width,map.Height));
            int w=Mathf.CeilToInt((max.x-min.x)*density)+1,h=Mathf.CeilToInt((max.y-min.y)*density)+1;
            var costs=new float[w*h];var previous=new int[w*h];var allowed=new bool[w*h];
            for(int i=0;i<costs.Length;i++){costs[i]=float.PositiveInfinity;previous[i]=-1;allowed[i]=Allowed(Pos(i));}
            int first=Index(start),last=Index(end);allowed[first]=true;allowed[last]=true;
            var open=new SortedSet<(float cost,int index)>();costs[first]=0;open.Add((0,first));
            while(open.Count>0)
            {
                var entry=open.Min;open.Remove(entry);int current=entry.index;if(entry.cost>costs[current]+.0001f)continue;if(current==last)break;
                int x=current%w,y=current/w;
                for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)
                {
                    if(dx==0 && dy==0)continue;int nx=x+dx,ny=y+dy;
                    if(nx<0 || ny<0 || nx>=w || ny>=h)continue;int next=ny*w+nx;
                    if(!allowed[next] || dx!=0 && dy!=0 && (!allowed[y*w+nx] || !allowed[ny*w+x]))continue;
                    float cost=costs[current]+(dx==0 || dy==0?1:1.414214f);
                    if(cost>=costs[next])continue;costs[next]=cost;previous[next]=current;open.Add((cost,next));
                }
            }
            if(float.IsPositiveInfinity(costs[last]))return null;
            var raw=new List<Vector2>();for(int i=last;i!=first;i=previous[i])raw.Add(Pos(i));raw.Add(start);raw.Reverse();raw[raw.Count-1]=end;
            var result=new List<Vector2>{start};int from=0;
            while(from<raw.Count-1)
            {
                int to=raw.Count-1;while(to>from+1 && !Visible(raw[from],raw[to]))to--;
                if(!Visible(raw[from],raw[to]))return null;
                result.Add(raw[to]);from=to;
            }
            return result;
            Vector2 Pos(int i)=>min+new Vector2(i%w,i/w)/density;
            int Index(Vector2 v)=>Mathf.Clamp(Mathf.RoundToInt((v.y-min.y)*density),0,h-1)*w+Mathf.Clamp(Mathf.RoundToInt((v.x-min.x)*density),0,w-1);
            bool Allowed(Vector2 q)
            {
                var cell=new CrownCell(Mathf.FloorToInt(q.x),Mathf.FloorToInt(q.y));
                if(!map.InBounds(cell))return false;
                if(InsideBuilding(q,building))return false;
                var type=map.BaseTerrain(cell);
                if(type!=CrownTerrain.Plain && type!=CrownTerrain.Road && !(cell.Equals(target) && type==CrownTerrain.Bridge))return false;
                return true;
            }
            bool Visible(Vector2 a,Vector2 b)
            {
                int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)*32));
                for(int n=0;n<=steps;n++)if(!Allowed(Vector2.Lerp(a,b,(float)n/steps)))return false;
                return true;
            }
        }
        private void Raster(Segment line)
        {
            // Keep a signed-distance band wide enough for coarse shoulder noise.
            // R retains the original coverage, G occupancy, B distance, A road style.
            const float distanceBand=.6f;
            float radius=Mathf.Max(line.RadiusA,line.RadiusB)+distanceBand*.5f;
            Vector2 min=Vector2.Min(line.A,line.B)-Vector2.one*radius,max=Vector2.Max(line.A,line.B)+Vector2.one*radius;
            int x0=Mathf.Max(0,Mathf.FloorToInt(min.x*scaleX)),x1=Mathf.Min(Texture.width-1,Mathf.CeilToInt(max.x*scaleX));
            int y0=Mathf.Max(0,Mathf.FloorToInt(min.y*scaleY)),y1=Mathf.Min(Texture.height-1,Mathf.CeilToInt(max.y*scaleY));
            Vector2 delta=line.B-line.A;float length=delta.sqrMagnitude;
            // The map shader uses a sign-independent double angle and an upward Y axis.
            float divisor=Mathf.Max(.000001f,length);
            var axis=new Vector2(delta.x*delta.x-delta.y*delta.y,-2*delta.x*delta.y)/divisor;
            byte axisX=(byte)Mathf.RoundToInt((axis.x*.5f+.5f)*255),axisY=(byte)Mathf.RoundToInt((axis.y*.5f+.5f)*255);
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
            {
                Vector2 q=new Vector2((x+.5f)/scaleX,(y+.5f)/scaleY);
                float t=length>.00001f?Mathf.Clamp01(Vector2.Dot(q-line.A,delta)/length):0;
                float centerDistance=Vector2.Distance(q,line.A+delta*t);
                float halfWidth=Mathf.Lerp(line.RadiusA,line.RadiusB,t);
                float distance=centerDistance-halfWidth;
                byte value=(byte)Mathf.RoundToInt(Mathf.Clamp01(.5f-distance/.12f)*255);
                int index=(Texture.height-1-y)*Texture.width+x;pixels[index].r=Math.Max(pixels[index].r,value);
                byte field=(byte)Mathf.RoundToInt(Mathf.Clamp01(.5f-distance/distanceBand)*255);
                byte blend=(byte)Mathf.RoundToInt(Mathf.Lerp(line.RoadBlendA,line.RoadBlendB,t)*255);
                if(field>0 && (field>pixels[index].b || field==pixels[index].b &&
                    centerDistance<DecodeLength(frames[index].a)))
                    frames[index]=new Color32(axisX,axisY,EncodeLength(halfWidth),EncodeLength(centerDistance));
                if(field>pixels[index].b){pixels[index].b=field;pixels[index].a=blend;}
                else if(field==pixels[index].b && field>0)pixels[index].a=Math.Max(pixels[index].a,blend);
            }
        }
        // Preserve narrow paths and multi-cell landings in the same linear-filtered field.
        private static byte EncodeLength(float value)=>(byte)Mathf.RoundToInt(255*value/(1+value));
        private static float DecodeLength(byte value)=>value/(255f-value);
        private void MergeJunctions()
        {
            if(segments.Count==0)return;
            // Closing the coverage field fills thin wedges between nearby branches,
            // without expanding the outer road shoulder or rounding free ends outward.
            float width=0;foreach(var model in models)if(model.Roads?.Enabled==true)width=Mathf.Max(width,model.Roads.Width);
            int rx=Mathf.Max(1,Mathf.CeilToInt(width*.75f*scaleX)),ry=Mathf.Max(1,Mathf.CeilToInt(width*.75f*scaleY));
            mergeA??=new byte[pixels.Length];mergeB??=new byte[pixels.Length];
            mergeQueue??=new int[Mathf.Max(Texture.width,Texture.height)];
            for(int i=0;i<pixels.Length;i++)mergeA[i]=pixels[i].b;
            Filter(mergeA,mergeB,rx,true,true);Filter(mergeB,mergeA,ry,false,true);
            Filter(mergeA,mergeB,rx,true,false);Filter(mergeB,mergeA,ry,false,false);
            for(int y=0;y<Texture.height;y++)for(int x=0;x<Texture.width;x++)
            {
                int i=y*Texture.width+x;if(mergeA[i]<=pixels[i].b)continue;
                var cell=new CrownCell(Mathf.FloorToInt((x+.5f)/scaleX),Mathf.FloorToInt((Texture.height-y-.5f)/scaleY));
                var type=map.BaseTerrain(cell);
                if(type==CrownTerrain.Plain || type==CrownTerrain.Road || type==CrownTerrain.Bridge)
                {
                    pixels[i].b=mergeA[i];
                    pixels[i].r=(byte)Mathf.RoundToInt(Mathf.Clamp01(.5f+(mergeA[i]/255f-.5f)*.6f/.12f)*255);
                }
            }
        }
        private void Filter(byte[] source,byte[] target,int radius,bool horizontal,bool dilate)
        {
            int length=horizontal?Texture.width:Texture.height,lines=horizontal?Texture.height:Texture.width;
            int stride=horizontal?1:Texture.width;
            // Monotonic windows keep all four morphology passes linear in texture area.
            for(int line=0;line<lines;line++)
            {
                int origin=horizontal?line*Texture.width:line,head=0,tail=0,end=-1;
                for(int position=0;position<length;position++)
                {
                    int limit=Math.Min(length-1,position+radius);
                    while(end<limit)
                    {
                        end++;byte value=source[origin+end*stride];
                        while(tail>head && (dilate?source[origin+mergeQueue[tail-1]*stride]<=value:source[origin+mergeQueue[tail-1]*stride]>=value))tail--;
                        mergeQueue[tail++]=end;
                    }
                    while(head<tail && mergeQueue[head]<position-radius)head++;
                    target[origin+position*stride]=!dilate && (position<radius || position+radius>=length)?(byte)0:source[origin+mergeQueue[head]*stride];
                }
            }
        }
        public void Dispose()
        {
            if(Texture!=null){if(Application.isPlaying)UnityEngine.Object.Destroy(Texture);else UnityEngine.Object.DestroyImmediate(Texture);}
            if(FrameTexture!=null){if(Application.isPlaying)UnityEngine.Object.Destroy(FrameTexture);else UnityEngine.Object.DestroyImmediate(FrameTexture);}
            Texture=null;FrameTexture=null;
        }
    }
}
