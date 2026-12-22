using System;
using UnityEngine;

namespace HighLevelWar
{
    public readonly struct CrownTerrainDrawing
    {
        public readonly CrownTerrain Terrain;
        public readonly string SpriteKey;
        public readonly int QuarterTurns,Connections;
        public CrownTerrainDrawing(CrownTerrain terrain,string sprite,int turns,int connections)
        {Terrain=terrain;SpriteKey=sprite;QuarterTurns=turns;Connections=connections;}
    }

    /// <summary>Derived per-map rendering state. Owned by the battle component or preview.</summary>
    public sealed class CrownTerrainLayout : IDisposable
    {
        public readonly int Width,Height;
        private readonly CrownTerrainDrawing[] cells;
        public Texture2D Topology {get;private set;}
        public CrownBuildingRoadLayout BuildingRoads {get;internal set;}
        public CrownFactionTerrainLayout Factions {get;internal set;}
        public CrownForestLayout Forests {get;internal set;}
        public CrownForestLayout Meadows {get;internal set;}
        public RenderTexture Surface {get;private set;}
        private int surfaceRevision=-1;
        private int factionRevision=-1;
        private RenderTexture transitionSource;
        public bool HasAuthoredDecoration {get;}
        private CrownMountainSurface mountains;
        private Texture2D shoreline, bankDetails;
        private int bankTileSize;
        private readonly CrownMapDefinition map;
        public bool IsRangeCell(CrownCell cell)=>(uint)cell.X<Width && (uint)cell.Y<Height && At(cell).Terrain==CrownTerrain.Mountain;
        public int BakeCount {get;private set;}
        internal CrownTerrainLayout(CrownMapDefinition source,CrownTerrainDrawing[] drawings,Color32[] pixels)
        {
            map=source;Width=source.Width;Height=source.Height;cells=drawings;
            int width=Width,height=Height;
            foreach(var drawing in drawings)if(drawing.SpriteKey!="Crown_Terrain_Plain_Quiet"){HasAuthoredDecoration=true;break;}
            Topology=new Texture2D(width,height,TextureFormat.RGBA32,false,true)
            {name="Crown adapted terrain",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
            Topology.SetPixels32(pixels);Topology.Apply(false,false);
        }
        public CrownTerrainDrawing At(CrownCell cell)=>cells[cell.Y*Width+cell.X];
        public void Bind(Material material)=>Bind(material,mountains??=new CrownMountainSurface());
        internal void Bind(Material material,CrownMountainSurface range)
        {
            if(Topology==null)throw new ObjectDisposedException(nameof(CrownTerrainLayout));
            CrownTerrainAdapter.ValidateMaterial(material);
            material.SetTexture("_BuildingRoads",BuildingRoads?.Texture??Texture2D.blackTexture);
            material.SetTexture("_BuildingRoadFrame",BuildingRoads?.FrameTexture??Texture2D.blackTexture);
            range.Bind(material,cells,Width,Height);
            material.SetTexture("_WetCells",Topology);material.SetVector("_MapSize",new Vector4(Width,Height,0,0));
            material.SetFloat("_UseBakedSurface",0);
            Factions?.Bind(material);
            Forests?.Prepare(material);
            if(shoreline==null)shoreline=CrownRiverField.Build(map,cells,Forests.Drawings,out bankDetails,out bankTileSize);
            material.SetTexture("_RiverField",shoreline);
            material.SetTexture("_BankDetails",bankDetails);
            material.SetFloat("_BankTileSize",bankTileSize);
            Meadows?.Prepare(material);
        }
        public void BindRocks(Material material,Material terrain)
        {
            material.CopyPropertiesFromMaterial(terrain);
            // SpriteRenderer needs explicit array uploads after a material copy.
            Factions.Bind(material);material.SetFloat("_RockOnly",1);
        }
        // Topology is immutable. Architecture roads and observed faction influence
        // invalidate this GPU cache only when their derived revisions change.
        public void PrepareSurface(Material material)
        {
            if(Topology==null)throw new ObjectDisposedException(nameof(CrownTerrainLayout));
            // Authored per-cell sprites and rotations require the original compositing
            // order. Keep that path rather than baking them as an unrelated white texel.
            if(Factions!=null)material.SetTexture("_TerrainTint",Factions.TintTexture);
            if(HasAuthoredDecoration){material.SetFloat("_UseBakedSurface",0);material.SetFloat("_UseFactionTransition",0);return;}
            bool transitioning=Factions?.IsTransitioning==true;
            int revision=BuildingRoads?.Revision??0;
            if(Surface==null || !Surface.IsCreated() || surfaceRevision!=revision || factionRevision!=(Factions?.Revision??0))
            {
                if(transitioning && Surface!=null && Surface.IsCreated())
                {
                    if(transitionSource==null)
                    {transitionSource=RenderTexture.GetTemporary(Surface.descriptor);transitionSource.name="Crown preserved terrain";transitionSource.filterMode=Surface.filterMode;transitionSource.wrapMode=Surface.wrapMode;}
                    // Snapshot the currently displayed blend before replacing either endpoint on interruption.
                    var snapshot=RenderTexture.GetTemporary(Surface.descriptor);
                    var capture=new Material(material){hideFlags=HideFlags.DontSave};var prior=RenderTexture.active;bool writeSrgb=GL.sRGBWrite;
                    try
                    {
                        capture.SetTexture("_TerrainTint",Texture2D.whiteTexture);
                        capture.SetVector("_PreviewCell",new Vector4(0,0,0,2));capture.SetColor("_Color",Color.white);
                        capture.DisableKeyword("UNITY_UI_CLIP_RECT");capture.DisableKeyword("UNITY_UI_ALPHACLIP");
                        capture.SetFloat("_StencilComp",8);capture.SetFloat("_Stencil",0);capture.SetFloat("_ColorMask",15);
                        GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                        Graphics.Blit(Texture2D.whiteTexture,snapshot,capture);Graphics.Blit(snapshot,transitionSource);
                    }
                    finally
                    {RenderTexture.active=prior;GL.sRGBWrite=writeSrgb;RenderTexture.ReleaseTemporary(snapshot);if(Application.isPlaying)UnityEngine.Object.Destroy(capture);else UnityEngine.Object.DestroyImmediate(capture);}
                    Factions.PrepareCachedTransition(material);
                }
                if(Surface==null)
                {
                    float scale=Mathf.Min(CrownMapZoom.CellPixels*CrownMapZoom.ArtResolutionZoom,4096f/Mathf.Max(Width,Height));
                    Surface=new RenderTexture(Mathf.Max(1,Mathf.RoundToInt(Width*scale)),Mathf.Max(1,Mathf.RoundToInt(Height*scale)),0,RenderTextureFormat.ARGB32)
                    {name="Crown cached terrain",hideFlags=HideFlags.DontSave,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,useMipMap=true,autoGenerateMips=true};
                    Surface.Create();
                }
                else if(!Surface.IsCreated())Surface.Create();
                var bake=new Material(material){hideFlags=HideFlags.DontSave};
                bool srgb=GL.sRGBWrite;var active=RenderTexture.active;
                try
                {
                    Bind(bake);bake.SetFloat("_UseFactionTransition",0);bake.SetTexture("_BakedSurface",Texture2D.blackTexture);
                    if(transitioning && transitionSource!=null)Factions.BindTransitionTarget(bake);
                    bake.SetTexture("_TerrainTint",Texture2D.whiteTexture);
                    bake.SetVector("_PreviewCell",new Vector4(0,0,0,2));bake.SetColor("_Color",Color.white);
                    bake.DisableKeyword("UNITY_UI_CLIP_RECT");bake.DisableKeyword("UNITY_UI_ALPHACLIP");
                    bake.SetFloat("_StencilComp",8);bake.SetFloat("_Stencil",0);bake.SetFloat("_ColorMask",15);
                    GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                    Graphics.Blit(Texture2D.whiteTexture,Surface,bake);
                    surfaceRevision=revision;factionRevision=Factions?.Revision??0;BakeCount++;
                }
                finally
                {
                    GL.sRGBWrite=srgb;RenderTexture.active=active;
                    if(Application.isPlaying)UnityEngine.Object.Destroy(bake);else UnityEngine.Object.DestroyImmediate(bake);
                }
            }
            material.SetTexture("_BakedSurface",Surface);material.SetFloat("_UseBakedSurface",1);
            material.SetTexture("_FactionSourceSurface",transitionSource);
            material.SetFloat("_UseFactionTransition",transitioning && transitionSource!=null?1:0);
            if(!transitioning && transitionSource!=null)
            {material.SetTexture("_FactionSourceSurface",null);RenderTexture.ReleaseTemporary(transitionSource);transitionSource=null;}
        }
        public void Dispose()
        {
            if(Topology!=null){if(Application.isPlaying)UnityEngine.Object.Destroy(Topology);else UnityEngine.Object.DestroyImmediate(Topology);}
            Topology=null;BuildingRoads?.Dispose();BuildingRoads=null;Forests?.Dispose();Forests=null;Meadows?.Dispose();Meadows=null;Factions?.Dispose();Factions=null;
            if(Surface!=null){Surface.Release();if(Application.isPlaying)UnityEngine.Object.Destroy(Surface);else UnityEngine.Object.DestroyImmediate(Surface);}
            mountains?.Dispose();mountains=null;
            if(shoreline!=null && shoreline!=Texture2D.blackTexture)
            {
                if(Application.isPlaying)UnityEngine.Object.Destroy(shoreline);
                else UnityEngine.Object.DestroyImmediate(shoreline);
            }
            shoreline=null;
            if(bankDetails!=null)
            {
                if(Application.isPlaying)UnityEngine.Object.Destroy(bankDetails);
                else UnityEngine.Object.DestroyImmediate(bankDetails);
                bankDetails=null;
            }
            Surface=null;surfaceRevision=-1;
            if(transitionSource!=null)RenderTexture.ReleaseTemporary(transitionSource);
            transitionSource=null;
        }
    }

    /// <summary>Type-only map to deterministic drawing recipe; never consumes battle RNG.</summary>
    public static class CrownTerrainAdapter
    {
        private static readonly string[] TextureProperties={"_GroundTex","_WaterTex","_ShoalTex","_BridgeTex",
            "_RoadDirtTex","_RoadGravelTex","_RoadCobbleTex","_RockTex"};
        public static void ValidateMaterial(Material material)
        {
            if(material==null)throw new ArgumentException("Missing terrain material");
            foreach(string property in TextureProperties)
                if(!material.HasProperty(property) || material.GetTexture(property)==null)
                    throw new ArgumentException("Missing terrain texture: "+property);
        }


        public static CrownTerrainLayout Build(CrownMapDefinition map,CrownMapCatalogData catalog)
        {
            if(map==null || map.Width<1 || map.Height<1)throw new ArgumentException("Invalid terrain map");
            int count=checked(map.Width*map.Height);
            var types=new CrownTerrain[count];
            foreach(var tile in map.Terrain)
            {
                if(tile==null || !map.InBounds(tile.Cell) || !Enum.IsDefined(typeof(CrownTerrain),tile.Terrain))
                    throw new ArgumentException("Invalid terrain placement");
                types[tile.Cell.Y*map.Width+tile.Cell.X]=tile.Terrain;
            }
            var decorations=new CrownTerrainArt[count];var yards=new bool[count];var occupied=new bool[count];
            foreach(var building in map.Buildings)
            {
                var template=catalog.Template(building.TemplateId);
                if(template==null)throw new ArgumentException("Missing village template: "+building.TemplateId);
                MarkYard(building.Anchor,template.UseMapGround);
                foreach(var cell in building.Members)MarkYard(cell,template.UseMapGround);
                foreach(var decoration in building.Decorations)
                {
                    if(!map.InBounds(decoration.Cell))throw new ArgumentException("Decoration outside map");
                    var art=catalog.TerrainArt.Find(a=>a.Id==decoration.ArtId);
                    if(art==null || !art.BuildingOnly)throw new ArgumentException("Invalid building decoration");
                    int index=decoration.Cell.Y*map.Width+decoration.Cell.X;decorations[index]=art;yards[index]=false;
                }
            }
            void MarkYard(CrownCell cell,bool enabled)
            {
                if(!map.InBounds(cell))throw new ArgumentException("Village outside map");
                int index=cell.Y*map.Width+cell.X;
                occupied[index]=true;
                yards[index]=enabled && (types[index]==CrownTerrain.Plain || types[index]==CrownTerrain.Road);
            }

            var roadShape=RoadShapeTags(types,occupied,map.Width,map.Height,out var extraCurves);
            var drawings=new CrownTerrainDrawing[count];var pixels=new Color32[count];
            for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
            {
                int index=y*map.Width+x;var type=types[index];int connections=0;
                for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)
                {
                    if(dx==0 && dy==0)continue;
                    int nx=x+dx,ny=y+dy;if(nx<0 || ny<0 || nx>=map.Width || ny>=map.Height)continue;
                    var neighbour=types[ny*map.Width+nx];
                    if(Math.Abs(dx)+Math.Abs(dy)!=1)continue;
                    bool linked=(type==CrownTerrain.Road || type==CrownTerrain.Bridge) &&
                        (neighbour==CrownTerrain.Road || neighbour==CrownTerrain.Bridge);
                    // A bridge can land on any dry terrain; obstacles still retain their rule type.
                    if(type==CrownTerrain.Bridge && !Wet(neighbour))linked=true;
                    if(linked)connections|=dx<0?1:dx>0?2:dy>0?4:8;
                }
                byte r=(byte)(type==CrownTerrain.Shoal?192:Wet(type)?255:0),g=0,b=0,a=0;
                if(type==CrownTerrain.Forest)
                {
                    g=224;
                }
                if(type==CrownTerrain.Hill)
                    g=(byte)(128+(Hash(x,y,(uint)(map.Width+map.Height*257+809))>.5f?2:1)*8);
                if(type==CrownTerrain.Road)
                {
                    b=(byte)(8+connections*8);
                    // Spurs and paired bends use the unused tags below gravel and cobble.
                    g=roadShape[index];
                    // Wetness starts at 128. Dry road cells use the lower range for wider curves.
                    r=extraCurves[index];
                }
                if(type==CrownTerrain.Bridge){b=255;g=(byte)(connections*16);}
                if(yards[index])a=16;
                var art=decorations[index];if(art!=null)a=8;
                drawings[index]=new CrownTerrainDrawing(type,art?.SpriteKey??"Crown_Terrain_Plain_Quiet",art?.QuarterTurns??0,connections);
                pixels[(map.Height-1-y)*map.Width+x]=new Color32(r,g,b,a);
            }
            var layout=new CrownTerrainLayout(map,drawings,pixels);
            try{layout.Factions=new CrownFactionTerrainLayout(map,catalog);layout.BuildingRoads=new CrownBuildingRoadLayout(map,catalog,layout.Factions);layout.Forests=new CrownForestLayout(map,layout.Factions);layout.Meadows=new CrownForestLayout(map,layout.Factions,true);return layout;}
            catch{layout.Dispose();throw;}
        }
        private static byte[] RoadShapeTags(CrownTerrain[] terrain,bool[] occupied,int width,int height,out byte[] extraCurves)
        {
            const int bothTurnSides=4;
            var tags=new byte[terrain.Length];
            var curves=new byte[terrain.Length];
            extraCurves=curves;
            var degree=new byte[terrain.Length];
            var anchored=new bool[terrain.Length];
            var passes=new System.Collections.Generic.List<(int junction,int tip,int length)>();
            bool InBounds(int x,int y)=>x>=0 && x<width && y>=0 && y<height;
            bool IsRoad(int index)=>index>=0 && !occupied[index] && terrain[index]==CrownTerrain.Road;
            int Neighbor(int index,int side)
            {
                int x=index%width+(side==0?-1:side==1?1:0);
                int y=index/width+(side==2?-1:side==3?1:0);
                return InBounds(x,y)?y*width+x:-1;
            }
            bool HasRoad(int x,int y)=>InBounds(x,y) && IsRoad(y*width+x);
            int Continue(int index,int previous)
            {
                for(int side=0;side<4;side++)
                {
                    int neighbor=Neighbor(index,side);
                    if(neighbor!=previous && IsRoad(neighbor))return neighbor;
                }
                return -1;
            }
            for(int index=0;index<terrain.Length;index++)
            {
                if(!IsRoad(index))continue;
                int x=index%width,y=index/width;
                for(int side=0;side<4;side++)
                {
                    int next=Neighbor(index,side);
                    if(IsRoad(next))degree[index]++;
                    if(next<0 || occupied[next] || terrain[next]==CrownTerrain.Bridge)anchored[index]=true;
                }
                // A parallel lane remains part of the broad road even if it ends locally.
                for(int dy=-1;dy<=1;dy+=2)for(int dx=-1;dx<=1;dx+=2)
                    if(HasRoad(x+dx,y) && HasRoad(x,y+dy) && HasRoad(x+dx,y+dy))anchored[index]=true;
            }
            for(int tip=0;tip<degree.Length;tip++)
            {
                if(degree[tip]!=1 || anchored[tip])continue;
                int previous=tip,current=Continue(tip,-1),length=1;
                while(current>=0 && !anchored[current] && degree[current]==2)
                {int next=Continue(current,previous);previous=current;current=next;length++;}
                if(current>=0 && !anchored[current] && degree[current]>2)passes.Add((current,tip,length));
            }
            passes.Sort((a,b)=>a.length!=b.length?a.length.CompareTo(b.length):a.tip.CompareTo(b.tip));
            var remaining=(byte[])degree.Clone();
            foreach(var pass in passes)
            {
                // Preserve two main approaches at each junction.
                if(remaining[pass.junction]<=2)continue;
                remaining[pass.junction]--;
                int previous=-1,current=pass.tip;
                while(current!=pass.junction)
                {tags[current]|=1;int next=Continue(current,previous);previous=current;current=next;}
            }
            for(int index=0;index<degree.Length;index++)
            {
                int pair=PairedSide(index);
                if(pair>=0)tags[index]|=(byte)((pair+1)*4);
            }
            // First reserve the spans between opposed turns. A single broad bend
            // can extend into the remaining straight approaches.
            for(int index=0;index<degree.Length;index++)
            {
                if(!CanExtend(index))continue;
                for(int side=1;side<=3;side+=2)
                {
                    int current=Neighbor(index,side);
                    if(!CanExtend(current))continue;
                    int positivePerpendicular=side==1?2:1;
                    int incoming=Continue(index,current);
                    int entrySide=incoming==Neighbor(index,positivePerpendicular)?positivePerpendicular:positivePerpendicular^1;
                    if(incoming!=Neighbor(index,entrySide))continue;
                    int previous=index;
                    for(int span=1;span<=3 && CanExtend(current) && tags[current]==tags[index];span++)
                    {
                        int outgoing=Continue(current,previous),straight=Neighbor(current,side);
                        if(outgoing==straight){previous=current;current=straight;continue;}
                        if(span>=2 && outgoing==Neighbor(current,entrySide^1))
                        {
                            int entryBit=entrySide==positivePerpendicular?4:0;
                            int stride=side==1?1:width;
                            for(int step=0;step<=span;step++)
                                curves[index+step*stride]=(byte)(1+side+entryBit+8*step+32*(span-2));
                        }
                        break;
                    }
                    if(curves[index]!=0)break;
                }
            }
            for(int index=0;index<degree.Length;index++)
            {
                if(!CanExtend(index))continue;
                int xSide=IsRoad(Neighbor(index,0))?0:1,ySide=IsRoad(Neighbor(index,2))?2:3;
                int xApproach=Neighbor(index,xSide),yApproach=Neighbor(index,ySide);
                if(!IsRoad(xApproach) || !IsRoad(yApproach))continue;
                bool extendX=StraightApproach(index,xApproach,xSide),extendY=StraightApproach(index,yApproach,ySide);
                int quadrant=(xSide==1?1:0)+(ySide==2?2:0);
                if(extendX && extendY)
                {
                    int corner=65+quadrant;
                    curves[index]=(byte)corner;
                    curves[xApproach]=(byte)(corner+4);
                    curves[yApproach]=(byte)(corner+8);
                }
                else if(extendX || extendY)
                {
                    // Keep the tangent on the protected side at the corner face.
                    int corner=77+quadrant+(extendY?8:0);
                    curves[index]=(byte)corner;
                    curves[extendX?xApproach:yApproach]=(byte)(corner+4);
                }
            }
            return tags;

            bool CanExtend(int index)=>index>=0 && !anchored[index] && degree[index]==2 && tags[index]<4 && curves[index]==0;
            bool StraightApproach(int corner,int approach,int side)
                =>CanExtend(approach) && tags[approach]==tags[corner] && Continue(approach,corner)==Neighbor(approach,side);

            int PairedSide(int index)
            {
                if(degree[index]!=2 || anchored[index])return -1;
                int mate=-1;
                for(int side=0;side<4;side++)
                {
                    int other=Neighbor(index,side);
                    if(!IsRoad(other) || degree[other]!=2 || anchored[other] || ((tags[index]^tags[other])&1)!=0)continue;
                    int from=Continue(index,other),to=Continue(other,index);
                    bool perpendicular=side<2?from%width==index%width:from/width==index/width;
                    if(!perpendicular || from-index!=other-to)continue;
                    if(mate>=0)return bothTurnSides;
                    mate=side;
                }
                return mate;
            }
        }
        internal static bool Wet(CrownTerrain type)=>type==CrownTerrain.Water || type==CrownTerrain.Shoal || type==CrownTerrain.Bridge;
        internal static float Hash(int x,int y,uint salt)
        {
            unchecked{uint value=(uint)x*374761393u+(uint)y*668265263u+salt*2246822519u;value=(value^(value>>13))*1274126177u;value^=value>>16;return (value&0x00ffffffu)/16777216f;}
        }
    }
}

