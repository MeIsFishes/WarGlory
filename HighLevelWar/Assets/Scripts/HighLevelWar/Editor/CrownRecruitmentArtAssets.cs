using System;
using System.IO;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    /// <summary>Imports the source artwork at the recruitment UI's actual display sizes.</summary>
    public static class CrownRecruitmentArtAssets
    {
        public static string ImportAvatars(string[] unitIds,int displaySize=68)
        {
            if(EditorApplication.isPlaying || EditorApplication.isCompiling || displaySize<1)
                throw new InvalidOperationException("Idle Edit Mode and positive display size required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            foreach(var id in unitIds)
            {
                var unit=DataApi.GetData<CrownUnitCsvData>(id)??throw new ArgumentException("Unknown unit: "+id);
                int size=Math.Max(displaySize,AvatarDisplaySize(unit));
                ImportImage("Crown/Art/Units/Avatars/"+unit.AvatarKey+".png",size,size,true,true);
            }
            ResourcesDictionaryBuilder.BuildResourcesDictionary();ResourceApi.EditorOperation.RefreshResourcesIndex();
            return unitIds.Length+" selected unit avatars imported at "+displaySize+" pixels";
        }
        public static string Import()
        {
            if(EditorApplication.isPlaying || EditorApplication.isCompiling)throw new InvalidOperationException("Idle Edit Mode required");
            ResourceApi.Initialize();
            using var scope=new CrownVerificationDataScope();
            int count=0;
            foreach(var unit in DataApi.GetEnumerator<CrownUnitCsvData>())
            {
                int size=AvatarDisplaySize(unit);
                ImportImage("Crown/Art/Units/Avatars/"+unit.AvatarKey+".png",size,size,true,true);
                count++;
            }
            foreach(var faction in DataApi.GetEnumerator<CrownFactionCsvData>())
                ImportImage("Crown/Art/UI/FactionBackdrops/"+faction.UnitBackdropKey+".png",264,330,false);
            ImportAvatarDyeMasks();
            ResourcesDictionaryBuilder.BuildResourcesDictionary();
            ResourceApi.EditorOperation.RefreshResourcesIndex();
            return count+" simplified unit avatars and 4 faction backdrops imported; hero recruitment portraits unchanged";
        }

        public static void ImportAvatarDyeMasks()
        {
            ImportImage("Crown/Art/UI/Crown_AvatarDyeMasks.png", 1088, 612, true);
        }

        private static int AvatarDisplaySize(CrownUnitCsvData unit)
        {
            foreach(var skill in DataApi.GetEnumerator<CrownSkillCsvData>())
                if(skill.IconKey==unit.AvatarKey)return (int)CrownSkillItemView.IconSize;
            return 68;
        }
        /// <summary>Reuses an existing transparent UI subject with an opaque icon background.</summary>
        public static void CompositeIconBackground(string subjectRelative,string iconRelative,Color background,int width,int height,bool pixelArt=true)
        {
            if(EditorApplication.isPlaying || width<1 || height<1 || background.a!=1)
                throw new InvalidOperationException("Idle Edit Mode, positive icon size and opaque background required");
            string source="ArtSources/General/Originals/"+subjectRelative,target="ArtSources/General/Originals/"+iconRelative;
            if(source==target)throw new ArgumentException("Keep transparent subject and opaque icon sources separate");
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                if(!texture.LoadImage(File.ReadAllBytes(source)))throw new IOException("Cannot load icon subject: "+source);
                var pixels=texture.GetPixels();
                for(int i=0;i<pixels.Length;i++)
                {
                    var color=pixels[i];float alpha=color.a;
                    pixels[i]=new Color(color.r*alpha+background.r*(1-alpha),color.g*alpha+background.g*(1-alpha),color.b*alpha+background.b*(1-alpha),1);
                }
                texture.SetPixels(pixels);texture.Apply();Directory.CreateDirectory(Path.GetDirectoryName(target));File.WriteAllBytes(target,texture.EncodeToPNG());
                ImportImage(iconRelative,width,height,pixelArt,preserveImporterSettings:AssetImporter.GetAtPath("Assets/Resources/"+iconRelative)!=null);
            }
            finally{UnityEngine.Object.DestroyImmediate(texture);}
        }
        public static void ImportImage(string relative,int width,int height,bool pixelArt,bool circularSafeArea=false,
            bool preserveImporterSettings=false,Color32? solidBackground=null)
        {
            string source="ArtSources/General/Originals/"+relative,path="Assets/Resources/"+relative;
            if(preserveImporterSettings && AssetImporter.GetAtPath(path)==null)throw new InvalidOperationException("Existing importer required when preserving settings: "+path);
            var original=new Texture2D(2,2,TextureFormat.RGBA32,false);
            var output=new Texture2D(width,height,TextureFormat.RGBA32,false);
            try
            {
                if(!original.LoadImage(File.ReadAllBytes(source)) || original.width<width || original.height<height)
                    throw new InvalidOperationException("Missing or undersized recruitment art: "+source);
                float fit=1;
                bool fitSubject=circularSafeArea || solidBackground.HasValue;
                if(fitSubject)
                {
                    var sourcePixels=original.GetPixels32();float extentSquared=0,longEdge=Mathf.Max(original.width,original.height);
                    for(int y=0;y<original.height;y++)for(int x=0;x<original.width;x++)
                    {
                        var pixel=sourcePixels[y*original.width+x];
                        if(pixel.a<=12 || solidBackground is Color32 bg &&
                            pixel.r==bg.r && pixel.g==bg.g && pixel.b==bg.b)continue;
                        float dx=(x+.5f-original.width*.5f)/longEdge,dy=(y+.5f-original.height*.5f)/longEdge;
                        float x2=dx*dx,y2=dy*dy;
                        extentSquared=Mathf.Max(extentSquared,circularSafeArea?x2+y2:Mathf.Max(x2,y2));
                    }
                    if(extentSquared>0)fit=(circularSafeArea?.47f:.445f)/Mathf.Sqrt(extentSquared);
                }
                float aspectX=fitSubject?Mathf.Max(original.width,original.height)/(float)original.width:1;
                float aspectY=fitSubject?Mathf.Max(original.width,original.height)/(float)original.height:1;
                Color outside=solidBackground.HasValue?(Color)solidBackground.Value:Color.clear;
                var paintedPixels=pixelArt?null:original.GetPixels32();
                float footprintX=original.width*aspectX/(width*fit),footprintY=original.height*aspectY/(height*fit);
                var colors=new Color[width*height];
                for(int y=0;y<height;y++)for(int x=0;x<width;x++)
                {
                    float u=((x+.5f)/width-.5f)/fit*aspectX+.5f,v=((y+.5f)/height-.5f)/fit*aspectY+.5f;
                    colors[y*width+x]=u<0 || u>=1 || v<0 || v>=1?outside:pixelArt?
                        original.GetPixel(Mathf.Min(original.width-1,(int)(u*original.width)),Mathf.Min(original.height-1,(int)(v*original.height))):
                        SamplePaintedImage(original,paintedPixels,u,v,footprintX,footprintY);
                }
                output.SetPixels(colors);output.Apply();Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path,output.EncodeToPNG());AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                if(preserveImporterSettings)return;
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);
                settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
                importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
                importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=Mathf.NextPowerOfTwo(Mathf.Max(width,height));
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=pixelArt?FilterMode.Point:FilterMode.Bilinear;
                importer.wrapMode=TextureWrapMode.Clamp;importer.isReadable=false;importer.SaveAndReimport();
            }
            finally{UnityEngine.Object.DestroyImmediate(original);UnityEngine.Object.DestroyImmediate(output);}
        }

        // Integrate the source footprint when reducing painted art; a single bilinear lookup
        // discards most source pixels and aliases thin strokes at small UI sizes.
        private static Color SamplePaintedImage(Texture2D source,Color32[] pixels,float u,float v,float footprintX,float footprintY)
        {
            if(footprintX<=1 && footprintY<=1)return source.GetPixelBilinear(u,v);
            float x0=u*source.width-footprintX*.5f,x1=x0+footprintX;
            float y0=v*source.height-footprintY*.5f,y1=y0+footprintY;
            float red=0,green=0,blue=0,alpha=0;
            int minX=Mathf.Max(0,Mathf.FloorToInt(x0)),maxX=Mathf.Min(source.width,Mathf.CeilToInt(x1));
            int minY=Mathf.Max(0,Mathf.FloorToInt(y0)),maxY=Mathf.Min(source.height,Mathf.CeilToInt(y1));
            for(int y=minY;y<maxY;y++)
            {
                float weightY=Mathf.Min(y+1,y1)-Mathf.Max(y,y0);
                for(int x=minX;x<maxX;x++)
                {
                    var color=pixels[y*source.width+x];
                    float weight=weightY*(Mathf.Min(x+1,x1)-Mathf.Max(x,x0))*color.a/255f;
                    red+=color.r*weight;green+=color.g*weight;blue+=color.b*weight;alpha+=weight;
                }
            }
            return alpha>0?new Color(red/(255*alpha),green/(255*alpha),blue/(255*alpha),alpha/(footprintX*footprintY)):Color.clear;
        }
    }
}
