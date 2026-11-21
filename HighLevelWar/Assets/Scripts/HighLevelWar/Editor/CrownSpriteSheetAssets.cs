using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    /// <summary>Pixel-only uniform atlas extraction. Does not author animation parameters.</summary>
    public static class CrownSpriteSheetAssets
    {
        public static string Extract(string source,string destinationFolder,string prefix,int columns,int rows,int padding=32,bool replace=false,byte alphaFloor=0)
        {
            if(EditorApplication.isPlaying || columns<1 || rows<1 || padding<0 || alphaFloor==255)
                throw new ArgumentException("Idle Edit Mode and a positive uniform grid are required.");
            const string allowed="Assets/Resources/Crown/Art/";
            destinationFolder=destinationFolder.Replace('\\','/').TrimEnd('/');
            if(!destinationFolder.StartsWith(allowed,StringComparison.Ordinal) || destinationFolder.Contains("..") ||
                string.IsNullOrWhiteSpace(prefix) || Path.GetFileName(prefix)!=prefix)
                throw new ArgumentException("A Crown art output folder and a filename prefix are required.");
            var input=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                if(!input.LoadImage(File.ReadAllBytes(source)))throw new IOException("Invalid source image: "+source);
                int width=Mathf.CeilToInt(input.width/(float)columns),height=Mathf.CeilToInt(input.height/(float)rows);
                var sourcePixels=input.GetPixels32();var borders=new List<string>();
                Directory.CreateDirectory(destinationFolder);
                for(int index=0;index<columns*rows;index++)
                {
                    int column=index%columns,row=rows-1-index/columns;
                    int left=Mathf.RoundToInt(column*input.width/(float)columns),bottom=Mathf.RoundToInt(row*input.height/(float)rows);
                    int cropWidth=Mathf.RoundToInt((column+1)*input.width/(float)columns)-left;
                    int cropHeight=Mathf.RoundToInt((row+1)*input.height/(float)rows)-bottom;
                    var pixels=new Color32[(width+padding*2)*(height+padding*2)];
                    bool edge=false;
                    for(int y=0;y<cropHeight;y++)for(int x=0;x<cropWidth;x++)
                    {
                        var value=sourcePixels[(bottom+y)*input.width+left+x];
                        // Remove low-alpha matte residue during extraction, preserving the original sheet.
                        if(alphaFloor>0)value.a=(byte)(Math.Max(0,value.a-alphaFloor)*255/(255-alphaFloor));
                        pixels[(y+padding)*(width+padding*2)+x+padding]=value;
                        if(value.a>16 && (x==0 || y==0 || x==cropWidth-1 || y==cropHeight-1))edge=true;
                    }
                    string path=destinationFolder+"/"+prefix+"_"+(index+1).ToString("00")+".png";
                    var output=new Texture2D(width+padding*2,height+padding*2,TextureFormat.RGBA32,false);
                    bool imported=false;
                    try
                    {
                        output.SetPixels32(pixels);output.Apply();var png=output.EncodeToPNG();
                        string original=CrownAnimationResolutionAssets.OriginalPath(path);
                        if(File.Exists(path) && !replace)
                        {
                            imported=File.Exists(original) && File.ReadAllBytes(original).SequenceEqual(png);
                            if(!imported && !File.ReadAllBytes(path).SequenceEqual(png))
                                throw new IOException("Refusing to replace a different existing frame: "+path);
                        }
                        if(!imported)File.WriteAllBytes(path,png);
                    }
                    finally{UnityEngine.Object.DestroyImmediate(output);}
                    if(!imported)CrownAnimationResolutionAssets.ImportSprite(path);
                    if(edge)borders.Add((index+1).ToString("00"));
                }
                return "frames="+(columns*rows)+" canvas="+(width+padding*2)+"x"+(height+padding*2)+" source-edge-alpha>16="+string.Join(",",borders);
            }
            finally{UnityEngine.Object.DestroyImmediate(input);}
        }
    }
}
