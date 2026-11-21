using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    /// <summary>Registers an artist-redrawn bitmap to an unchanged reference region, then composites pixels only.</summary>
    public static class CrownSpriteRepairAssets
    {
        // Pixel-space inputs for offline image composition, never serialized to animation assets.
        // Coordinates are bottom-left, rotation is counterclockwise, Scale is uniform.
        public sealed class PixelLayer
        {
            public string Source;
            public Vector2 Pivot,Position;
            public float Scale=1,Angle;
            public bool MirrorX;
            public Vector2[] ClipPolygon;
            public Vector2[][] CutoutPolygons;
            public Vector2[][] CutoutProtectionPolygons;
        }

        /// <summary>Composites existing painted or rendered layers on a fixed canvas, retaining source alpha.</summary>
        public static string ComposeLayers(string output,int width,int height,params PixelLayer[] layers)
        {
            if(EditorApplication.isPlaying || width<1 || height<1 || width>8192 || height>8192 ||
                layers==null || layers.Length==0 || layers.Length>64)
                throw new ArgumentException("Edit Mode, a bounded canvas and nonempty layers required.");
            output=output.Replace('\\','/');
            if(!output.StartsWith("ArtSources/",StringComparison.Ordinal) || output.Contains("..") || Path.GetExtension(output)!=".png")
                throw new ArgumentException("Composed candidates must stay under ArtSources as PNG.");
            bool Finite(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
            foreach(var layer in layers)
            {
                if(layer==null || string.IsNullOrWhiteSpace(layer.Source) || !File.Exists(layer.Source) ||
                    !Finite(layer.Scale) || layer.Scale<=0 || !Finite(layer.Angle) ||
                    !Finite(layer.Pivot.x) || !Finite(layer.Pivot.y) || !Finite(layer.Position.x) || !Finite(layer.Position.y))
                    throw new ArgumentException("Valid source and finite layer registration required.");
                foreach(var set in new[]{layer.CutoutPolygons,layer.CutoutProtectionPolygons})if(set!=null)
                {
                    foreach(var polygon in set)
                    {
                        if(polygon==null || polygon.Length<3 || polygon.Length>256)throw new ArgumentException("Invalid cutout polygon.");
                        foreach(var point in polygon)if(!Finite(point.x)||!Finite(point.y))throw new ArgumentException("Nonfinite cutout point.");
                    }
                }
                if(layer.ClipPolygon!=null)
                {
                    if(layer.ClipPolygon.Length<3 || layer.ClipPolygon.Length>256)throw new ArgumentException("Invalid layer clip polygon.");
                    foreach(var point in layer.ClipPolygon)if(!Finite(point.x)||!Finite(point.y))throw new ArgumentException("Nonfinite clip point.");
                }
            }
            var canvas=new Color[checked(width*height)];
            var textures=new Dictionary<string,Texture2D>(StringComparer.OrdinalIgnoreCase);
            var pixels=new Dictionary<string,Color32[]>(StringComparer.OrdinalIgnoreCase);
            var sourceBounds=new Dictionary<string,Rect>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach(var layer in layers)
                {
                    if(!textures.TryGetValue(layer.Source,out var texture))
                    {
                        texture=new Texture2D(2,2,TextureFormat.RGBA32,false);textures.Add(layer.Source,texture);
                        if(!texture.LoadImage(File.ReadAllBytes(layer.Source)))throw new IOException("Invalid layer PNG: "+layer.Source);
                        var raw=texture.GetPixels32();pixels.Add(layer.Source,raw);
                        int alphaLeft=texture.width,alphaBottom=texture.height,alphaRight=-1,alphaTop=-1;
                        for(int y=0;y<texture.height;y++)for(int x=0;x<texture.width;x++)if(raw[y*texture.width+x].a!=0)
                        {alphaLeft=Math.Min(alphaLeft,x);alphaBottom=Math.Min(alphaBottom,y);alphaRight=Math.Max(alphaRight,x);alphaTop=Math.Max(alphaTop,y);}
                        sourceBounds.Add(layer.Source,alphaRight<0?new Rect():new Rect(alphaLeft-1,alphaBottom-1,alphaRight-alphaLeft+3,alphaTop-alphaBottom+3));
                    }
                    var source=pixels[layer.Source];float radians=layer.Angle*Mathf.Deg2Rad,c=Mathf.Cos(radians),s=Mathf.Sin(radians);
                    var bounds=sourceBounds[layer.Source];
                    var boundary=layer.ClipPolygon??new[]{new Vector2(bounds.xMin,bounds.yMin),new Vector2(bounds.xMax,bounds.yMin),new Vector2(bounds.xMax,bounds.yMax),new Vector2(bounds.xMin,bounds.yMax)};
                    float minX=width,minY=height,maxX=0,maxY=0;
                    foreach(var point in boundary)
                    {
                        float bx=point.x-layer.Pivot.x,by=point.y-layer.Pivot.y;
                        if(layer.MirrorX)bx=-bx;
                        float tx=layer.Position.x+layer.Scale*(c*bx-s*by),ty=layer.Position.y+layer.Scale*(s*bx+c*by);
                        minX=Mathf.Min(minX,tx);minY=Mathf.Min(minY,ty);maxX=Mathf.Max(maxX,tx);maxY=Mathf.Max(maxY,ty);
                    }
                    int startX=Mathf.Clamp(Mathf.FloorToInt(minX)-2,0,width),endX=Mathf.Clamp(Mathf.CeilToInt(maxX)+2,0,width);
                    int startY=Mathf.Clamp(Mathf.FloorToInt(minY)-2,0,height),endY=Mathf.Clamp(Mathf.CeilToInt(maxY)+2,0,height);
                    for(int y=startY;y<endY;y++)for(int x=startX;x<endX;x++)
                    {
                        float dx=(x+.5f-layer.Position.x)/layer.Scale,dy=(y+.5f-layer.Position.y)/layer.Scale;
                        float sx=c*dx+s*dy+layer.Pivot.x,sy=-s*dx+c*dy+layer.Pivot.y;
                        if(layer.MirrorX)sx=2*layer.Pivot.x-sx;
                        if(sx<-.5f || sy<-.5f || sx>=texture.width+.5f || sy>=texture.height+.5f || !Inside(layer.ClipPolygon,sx,sy))continue;
                        bool cut=false;
                        if(layer.CutoutPolygons!=null)foreach(var polygon in layer.CutoutPolygons)if(Inside(polygon,sx,sy)){cut=true;break;}
                        if(cut && layer.CutoutProtectionPolygons!=null)foreach(var polygon in layer.CutoutProtectionPolygons)if(Inside(polygon,sx,sy)){cut=false;break;}
                        if(cut)continue;
                        Color foreground=PremultipliedSample(source,texture.width,texture.height,sx,sy);
                        int at=y*width+x;canvas[at]=foreground+canvas[at]*(1-foreground.a);
                    }
                }
                var result=new Texture2D(width,height,TextureFormat.RGBA32,false);
                try
                {
                    for(int i=0;i<canvas.Length;i++)
                    {
                        var color=canvas[i];if(color.a>0){color.r/=color.a;color.g/=color.a;color.b/=color.a;}
                        canvas[i]=color;
                    }
                    result.SetPixels(canvas);result.Apply();Directory.CreateDirectory(Path.GetDirectoryName(output));
                    File.WriteAllBytes(output,result.EncodeToPNG());
                }
                finally{UnityEngine.Object.DestroyImmediate(result);}
                return output+": "+width+"x"+height+", "+layers.Length+" layers";
            }
            finally{foreach(var texture in textures.Values)UnityEngine.Object.DestroyImmediate(texture);}
        }

        private static bool Inside(Vector2[] polygon,float x,float y)
        {
            if(polygon==null)return true;
            bool inside=false;
            for(int i=0,j=polygon.Length-1;i<polygon.Length;j=i++)
            {
                var a=polygon[i];var b=polygon[j];
                if((a.y>y)!=(b.y>y) && x<(b.x-a.x)*(y-a.y)/(b.y-a.y)+a.x)inside=!inside;
            }
            return inside;
        }

        private static Color PremultipliedSample(Color32[] pixels,int width,int height,float x,float y)
        {
            float px=x-.5f,py=y-.5f;int ix=Mathf.FloorToInt(px),iy=Mathf.FloorToInt(py);
            Color At(int sx,int sy)
            {
                if(sx<0 || sy<0 || sx>=width || sy>=height)return Color.clear;
                Color color=pixels[sy*width+sx];color.r*=color.a;color.g*=color.a;color.b*=color.a;return color;
            }
            return Color.Lerp(Color.Lerp(At(ix,iy),At(ix+1,iy),px-ix),
                Color.Lerp(At(ix,iy+1),At(ix+1,iy+1),px-ix),py-iy);
        }

        [Serializable] private sealed class Evidence
        {
            public string Baseline, Candidate, Output;
            public Rect FitRegion, PatchRegion;
            public float Scale, X, Y;
            public double Loss;
            public int Width, Height, ChangedPixels;
        }

        // Coordinates use normalized, bottom-left image space. This tool never edits animation assets.
        public static string Compose(string baseline, string candidate, string output, Rect fitRegion, Rect patchRegion, int padding=0)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required.");
            output=output.Replace('\\','/');
            if(!output.StartsWith("ArtSources/",StringComparison.Ordinal) || output.Contains(".."))
                throw new ArgumentException("Repair candidates must stay outside Assets under ArtSources.");
            if(padding<0 || padding>1024 || fitRegion.width<=0 || fitRegion.height<=0 || patchRegion.width<=0 || patchRegion.height<=0)
                throw new ArgumentException("Non-empty normalized regions required.");
            var a=new Texture2D(2,2,TextureFormat.RGBA32,false);
            var b=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                if(!a.LoadImage(File.ReadAllBytes(baseline)) || !b.LoadImage(File.ReadAllBytes(candidate)))
                    throw new IOException("Invalid repair input PNG.");
                var ap=a.GetPixels32();var bp=b.GetPixels32();
                var positions=new List<Vector2>();var samples=new List<Color32>();
                int step=Math.Max(5,Math.Min(a.width,a.height)/64);
                for(int y=Mathf.Max(0,Mathf.FloorToInt(fitRegion.yMin*a.height));y<Mathf.Min(a.height,fitRegion.yMax*a.height);y+=step)
                for(int x=Mathf.Max(0,Mathf.FloorToInt(fitRegion.xMin*a.width));x<Mathf.Min(a.width,fitRegion.xMax*a.width);x+=step)
                {positions.Add(new Vector2((x+.5f)/a.width,(y+.5f)/a.height));samples.Add(ap[y*a.width+x]);}
                float scale=1,offsetX=0,offsetY=0;double best=double.MaxValue;
                float scaleStep=.1f,translationStep=.05f;
                for(int round=0;round<5;round++)
                {
                    float centerScale=scale,centerX=offsetX,centerY=offsetY;int radius=round==0?6:2;
                    for(int ds=-radius;ds<=radius;ds++)for(int dx=-radius;dx<=radius;dx++)for(int dy=-radius;dy<=radius;dy++)
                    {
                        float s=centerScale+ds*scaleStep,tx=centerX+dx*translationStep,ty=centerY+dy*translationStep;
                        if(s<.4f || s>2f)continue;
                        double loss=0;
                        for(int i=0;i<positions.Count;i++)
                        {
                            Vector2 uv=positions[i];Color32 p=samples[i];
                            float u=uv.x*s+tx,v=uv.y*s+ty;
                            Color32 c=u<0 || v<0 || u>=1 || v>=1?default:bp[(int)(v*b.height)*b.width+(int)(u*b.width)];
                            float da=(p.a-c.a)/255f,dr=(p.r*p.a-c.r*c.a)/65025f,
                                dg=(p.g*p.a-c.g*c.a)/65025f,db=(p.b*p.a-c.b*c.a)/65025f;
                            loss+=2*da*da+dr*dr+dg*dg+db*db;
                        }
                        if(loss>=best)continue;
                        best=loss;scale=s;offsetX=tx;offsetY=ty;
                    }
                    scaleStep/=4;translationStep/=4;
                }
                int outWidth=a.width+padding*2,outHeight=a.height+padding*2;
                var edited=new Color32[outWidth*outHeight];int changed=0;
                for(int y=0;y<a.height;y++)Array.Copy(ap,y*a.width,edited,(y+padding)*outWidth+padding,a.width);
                int minX=Mathf.Clamp(Mathf.FloorToInt(patchRegion.xMin*a.width),-padding,a.width+padding),
                    maxX=Mathf.Clamp(Mathf.CeilToInt(patchRegion.xMax*a.width),-padding,a.width+padding),
                    minY=Mathf.Clamp(Mathf.FloorToInt(patchRegion.yMin*a.height),-padding,a.height+padding),
                    maxY=Mathf.Clamp(Mathf.CeilToInt(patchRegion.yMax*a.height),-padding,a.height+padding);
                for(int y=minY;y<maxY;y++)for(int x=minX;x<maxX;x++)
                {
                    float edge=Mathf.Min(x-minX,maxX-1-x,y-minY,maxY-1-y),weight=Mathf.Clamp01(edge/4f);
                    int destination=(y+padding)*outWidth+x+padding;var original=edited[destination];
                    var next=(Color32)Color.Lerp((Color)original,Sample(bp,b.width,b.height,
                        ((x+.5f)/a.width)*scale+offsetX,((y+.5f)/a.height)*scale+offsetY),weight);
                    if(!next.Equals(original))changed++;
                    edited[destination]=next;
                }
                var composed=new Texture2D(outWidth,outHeight,TextureFormat.RGBA32,false);
                try{composed.SetPixels32(edited);composed.Apply();Directory.CreateDirectory(Path.GetDirectoryName(output));
                    File.WriteAllBytes(output,composed.EncodeToPNG());}
                finally{UnityEngine.Object.DestroyImmediate(composed);}
                var evidence=new Evidence{Baseline=baseline,Candidate=candidate,Output=output,FitRegion=fitRegion,
                    PatchRegion=patchRegion,Scale=scale,X=offsetX,Y=offsetY,Loss=best/positions.Count,
                    Width=outWidth,Height=outHeight,ChangedPixels=changed};
                string result=JsonUtility.ToJson(evidence,true);File.WriteAllText(output+".json",result);return result;
            }
            finally{UnityEngine.Object.DestroyImmediate(a);UnityEngine.Object.DestroyImmediate(b);}
        }

        private static Color Sample(Color32[] pixels,int width,int height,float u,float v)
        {
            if(u<0 || v<0 || u>=1 || v>=1)return Color.clear;
            float px=u*width-.5f,py=v*height-.5f;int x=Mathf.FloorToInt(px),y=Mathf.FloorToInt(py);
            int x0=Mathf.Clamp(x,0,width-1),x1=Mathf.Clamp(x+1,0,width-1),
                y0=Mathf.Clamp(y,0,height-1),y1=Mathf.Clamp(y+1,0,height-1);
            return Color.Lerp(Color.Lerp(pixels[y0*width+x0],pixels[y0*width+x1],px-x),
                Color.Lerp(pixels[y1*width+x0],pixels[y1*width+x1],px-x),py-y);
        }

        /// <summary>Adds a black silhouette behind a source PNG without changing its canvas or opaque pixels.</summary>
        public static string Outline(string source,string output,int radius=2)
        {
            if(EditorApplication.isPlaying || radius<1 || radius>16)
                throw new ArgumentException("Edit Mode and a bounded outline radius required.");
            output=output.Replace('\\','/');
            if(!output.StartsWith("ArtSources/",StringComparison.Ordinal) || output.Contains("..") || Path.GetExtension(output)!=".png")
                throw new ArgumentException("Outlined candidates must stay under ArtSources as PNG.");
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                if(!texture.LoadImage(File.ReadAllBytes(source)))throw new IOException("Invalid source PNG.");
                int width=texture.width,height=texture.height;var pixels=texture.GetPixels32();
                var result=(Color32[])pixels.Clone();
                for(int y=0;y<height;y++)for(int x=0;x<width;x++)
                {
                    int at=y*width+x;var pixel=pixels[at];if(pixel.a==255)continue;
                    int alpha=0;
                    for(int dy=-radius;dy<=radius;dy++)for(int dx=-radius;dx<=radius;dx++)
                    {
                        if(dx*dx+dy*dy>radius*radius)continue;
                        int nx=x+dx,ny=y+dy;if(nx<0||ny<0||nx>=width||ny>=height)continue;
                        alpha=Math.Max(alpha,pixels[ny*width+nx].a);
                    }
                    float a=pixel.a/255f,behind=alpha/255f*(1-a),combined=a+behind;
                    if(combined<=0)continue;
                    result[at]=new Color32((byte)Mathf.RoundToInt(pixel.r*a/combined),
                        (byte)Mathf.RoundToInt(pixel.g*a/combined),(byte)Mathf.RoundToInt(pixel.b*a/combined),
                        (byte)Mathf.RoundToInt(combined*255));
                }
                texture.SetPixels32(result);texture.Apply();Directory.CreateDirectory(Path.GetDirectoryName(output));
                File.WriteAllBytes(output,texture.EncodeToPNG());return output+": outline radius="+radius;
            }
            finally{UnityEngine.Object.DestroyImmediate(texture);}
        }

        /// <summary>Discards isolated extraction specks, preserving the exact RGBA values of retained subject pixels.</summary>
        public static string CleanSpecks(string source,string output,int minimumCorePixels=32)
        {
            if(EditorApplication.isPlaying || minimumCorePixels<1 || minimumCorePixels>256)
                throw new ArgumentException("Edit Mode and a small positive component threshold required.");
            output=output.Replace('\\','/');
            if(!output.StartsWith("ArtSources/",StringComparison.Ordinal) || output.Contains(".."))
                throw new ArgumentException("Cleaned candidates must stay under ArtSources.");
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                if(!texture.LoadImage(File.ReadAllBytes(source)))throw new IOException("Invalid source PNG.");
                int width=texture.width,height=texture.height;var pixels=texture.GetPixels32();
                var seen=new bool[pixels.Length];var keep=new bool[pixels.Length];var queue=new int[pixels.Length];
                int removed=0;
                for(int start=0;start<pixels.Length;start++)
                {
                    if(seen[start] || pixels[start].a<=16)continue;
                    int head=0,tail=1;seen[start]=true;queue[0]=start;
                    while(head<tail)
                    {
                        int at=queue[head++],x=at%width,y=at/width;
                        for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)
                        {
                            int nx=x+dx,ny=y+dy;if(nx<0 || ny<0 || nx>=width || ny>=height)continue;
                            int next=ny*width+nx;if(seen[next] || pixels[next].a<=16)continue;
                            seen[next]=true;queue[tail++]=next;
                        }
                    }
                    if(tail<minimumCorePixels)continue;
                    for(int i=0;i<tail;i++)keep[queue[i]]=true;
                }
                // Keep soft antialiasing and tiny details close to a retained opaque component.
                var originalKeep=(bool[])keep.Clone();
                for(int at=0;at<pixels.Length;at++)
                {
                    if(pixels[at].a==0 || keep[at])continue;
                    int x=at%width,y=at/width;bool near=false;
                    for(int dy=-4;dy<=4 && !near;dy++)for(int dx=-4;dx<=4;dx++)
                    {
                        int nx=x+dx,ny=y+dy;if(nx<0 || ny<0 || nx>=width || ny>=height)continue;
                        if(originalKeep[ny*width+nx]){near=true;break;}
                    }
                    if(near)continue;
                    pixels[at]=default;removed++;
                }
                texture.SetPixels32(pixels);texture.Apply();Directory.CreateDirectory(Path.GetDirectoryName(output));
                File.WriteAllBytes(output,texture.EncodeToPNG());
                return "pixels="+width+"x"+height+" removedSpeckPixels="+removed;
            }
            finally{UnityEngine.Object.DestroyImmediate(texture);}
        }
    }
}
