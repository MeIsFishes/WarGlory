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
        private const string HeroLevelBadgePath="Assets/Resources/Crown/Art/UI/Crown_UI_HeroLevelBadge_Dark.png";

        public static void UpdateUnitInfo()
        {
            const string path="Assets/Resources/Crown/UI/CrownBoard.prefab";
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var view=root.GetComponent<CrownBoardView>();
                int index=view.UnitPanel.transform.GetSiblingIndex();
                UnityEngine.Object.DestroyImmediate(view.UnitPanel);
                AddUnitInfo(view,(RectTransform)root.transform);
                view.UnitPanel.transform.SetSiblingIndex(index);
                view.UnitPanel.GetComponent<Image>().color=CrownUiColors.Panel;
                view.InfoPortraitFrame.GetComponent<Image>().color=CrownUiColors.Panel;
                CrownUiEditor.LocalizeTexts(view);
                UiApi.EditorOperation.PreInitializeView(view);
                PrefabUtility.SaveAsPrefabAsset(root,path,out bool saved);
                if(!saved)throw new InvalidOperationException("Failed to save the battle unit panel.");
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }

        private static void AddUnitInfo(CrownBoardView view,RectTransform root)
        {
            var panel=CrownUiEditor.Image("UnitPanel",root,0,0,CrownBoardController.UnitInfoWidth,CrownBoardController.UnitInfoHeight,Color.white,true);
            var detail=panel.rectTransform;
            panel.raycastTarget=true;
            panel.pixelsPerUnitMultiplier=4;
            view.UnitPanel=panel.gameObject;
            Pin(detail,Vector2.zero,CrownBoardController.UnitInfoPosition(view));

            var paper=CrownUiEditor.Image("Paper",detail,0,-28.5f,732,295,CrownUiColors.Parchment,true);
            paper.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");
            if(paper.sprite==null)throw new InvalidOperationException("Missing unit detail parchment.");
            paper.pixelsPerUnitMultiplier=12;

            var portraitFrame=CrownUiEditor.Image("InfoPortraitFrame",detail,-224,-28,248,252,Color.white,true);
            portraitFrame.pixelsPerUnitMultiplier=12;
            view.InfoPortraitFrame=portraitFrame.rectTransform;
            var portraitClip=CrownUiEditor.Rect("PortraitClip",portraitFrame.transform,0,0,236,236);
            portraitClip.gameObject.AddComponent<RectMask2D>();
            var portraitSky=CrownUiEditor.Rect("PortraitSky",portraitClip,0,0,236,236).gameObject.AddComponent<RawImage>();
            portraitSky.texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_UI_UnitPortraitBackdrop.png");
            if(portraitSky.texture==null)throw new InvalidOperationException("Missing unit portrait backdrop.");
            portraitSky.uvRect=new Rect(.18f,.08f,.3f,.3f);
            portraitSky.raycastTarget=false;
            view.InfoPortraitBackdrop=portraitSky;
            view.Portrait=CrownUiEditor.Image("Portrait",portraitClip,0,0,236,236,Color.white);
            view.Portrait.preserveAspect=true;
            view.InfoFactionFlag=CrownUiEditor.Image("InfoFactionFlag",portraitFrame.transform,-92,94,64,80,Color.white);
            view.InfoFactionFlag.preserveAspect=true;
            view.InfoFactionFlag.raycastTarget=false;

            var summary=CrownUiEditor.Rect("UnitSummary",detail,126,-29,440,278);
            view.UnitSummary=summary.gameObject;
            AddUnitVitals(view,summary);
            AddUnitStatuses(view,summary);
            AddUnitAttributes(view,summary);

            var header=CrownUiEditor.Rect("UnitHeader",detail,0,144,detail.rect.width,52);
            view.UnitTitle=CrownUiEditor.Text("UnitTitle",header,"",0,0,460,52,32);
            var titleRect=view.UnitTitle.rectTransform;
            titleRect.anchorMin=Vector2.zero;
            titleRect.anchorMax=Vector2.one;
            titleRect.offsetMin=new Vector2(CrownBoardController.UnitTitleLeft,0);
            titleRect.offsetMax=new Vector2(-268,0);
            view.UnitTitle.fontStyle=FontStyles.Bold;
            view.UnitTitle.richText=false;
            view.UnitTitle.enableWordWrapping=false;
            view.UnitTitle.enableAutoSizing=true;
            view.UnitTitle.fontSizeMin=14;
            view.UnitTitle.fontSizeMax=32;

            var outlineMaterial=AssetDatabase.LoadAssetAtPath<Material>(CrownUiEditor.Folder+"CrownFeedbackText.mat");
            if(outlineMaterial==null)throw new InvalidOperationException("Missing text outline material.");
            view.UnitPlayerName=CrownUiEditor.Text("PlayerName",header,"",236,0,224,52,24);
            view.UnitPlayerName.alignment=TextAlignmentOptions.MidlineRight;
            view.UnitPlayerName.fontStyle=FontStyles.Bold;
            view.UnitPlayerName.richText=false;
            view.UnitPlayerName.enableWordWrapping=false;
            view.UnitPlayerName.overflowMode=TextOverflowModes.Ellipsis;
            view.UnitPlayerName.fontSharedMaterial=outlineMaterial;
            AddHeroExperience(view,header,outlineMaterial);
            view.UnitPanel.SetActive(false);
        }

        public static void ImportExperienceArt()
        {
            const string name="Crown_UI_HeroLevelBadge_Dark";
            {
                const string path=HeroLevelBadgePath;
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
                    const int maximumSize=256;
                    int padding=Mathf.CeilToInt(Mathf.Max(source.width,source.height)*4f/maximumSize);
                    left=Mathf.Max(0,left-padding);right=Mathf.Min(source.width-1,right+padding);
                    bottom=Mathf.Max(0,bottom-padding);top=Mathf.Min(source.height-1,top+padding);
                    importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
                    var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);
                    settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
                    importer.spritesheet=new[]{new SpriteMetaData{name=name,rect=new Rect(left,bottom,right-left+1,top-bottom+1),
                        alignment=(int)SpriteAlignment.Center,pivot=Vector2.one*.5f}};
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
        public static void ConfigureUnitAttributeIcons(CrownBoardView view)
        {
            if(view.UnitAttributeIconSurface==null)
            {
                var rect=CrownUiEditor.Rect("AttributeIconSurface",view.UnitAttributes.transform,0,0,0,0);
                rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
                rect.SetAsFirstSibling();view.UnitAttributeIconSurface=rect.gameObject.AddComponent<RawImage>();
            }
            view.UnitAttributeIconSurface.raycastTarget=false;
            view.UnitAttributeIconSurface.material=AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_SpriteComposite.mat");
            if(view.UnitAttributeIconCamera==null)
            {
                var camera=new GameObject("AttributeIconCamera",typeof(Camera));
                camera.transform.SetParent(view.UnitAttributes.transform,false);
                view.UnitAttributeIconCamera=camera.GetComponent<Camera>();
            }
            var cam=view.UnitAttributeIconCamera;
            cam.enabled=false;cam.orthographic=true;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.clear;
            cam.cullingMask=1<<CrownBattleSpriteViewport.HudIconLayer;
            cam.nearClipPlane=.01f;cam.farClipPlane=30;cam.allowHDR=false;cam.allowMSAA=false;cam.useOcclusionCulling=false;
        }
        private static void AddUnitVitals(CrownBoardView view,RectTransform summary)
        {
            view.UnitVitalValues=new TextMeshProUGUI[3];
            view.UnitVitalFills=new Image[3];view.UnitVitalTracks=new Image[3];
            view.UnitVitalHover=new UiEventListener[3];
            var labels=new[]{"CROWN_TEXT_0854","CROWN_BUFF_SP","CROWN_TEXT_0855"};
            var colors=new Color[]{new Color(.30f,.52f,.30f),new Color32(34,139,189,255),CrownShieldBar.Universal};
            var icons=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_AttributeIcons.png");
            var drop=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_SpDroplet.png");
            for(int i=0;i<3;i++)
            {
                var row=CrownUiEditor.Image("Vital"+i,summary,0,114-32*i,440,32,Color.clear);
                row.raycastTarget=true;
                view.UnitVitalHover[i]=row.gameObject.AddComponent<UiEventListener>();
                var icon=CrownUiEditor.Rect("Icon",row.transform,-204,0,30,30).gameObject.AddComponent<RawImage>();
                icon.texture=i==1?drop:icons;
                if(i!=1)icon.uvRect=new Rect(i==0?0:1f/3,.5f,1f/3,.5f);
                icon.raycastTarget=false;
                var caption=CrownUiEditor.Text("Label",row.transform,labels[i],-152,0,56,32,22);
                caption.enableWordWrapping=false;caption.color=CrownUiColors.Ink;
                var track=CrownUiEditor.Image("Track",row.transform,-2,0,244,10,CrownBattleInteractionUiLayout.VitalTrackColor);
                view.UnitVitalTracks[i]=track;track.raycastTarget=false;
                var fill=CrownUiEditor.Image("Fill",track.transform,1,0,0,8,colors[i]);
                fill.raycastTarget=false;
                var rect=fill.rectTransform;
                rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,.5f);
                view.UnitVitalFills[i]=fill;
                if(i==2)
                {
                    view.UnitPhysicalFill=Part("Physical",CrownShieldBar.Physical);
                    view.UnitMagicalFill=Part("Magical",CrownShieldBar.Magical);
                }
                var value=CrownUiEditor.Text("Value",row.transform,"",171,0,96,36,25);
                value.alignment=TextAlignmentOptions.MidlineRight;value.characterWidthAdjustment=18;
                value.color=CrownUiColors.Ink;value.enableWordWrapping=false;
                view.UnitVitalValues[i]=value;
                Image Part(string name,Color color)
                {
                    var part=UnityEngine.Object.Instantiate(fill,track.transform,false);
                    part.name=name;part.color=color;return part;
                }
            }
        }

        private static void AddUnitStatuses(CrownBoardView view,RectTransform summary)
        {
            var viewport=CrownUiEditor.Rect("StatusViewport",summary,0,-113.5f,440,34);
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll=view.UnitStatusScroll=viewport.gameObject.AddComponent<ScrollRect>();
            var row=CrownUiEditor.Rect("StatusList",viewport,0,0,440,34);
            row.anchorMin=row.anchorMax=row.pivot=new Vector2(0,.5f);
            scroll.viewport=viewport;scroll.content=row;scroll.horizontal=true;scroll.vertical=false;
            scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=32;
            view.UnitStatuses=row.gameObject.AddComponent<UiList>();
            view.UnitStatuses.ArragementType=UiList.EArrangement.ConstantSlot;
            view.UnitStatuses.ConstantSlotDirection=UiList.EDirection.Horizontal;
            view.UnitStatuses.ConstantSlotSize=new Vector2(CrownUnitStatusView.Stride,34);
            view.UnitStatuses.UseTranslation=false;
        }

        private static void AddUnitAttributes(CrownBoardView view,RectTransform summary)
        {
            var list=CrownUiEditor.Rect("Attributes",summary,0,32,440,64);
            list.pivot=new Vector2(.5f,1);
            view.UnitAttributes=list.gameObject.AddComponent<UiList>();
            view.UnitAttributes.ArragementType=UiList.EArrangement.ConstantSlot;
            view.UnitAttributes.ConstantSlotDirection=UiList.EDirection.Horizontal;
            view.UnitAttributes.ConstantSlotSize=new Vector2(220,32);view.UnitAttributes.UseTranslation=false;
            ConfigureUnitAttributeIcons(view);
            view.UnitTagsRoot=CrownUiEditor.Rect("Tags",summary,0,-33,440,64);view.UnitTagsRoot.pivot=new Vector2(.5f,1);
            var label=CrownUiEditor.Text("Label",view.UnitTagsRoot,"CROWN_TEXT_0858",-190,-16,56,32,22);
            label.rectTransform.anchorMin=label.rectTransform.anchorMax=new Vector2(.5f,1);label.color=CrownUiColors.Ink;
            view.UnitTags=CrownUiEditor.Text("Value",view.UnitTagsRoot,"",30,0,380,64,22);
            view.UnitTags.color=CrownUiColors.Ink;
            var valueRect=view.UnitTags.rectTransform;
            valueRect.anchorMin=new Vector2(.5f,0);
            valueRect.anchorMax=valueRect.pivot=new Vector2(.5f,1);
            valueRect.sizeDelta=new Vector2(380,0);
            valueRect.anchoredPosition=new Vector2(30,0);
            view.UnitTags.alignment=TextAlignmentOptions.TopLeft;view.UnitTags.overflowMode=TextOverflowModes.Ellipsis;
            view.UnitTags.enableWordWrapping=true;view.UnitTags.enableAutoSizing=true;
            view.UnitTags.fontSizeMin=16;view.UnitTags.fontSizeMax=22;view.UnitTags.maxVisibleLines=2;
            var hit=CrownUiEditor.Image("Hover",view.UnitTagsRoot,-190,-16,56,32,Color.clear);hit.raycastTarget=true;
            hit.rectTransform.anchorMin=hit.rectTransform.anchorMax=new Vector2(.5f,1);
            view.UnitTagHover=hit.gameObject.AddComponent<UiEventListener>();
        }

        private static void AddHeroExperience(CrownBoardView view,RectTransform header,Material outlineMaterial)
        {
            const float diameter=44.2f;
            var sprite=AssetDatabase.LoadAllAssetsAtPath(HeroLevelBadgePath).OfType<Sprite>().Single();
            view.HeroExperienceRoot=CrownUiEditor.Rect("HeroExperience",header,54,-3,diameter,diameter);
            view.HeroExperienceRoot.anchorMin=view.HeroExperienceRoot.anchorMax=new Vector2(0,.5f);
            var badge=CrownUiEditor.Image("LevelFrame",view.HeroExperienceRoot,0,0,diameter,diameter,Color.white);
            badge.sprite=sprite;
            badge.preserveAspect=true;
            badge.raycastTarget=true;
            view.HeroExperienceHover=badge.gameObject.AddComponent<UiEventListener>();
            var fill=CrownUiEditor.Image("Fill",badge.transform,0,0,34,34,new Color32(242,207,87,255));
            fill.sprite=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            if(fill.sprite==null)throw new InvalidOperationException("Missing circular progression sprite.");
            fill.preserveAspect=true;
            fill.type=Image.Type.Filled;
            fill.fillMethod=Image.FillMethod.Radial360;
            fill.fillOrigin=(int)Image.Origin360.Top;
            fill.fillClockwise=true;
            fill.fillAmount=0;
            view.HeroExperienceFill=fill;
            view.HeroLevel=CrownUiEditor.Text("Level",badge.transform,"",0,0,30.6f,30.6f,20);
            view.HeroLevel.fontSize=20.4f;
            view.HeroLevel.alignment=TextAlignmentOptions.Center;view.HeroLevel.fontStyle=FontStyles.Bold;
            view.HeroLevel.color=new Color(.92f,.88f,.77f);
            view.HeroLevel.fontSharedMaterial=outlineMaterial;
            view.HeroExperienceRoot.gameObject.SetActive(false);
        }
    }
}
