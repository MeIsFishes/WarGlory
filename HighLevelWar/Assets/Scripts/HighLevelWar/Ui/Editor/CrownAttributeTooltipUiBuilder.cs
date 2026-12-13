using UnityEngine;
using UnityEngine.UI;
using System;
using System.IO;
using BbxCommon.Ui;
using TMPro;
using UnityEditor;
using UnityEngine.TextCore;
namespace HighLevelWar
{
    public static class CrownAttributeTooltipUiBuilder
    {
        public const string DividerPath="Assets/Resources/Crown/Art/UI/Crown_UI_TooltipDivider.png";
        public const string FortificationPath="Assets/Resources/Crown/Art/UI/Crown_UI_Fortification.png";
        internal const string MapIconsPath="Assets/Resources/Crown/UI/CrownMapHoverIcons.asset";

        public static void UpdateMapPreview()
        {
            BuildMapIcons();
            const string path="Assets/Resources/Crown/UI/CrownAttributeTooltip.prefab";
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var view=root.GetComponent<CrownAttributeTooltipView>();
                ConfigureMapPreview(view);
                UiApi.EditorOperation.PreInitializeView(view);
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }

        private static void ConfigureMapPreview(CrownAttributeTooltipView view)
        {
            if(!view.Panel.TryGetComponent<CanvasGroup>(out var group))group=view.Panel.gameObject.AddComponent<CanvasGroup>();
            view.InputGroup=group;
            view.MapIcons=AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(MapIconsPath);
            if(view.MapOwner==null)view.MapOwner=CrownUiEditor.Text("MapOwner",view.Header,"",0,0,94,64,20);
            view.MapOwner.color=view.Title.color;
            view.MapOwner.alignment=TextAlignmentOptions.MidlineRight;
            view.MapOwner.fontSizeMin=14;
            view.MapOwner.fontSizeMax=20;
            view.MapOwner.enableAutoSizing=true;
            view.MapOwner.enableWordWrapping=false;
            var rect=view.MapOwner.rectTransform;
            rect.anchorMin=new Vector2(1,0);
            rect.anchorMax=Vector2.one;
            rect.sizeDelta=new Vector2(94,0);
            rect.anchoredPosition=new Vector2(-47,0);
            rect.gameObject.SetActive(false);
            if(view.MapCards==null)
            {
                var queue=CrownUiEditor.Rect("MapCards",view.transform,0,0,456,0);
                queue.anchorMin=queue.anchorMax=new Vector2(.5f,.5f);
                queue.pivot=new Vector2(0,1);
                view.MapCards=queue.gameObject.AddComponent<UiList>();
                view.MapCards.ArragementType=UiList.EArrangement.Manual;
            }
            view.MapCards.gameObject.SetActive(false);
        }

        public static void BuildMapIcons()
        {
            const string ui="Assets/Resources/Crown/Art/UI/";
            const string bonus="Assets/Resources/Crown/Art/UnitBonus/";
            const string attacks="ArtSources/General/Originals/Crown/Art/UI/Attacks/";
            const int size=32, pitch=36, columns=4, atlasWidth=columns*pitch, attackSize=24;
            var full=new Rect(0,0,1,1);
            // The offset healing staff needs a wider crop to keep the pearl inside the symbol.
            var symbol=new Rect(.1f,.1f,.8f,.8f);
            var sources=new (string Name,string Path,Rect Region)[]
            {
                ("Food",ui+"Crown_ResourceIcons.png",new Rect(0,0,1f/3,1)),
                ("Gold",ui+"Crown_ResourceIcons.png",new Rect(1f/3,0,1f/3,1)),
                ("Tribute",ui+"Crown_TributeIcon.png",full),
                ("Fortification",FortificationPath,full),
                ("Recruitment",bonus+"Crown_Bonus_Recruitment.png",full),
                ("Attack",bonus+"Crown_Bonus_Attack.png",full),
                ("Health",bonus+"Crown_Bonus_Health.png",full),
                ("Armor",bonus+"Crown_Bonus_Armor.png",full),
                ("Move",ui+"Crown_AttributeIcons.png",new Rect(1f/3,0,1f/3,.5f)),
                ("SiteArrows",ui+"Crown_ProductionAttributeIcons.png",new Rect(.75f,.5f,.25f,.5f)),
                ("SiteTarget",ui+"Crown_ProductionAttributeIcons.png",new Rect(.5f,0,.25f,.5f)),
                ("FlagEmpire",ui+"Crown_Flag_Empire.png",full),
                ("FlagRepublic",ui+"Crown_Flag_Republic.png",full),
                ("FlagGoblin",ui+"Crown_Flag_Goblin.png",full),
                ("FlagNorthern",ui+"Crown_Flag_Northern.png",full),
                ("FlagDesertNomads",ui+"Crown_Flag_DesertNomads.png",full),
                ("Crown_Attack_Melee",attacks+"Crown_Attack_Melee.png",symbol),
                ("Crown_Attack_Ranged",attacks+"Crown_Attack_Ranged.png",symbol),
                ("Crown_Attack_Magical",attacks+"Crown_Attack_Magical.png",symbol),
                ("Crown_Attack_Healing",attacks+"Crown_Attack_Healing.png",new Rect(.06f,.06f,.88f,.88f))
            };
            int atlasHeight=(sources.Length+columns-1)/columns*pitch;
            var asset=AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(MapIconsPath);
            if(asset==null)
            {
                asset=ScriptableObject.CreateInstance<TMP_SpriteAsset>();
                var serialized=new SerializedObject(asset);
                serialized.FindProperty("m_Version").stringValue="1.1.0";
                serialized.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.CreateAsset(asset,MapIconsPath);
            }
            var atlas=asset.spriteSheet as Texture2D;
            if(atlas==null)
            {
                atlas=new Texture2D(atlasWidth,atlasHeight,TextureFormat.RGBA32,false){name="MapHoverAtlas",wrapMode=TextureWrapMode.Clamp};
                AssetDatabase.AddObjectToAsset(atlas,asset);
                asset.spriteSheet=atlas;
            }
            else if(atlas.width!=atlasWidth || atlas.height!=atlasHeight)
                atlas.Reinitialize(atlasWidth,atlasHeight,TextureFormat.RGBA32,false);
            atlas.SetPixels32(new Color32[atlasWidth*atlasHeight]);
            if(asset.material==null)
            {
                asset.material=new Material(Shader.Find("TextMeshPro/Sprite")){name="MapHoverSprites"};
                AssetDatabase.AddObjectToAsset(asset.material,asset);
            }
            asset.material.mainTexture=atlas;
            asset.spriteGlyphTable.Clear();
            asset.spriteCharacterTable.Clear();
            var source=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                for(int i=0;i<sources.Length;i++)
                {
                    var (name,path,region)=sources[i];
                    if(!source.LoadImage(File.ReadAllBytes(path)))throw new InvalidOperationException(path);
                    int left=i%columns*pitch+2, bottom=i/columns*pitch+2;
                    float aspect=name.StartsWith("Flag",StringComparison.Ordinal)?(float)source.width/source.height:1;
                    bool attack=path.StartsWith(attacks,StringComparison.Ordinal);
                    int width=attack?attackSize:Mathf.Clamp(Mathf.RoundToInt(size*aspect),1,size);
                    int height=attack?attackSize:Mathf.Clamp(Mathf.RoundToInt(size/aspect),1,size);
                    var pixels=attack?source.GetPixels32():null;
                    for(int y=0;y<height;y++)
                    for(int x=0;x<width;x++)
                    {
                        float u=region.x+region.width*(x+.5f)/width,v=region.y+region.height*(y+.5f)/height;
                        var color=attack?HighLevelWar.Editor.CrownRecruitmentArtAssets.SamplePaintedImage(
                            source,pixels,u,v,source.width*region.width/width,source.height*region.height/height):
                            source.GetPixelBilinear(u,v);
                        // Lift the dark wood against the navy heading without changing alpha.
                        if(attack)color*=new Color(1.55f,1.55f,1.55f,1);
                        atlas.SetPixel(left+x,bottom+y,color);
                    }
                    var glyph=new TMP_SpriteGlyph((uint)i,new GlyphMetrics(width,height,0,attack?20:27-(size-height)*.5f,width),
                        new GlyphRect(left,bottom,width,height),attack ? .87f : 1f,0);
                    asset.spriteGlyphTable.Add(glyph);
                    asset.spriteCharacterTable.Add(new TMP_SpriteCharacter((uint)(0xE000+i),glyph){name=name});
                }
            }
            finally{UnityEngine.Object.DestroyImmediate(source);}
            atlas.Apply();
            asset.UpdateLookupTables();
            EditorUtility.SetDirty(atlas);
            EditorUtility.SetDirty(asset.material);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
        }

        public static void ConfigureDividerSampling(TextureImporter importer)
        {
            if(importer.assetPath!=DividerPath)return;
            var source=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                source.LoadImage(System.IO.File.ReadAllBytes(DividerPath));var pixels=source.GetPixels32();
                int left=source.width,right=-1,bottom=source.height,top=-1;
                for(int y=0;y<source.height;y++)for(int x=0;x<source.width;x++)
                    if(pixels[y*source.width+x].a>32){left=Mathf.Min(left,x);right=Mathf.Max(right,x);bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);}
                if(right<left)throw new InvalidOperationException("Empty tooltip divider");
                left=Mathf.Max(0,left-4);right=Mathf.Min(source.width-1,right+4);
                bottom=Mathf.Max(0,bottom-4);top=Mathf.Min(source.height-1,top+4);
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
                importer.spritesheet=new[]{new SpriteMetaData{name="Crown_UI_TooltipDivider",rect=new Rect(left,bottom,right-left+1,top-bottom+1),alignment=(int)SpriteAlignment.Center,pivot=Vector2.one*.5f}};
                importer.alphaIsTransparency=true;importer.spritePixelsPerUnit=100;
                importer.maxTextureSize=2048;importer.npotScale=TextureImporterNPOTScale.None;
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=true;
                importer.filterMode=FilterMode.Trilinear;importer.wrapMode=TextureWrapMode.Clamp;
                var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
            }
            finally{UnityEngine.Object.DestroyImmediate(source);}
        }
        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            BuildMapIcons();
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var temporary=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(temporary);BuildContents();
            }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(temporary,true);
            }
        }
        private static void BuildContents()
        {
            CrownUiEditor.EnsureFolders();
            var root=CrownUiEditor.Rect("CrownAttributeTooltip",null,0,0,1920,1080);
            var v=root.gameObject.AddComponent<CrownAttributeTooltipView>();v.DefaultShow=false;
            var panel=CrownUiEditor.Image("Panel",root,0,0,480,520,Color.white,true);panel.raycastTarget=true;v.Panel=panel.rectTransform;
            var paper=CrownUiEditor.Image("Paper",v.Panel,0,0,448,488,Color.white,true);
            paper.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");
            paper.pixelsPerUnitMultiplier=12;
            v.Paper=paper.rectTransform;
            v.Paper.anchorMin=Vector2.zero;v.Paper.anchorMax=Vector2.one;
            v.Paper.offsetMin=new Vector2(16,16);v.Paper.offsetMax=new Vector2(-16,-16);
            v.Header=CrownUiEditor.Rect("Header",v.Panel,0,-58,400,84);
            v.Header.anchorMin=new Vector2(0,1);v.Header.anchorMax=Vector2.one;
            v.Header.sizeDelta=new Vector2(-80,84);
            v.Header.anchoredPosition=new Vector2(0,-58);
            v.Icon=CrownUiEditor.Image("Icon",v.Header,26,0,52,52,Color.white);
            v.Icon.preserveAspect=true;
            v.Icon.rectTransform.anchorMin=v.Icon.rectTransform.anchorMax=new Vector2(0,.5f);
            v.Icon.rectTransform.anchoredPosition=new Vector2(26,0);
            v.Title=CrownUiEditor.Text("Title",v.Header,"",0,0,400,64,26);
            v.Title.enableAutoSizing=false;
            v.Title.rectTransform.anchorMin=Vector2.zero;v.Title.rectTransform.anchorMax=Vector2.one;
            v.Title.rectTransform.offsetMin=v.Title.rectTransform.offsetMax=Vector2.zero;

            v.PageTitleViewport=CrownUiEditor.Rect("PageTitleViewport",v.Panel,0,-48,400,64);
            v.PageTitleViewport.anchorMin=new Vector2(0,1);v.PageTitleViewport.anchorMax=Vector2.one;
            v.PageTitleViewport.sizeDelta=new Vector2(-80,64);
            v.PageTitleViewport.anchoredPosition=new Vector2(0,-48);
            v.PageTitleViewport.gameObject.AddComponent<RectMask2D>();
            var titles=CrownUiEditor.Rect("PageTitles",v.PageTitleViewport,0,0,400,64);
            titles.anchorMin=titles.anchorMax=titles.pivot=new Vector2(0,1);titles.anchoredPosition=Vector2.zero;
            v.PageTitles=titles.gameObject.AddComponent<UiList>();v.PageTitles.ArragementType=UiList.EArrangement.Manual;

            var viewport=CrownUiEditor.Rect("Viewport",v.Panel,0,0,400,-80);
            viewport.anchorMin=new Vector2(.5f,0);viewport.anchorMax=new Vector2(.5f,1);
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit=viewport.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
            var content=CrownUiEditor.Rect("Content",viewport,0,0,400,800);
            content.anchorMin=content.anchorMax=content.pivot=new Vector2(.5f,1);
            v.Scroll=viewport.gameObject.AddComponent<ScrollRect>();v.Scroll.viewport=viewport;v.Scroll.content=content;
            v.Scroll.horizontal=false;v.Scroll.movementType=ScrollRect.MovementType.Clamped;
            v.Scroll.scrollSensitivity=80;
            var sections=CrownUiEditor.Rect("Sections",content,0,0,400,400);
            sections.anchorMin=sections.anchorMax=sections.pivot=new Vector2(0,1);sections.anchoredPosition=Vector2.zero;
            v.Sections=sections.gameObject.AddComponent<UiList>();v.Sections.ArragementType=UiList.EArrangement.Manual;
            v.SkillRange=CrownUiEditor.SkillRange(content);
            AddScrollbar(v,false);AddScrollbar(v,true);
            ConfigureMapPreview(v);
            CrownUiEditor.Save(v,"CrownAttributeTooltip");
        }
        private static void AddScrollbar(CrownAttributeTooltipView view,bool vertical)
        {
            var track=CrownUiEditor.Image(vertical?"VerticalScrollbar":"HorizontalScrollbar",view.Panel,0,0,vertical?20:400,vertical?400:22,Color.white);
            track.raycastTarget=true;
            var rect=track.rectTransform;
            rect.anchorMin=vertical?new Vector2(1,0):new Vector2(0,0);
            rect.anchorMax=vertical?Vector2.one:new Vector2(1,0);
            rect.sizeDelta=vertical?new Vector2(20,-96):new Vector2(-80,22);
            rect.anchoredPosition=vertical?new Vector2(-22,0):new Vector2(0,22);
            var area=CrownUiEditor.Rect("SlidingArea",rect,0,0,0,0);area.anchorMin=Vector2.zero;area.anchorMax=Vector2.one;
            var handle=CrownUiEditor.Image("Handle",area,0,0,0,0,Color.white);handle.raycastTarget=true;
            handle.rectTransform.anchorMin=Vector2.zero;handle.rectTransform.anchorMax=Vector2.one;handle.rectTransform.offsetMin=handle.rectTransform.offsetMax=Vector2.zero;
            var bar=track.gameObject.AddComponent<Scrollbar>();bar.handleRect=handle.rectTransform;bar.targetGraphic=handle;
            bar.direction=vertical?Scrollbar.Direction.BottomToTop:Scrollbar.Direction.LeftToRight;
            if(vertical){view.Scroll.verticalScrollbar=bar;view.Scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;}
            else{view.Scroll.horizontalScrollbar=bar;view.Scroll.horizontalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;}
        }
    }
}
