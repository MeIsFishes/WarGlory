using System;
using System.Linq;
using BbxCommon.Ui;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    public static partial class CrownBoardUiBuilder
    {
        public static void ImportExperienceArt()
        {
            foreach(string name in new[]{"Crown_UI_HeroLevelBadge_Dark","Crown_UI_HeroExperienceTrack_Dark","Crown_UI_HeroExperienceFill_Dark"})
            {
                string path="Assets/Resources/Crown/Art/UI/"+name+".png";
                AssetDatabase.ImportAsset(path);
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                var source=new Texture2D(2,2,TextureFormat.RGBA32,false);
                try
                {
                    source.LoadImage(System.IO.File.ReadAllBytes(path));
                    var pixels=source.GetPixels32();int left=source.width,right=-1,bottom=source.height,top=-1;
                    for(int y=0;y<source.height;y++)for(int x=0;x<source.width;x++)
                        if(pixels[y*source.width+x].a>128){left=Mathf.Min(left,x);right=Mathf.Max(right,x);bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);}
                    if(right<left)throw new InvalidOperationException("Empty experience artwork: "+path);
                    // Keep a transparent gutter after import downsampling so filtered edges are not clipped.
                    int maximumSize=name.Contains("LevelBadge")?256:512;
                    int padding=Mathf.CeilToInt(Mathf.Max(source.width,source.height)*4f/maximumSize);
                    left=Mathf.Max(0,left-padding);right=Mathf.Min(source.width-1,right+padding);
                    bottom=Mathf.Max(0,bottom-padding);top=Mathf.Min(source.height-1,top+padding);
                    importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
                    var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);
                    settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
                    int cap=(top-bottom+1)/2;
                    importer.spritesheet=new[]{new SpriteMetaData{name=name,rect=new Rect(left,bottom,right-left+1,top-bottom+1),
                        alignment=(int)SpriteAlignment.Center,pivot=Vector2.one*.5f,
                        border=name.Contains("ExperienceTrack")?new Vector4(cap,cap/3,cap,cap/3):Vector4.zero}};
                    importer.spritePixelsPerUnit=100;importer.alphaIsTransparency=true;importer.mipmapEnabled=true;
                    importer.mipmapFilter=TextureImporterMipFilter.KaiserFilter;
                    importer.mipMapsPreserveCoverage=false;importer.streamingMipmaps=false;
                    importer.npotScale=TextureImporterNPOTScale.None;importer.textureCompression=TextureImporterCompression.Uncompressed;
                    importer.maxTextureSize=maximumSize;importer.filterMode=FilterMode.Trilinear;importer.wrapMode=TextureWrapMode.Clamp;
                    importer.SaveAndReimport();
                }
                finally{UnityEngine.Object.DestroyImmediate(source);}
            }
        }
        private static Sprite ExperienceSprite(string name)
            =>AssetDatabase.LoadAllAssetsAtPath("Assets/Resources/Crown/Art/UI/"+name+".png").OfType<Sprite>().Single();

        private static void AddUnitAttributes(CrownBoardView view,RectTransform summary)
        {
            var list=CrownUiEditor.Rect("Attributes",summary,126,-4,440,144);
            view.UnitAttributes=list.gameObject.AddComponent<UiList>();
            view.UnitAttributes.ArragementType=UiList.EArrangement.ConstantSlot;
            view.UnitAttributes.ConstantSlotDirection=UiList.EDirection.Vertical;
            view.UnitAttributes.ConstantSlotSize=new Vector2(220,36);view.UnitAttributes.UseTranslation=false;
            view.UnitTagsRoot=CrownUiEditor.Rect("Tags",summary,126,-88,440,68);view.UnitTagsRoot.pivot=new Vector2(.5f,1);
            var label=CrownUiEditor.Text("Label",view.UnitTagsRoot,"CROWN_TEXT_0858",-190,-16,56,32,22);
            label.rectTransform.anchorMin=label.rectTransform.anchorMax=new Vector2(.5f,1);label.color=new Color(.81f,.79f,.70f);
            view.UnitTags=CrownUiEditor.Text("Value",view.UnitTagsRoot,"",30,0,380,68,22);
            view.UnitTags.rectTransform.anchorMin=view.UnitTags.rectTransform.anchorMax=view.UnitTags.rectTransform.pivot=new Vector2(.5f,1);
            view.UnitTags.alignment=TextAlignmentOptions.TopLeft;view.UnitTags.overflowMode=TextOverflowModes.Ellipsis;
            view.UnitTags.enableWordWrapping=true;
            var hit=CrownUiEditor.Image("Hover",view.UnitTagsRoot,-190,-16,56,32,Color.clear);hit.raycastTarget=true;
            hit.rectTransform.anchorMin=hit.rectTransform.anchorMax=new Vector2(.5f,1);
            view.UnitTagHover=hit.gameObject.AddComponent<UiEventListener>();
        }

        private static void AddHeroExperience(CrownBoardView view)
        {
            view.HeroExperienceRoot=CrownUiEditor.Rect("HeroExperience",view.UnitPanel.transform,-232,-130,210.8f,44.2f);
            var track=CrownUiEditor.Image("Track",view.HeroExperienceRoot,18.7f,0,173.4f,23.8f,Color.white);
            track.sprite=ExperienceSprite("Crown_UI_HeroExperienceTrack_Dark");track.type=Image.Type.Sliced;
            // Unity scales Sprite PPU with the import size; compensate so the sliced end caps keep their shape.
            track.pixelsPerUnitMultiplier=track.sprite.rect.height*100/(track.sprite.pixelsPerUnit*23.8f);
            var fill=CrownUiEditor.Image("Fill",track.transform,0,0,166.6f,15.3f,Color.white);
            fill.sprite=ExperienceSprite("Crown_UI_HeroExperienceFill_Dark");fill.type=Image.Type.Filled;
            fill.fillMethod=Image.FillMethod.Horizontal;fill.fillOrigin=0;view.HeroExperienceFill=fill;
            view.HeroExperienceValue=CrownUiEditor.Text("Experience",track.transform,"",2.55f,0,153,22.1f,15);
            view.HeroExperienceValue.alignment=TextAlignmentOptions.Center;view.HeroExperienceValue.fontStyle=FontStyles.Bold;
            view.HeroExperienceValue.enableAutoSizing=true;view.HeroExperienceValue.fontSizeMin=10.2f;
            view.HeroExperienceValue.fontSize=view.HeroExperienceValue.fontSizeMax=15.3f;
            var badge=CrownUiEditor.Image("LevelFrame",view.HeroExperienceRoot,-83.3f,0,44.2f,44.2f,Color.white);
            badge.sprite=ExperienceSprite("Crown_UI_HeroLevelBadge_Dark");badge.preserveAspect=true;
            view.HeroLevel=CrownUiEditor.Text("Level",badge.transform,"",0,0,30.6f,30.6f,20);
            view.HeroLevel.fontSize=20.4f;
            view.HeroLevel.alignment=TextAlignmentOptions.Center;view.HeroLevel.fontStyle=FontStyles.Bold;
            view.HeroLevel.color=view.HeroExperienceValue.color=new Color(.92f,.88f,.77f);
            view.HeroLevel.font=view.HeroExperienceValue.font=CrownUiEditor.SerifFont();
            view.HeroExperienceRoot.gameObject.SetActive(false);
        }
    }
}
