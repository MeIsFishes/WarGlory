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
        public RenderTexture Surface {get;private set;}
        private int surfaceRevision=-1;
        private int factionRevision=-1;
        private RenderTexture transitionSource;
        public bool HasAuthoredDecoration {get;}
        public int BakeCount {get;private set;}
        internal CrownTerrainLayout(int width,int height,CrownTerrainDrawing[] drawings,Color32[] pixels)
        {
            Width=width;Height=height;cells=drawings;
            foreach(var drawing in drawings)if(drawing.SpriteKey!="Crown_Terrain_Plain_Quiet"){HasAuthoredDecoration=true;break;}
            Topology=new Texture2D(width,height,TextureFormat.RGBA32,false,true)
            {name="Crown adapted terrain",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
            Topology.SetPixels32(pixels);Topology.Apply(false,false);
        }
        public CrownTerrainDrawing At(CrownCell cell)=>cells[cell.Y*Width+cell.X];
        public void Bind(Material material)
        {
            if(Topology==null)throw new ObjectDisposedException(nameof(CrownTerrainLayout));
            CrownTerrainAdapter.ValidateMaterial(material);
            material.SetTexture("_BuildingRoads",BuildingRoads?.Texture??Texture2D.blackTexture);
            material.SetTexture("_WetCells",Topology);material.SetVector("_MapSize",new Vector4(Width,Height,0,0));
            material.SetFloat("_UseBakedSurface",0);
            Factions?.Bind(material);
            Forests?.Prepare(material);
        }
        // Topology is immutable. Architecture roads and observed faction influence
        // invalidate this GPU cache only when their derived revisions change.
        public void PrepareSurface(Material material)
        {
            if(Topology==null)throw new ObjectDisposedException(nameof(CrownTerrainLayout));
            // Authored per-cell sprites and rotations require the original compositing
            // order. Keep that path rather than baking them as an unrelated white texel.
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
            Topology=null;BuildingRoads?.Dispose();BuildingRoads=null;Forests?.Dispose();Forests=null;Factions?.Dispose();Factions=null;
            if(Surface!=null){Surface.Release();if(Application.isPlaying)UnityEngine.Object.Destroy(Surface);else UnityEngine.Object.DestroyImmediate(Surface);}
            Surface=null;surfaceRevision=-1;
            if(transitionSource!=null)RenderTexture.ReleaseTemporary(transitionSource);
            transitionSource=null;
        }
    }

    /// <summary>Type-only map to deterministic drawing recipe; never consumes battle RNG.</summary>
    public static class CrownTerrainAdapter
    {
        private static readonly string[] TextureProperties={"_GroundTex","_WaterTex","_ShoalTex","_BridgeTex",
            "_RoadDirtTex","_RoadGravelTex","_RoadCobbleTex","_DetailTex","_RockTex","_ShoreTex"};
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
            var decorations=new CrownTerrainArt[count];var yards=new bool[count];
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
                yards[index]=enabled && (types[index]==CrownTerrain.Plain || types[index]==CrownTerrain.Road);
            }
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
                uint salt=(uint)(map.Width+map.Height*257);
                byte r=(byte)(type==CrownTerrain.Shoal?192:Wet(type)?255:0),g=0,b=0,a=0;
                if(type==CrownTerrain.Forest)
                {
                    g=224;
                }
                if(type==CrownTerrain.Hill || type==CrownTerrain.Mountain)
                    g=(byte)((type==CrownTerrain.Hill?128:64)+(Hash(x,y,salt+809)>.5f?2:1)*8);
                if(type==CrownTerrain.Road)b=(byte)(8+connections*8);
                if(type==CrownTerrain.Bridge){b=255;g=(byte)(connections*16);}
                if(type==CrownTerrain.Plain && !yards[index] && decorations[index]==null)
                {
                    // Rock clusters are sparse local minima: an eight-neighbour exclusion
                    // guarantees even diagonal meadow cells cannot both receive stones.
                    float rank=Hash(x,y,salt+137);
                    bool stone=rank<.065f;
                    for(int dy=-1;dy<=1 && stone;dy++)for(int dx=-1;dx<=1 && stone;dx++)
                    {
                        if(dx==0 && dy==0)continue;
                        int nx=x+dx,ny=y+dy;if(nx<0 || ny<0 || nx>=map.Width || ny>=map.Height)continue;
                        int other=ny*map.Width+nx;
                        if(types[other]!=CrownTerrain.Plain || yards[other] || decorations[other]!=null)continue;
                        float next=Hash(nx,ny,salt+137);
                        if(next<rank || next==rank && other<index)stone=false;
                    }
                    if(stone)a=153;
                    else if(Hash(x,y,salt+997)<.17f)a=204;

                }
                if(yards[index])a=16;
                var art=decorations[index];if(art!=null)a=8;
                drawings[index]=new CrownTerrainDrawing(type,art?.SpriteKey??"Crown_Terrain_Plain_Quiet",art?.QuarterTurns??0,connections);
                pixels[(map.Height-1-y)*map.Width+x]=new Color32(r,g,b,a);
            }
            var layout=new CrownTerrainLayout(map.Width,map.Height,drawings,pixels);
            try{layout.BuildingRoads=new CrownBuildingRoadLayout(map,catalog);layout.Factions=new CrownFactionTerrainLayout(map,catalog);layout.Forests=new CrownForestLayout(map,layout.Factions);return layout;}
            catch{layout.Dispose();throw;}
        }
        private static bool Wet(CrownTerrain type)=>type==CrownTerrain.Water || type==CrownTerrain.Shoal || type==CrownTerrain.Bridge;
        internal static float Hash(int x,int y,uint salt)
        {
            unchecked{uint value=(uint)x*374761393u+(uint)y*668265263u+salt*2246822519u;value=(value^(value>>13))*1274126177u;value^=value>>16;return (value&0x00ffffffu)/16777216f;}
        }
    }
}

