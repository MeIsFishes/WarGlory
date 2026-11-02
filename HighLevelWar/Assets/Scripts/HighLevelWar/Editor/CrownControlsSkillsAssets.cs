using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace HighLevelWar.Editor
{
    public static class CrownControlsSkillsAssets
    {
        public static void BuildImages()
        {
            const string folder="Assets/Resources/Crown/Art/UI/";
            Write("Crown_SelectionFrame",128,(x,y)=>
            {
                int edge=Math.Min(Math.Min(x,y),Math.Min(127-x,127-y));bool corner=x<20 || x>107 || y<20 || y>107;
                return edge<2 || edge<5 && corner?Color.white:edge>5?new Color(1,1,1,.075f):Color.clear;
            },new Vector4(20,20,20,20));
            Write("Crown_SpOctagon",64,(x,y)=>
            {
                float dx=Math.Abs(x-31.5f),dy=Math.Abs(y-31.5f);bool inside=dx<=29 && dy<=29 && dx+dy<=42;
                if(!inside)return Color.clear;return dx>26 || dy>26 || dx+dy>38?new Color(.32f,.65f,1):new Color(.04f,.24f,.7f);
            },Vector4.zero);
            foreach(string name in new[]{"Catapult","Reload"})Import("Assets/Resources/Crown/Art/Skills/Crown_Skill_"+name+".png",Vector4.zero);
            void Write(string name,int size,Func<int,int,Color> pixel,Vector4 border)
            {
                var image=new Texture2D(size,size,TextureFormat.RGBA32,false);var colors=new Color[size*size];
                for(int y=0;y<size;y++)for(int x=0;x<size;x++)colors[y*size+x]=pixel(x,y);image.SetPixels(colors);image.Apply();
                string path=folder+name+".png";File.WriteAllBytes(path,image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);Import(path,border);
            }
        }
        public static void Import(string path,Vector4 border)
        {
            AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.spriteBorder=border;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.maxTextureSize=512;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        }
    }
}
