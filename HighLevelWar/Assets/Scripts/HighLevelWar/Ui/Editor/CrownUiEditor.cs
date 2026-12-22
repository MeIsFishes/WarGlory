using System;
using BbxCommon.Ui;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    /// <summary>Pure Editor primitives shared by the individual prefab builders.</summary>
    public static class CrownUiEditor
    {
        public const string Folder="Assets/Resources/Crown/UI/";
        public static readonly Color Ink=new Color(.055f,.09f,.14f),Paper=CrownUiColors.Text;
        public static RectTransform Rect(string name,Transform parent,float x,float y,float width,float height)
        {
            var go=new GameObject(name,typeof(RectTransform));var rect=(RectTransform)go.transform;
            rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);
            rect.sizeDelta=new Vector2(width,height);rect.anchoredPosition=new Vector2(x,y);return rect;
        }
        internal static RectTransform DropClip(Transform parent,string name,float width,float height)
        {
            var clip=Rect(name,parent,0,0,width,height);
            clip.gameObject.AddComponent<RectMask2D>();
            return clip;
        }
        public static Image Image(string name,Transform parent,float x,float y,float width,float height,Color color,bool panel=false)
        {
            var image=Rect(name,parent,x,y,width,height).gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=false;
            if(panel){image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Panel.png");image.type=UnityEngine.UI.Image.Type.Sliced;image.pixelsPerUnitMultiplier=height<=100?12:4;}
            return image;
        }
        public static TMP_FontAsset Font()=>CreateFont("CrownChineseFont","NotoSansCJKsc-Regular.otf");
        public static TMP_FontAsset SerifFont()=>CreateFont("CrownChineseSerifFont","NotoSerifCJKsc-Regular.otf");
        public static Material FeedbackTextMaterial()
        {
            const string path=Folder+"CrownFeedbackText.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null){material=new Material(SerifFont().material);AssetDatabase.CreateAsset(material,path);}
            material.CopyPropertiesFromMaterial(SerifFont().material);
            material.shader=Shader.Find("TextMeshPro/Distance Field");
            material.SetColor("_OutlineColor",Color.black);
            material.SetFloat("_OutlineWidth",.16f);
            material.SetFloat("_FaceDilate",.18f);
            material.EnableKeyword("OUTLINE_ON");
            EditorUtility.SetDirty(material);
            return material;
        }
        private static TMP_FontAsset CreateFont(string name,string file)
        {
            string path=Folder+name+".asset";var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if(font!=null)return font;
            var source=AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Crown/Fonts/"+file);
            if(source==null)throw new InvalidOperationException("缺少中文字体");
            font=TMP_FontAsset.CreateFontAsset(source,48,5,UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,2048,2048,AtlasPopulationMode.Dynamic,true);
            if(name=="CrownChineseSerifFont")font.fallbackFontAssetTable.Add(Font());
            font.name=name;AssetDatabase.CreateAsset(font,path);
            foreach(var atlas in font.atlasTextures){atlas.name="CrownChineseAtlas";AssetDatabase.AddObjectToAsset(atlas,font);}
            font.material.name="CrownChineseMaterial";AssetDatabase.AddObjectToAsset(font.material,font);
            EditorUtility.SetDirty(font);AssetDatabase.SaveAssets();return font;
        }
        public static TextMeshProUGUI Text(string name,Transform parent,string value,float x,float y,float w,float h,int size=22)
        {
            var text=Rect(name,parent,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();text.font=SerifFont();text.text=value;
            text.fontSize=size;text.color=Paper;text.raycastTarget=false;text.enableWordWrapping=true;text.alignment=TextAlignmentOptions.MidlineLeft;
            if(h<=80 && w<=500){text.enableAutoSizing=true;text.fontSizeMax=size;text.fontSizeMin=Mathf.Min(size,12);}
            return text;
        }
        public static Button Button(string name,Transform parent,string label,float x,float y,float width=160)
        {
            var image=Image(name,parent,x,y,width,56,Color.white,true);image.raycastTarget=true;
            image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_PrimaryButton.png");
            image.pixelsPerUnitMultiplier=12;
            var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;
            var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1,.91f,.65f);colors.selectedColor=new Color(1,.91f,.65f);
            colors.pressedColor=new Color(.55f,.7f,.72f);colors.disabledColor=new Color(.4f,.45f,.5f,.65f);button.colors=colors;
            Text("Label",image.transform,label,0,0,width-24,48).alignment=TextAlignmentOptions.Center;return button;
        }
        public static void ConfirmationActions(Button confirm,Button back)
        {
            var image=(Image)confirm.targetGraphic;
            image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_PrimaryButton.png");
            image.color=Color.white;image.pixelsPerUnitMultiplier=12;
            foreach(var button in new[]{confirm,back})
            {
                ((RectTransform)button.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,64);
                var label=button.GetComponentInChildren<TextMeshProUGUI>();label.fontSize=28;label.fontStyle=FontStyles.Bold;
                label.rectTransform.sizeDelta=new Vector2(((RectTransform)button.transform).sizeDelta.x-32,56);
            }
            confirm.GetComponentInChildren<TextMeshProUGUI>().color=Paper;
        }
        public static void EnsureFolders()
        {
            foreach(var path in new[]{"Assets/Resources/Crown/UI","Assets/Scenes/UI"})
            {
                string current="Assets";var parts=path.Split('/');for(int i=1;i<parts.Length;i++){string next=current+"/"+parts[i];if(!AssetDatabase.IsValidFolder(next))AssetDatabase.CreateFolder(current,parts[i]);current=next;}
            }
        }
        public static T Sheet<T>(string name,string title,out RectTransform panel,float width=1380,float height=900) where T:UiViewBase
        {
            EnsureFolders();var root=Rect(name,null,0,0,1920,1080);var view=root.gameObject.AddComponent<T>();view.DefaultShow=false;
            var shade=Image("Shade",root,0,0,2400,1400,new Color(0,0,0,.6f));shade.raycastTarget=true;
            panel=(RectTransform)Image("Panel",root,0,0,width,height,Color.white,true).transform;
            Text("Title",panel,title,0,height*.5f-70,width-130,80,34);return view;
        }
        internal static RawImage SkillRange(Transform parent)
        {
            var rect=Rect("SkillRange",parent,0,0,0,0);
            rect.anchorMin=rect.anchorMax=new Vector2(0,1);
            rect.pivot=new Vector2(.5f,1);
            var image=rect.gameObject.AddComponent<RawImage>();
            image.raycastTarget=false;
            rect.gameObject.SetActive(false);
            return image;
        }
        public static void Save(UiViewBase view,string name,bool preload=false,float buttonPixelsPerUnit=0)
        {
            bool styled=view is CrownMenuView or CrownSettingsView or CrownSetupView or CrownSetupPlayerRowView
                or CrownSetupMapRowView or CrownLoadingView or CrownBoardView or CrownPauseView or CrownLogView
                or CrownConfirmationView or CrownResultView or CrownProductionView or CrownUnitOverviewView
                or CrownHeroPreviewView or CrownTechnologyView or CrownUnitBonusRowView or CrownUnitCardView;
            // Preserve the paper grain while reducing glare on information surfaces.
            foreach(var image in view.GetComponentsInChildren<Image>(true))
            {
                if(image.sprite!=null && image.sprite.name=="Crown_UI_Parchment" && image.rectTransform.rect.width>64)
                    image.color=CrownUiColors.Parchment;
                if(image.sprite!=null && image.sprite.name=="Crown_UI_Panel" && image.rectTransform.rect.width>100 && image.rectTransform.rect.height>60)
                {
                    image.color*=CrownUiColors.Panel;
                    if(styled && image.GetComponent<Button>()==null && image.color==CrownUiColors.Panel)
                        image.gameObject.AddComponent<UiCrownSurface>();
                }
            }
            // Normalize after the page builder has chosen its final button dimensions.
            // Stretch insets remain valid when a Controller later resizes the button.
            foreach(var button in view.GetComponentsInChildren<Button>(true))
            {
                var label=button.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
                if(label==null)continue; // Unit/tile cards have their own composed content.
                var box=(RectTransform)button.transform;var rect=label.rectTransform;
                float left=16,right=16;
                if(rect.anchorMin==rect.anchorMax)
                {left=Mathf.Max(left,(box.rect.width-rect.rect.width)*.5f+rect.anchoredPosition.x);right=Mathf.Max(right,(box.rect.width-rect.rect.width)*.5f-rect.anchoredPosition.x);}
                else {left=Mathf.Max(left,rect.offsetMin.x);right=Mathf.Max(right,-rect.offsetMax.x);}
                float vertical=box.rect.height>=100?16:box.rect.height>=60?10:6;
                rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
                rect.offsetMin=new Vector2(left,vertical);rect.offsetMax=new Vector2(-right,-vertical);
                label.enableAutoSizing=true;label.fontSizeMax=label.fontSize;label.fontSizeMin=Mathf.Min(label.fontSize,20);
                var graphic=button.targetGraphic as Image;
                if(graphic!=null && graphic.sprite!=null && (graphic.sprite.name=="Crown_UI_Panel" || graphic.sprite.name=="Crown_UI_Parchment" || graphic.sprite.name=="Crown_UI_PrimaryButton"))
                {
                    graphic.color=Color.white;
                    label.color=Paper;
                    if(styled)
                    {
                        graphic.sprite=null;
                        graphic.type=UnityEngine.UI.Image.Type.Simple;
                        button.transition=Selectable.Transition.None;
                        var skin=graphic.gameObject.AddComponent<UiCrownSurface>();
                        skin.Control=button;
                        skin.Label=label;
                        if(button.TryGetComponent<UiChoiceButton>(out var choice) && choice.Arrow!=null)
                            skin.HoverStyle=UiCrownSurface.HighlightStyle.TintOnly;
                        skin.Primary=button.name is "Start" or "Skirmish" or "Retry" or "EndTurn" or "Confirm" or "KeepDisplay";
                    }
                    else
                    {
                        graphic.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_PrimaryButton.png");
                        graphic.pixelsPerUnitMultiplier=buttonPixelsPerUnit>0?buttonPixelsPerUnit:box.rect.height>=100?12:24;
                    }
                }
            }
            var root=(RectTransform)view.transform;
            if(root.sizeDelta.x>=1920 && root.sizeDelta.y>=1080)
            {
                root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.sizeDelta=Vector2.zero;
                foreach(Transform child in root)
                {
                    var cover=child as RectTransform;if(cover==null)continue;
                    if(child.name=="Backdrop" || child.name=="Shade" || child.name=="ConfirmShade")
                    {cover.anchorMin=Vector2.zero;cover.anchorMax=Vector2.one;cover.sizeDelta=Vector2.zero;cover.anchoredPosition=Vector2.zero;}
                }
            }
            CrownSpriteEditor.ConfigureWorldGraphics(view);
            CrownScrollbarSkin.Apply(view);
            LocalizeTexts(view);
            UiApi.EditorOperation.PreInitializeView(view);
            foreach(var sprite in view.GetComponentsInChildren<CrownSpriteVisual>(true))if(sprite.IsTextureVisual)sprite.Renderer.sprite=null;
            string path=Folder+name+".prefab";
            PrefabUtility.SaveAsPrefabAsset(view.gameObject,path);UnityEngine.Object.DestroyImmediate(view.gameObject);
            if(preload)UiApi.EditorOperation.ExportPreloadedView(AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<UiViewBase>());
        }
        public static void ImportArt()
        {
            foreach(string guid in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Resources/Crown/Art"}))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);
                if(path.EndsWith("Crown_BuildingBusyAtlas.png"))continue; // Multi-sprite import belongs to CrownVillageUiBuilder.
                if(path.EndsWith("Crown_UI_HeroLevelBadge_Dark.png",StringComparison.Ordinal) ||
                    path.EndsWith("Crown_UI_HeroExperienceTrack_Dark.png",StringComparison.Ordinal) ||
                    path.EndsWith("Crown_UI_HeroExperienceFill_Dark.png",StringComparison.Ordinal))continue;
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                if(CrownSpriteEditor.ConfigureGroundShadowSampling(importer))
                {
                    importer.SaveAndReimport();
                    continue;
                }
                if(path.StartsWith("Assets/Resources/Crown/Art/Terrain/",StringComparison.Ordinal))
                {
                    if(HighLevelWar.Editor.CrownTerrainAssets.ConfigureTerrainSampling(importer))importer.SaveAndReimport();
                    continue;
                }
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;
                importer.mipmapEnabled=false;importer.maxTextureSize=1024;importer.spritePixelsPerUnit=100;
                if(path.EndsWith("Crown_UI_Panel.png") || path.EndsWith("Crown_UI_Parchment.png"))importer.spriteBorder=new Vector4(170,170,170,170);
                ConfigureLockIconSampling(importer);
                ConfigurePrimaryButtonSampling(importer);
                ConfigureSideTabSampling(importer);
                CrownEditorSkin.ConfigureSampling(importer);
                ConfigureRoleSampling(importer);
                CrownScrollbarSkin.ConfigureSampling(importer);
                CrownAttributeTooltipUiBuilder.ConfigureDividerSampling(importer);
                if(path==CrownAttributeTooltipUiBuilder.FortificationPath)
                {
                    importer.npotScale=TextureImporterNPOTScale.None;
                    importer.textureCompression=TextureImporterCompression.Uncompressed;
                    importer.wrapMode=TextureWrapMode.Clamp;
                    importer.filterMode=FilterMode.Bilinear;
                }
                ConfigureSetupRulesSampling(importer);
                CrownTurnBannerUiBuilder.ConfigureSampling(importer);
                ConfigureMapBorderSampling(importer);
                HighLevelWar.Editor.CrownAnimationResolutionAssets.ConfigureUnitSampling(importer);
                HighLevelWar.Editor.CrownVillageTemplateAssets.ConfigureVillageSampling(importer);
                ConfigureSettlementWholeSampling(importer);
                HighLevelWar.Editor.CrownAnimationResolutionAssets.ConfigureSettlementSampling(importer);
                importer.SaveAndReimport();
            }
            CrownBoardUiBuilder.ImportExperienceArt();
        }
        public static void ConfigureMapBorderSampling(TextureImporter importer)
        {
            if(!importer.assetPath.EndsWith("/Crown_MapBorder.png",StringComparison.Ordinal))return;
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.alphaIsTransparency=true;importer.spriteBorder=new Vector4(80,80,80,80);importer.spritePixelsPerUnit=100;
            importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled=true;importer.filterMode=FilterMode.Trilinear;
            importer.wrapMode=TextureWrapMode.Clamp;importer.npotScale=TextureImporterNPOTScale.None;
        }
        public static void ConfigureSettlementWholeSampling(TextureImporter importer)
        {
            if(!importer.assetPath.StartsWith("Assets/Resources/Crown/Art/Buildings/SettlementWhole/",StringComparison.Ordinal))return;
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);
            settings.spriteMeshType=SpriteMeshType.FullRect;settings.spriteAlignment=(int)SpriteAlignment.Center;
            settings.spritePivot=new Vector2(.5f,.5f);importer.SetTextureSettings(settings);
            importer.spriteBorder=Vector4.zero;
            importer.spritePixelsPerUnit=100;importer.alphaIsTransparency=true;importer.maxTextureSize=2048;
            importer.npotScale=TextureImporterNPOTScale.None;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled=true;importer.filterMode=FilterMode.Trilinear;importer.wrapMode=TextureWrapMode.Clamp;
        }
        public static void LocalizeTexts(UiViewBase view)
        {
            foreach(var text in view.GetComponentsInChildren<TextMeshProUGUI>(true))
                if(text.text.StartsWith("CROWN_",StringComparison.Ordinal))
                {
                    var loc=text.GetComponent<UiLocText>()??text.gameObject.AddComponent<UiLocText>();
                    loc.LocKey=text.text;loc.TmpText=text;
                    text.text=BbxCommon.LocApi.GetLocText(loc.LocKey);
                    text.enableAutoSizing=true;text.fontSizeMax=text.fontSize;text.fontSizeMin=Mathf.Min(text.fontSize,14);
                }
        }
        public static void ConfigureSideTabSampling(TextureImporter importer)
        {
            if(!importer.assetPath.EndsWith("Crown_UI_SideTab.png",StringComparison.Ordinal))return;
            // Keep the generated PNG intact; the sprite rect excludes transparent safety margins.
            var source=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                source.LoadImage(System.IO.File.ReadAllBytes(importer.assetPath));
                var pixels=source.GetPixels32();int left=source.width,right=0,bottom=source.height,top=0;
                for(int y=0;y<source.height;y++)for(int x=0;x<source.width;x++)
                    if(pixels[y*source.width+x].a>128){left=Mathf.Min(left,x);right=Mathf.Max(right,x);bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);}
                if(right<left || top<bottom)throw new InvalidOperationException("Empty UI side tab");
                left=Mathf.Max(0,left-2);bottom=Mathf.Max(0,bottom-2);right=Mathf.Min(source.width-1,right+2);top=Mathf.Min(source.height-1,top+2);
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
                importer.spritesheet=new[]{new SpriteMetaData{name="Crown_UI_SideTab",rect=new Rect(left,bottom,right-left+1,top-bottom+1),alignment=(int)SpriteAlignment.Center,pivot=new Vector2(.5f,.5f)}};
                importer.spriteBorder=Vector4.zero;importer.spritePixelsPerUnit=100;importer.alphaIsTransparency=true;
                importer.maxTextureSize=2048;importer.npotScale=TextureImporterNPOTScale.None;
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;
                importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;
            }
            finally{UnityEngine.Object.DestroyImmediate(source);}
        }
        public static void ConfigureSetupRulesSampling(TextureImporter importer)
        {
            if(!importer.assetPath.EndsWith("/Crown_Setup_RulesParchment.png",StringComparison.Ordinal))return;
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.spriteBorder=new Vector4(90,90,90,90);importer.spritePixelsPerUnit=100;
            importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.maxTextureSize=2048;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;
        }
        public static void ConfigureRoleSampling(TextureImporter importer)
        {
            string name=System.IO.Path.GetFileNameWithoutExtension(importer.assetPath);
            if(name!="Crown_Role_Mayor" && name!="Crown_Role_Consul" && name!="Crown_Skirmish_Background")return;
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.maxTextureSize=2048;importer.npotScale=TextureImporterNPOTScale.None;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;
            importer.spritePixelsPerUnit=100;importer.spriteBorder=Vector4.zero;
            importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;
        }
        public static void ConfigurePrimaryButtonSampling(TextureImporter importer)
        {
            if(!importer.assetPath.EndsWith("/Crown_UI_PrimaryButton.png",StringComparison.Ordinal))return;
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.spritePixelsPerUnit=100;importer.spriteBorder=new Vector4(310,310,310,310);
            importer.maxTextureSize=1024;importer.mipmapEnabled=true;importer.mipmapFilter=TextureImporterMipFilter.KaiserFilter;
            importer.filterMode=FilterMode.Trilinear;importer.wrapMode=TextureWrapMode.Clamp;importer.npotScale=TextureImporterNPOTScale.None;
        }
        public static void ConfigureLockIconSampling(TextureImporter importer)
        {
            if(!importer.assetPath.EndsWith("/Crown_Icon_Lock.png",StringComparison.Ordinal))return;
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.maxTextureSize=256;importer.mipmapEnabled=true;
            importer.mipmapFilter=TextureImporterMipFilter.KaiserFilter;importer.filterMode=FilterMode.Trilinear;
            importer.wrapMode=TextureWrapMode.Clamp;importer.npotScale=TextureImporterNPOTScale.None;
        }
    }
}
