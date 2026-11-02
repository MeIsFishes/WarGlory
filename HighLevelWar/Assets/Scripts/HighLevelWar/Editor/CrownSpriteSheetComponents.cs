using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    /// <summary>Lossless pixel extraction for subjects extending across nominal atlas cells. Never authors animation parameters.</summary>
    public static class CrownSpriteSheetComponents
    {
        [Serializable] private sealed class Part
        {
            public int Id,Frame,Pixels,Left,Bottom,Right,Top;
            public bool SourceEdge;
        }
        [Serializable] private sealed class Audit
        {
            public string Source;
            public string Status="segmented";
            public int Width,Height,CanvasWidth,CanvasHeight,SourcePixels,OutputPixels,ExcludedPixels;
            public int[] SelectedFrames;
            public List<Part> Parts=new();
        }

        // Overrides use stable bottom-up component scan IDs: "12=5;19=6" assigns parts to one-based frames.
        public static string Extract(string source,string destinationFolder,string prefix,int columns,int rows,
            int padding=96,bool replace=false,string overrides="",string auditPath=null,int coreAlpha=128,string onlyFrames=null)
        {
            if(EditorApplication.isPlaying || columns<1 || rows<1 || padding<0 || coreAlpha<1 || coreAlpha>254)
                throw new ArgumentException("Idle Edit Mode, positive grid dimensions and nonnegative padding required.");
            destinationFolder=destinationFolder.Replace('\\','/').TrimEnd('/');
            if(!destinationFolder.StartsWith("Assets/Resources/Crown/Art/",StringComparison.Ordinal) ||
                destinationFolder.Contains("..") || string.IsNullOrWhiteSpace(prefix) || Path.GetFileName(prefix)!=prefix)
                throw new ArgumentException("A Crown art destination and filename prefix are required.");
            if(auditPath!=null && (!auditPath.Replace('\\','/').StartsWith("AutoDoc/Temp/",StringComparison.Ordinal) || auditPath.Contains("..")))
                throw new ArgumentException("Pixel audit must remain under AutoDoc/Temp.");
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                if(!texture.LoadImage(File.ReadAllBytes(source)))throw new IOException("Invalid source: "+source);
                int width=texture.width,height=texture.height,count=checked(columns*rows);
                var selected=new bool[count];
                if(string.IsNullOrWhiteSpace(onlyFrames))for(int i=0;i<count;i++)selected[i]=true;
                else foreach(string token in onlyFrames.Split(','))
                {
                    if(!int.TryParse(token,NumberStyles.Integer,CultureInfo.InvariantCulture,out int frame) || frame<1 || frame>count)
                        throw new ArgumentException("Invalid selected frame: "+token);
                    selected[frame-1]=true;
                }
                var pixels=texture.GetPixels32();var labels=new int[pixels.Length];var queue=new int[pixels.Length];
                var audit=new Audit{Source=source,Width=width,Height=height,
                    CanvasWidth=Mathf.CeilToInt(width/(float)columns)+padding*2,
                    CanvasHeight=Mathf.CeilToInt(height/(float)rows)+padding*2,
                    SelectedFrames=Enumerable.Range(1,count).Where(i=>selected[i-1]).ToArray()};
                for(int start=0;start<pixels.Length;start++)
                {
                    if(pixels[start].a<=coreAlpha || labels[start]!=0)continue;
                    var part=new Part{Id=audit.Parts.Count+1,Left=width,Bottom=height,Right=-1,Top=-1};
                    var votes=new int[count];int head=0,tail=1;queue[0]=start;labels[start]=part.Id;
                    while(head<tail)
                    {
                        int point=queue[head++],x=point%width,y=point/width;part.Pixels++;
                        part.Left=Math.Min(part.Left,x);part.Right=Math.Max(part.Right,x);
                        part.Bottom=Math.Min(part.Bottom,y);part.Top=Math.Max(part.Top,y);
                        if(pixels[point].a>16 && (x==0 || y==0 || x==width-1 || y==height-1))part.SourceEdge=true;
                        int frame=(rows-1-Math.Min(rows-1,y*rows/height))*columns+Math.Min(columns-1,x*columns/width);
                        votes[frame]++;
                        for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)
                        {
                            int nx=x+dx,ny=y+dy;
                            if(nx<0 || ny<0 || nx>=width || ny>=height)continue;
                            int next=ny*width+nx;
                            if(labels[next]!=0 || pixels[next].a<=coreAlpha)continue;
                            labels[next]=part.Id;queue[tail++]=next;
                        }
                    }
                    int best=0;for(int i=1;i<count;i++)if(votes[i]>votes[best])best=i;
                    part.Frame=best+1;audit.SourcePixels+=part.Pixels;audit.Parts.Add(part);
                }
                // Faint antialias/matte pixels must not join two otherwise separate subjects.
                // Keep every original soft pixel, attaching to the closest opaque core or its nominal cell.
                var looseParts=new int[count];
                for(int point=0;point<pixels.Length;point++)
                {
                    if(pixels[point].a==0 || labels[point]!=0)continue;
                    int x=point%width,y=point/width,bestLabel=0,bestDistance=int.MaxValue;
                    for(int dy=-4;dy<=4;dy++)for(int dx=-4;dx<=4;dx++)
                    {
                        int nx=x+dx,ny=y+dy,distance=dx*dx+dy*dy;
                        if(nx<0 || ny<0 || nx>=width || ny>=height || distance>=bestDistance)continue;
                        int next=ny*width+nx;
                        if(pixels[next].a<=coreAlpha || labels[next]==0)continue;
                        bestLabel=labels[next];bestDistance=distance;
                    }
                    if(bestLabel==0)
                    {
                        int frame=(rows-1-Math.Min(rows-1,y*rows/height))*columns+Math.Min(columns-1,x*columns/width);
                        if(looseParts[frame]==0)
                        {
                            var loose=new Part{Id=audit.Parts.Count+1,Frame=frame+1,Left=width,Bottom=height,Right=-1,Top=-1};
                            audit.Parts.Add(loose);looseParts[frame]=loose.Id;
                        }
                        bestLabel=looseParts[frame];
                    }
                    labels[point]=bestLabel;var part=audit.Parts[bestLabel-1];part.Pixels++;audit.SourcePixels++;
                    part.Left=Math.Min(part.Left,x);part.Right=Math.Max(part.Right,x);
                    part.Bottom=Math.Min(part.Bottom,y);part.Top=Math.Max(part.Top,y);
                    if(pixels[point].a>16 && (x==0 || y==0 || x==width-1 || y==height-1))part.SourceEdge=true;
                }
                foreach(string token in (overrides??"").Split(new[]{';'},StringSplitOptions.RemoveEmptyEntries))
                {
                    var pair=token.Split('=');
                    if(pair.Length!=2 || !int.TryParse(pair[0],NumberStyles.Integer,CultureInfo.InvariantCulture,out int id) ||
                        !int.TryParse(pair[1],NumberStyles.Integer,CultureInfo.InvariantCulture,out int frame) ||
                        id<1 || id>audit.Parts.Count || frame<1 || frame>count)throw new ArgumentException("Invalid component assignment: "+token);
                    audit.Parts[id-1].Frame=frame;
                }
                if(auditPath!=null){Directory.CreateDirectory(Path.GetDirectoryName(auditPath));File.WriteAllText(auditPath,JsonUtility.ToJson(audit,true));}
                var outputs=new Color32[count][];var outputCounts=new int[count];
                for(int i=0;i<count;i++)outputs[i]=new Color32[audit.CanvasWidth*audit.CanvasHeight];
                for(int point=0;point<pixels.Length;point++)
                {
                    if(labels[point]==0)continue;
                    int frame=audit.Parts[labels[point]-1].Frame-1;
                    if(!selected[frame]){audit.ExcludedPixels++;continue;}
                    int left=Mathf.RoundToInt(frame%columns*width/(float)columns);
                    int bottom=Mathf.RoundToInt((rows-1-frame/columns)*height/(float)rows);
                    int x=point%width-left+padding,y=point/width-bottom+padding;
                    if(x<0 || y<0 || x>=audit.CanvasWidth || y>=audit.CanvasHeight)
                        throw new InvalidOperationException("Component "+labels[point]+" exceeds the shared canvas; inspect assignment or increase common padding.");
                    outputs[frame][y*audit.CanvasWidth+x]=pixels[point];outputCounts[frame]++;audit.OutputPixels++;
                }
                if(Enumerable.Range(0,count).Any(i=>selected[i] && outputCounts[i]<1000) || audit.SourcePixels!=audit.OutputPixels+audit.ExcludedPixels)
                    throw new InvalidOperationException("Empty frame or incomplete pixel extraction; inspect connected subjects and assignments.");
                Directory.CreateDirectory(destinationFolder);
                // Validate every output before changing any existing file.
                var encoded=new byte[count][];
                for(int i=0;i<count;i++)
                {
                    if(!selected[i])continue;
                    var frame=new Texture2D(audit.CanvasWidth,audit.CanvasHeight,TextureFormat.RGBA32,false);
                    try{frame.SetPixels32(outputs[i]);frame.Apply();encoded[i]=frame.EncodeToPNG();}
                    finally{UnityEngine.Object.DestroyImmediate(frame);}
                    string path=destinationFolder+"/"+prefix+"_"+(i+1).ToString("00")+".png";
                    string original=CrownAnimationResolutionAssets.OriginalPath(path);
                    if(File.Exists(path) && !replace && !File.ReadAllBytes(File.Exists(original)?original:path).SequenceEqual(encoded[i]))
                        throw new IOException("Refusing to replace a different existing frame: "+path);
                }
                for(int i=0;i<count;i++)
                {
                    if(!selected[i])continue;
                    string path=destinationFolder+"/"+prefix+"_"+(i+1).ToString("00")+".png";
                    string original=CrownAnimationResolutionAssets.OriginalPath(path);
                    if(File.Exists(original) && File.ReadAllBytes(original).SequenceEqual(encoded[i]))continue;
                    File.WriteAllBytes(path,encoded[i]);CrownAnimationResolutionAssets.ImportSprite(path);
                }
                audit.Status=audit.ExcludedPixels==0?"extracted":"extracted-selection";
                if(auditPath!=null)File.WriteAllText(auditPath,JsonUtility.ToJson(audit,true));
                return "frames="+audit.SelectedFrames.Length+"/"+count+" canvas="+audit.CanvasWidth+"x"+audit.CanvasHeight+
                    " sourcePixels="+audit.SourcePixels+" outputPixels="+audit.OutputPixels+" excludedPixels="+audit.ExcludedPixels+
                    " sourceEdgeFrames="+string.Join(",",audit.Parts.Where(p=>p.SourceEdge && selected[p.Frame-1]).Select(p=>p.Frame).Distinct().OrderBy(i=>i));
            }
            finally{UnityEngine.Object.DestroyImmediate(texture);}
        }
    }
}
