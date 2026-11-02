using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using BbxCommon;
using UnityEngine;
using Unity.Profiling;

namespace HighLevelWar
{
    /// <summary>Small, deterministic map diagram, independent of battle materials and unit assets.</summary>
    public sealed class CrownSetupMapPreview : IDisposable
    {
        // Increment when diagram drawing changes, so existing user caches are regenerated.
        private const int CacheVersion=1;
        private static readonly ProfilerMarker RenderMarker=new("CrownSetup.Preview.Render");
        private readonly string cacheDirectory;
        private string renderedKey;
        private Texture2D texture;
        private Color32[] buffer;
        private int width,height;
        private float cell;
        public Sprite Sprite { get; private set; }
        private static readonly Color32 Grass=new(126,157,57,255), Road=new(213,189,125,255);

        public CrownSetupMapPreview(string cacheDirectory=null)=>this.cacheDirectory=cacheDirectory;

        public Sprite Render(CrownMapDefinition map)
        {
            using var sample=RenderMarker.Auto();
            if(map==null || map.Width<=0 || map.Height<=0)throw new ArgumentException("Invalid preview dimensions");
            float scale=Mathf.Min(32f,1024f/Mathf.Max(map.Width,map.Height));
            int w=Mathf.Max(1,Mathf.RoundToInt(map.Width*scale)),h=Mathf.Max(1,Mathf.RoundToInt(map.Height*scale));
            string content=CrownMapCacheStorage.ContentFingerprint(map);
            string key=Hash(CacheVersion+"\n"+content);
            if(renderedKey==key && Sprite!=null)return Sprite;
            string prefix="preview-"+content.Substring(0,32)+"-",path=null;
            try
            {
                path=Path.Combine(cacheDirectory??CrownMapCacheStorage.DirectoryForContent(content),prefix+"v"+CacheVersion+".png");
                if(TryLoad(path,w,h)){renderedKey=key;return Sprite;}
                // Read-only compatibility with the original flat thumbnail cache.
                string legacyName=Hash(map.Id??"").Substring(0,32)+"-"+Hash(CacheVersion+"\n"+JsonUtility.ToJson(map))+".png";
                if(cacheDirectory==null && TryLoad(Path.Combine(CrownUserFiles.Root,"Cache","SetupPreviews",legacyName),w,h))
                {SaveCache(path,prefix);renderedKey=key;return Sprite;}
            }
            catch(Exception error) when(error is IOException || error is UnauthorizedAccessException || error is UnityException)
            { /* A disposable cache must never prevent map selection. */ }
            if(texture==null || width!=w || height!=h)
            {
                Dispose();width=w;height=h;buffer=new Color32[w*h];
                texture=new Texture2D(w,h,TextureFormat.RGBA32,false){name="Crown setup map diagram",hideFlags=HideFlags.DontSave,wrapMode=TextureWrapMode.Clamp};
                Sprite=UnityEngine.Sprite.Create(texture,new Rect(0,0,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
                Sprite.hideFlags=HideFlags.DontSave;
            }
            buffer??=new Color32[w*h];
            cell=scale;
            var types=new CrownTerrain[map.Width*map.Height];
            var occupied=new bool[types.Length];
            foreach(var entry in map.Terrain)if(entry!=null && map.InBounds(entry.Cell))types[entry.Cell.Y*map.Width+entry.Cell.X]=entry.Terrain;
            foreach(var building in map.Buildings)
            {
                if(map.InBounds(building.Anchor))occupied[building.Anchor.Y*map.Width+building.Anchor.X]=true;
                foreach(var member in building.Members)if(map.InBounds(member))occupied[member.Y*map.Width+member.X]=true;
            }
            bool Connects(int x,int y)=>x>=0 && y>=0 && x<map.Width && y<map.Height &&
                (types[y*map.Width+x]==CrownTerrain.Road || types[y*map.Width+x]==CrownTerrain.Bridge || occupied[y*map.Width+x]);
            for(int i=0;i<buffer.Length;i++)buffer[i]=Grass;
            // Read the same authored cells as battle; missing entries are plain grass.
            for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
            {
                var terrain=types[y*map.Width+x];
                Color32 ground=terrain==CrownTerrain.Water?new Color32(91,147,169,255):
                    terrain==CrownTerrain.Shoal?new Color32(154,181,165,255):Grass;
                Box(x,y,1,1,ground);
                // Small painted flecks are cheap diagram detail, not battle texture sampling.
                if(terrain==CrownTerrain.Plain)
                {
                    for(int n=0;n<3;n++)
                    {
                        float fx=((x*17+y*29+n*31)%83)/100f+.08f,fy=((x*37+y*11+n*19)%79)/100f+.10f;
                        Box(x+fx,y+fy,.035f,.07f,new Color32(146,169,74,255));
                    }
                }
                Box(x,y,1,.025f,new Color32((byte)(ground.r*.975f),(byte)(ground.g*.975f),(byte)(ground.b*.975f),255));
                Box(x,y,.025f,1,new Color32((byte)(ground.r*.975f),(byte)(ground.g*.975f),(byte)(ground.b*.975f),255));
                if(terrain==CrownTerrain.Road || terrain==CrownTerrain.Bridge)
                {
                    bool left=Connects(x-1,y),right=Connects(x+1,y),up=Connects(x,y-1),down=Connects(x,y+1);
                    float x0=left?0:.22f,x1=right?1:.78f,y0=up?0:.22f,y1=down?1:.78f;
                    Box(x+x0,y+y0,x1-x0,y1-y0,Road);
                    // Rail only the outside of the combined bridge, never the shared lane edge.
                    if(terrain==CrownTerrain.Bridge)
                    {
                        var rail=new Color32(107,82,53,255);
                        if(!left)Box(x+x0,y+y0,.05f,y1-y0,rail);
                        if(!right)Box(x+x1-.05f,y+y0,.05f,y1-y0,rail);
                        if(!up)Box(x+x0,y+y0,x1-x0,.05f,rail);
                        if(!down)Box(x+x0,y+y1-.05f,x1-x0,.05f,rail);
                    }
                }
                else if(terrain==CrownTerrain.Forest)
                {
                    Tree(x+.30f,y+.59f,.67f);Tree(x+.72f,y+.62f,.62f);Tree(x+.51f,y+.91f,.78f);
                }
                else if(terrain==CrownTerrain.Hill || terrain==CrownTerrain.Mountain)
                {
                    Ellipse(x+.53f,y+.79f,.39f,.13f,new Color32(102,125,52,255));
                    Triangle(x+.12f,y+.74f,x+.35f,y+.21f,x+.76f,y+.79f,new Color32(137,144,128,255));
                    Triangle(x+.35f,y+.21f,x+.62f,y+.17f,x+.76f,y+.79f,new Color32(182,186,164,255));
                    Triangle(x+.62f,y+.17f,x+.92f,y+.68f,x+.76f,y+.79f,new Color32(101,111,104,255));
                    Triangle(x+.17f,y+.69f,x+.35f,y+.21f,x+.38f,y+.67f,new Color32(161,169,150,255));
                    if(terrain==CrownTerrain.Mountain)Triangle(x+.35f,y+.35f,x+.55f,y+.12f,x+.71f,y+.34f,new Color32(224,225,203,255));
                }
            }
            foreach(var b in map.Buildings)
            {
                Village(b);
            }
            texture.SetPixels32(buffer);texture.Apply(false,false);renderedKey=key;
            if(path!=null)SaveCache(path,prefix);
            return Sprite;
        }

        private bool TryLoad(string path,int w,int h)
        {
            if(!File.Exists(path))return false;
            // A diagram never exceeds 1024 square pixels; reject implausible files before decoding.
            if(new FileInfo(path).Length>8*1024*1024)return false;
            byte[] bytes=File.ReadAllBytes(path);
            if(bytes.Length<24 || bytes[0]!=137 || bytes[1]!=80 || bytes[2]!=78 || bytes[3]!=71 ||
                bytes[4]!=13 || bytes[5]!=10 || bytes[6]!=26 || bytes[7]!=10 ||
                ReadDimension(16)!=w || ReadDimension(20)!=h)return false;
            var loaded=new Texture2D(2,2,TextureFormat.RGBA32,false)
                {name="Crown setup map diagram",hideFlags=HideFlags.DontSave,wrapMode=TextureWrapMode.Clamp};
            try
            {
                if(!loaded.LoadImage(bytes) || loaded.width!=w || loaded.height!=h)return false;
                Dispose();width=w;height=h;texture=loaded;
                Sprite=UnityEngine.Sprite.Create(texture,new Rect(0,0,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
                Sprite.hideFlags=HideFlags.DontSave;
                loaded=null;
                return true;
            }
            finally{Destroy(loaded);}
            int ReadDimension(int start)=>(bytes[start]<<24)|(bytes[start+1]<<16)|(bytes[start+2]<<8)|bytes[start+3];
        }

        private void SaveCache(string path,string prefix)
        {
            string temporary=Path.Combine(Path.GetDirectoryName(path),Guid.NewGuid().ToString("N")+".tmp");
            try
            {
                FileApi.CreateAbsoluteDirectory(path);
                File.WriteAllBytes(temporary,texture.EncodeToPNG());
                if(File.Exists(path))File.Replace(temporary,path,null);else File.Move(temporary,path);
                // Keep one completed version per map; never discard the previous cache before writing succeeds.
                foreach(string old in Directory.EnumerateFiles(Path.GetDirectoryName(path),prefix+"*.png",SearchOption.TopDirectoryOnly))
                    if(!string.Equals(old,path,StringComparison.OrdinalIgnoreCase))File.Delete(old);
            }
            catch(Exception error) when(error is IOException || error is UnauthorizedAccessException || error is UnityException)
            { /* Keep the rendered preview when caching is unavailable. */ }
            finally
            {
                try{if(File.Exists(temporary))File.Delete(temporary);}
                catch(Exception error) when(error is IOException || error is UnauthorizedAccessException){}
            }
        }

        private static string Hash(string value)
        {
            using var sha=SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-","").ToLowerInvariant();
        }
        private void Village(CrownBuildingDefinition building)
        {
            var footprint=new HashSet<CrownCell>(building.Members){building.Anchor};
            int minX=building.Anchor.X,maxX=minX,minY=building.Anchor.Y,maxY=minY;
            foreach(var p in footprint)
            {
                minX=Mathf.Min(minX,p.X);maxX=Mathf.Max(maxX,p.X);
                minY=Mathf.Min(minY,p.Y);maxY=Mathf.Max(maxY,p.Y);
            }
            float ratio=Mathf.Clamp((float)(maxX-minX+1)/(maxY-minY+1),.65f,1.7f);
            float w=Mathf.Sqrt(footprint.Count*ratio)*.64f,h=Mathf.Sqrt(footprint.Count/ratio)*.64f;
            float x=(minX+maxX+1)*.5f,y=(minY+maxY+1)*.5f;
            // One composed village vignette, scaled by area, never traced along grid edges.
            Ellipse(x,y+h*.27f,w*.72f,h*.52f,new Color32(153,163,81,255));
            Ellipse(x-w*.12f,y+h*.35f,w*.56f,h*.34f,new Color32(185,173,112,255));
            Ellipse(x+w*.39f,y+h*.45f,w*.27f,h*.20f,new Color32(175,169,100,255));
            bool spawn=building.Headquarters || building.SpawnPoint;
            if(footprint.Count>=6)
            {
                // Large-village variant: separate side cottages and a taller central hall.
                // Scale each building uniformly; only the composition follows map proportions.
                float size=Mathf.Min(w/1.65f,h/1.25f);
                House(x-w*.47f,y+h*.16f,size*.72f,size*.72f,spawn);
                House(x+w*.47f,y+h*.16f,size*.72f,size*.72f,spawn);
                House(x,y-h*.14f,size,size,spawn);
            }
            else
            {
                // Preserve the original small-village illustration.
                Box(x+w*.14f,y+h*.06f,w*.46f,h*.42f,new Color32(198,181,133,255));
                Triangle(x+w*.08f,y+h*.08f,x+w*.21f,y-h*.22f,x+w*.66f,y+h*.08f,new Color32(135,98,51,255));
                Triangle(x+w*.14f,y+h*.05f,x+w*.23f,y-h*.17f,x+w*.58f,y+h*.05f,new Color32(188,143,74,255));
                Box(x+w*.38f,y+h*.20f,w*.12f,h*.17f,new Color32(91,100,84,255));
                House(x-w*.16f,y-h*.10f,w*.78f,h*.79f,spawn);
            }
            // Courtyard well and short broken fence give a village reading at thumbnail size.
            Ellipse(x+w*.39f,y+h*.53f,w*.13f,h*.10f,new Color32(106,108,87,255));
            Ellipse(x+w*.39f,y+h*.49f,w*.13f,h*.10f,new Color32(207,203,171,255));
            Ellipse(x+w*.39f,y+h*.49f,w*.075f,h*.055f,new Color32(89,104,99,255));
            Box(x-w*.53f,y+h*.63f,w*.49f,h*.035f,new Color32(136,113,65,255));
            for(int post=0;post<3;post++)Box(x-w*(.53f-post*.22f),y+h*.57f,w*.035f,h*.15f,new Color32(114,99,58,255));
        }
        private void Tree(float x,float y,float size)
        {
            Ellipse(x+size*.07f,y+size*.06f,size*.34f,size*.13f,new Color32(93,119,46,255));
            Box(x-.035f,y-.12f,.07f,.23f,new Color32(102,78,45,255));
            for(int tier=0;tier<3;tier++)
            {
                float top=y-size*(.92f-tier*.18f),bottom=y-size*(.37f-tier*.17f),half=size*(.19f+tier*.065f);
                Triangle(x-half,bottom,x,top,x+half,bottom,new Color32(38,80,48,255));
                Triangle(x-half*.85f,bottom-.035f,x,top+.025f,x+.02f,bottom-.035f,new Color32((byte)(80-tier*5),(byte)(127-tier*6),61,255));
                Triangle(x+.02f,bottom-.025f,x,top+.025f,x+half*.80f,bottom-.025f,new Color32(52,102,53,255));
            }
        }
        private void House(float x,float y,float w,float h,bool spawn)
        {
            Ellipse(x+.07f*w,y+.59f*h,.65f*w,.16f*h,new Color32(123,122,74,255));
            Box(x+.24f*w,y-.52f*h,.13f*w,.35f*h,new Color32(153,139,106,255));
            Box(x+.22f*w,y-.55f*h,.17f*w,.07f*h,new Color32(91,85,67,255));
            Box(x-.51f*w,y-.08f*h,1.02f*w,.70f*h,new Color32(79,65,43,255));
            Box(x-.45f*w,y-.06f*h,.9f*w,.62f*h,new Color32(229,213,166,255));
            Triangle(x-.64f*w,y-.05f*h,x,y-.68f*h,x+.64f*w,y-.05f*h,new Color32(85,60,34,255));
            Triangle(x-.52f*w,y-.10f*h,x,y-.60f*h,x+.52f*w,y-.10f*h,spawn?new Color32(143,80,48,255):new Color32(174,130,65,255));
            Box(x+.22f*w,y-.06f*h,.23f*w,.62f*h,new Color32(201,181,133,255));
            Triangle(x-.46f*w,y-.13f*h,x,y-.54f*h,x+.01f*w,y-.13f*h,new Color32(194,153,85,255));
            for(int tile=0;tile<3;tile++)Box(x-(.34f-tile*.09f)*w,y-(.18f+tile*.11f)*h,(.68f-tile*.18f)*w,.022f*h,new Color32(128,91,49,255));
            Box(x-.53f*w,y-.07f*h,1.06f*w,.065f*h,new Color32(112,78,41,255));
            Box(x-.15f*w,y+.55f*h,.3f*w,.08f*h,new Color32(186,171,130,255));
            Box(x-.11f*w,y+.20f*h,.22f*w,.36f*h,new Color32(83,66,43,255));
            Box(x-.35f*w,y+.13f*h,.16f*w,.18f*h,new Color32(101,128,126,255));
            Box(x+.2f*w,y+.13f*h,.16f*w,.18f*h,new Color32(101,128,126,255));
        }
        private void Ellipse(float x,float y,float rx,float ry,Color32 color)
        {
            int minX=Mathf.Max(0,Mathf.FloorToInt((x-rx)*cell)),maxX=Mathf.Min(width-1,Mathf.CeilToInt((x+rx)*cell));
            int minY=Mathf.Max(0,Mathf.FloorToInt((y-ry)*cell)),maxY=Mathf.Min(height-1,Mathf.CeilToInt((y+ry)*cell));
            for(int py=minY;py<=maxY;py++)for(int px=minX;px<=maxX;px++)
            {
                float dx=((px+.5f)/cell-x)/rx,dy=((py+.5f)/cell-y)/ry;
                if(dx*dx+dy*dy<=1)buffer[(height-1-py)*width+px]=color;
            }
        }
        private void Box(float x,float y,float w,float h,Color32 color)
        {
            int minX=Mathf.Max(0,Mathf.RoundToInt(x*cell)),maxX=Mathf.Min(width,Mathf.RoundToInt((x+w)*cell));
            int minY=Mathf.Max(0,Mathf.RoundToInt(y*cell)),maxY=Mathf.Min(height,Mathf.RoundToInt((y+h)*cell));
            for(int py=minY;py<maxY;py++)for(int px=minX;px<maxX;px++)buffer[(height-1-py)*width+px]=color;
        }
        private void Triangle(float ax,float ay,float bx,float by,float cx,float cy,Color32 color)
        {
            int minX=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(ax,Mathf.Min(bx,cx))*cell)),maxX=Mathf.Min(width-1,Mathf.CeilToInt(Mathf.Max(ax,Mathf.Max(bx,cx))*cell));
            int minY=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(ay,Mathf.Min(by,cy))*cell)),maxY=Mathf.Min(height-1,Mathf.CeilToInt(Mathf.Max(ay,Mathf.Max(by,cy))*cell));
            for(int y=minY;y<=maxY;y++)for(int x=minX;x<=maxX;x++)
            {
                float px=(x+.5f)/cell,py=(y+.5f)/cell;
                float a=(bx-ax)*(py-ay)-(by-ay)*(px-ax),b=(cx-bx)*(py-by)-(cy-by)*(px-bx),c=(ax-cx)*(py-cy)-(ay-cy)*(px-cx);
                if((a>=0 && b>=0 && c>=0)||(a<=0 && b<=0 && c<=0))buffer[(height-1-y)*width+x]=color;
            }
        }
        public void Dispose()
        {
            Destroy(Sprite);Destroy(texture);Sprite=null;texture=null;buffer=null;renderedKey=null;
        }
        private static void Destroy(UnityEngine.Object value)
        {
            if(value==null)return;
            if(Application.isPlaying)UnityEngine.Object.Destroy(value);else UnityEngine.Object.DestroyImmediate(value);
        }
    }
}
