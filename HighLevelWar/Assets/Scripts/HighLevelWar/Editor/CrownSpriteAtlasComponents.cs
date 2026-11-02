using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    /// <summary>Extracts authored subjects from packed sheets without scaling their anatomy.</summary>
    public static class CrownSpriteAtlasComponents
    {
        /// <summary>Keep fixed illustration pixels identical; copy only explicitly authored changing regions.</summary>
        public static string LockBackground(string[] paths,string referencePath,Vector2[] boundary)
        {
            if(EditorApplication.isPlaying || paths==null || paths.Length==0 || boundary==null || boundary.Length<3)
                throw new ArgumentException("Idle Editor, frames and an explicit changing polygon required");
            foreach(var point in boundary)
                if(!float.IsFinite(point.x) || !float.IsFinite(point.y) || point.x<0 || point.y<0 || point.x>1 || point.y>1)
                    throw new ArgumentException("Changing polygon outside source canvas");
            var reference=new Texture2D(2,2,TextureFormat.RGBA32,false);var encoded=new byte[paths.Length][];
            try
            {
                if(!reference.LoadImage(File.ReadAllBytes(CrownAnimationResolutionAssets.SourcePath(Path.GetFileNameWithoutExtension(referencePath)))))
                    throw new IOException("Cannot decode fixed reference");
                var fixedPixels=reference.GetPixels32();int width=reference.width,height=reference.height;
                var changing=new bool[width*height];
                for(int y=0;y<height;y++)for(int x=0;x<width;x++)
                {
                    var point=new Vector2((x+.5f)/width,(y+.5f)/height);bool inside=false;
                    for(int a=0,b=boundary.Length-1;a<boundary.Length;b=a++)
                        if((boundary[a].y>point.y)!=(boundary[b].y>point.y) && point.x<(boundary[b].x-boundary[a].x)*(point.y-boundary[a].y)/(boundary[b].y-boundary[a].y)+boundary[a].x)inside=!inside;
                    changing[y*width+x]=inside;
                }
                for(int i=0;i<paths.Length;i++)
                {
                    string path=paths[i].Replace('\\','/');
                    if(!path.StartsWith("Assets/Resources/Crown/Art/",StringComparison.Ordinal) || path.Contains("..") || !path.EndsWith(".png",StringComparison.OrdinalIgnoreCase))
                        throw new ArgumentException("Invalid registered source path");
                    var source=new Texture2D(2,2,TextureFormat.RGBA32,false);
                    try
                    {
                        if(!source.LoadImage(File.ReadAllBytes(CrownAnimationResolutionAssets.SourcePath(Path.GetFileNameWithoutExtension(path)))))throw new IOException("Cannot decode "+path);
                        if(source.width!=width || source.height!=height)throw new ArgumentException("Register matching canvases first");
                        var pixels=source.GetPixels32();
                        for(int pixel=0;pixel<pixels.Length;pixel++)if(!changing[pixel])pixels[pixel]=fixedPixels[pixel];
                        source.SetPixels32(pixels);source.Apply();encoded[i]=source.EncodeToPNG();
                    }
                    finally{UnityEngine.Object.DestroyImmediate(source);}
                }
                for(int i=0;i<paths.Length;i++){File.WriteAllBytes(paths[i],encoded[i]);CrownAnimationResolutionAssets.ImportSprite(paths[i]);}
                return "Locked fixed background across "+paths.Length+" complete frames; polygon vertices="+boundary.Length;
            }
            finally{UnityEngine.Object.DestroyImmediate(reference);}
        }

        /// <summary>Translate authored frames onto one fixed landmark; never scale individual subjects.</summary>
        public static string Register(string[] paths, Vector2Int[] landmarks, int padding=32, bool replace=false)
        {
            if(EditorApplication.isPlaying || paths==null || landmarks==null || paths.Length==0 || paths.Length!=landmarks.Length || padding<4)
                throw new ArgumentException("Idle Editor, explicit matching landmarks and padding are required.");
            paths=(string[])paths.Clone();
            var textures=new List<Texture2D>();
            var originals=new List<byte[]>();
            var unique=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                int left=0,right=0,above=0,below=0;
                for(int i=0;i<paths.Length;i++)
                {
                    string path=paths[i]?.Replace('\\','/');
                    if(path==null || !path.StartsWith("Assets/Resources/Crown/Art/",StringComparison.Ordinal) || path.Contains("..") || !path.EndsWith(".png",StringComparison.OrdinalIgnoreCase))
                        throw new ArgumentException("Invalid registration image path");
                    paths[i]=path;
                    if(!unique.Add(path))throw new ArgumentException("Repeated registration image: "+path);
                    var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);textures.Add(texture);
                    // Registered runtime images may already be ground-baked or downsampled.
                    // Always edit the existing full original, never capture a derivative as a new mother.
                    var bytes=File.ReadAllBytes(CrownAnimationResolutionAssets.SourcePath(Path.GetFileNameWithoutExtension(path)));
                    originals.Add(bytes);
                    if(!texture.LoadImage(bytes))throw new IOException("Invalid source frame: "+path);
                    var anchor=landmarks[i];
                    if(anchor.x<0 || anchor.y<0 || anchor.x>=texture.width || anchor.y>=texture.height)throw new ArgumentException("Landmark outside frame: "+path);
                    var pixels=texture.GetPixels32();
                    for(int y=0;y<texture.height;y++)for(int x=0;x<texture.width;x++)
                        if(pixels[y*texture.width+x].a>0)
                        {left=Math.Max(left,anchor.x-x);right=Math.Max(right,x-anchor.x);below=Math.Max(below,anchor.y-y);above=Math.Max(above,y-anchor.y);}
                }
                int canvas=Mathf.CeilToInt(Math.Max(left+right+1+padding*2,above+below+1+padding*2)/4f)*4;
                int anchorX=padding+left,anchorY=padding+below;
                var encoded=new byte[paths.Length][];
                for(int i=0;i<paths.Length;i++)
                {
                    var texture=textures[i];var source=texture.GetPixels32();var target=new Color32[canvas*canvas];
                    int dx=anchorX-landmarks[i].x,dy=anchorY-landmarks[i].y;
                    for(int y=0;y<texture.height;y++)for(int x=0;x<texture.width;x++)
                    {
                        var pixel=source[y*texture.width+x];if(pixel.a==0)continue;
                        int tx=x+dx,ty=y+dy;
                        if(tx<0||ty<0||tx>=canvas||ty>=canvas)throw new InvalidOperationException("Registration would clip a foreground pixel");
                        target[ty*canvas+tx]=pixel;
                    }
                    var output=new Texture2D(canvas,canvas,TextureFormat.RGBA32,false);
                    try{output.SetPixels32(target);output.Apply();encoded[i]=output.EncodeToPNG();}
                    finally{UnityEngine.Object.DestroyImmediate(output);}
                }
                // All input and clipping checks complete before any frame is replaced.
                for(int i=0;i<paths.Length;i++)
                    if(!replace && !originals[i].SequenceEqual(encoded[i]))throw new IOException("Registration requires explicit source replacement: "+paths[i]);
                int changed=0;
                for(int i=0;i<paths.Length;i++)
                {
                    if(originals[i].SequenceEqual(encoded[i]))continue; // Leave a valid baked runtime untouched on a no-op.
                    File.WriteAllBytes(paths[i],encoded[i]);CrownAnimationResolutionAssets.ImportSprite(paths[i]);changed++;
                }
                return "registered="+paths.Length+" changed="+changed+" canvas="+canvas+" landmark="+anchorX+","+anchorY+" no scaling; no clipped alpha pixels";
            }
            finally{foreach(var texture in textures)UnityEngine.Object.DestroyImmediate(texture);}
        }

        private sealed class Island
        {
            public int Id,Area,Left=int.MaxValue,Bottom=int.MaxValue,Right,Top;
            public float CenterX=>(Left+Right)*.5f;
            public float CenterY=>(Bottom+Top)*.5f;
            public void Add(int x,int y){Area++;Left=Math.Min(Left,x);Right=Math.Max(Right,x);Bottom=Math.Min(Bottom,y);Top=Math.Max(Top,y);}
        }

        public static string Extract(string source,string destinationFolder,string prefix,int columns,int rows,int padding=32,bool replace=false)
        {
            if(EditorApplication.isPlaying || columns<1 || rows<1 || padding<4)throw new ArgumentException("Idle Editor and a valid layout are required.");
            destinationFolder=destinationFolder.Replace('\\','/').TrimEnd('/');
            if(!destinationFolder.StartsWith("Assets/Resources/Crown/Art/",StringComparison.Ordinal) || destinationFolder.Contains("..") ||
                string.IsNullOrWhiteSpace(prefix) || Path.GetFileName(prefix)!=prefix)throw new ArgumentException("Invalid art output path.");
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                if(!texture.LoadImage(File.ReadAllBytes(source)))throw new IOException("Invalid source: "+source);
                int width=texture.width,height=texture.height,count=columns*rows;
                var pixels=texture.GetPixels32();var labels=new int[pixels.Length];
                var queue=new int[pixels.Length];var islands=new List<Island>();
                for(int index=0;index<pixels.Length;index++)
                {
                    if(labels[index]!=0 || pixels[index].a<128)continue;
                    var island=new Island{Id=islands.Count+1};islands.Add(island);
                    int head=0,tail=1;queue[0]=index;labels[index]=island.Id;
                    while(head<tail)
                    {
                        int current=queue[head++],x=current%width,y=current/width;island.Add(x,y);
                        if(x>0)Visit(current-1);if(x+1<width)Visit(current+1);
                        if(y>0)Visit(current-width);if(y+1<height)Visit(current+width);
                    }
                    void Visit(int next)
                    {
                        if(labels[next]!=0 || pixels[next].a<128)return;
                        labels[next]=island.Id;queue[tail++]=next;
                    }
                }
                var bodies=islands.OrderByDescending(i=>i.Area).Take(count).OrderByDescending(i=>i.CenterY).ToArray();
                if(bodies.Length!=count || bodies.Any(i=>i.Area<300))throw new InvalidOperationException("Could not identify all authored subjects.");
                var ordered=new Island[count];
                for(int row=0;row<rows;row++)
                {
                    var line=bodies.Skip(row*columns).Take(columns).OrderBy(i=>i.CenterX).ToArray();
                    Array.Copy(line,0,ordered,row*columns,columns);
                }
                var owner=new int[islands.Count+1];for(int i=0;i<owner.Length;i++)owner[i]=-1;
                for(int i=0;i<count;i++)owner[ordered[i].Id]=i;
                // Disconnected dropped equipment belongs to the nearest full subject, not to a grid cut.
                foreach(var island in islands)
                {
                    if(owner[island.Id]>=0 || island.Area<12)continue;
                    double best=double.MaxValue;int selected=-1;
                    for(int i=0;i<count;i++)
                    {
                        var body=ordered[i];
                        int dx=Math.Max(0,Math.Max(body.Left-island.Right,island.Left-body.Right));
                        int dy=Math.Max(0,Math.Max(body.Bottom-island.Top,island.Bottom-body.Top));
                        double distance=(double)dx*dx+(double)dy*dy+.001*((island.CenterX-body.CenterX)*(island.CenterX-body.CenterX)+(island.CenterY-body.CenterY)*(island.CenterY-body.CenterY));
                        if(distance<best){best=distance;selected=i;}
                    }
                    if(best<Math.Max(width/(float)columns,height/(float)rows)*Math.Max(width/(float)columns,height/(float)rows)*.36)
                        owner[island.Id]=selected;
                }
                // Grow only a three-pixel fringe to retain antialiasing, without joining subjects through transparent RGB matte.
                var fringe=(int[])labels.Clone();
                for(int step=0;step<3;step++)
                {
                    var next=(int[])fringe.Clone();
                    for(int index=0;index<fringe.Length;index++)
                    {
                        if(fringe[index]!=0 || pixels[index].a==0)continue;
                        int x=index%width,y=index/width,label=0;
                        if(x>0)label=fringe[index-1];if(label==0 && x+1<width)label=fringe[index+1];
                        if(label==0 && y>0)label=fringe[index-width];if(label==0 && y+1<height)label=fringe[index+width];
                        if(label>0 && owner[label]>=0)next[index]=label;
                    }
                    fringe=next;
                }
                var floor=new int[rows];for(int r=0;r<rows;r++)floor[r]=int.MaxValue;
                int above=0;float side=0;
                foreach(var island in islands)
                {
                    int frame=owner[island.Id];if(frame<0)continue;
                    int row=frame/columns;floor[row]=Math.Min(floor[row],island.Bottom);
                }
                foreach(var island in islands)
                {
                    int frame=owner[island.Id];if(frame<0)continue;
                    float center=(frame%columns+.5f)*width/columns;
                    side=Math.Max(side,Math.Max(center-island.Left,island.Right-center));
                    above=Math.Max(above,island.Top-floor[frame/columns]+1);
                }
                int canvas=Mathf.CeilToInt(Math.Max(side*2+padding*2,above+padding*2)/4)*4;
                var frames=new Color32[count][];for(int i=0;i<count;i++)frames[i]=new Color32[canvas*canvas];
                var offsetX=new int[count];
                // Round the translation once. Rounding x + a half-pixel offset per
                // sample uses ties-to-even and collapses neighbouring source columns.
                for(int i=0;i<count;i++)offsetX[i]=Mathf.RoundToInt(canvas*.5f-(i%columns+.5f)*width/columns);
                int clipped=0;
                for(int index=0;index<pixels.Length;index++)
                {
                    int label=fringe[index];if(label==0 || owner[label]<0)continue;
                    int frame=owner[label],x=index%width,y=index/width;
                    int targetX=x+offsetX[frame];
                    int targetY=y-floor[frame/columns]+padding;
                    if(targetX<0 || targetX>=canvas || targetY<0 || targetY>=canvas){if(pixels[index].a>16)clipped++;continue;}
                    frames[frame][targetY*canvas+targetX]=pixels[index];
                }
                if(clipped>0)throw new InvalidOperationException("Extraction would clip "+clipped+" foreground pixels.");
                var outputBytes=new byte[count][];
                for(int i=0;i<count;i++)
                {
                    var output=new Texture2D(canvas,canvas,TextureFormat.RGBA32,false);
                    try{output.SetPixels32(frames[i]);output.Apply();outputBytes[i]=output.EncodeToPNG();}
                    finally{UnityEngine.Object.DestroyImmediate(output);}
                    string path=destinationFolder+"/"+prefix+"_"+(i+1).ToString("00")+".png";
                    if(File.Exists(path) && !replace && !File.ReadAllBytes(path).SequenceEqual(outputBytes[i]))throw new IOException("Refusing to replace existing frame: "+path);
                }
                Directory.CreateDirectory(destinationFolder);
                for(int i=0;i<count;i++)
                {
                    string path=destinationFolder+"/"+prefix+"_"+(i+1).ToString("00")+".png";
                    File.WriteAllBytes(path,outputBytes[i]);CrownAnimationResolutionAssets.ImportSprite(path);
                }
                return "frames="+count+" canvas="+canvas+" fixed-column-centers; per-row-floor="+string.Join(",",floor)+" no scaling; core-areas="+string.Join(",",ordered.Select(i=>i.Area));
            }
            finally{UnityEngine.Object.DestroyImmediate(texture);}
        }
    }
}
