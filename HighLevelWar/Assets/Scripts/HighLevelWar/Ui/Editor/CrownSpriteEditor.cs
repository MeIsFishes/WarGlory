using BbxCommon.Ui;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace HighLevelWar
{
    /// <summary>Shared construction of native drawing components, also used by the one-to-one prefab builders.</summary>
    public static class CrownSpriteEditor
    {
        private const string MaterialPath="Assets/Resources/Crown/Art/UI/Crown_SpriteSurface.mat";
        public static CrownSpriteVisual Image(string name,Transform parent,float x,float y,float width,float height,Color color)
        {
            var visual=CrownUiEditor.Rect(name,parent,x,y,width,height).gameObject.AddComponent<CrownSpriteVisual>();
            Initialize(visual,false);visual.color=color;return visual;
        }
        public const string GroundShadowFolder="Assets/Resources/Crown/Art/Effects/Shadows/";
        public static bool ConfigureGroundShadowSampling(TextureImporter importer)
        {
            if(!importer.assetPath.StartsWith(GroundShadowFolder,System.StringComparison.Ordinal))return false;
            importer.textureType=TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Single;
            importer.alphaIsTransparency=true;
            importer.npotScale=TextureImporterNPOTScale.None;
            importer.mipmapEnabled=true;
            importer.mipmapFilter=TextureImporterMipFilter.KaiserFilter;
            importer.filterMode=FilterMode.Trilinear;
            importer.wrapMode=TextureWrapMode.Clamp;
            importer.mipMapBias=0;
            importer.maxTextureSize=2048;
            importer.textureCompression=TextureImporterCompression.CompressedHQ;
            importer.isReadable=false;
            var settings=new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType=SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            return true;
        }
        public static CrownSpriteVisual GroundShadow(Transform parent,string spriteKey,int order)
        {
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(GroundShadowFolder+spriteKey+".png");
            if(sprite==null)throw new System.InvalidOperationException("Missing board shadow sprite: "+spriteKey);
            var shadow=Image("GroundShadow",parent,0,0,1,1,Color.white);
            shadow.DefaultMaterial=GroundShadowMaterial();
            shadow.Renderer.gameObject.layer=CrownBattleSpriteViewport.ShadowLayer;
            shadow.FixedArtwork=true;
            shadow.sprite=sprite;
            shadow.enabled=false;
            var group=Group(shadow.rectTransform);
            group.sortAtRoot=true;
            group.sortingOrder=order;
            return shadow;
        }
        public static Material GroundShadowMaterial()
        {
            const string path=GroundShadowFolder+"Crown_SettlementFoundationShadow";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path+"Surface.mat");
            if(material!=null)return material;
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(path+".shader");
            if(shader==null)throw new System.InvalidOperationException("Missing board shadow shader");
            material=new Material(shader);
            AssetDatabase.CreateAsset(material,path+"Surface.mat");
            return material;
        }
        public static CrownSpriteVisual StatusImage(string name,Transform parent,float x,float y,float width,float height,Color color)
        {
            var visual=Image(name,parent,x,y,width,height,color);
            visual.FixedArtwork=true;
            visual.sprite=visual.DefaultSprite;
            return visual;
        }
        public static void Initialize(CrownSpriteVisual visual,bool texture)
        {
            if(visual.Renderer==null)
            {
                var child=new GameObject("Sprite",typeof(SpriteRenderer));child.layer=CrownBattleSpriteViewport.Layer;
                child.transform.SetParent(visual.transform,false);visual.Renderer=child.GetComponent<SpriteRenderer>();
            }
            if(visual.DefaultMaterial==null)
            {
                var material=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
                if(material==null)
                {
                    var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Crown/Art/UI/Crown_SpriteSurface.shader");
                    material=new Material(shader);AssetDatabase.CreateAsset(material,MaterialPath);
                }
                visual.DefaultMaterial=material;
            }
            if(visual.DefaultSprite==null)visual.DefaultSprite=SharedQuad();
            if(texture)visual.texture=visual.texture;
            visual.Refresh();
        }
        internal static Sprite SharedQuad()
        {
            const string path="Assets/Resources/Crown/Art/UI/Crown_SpriteQuad.asset";
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if(sprite==null)
            {
                var white=new Texture2D(2,2,TextureFormat.RGBA32,false){name="Crown shared sprite quad",filterMode=FilterMode.Point};
                white.SetPixels(new[]{Color.white,Color.white,Color.white,Color.white});white.Apply();AssetDatabase.CreateAsset(white,path);
                sprite=Sprite.Create(white,new Rect(0,0,2,2),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);sprite.name="Crown_SpriteQuad";
                AssetDatabase.AddObjectToAsset(sprite,white);AssetDatabase.SaveAssetIfDirty(white);
            }
            return sprite;
        }
        public static SortingGroup Group(RectTransform root)
        {
            var group=root.GetComponent<SortingGroup>();return group!=null?group:root.gameObject.AddComponent<SortingGroup>();
        }
        public static void ConfigureUnit(CrownUnitView v)
        {
            foreach(var visual in v.GetComponentsInChildren<CrownSpriteVisual>(true))Initialize(visual,visual==v.HeroHalo || visual==v.HeroRing);
            v.DrawingGroup=Group(v.UnitLayer);v.OcclusionGroup=Group(v.OcclusionLayer);v.OcclusionGroup.sortingOrder=CrownSpriteOrder.Ghost;
            v.HeroRing.Renderer.sortingOrder=0;v.PoseEcho.Renderer.sortingOrder=1;v.Unit.Renderer.sortingOrder=2;v.HeroHalo.Renderer.sortingOrder=3;
            // Native status art sits above the range and below the world text Canvas.
            foreach(var track in new[]{v.HealthTrack,v.ShieldTrack,v.SpTrack})track.Renderer.sortingOrder=CrownSpriteOrder.Status;
            foreach(var trail in new[]{v.HealthTrail,v.ShieldTrail,v.SpTrail})trail.Renderer.sortingOrder=CrownSpriteOrder.Status+1;
            foreach(var fill in new[]{v.HealthFill,v.ShieldFill,v.SpFill})fill.Renderer.sortingOrder=CrownSpriteOrder.Status+2;
            foreach(var image in v.PreviewPossible)image.Renderer.sortingOrder=CrownSpriteOrder.Status+3;
            foreach(var image in v.PreviewGuaranteed)image.Renderer.sortingOrder=CrownSpriteOrder.Status+4;
            v.StatusBacking.Renderer.sortingOrder=CrownSpriteOrder.Status;
            v.ReloadIcon.Renderer.sortingOrder=CrownSpriteOrder.Status+5;
            foreach(var icon in v.StatIcons)icon.Renderer.sortingOrder=CrownSpriteOrder.Status+6;
            v.ShieldPulse.Renderer.sortingOrder=CrownSpriteOrder.Status+5;
            v.TemporaryShieldIcon.Renderer.sortingOrder=CrownSpriteOrder.Status+7;
            v.HitFlash.Renderer.sortingOrder=4;v.TemporaryShieldGlow.Renderer.sortingOrder=5;v.Effect.Renderer.sortingOrder=CrownSpriteOrder.Effects;
        }
        public static void ConfigurePart(CrownSettlementPartView v)
        {
            v.DrawingGroup=Group(v.Drawing);Initialize(v.Body,true);Initialize(v.Smoke,true);Initialize(v.Mallet,true);
            v.Body.Renderer.sortingOrder=0;v.Smoke.Renderer.sortingOrder=1;v.Mallet.Renderer.sortingOrder=2;
        }
        public static void ConfigureEffects(CrownCombatEffectsView v)
        {
            foreach(var image in v.GetComponentsInChildren<CrownSpriteVisual>(true))Initialize(image,false);
            v.Projectile.Renderer.sortingOrder=CrownSpriteOrder.Projectile;v.MapImpact.Renderer.sortingOrder=CrownSpriteOrder.Effects;
            foreach(var image in v.ScatterProjectiles)image.Renderer.sortingOrder=CrownSpriteOrder.Projectile;
            foreach(var image in v.ScatterImpacts)image.Renderer.sortingOrder=CrownSpriteOrder.Effects;
            foreach(var image in v.TetherLinks)image.Renderer.sortingOrder=CrownSpriteOrder.Projectile-1;
        }
        public static void ConfigureBoard(CrownBoardView v)
        {
            if(v.MapForest==null)
            {
                v.MapForest=CrownUiEditor.Rect("ForestSurface",v.Board,0,0,1152,864).gameObject.AddComponent<CrownSpriteVisual>();
                v.MapForest.PremultipliedTexture=true;
            }
            foreach(var visual in v.GetComponentsInChildren<CrownSpriteVisual>(true))Initialize(visual,visual==v.MapTerrain || visual==v.MapGrid || visual==v.HeadquartersUpgrade || visual==v.UpgradeSmoke || visual==v.UpgradeMallet || visual==v.UpgradeFireworks);
            v.MapTerrain.Renderer.sortingOrder=CrownSpriteOrder.Terrain;v.MapGrid.Renderer.sortingOrder=CrownSpriteOrder.Grid;
            Initialize(v.MapForest,true);v.MapForest.Renderer.sortingOrder=CrownSpriteOrder.Forest;
            v.Projectile.Renderer.sortingOrder=CrownSpriteOrder.Projectile;v.MapImpact.Renderer.sortingOrder=CrownSpriteOrder.Effects;
            foreach(var visual in v.ScatterProjectiles)visual.Renderer.sortingOrder=CrownSpriteOrder.Projectile;
            foreach(var visual in v.ScatterImpacts)visual.Renderer.sortingOrder=CrownSpriteOrder.Effects;
            foreach(var visual in new[]{v.HeadquartersUpgrade,v.UpgradeSmoke,v.UpgradeMallet,v.UpgradeFireworks})visual.Renderer.sortingOrder=CrownSpriteOrder.Effects;
            var world=v.GetComponent<CrownBattleSpriteViewport>();
            if(world==null)world=v.gameObject.AddComponent<CrownBattleSpriteViewport>();
            world.Viewport=v.MapViewport;world.Board=v.Board;
            if(world.Surface==null)
            {
                var rect=CrownUiEditor.Rect("SpriteSurface",v.MapViewport,0,0,0,0);
                rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
                // UI annotations and input stay above the single native-world surface.
                rect.SetSiblingIndex(v.Board.GetSiblingIndex());world.Surface=rect.gameObject.AddComponent<RawImage>();world.Surface.raycastTarget=false;
                const string path="Assets/Resources/Crown/Art/UI/Crown_SpriteComposite.mat";
                var material=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(material==null){material=new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Crown/Art/UI/Crown_SpriteComposite.shader"));AssetDatabase.CreateAsset(material,path);}
                world.Surface.material=material;
            }
            if(world.Camera==null)
            {
                var camera=new GameObject("SpriteCamera",typeof(Camera));camera.transform.SetParent(v.transform,false);world.Camera=camera.GetComponent<Camera>();
            }
            world.Camera.enabled=false;world.Camera.orthographic=true;world.Camera.cullingMask=1<<CrownBattleSpriteViewport.Layer;
            world.Camera.clearFlags=CameraClearFlags.SolidColor;world.Camera.backgroundColor=Color.clear;
            world.Camera.nearClipPlane=.1f;world.Camera.farClipPlane=1000;world.Camera.depth=-10;world.Camera.allowHDR=false;world.Camera.allowMSAA=false;
            world.Camera.transparencySortMode=TransparencySortMode.CustomAxis;world.Camera.transparencySortAxis=Vector3.back;
            if(world.ForegroundSurface==null)
            {
                var rect=CrownUiEditor.Rect("ForegroundSpriteSurface",v.Board,0,0,1,1);
                rect.SetSiblingIndex(v.OverlayLayer.GetSiblingIndex()+1);world.ForegroundSurface=rect.gameObject.AddComponent<RawImage>();
                world.ForegroundSurface.material=world.Surface.material;world.ForegroundSurface.raycastTarget=false;world.ForegroundSurface.enabled=false;
            }
            if(v.ForegroundStatus==null)
                v.ForegroundStatus=CrownUiEditor.Rect("ForegroundStatus",v.Board,0,0,1152,864);
            if(world.ForegroundCamera==null)
            {
                var camera=new GameObject("ForegroundSpriteCamera",typeof(Camera));camera.transform.SetParent(v.transform,false);world.ForegroundCamera=camera.GetComponent<Camera>();
            }
            world.ForegroundCamera.CopyFrom(world.Camera);world.ForegroundCamera.cullingMask=1<<CrownBattleSpriteViewport.ForegroundLayer;world.ForegroundCamera.enabled=false;
            if(world.ForegroundWorld==null)world.ForegroundWorld=CrownUiEditor.Rect("ForegroundWorld",v.transform,0,0,1152,864);
            v.ForegroundStatus.SetParent(world.ForegroundWorld,false);
            world.WorldCanvas=ConfigureCanvas(v.Board,world.Camera,CrownBattleSpriteViewport.Layer);
            world.ForegroundCanvas=ConfigureCanvas(world.ForegroundWorld,world.ForegroundCamera,CrownBattleSpriteViewport.ForegroundLayer);
            ConfigureSettlementOverlay(v);
            foreach(var surface in new[]{world.Surface,world.ForegroundSurface})
            {
                var rect=surface.rectTransform;rect.SetParent(v.MapViewport,false);
                rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            }
            world.ForegroundSurface.transform.SetSiblingIndex(world.Surface.transform.GetSiblingIndex()+1);
            var tween=v.Board.GetComponent<UiTweenPos>();
            if(tween!=null){v.CameraPanCurve=tween.Curve;v.CameraPanDuration=tween.Duration;Object.DestroyImmediate(tween);}
            if(v.CameraPanCurve==null || v.CameraPanCurve.length==0)v.CameraPanCurve=AnimationCurve.EaseInOut(0,0,1,1);
            if(v.CameraPanDuration<=0)v.CameraPanDuration=.55f;
        }
        internal static void ConfigureSettlementOverlay(CrownBoardView view)
        {
            var overlay=view.SettlementOverlay;
            overlay.SetParent(view.Board,false);
            overlay.gameObject.layer=CrownBattleSpriteViewport.Layer;
            var canvas=overlay.GetComponent<Canvas>();
            if(canvas==null)canvas=overlay.gameObject.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.WorldSpace;
            canvas.overrideSorting=true;
            canvas.sortingOrder=CrownSpriteOrder.SettlementMarkers;
            canvas.additionalShaderChannels=view.Board.GetComponent<Canvas>().additionalShaderChannels;
        }
        private static Material WorldMaterial()
        {
            const string path="Assets/Resources/Crown/Art/UI/Crown_WorldUi.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null){material=new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Crown/Art/UI/Crown_WorldUi.shader"));AssetDatabase.CreateAsset(material,path);}
            return material;
        }
        private static Canvas ConfigureCanvas(RectTransform root,Camera camera,int layer)
        {
            root.localScale=Vector3.one;root.localRotation=Quaternion.identity;root.anchoredPosition=Vector2.zero;
            var canvas=root.GetComponent<Canvas>();if(canvas==null)canvas=root.gameObject.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=camera;canvas.overrideSorting=true;canvas.sortingOrder=32700;
            canvas.additionalShaderChannels=AdditionalCanvasShaderChannels.TexCoord1|AdditionalCanvasShaderChannels.Normal|AdditionalCanvasShaderChannels.Tangent;
            var style=root.GetComponent<CrownWorldCanvas>();if(style==null)style=root.gameObject.AddComponent<CrownWorldCanvas>();style.DefaultMaterial=WorldMaterial();
            root.gameObject.layer=layer;ConfigureWorldGraphics(root,layer);return canvas;
        }
        private static void ConfigureWorldGraphics(Transform root,int layer)
        {
            var material=WorldMaterial();
            foreach(var graphic in root.GetComponentsInChildren<Graphic>(true))
            {
                graphic.gameObject.layer=layer;
                if(graphic.material==graphic.defaultMaterial)graphic.material=material;
            }
        }
        public static void ConfigureWorldGraphics(UiViewBase view)
        {
            if(view is CrownUnitView || view is CrownUnitModuleView || view is CrownTileView || view is CrownCellHintView || view is CrownAreaEffectView || view is CrownCombatEffectsView || view is CrownSettlementPartView)
                ConfigureWorldGraphics(view.transform,CrownBattleSpriteViewport.Layer);
            else if(view is CrownVillageView)ConfigureWorldGraphics(view.transform,CrownBattleSpriteViewport.ForegroundLayer);
        }
    }
}
