using BbxCommon.Ui;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace HighLevelWar
{
    public static class CrownTurnBannerUiBuilder
    {
        private const string ArtPath="Assets/Resources/Crown/Art/UI/Crown_UI_TurnBannerBrush.png";
        private const string NoisePath="Assets/Resources/Crown/Art/UI/Crown_UI_TurnBannerNoise.png";
        public static void Build()
        {
            CrownUiEditor.EnsureFolders();
            var importer=(TextureImporter)AssetImporter.GetAtPath(ArtPath);
            ConfigureSampling(importer);importer.SaveAndReimport();
            var noiseImporter=(TextureImporter)AssetImporter.GetAtPath(NoisePath);
            ConfigureSampling(noiseImporter);noiseImporter.SaveAndReimport();
            var noise=AssetDatabase.LoadAssetAtPath<Texture2D>(NoisePath);
            var brush=AssetDatabase.LoadAllAssetsAtPath(ArtPath).OfType<Sprite>().Single();
            var portraitMaterial=SweepMaterial("CrownTurnPortraitSweep", "Crown/UI Turn Portrait Sweep");
            var textMaterial=SweepMaterial("CrownTurnNameSweep", "Crown/UI Turn Name Sweep");
            textMaterial.CopyPropertiesFromMaterial(CrownUiEditor.FeedbackTextMaterial());
            textMaterial.shader=Shader.Find("Crown/UI Turn Name Sweep");
            textMaterial.EnableKeyword("OUTLINE_ON");EditorUtility.SetDirty(textMaterial);
            var brushMaterial=SweepMaterial("CrownTurnBrushFade", "Crown/UI Turn Portrait Sweep");
            brushMaterial.SetFloat("_SweepStrength",0);
            var borderMaterial=SweepMaterial("CrownTurnBorderFade", "Crown/UI Turn Portrait Sweep");
            borderMaterial.SetFloat("_SweepStrength",0);
            brushMaterial.SetFloat("_BorderInnerScale",0);portraitMaterial.SetFloat("_BorderInnerScale",0);
            borderMaterial.SetFloat("_BorderInnerScale",264f/288);
            borderMaterial.SetFloat("_BorderUvCenter",brush.textureRect.center.y/brush.texture.height);
            var brushUv=brush.textureRect;
            portraitMaterial.SetFloat("_PortraitMaskEnabled",1);
            portraitMaterial.SetTexture("_PortraitMaskTex",brush.texture);
            portraitMaterial.SetVector("_PortraitMaskUV",new Vector4(brushUv.x/brush.texture.width,brushUv.y/brush.texture.height,brushUv.width/brush.texture.width,brushUv.height/brush.texture.height));
            portraitMaterial.SetFloat("_PortraitMaskInset",2);
            brushMaterial.SetFloat("_PortraitMaskEnabled",0);borderMaterial.SetFloat("_PortraitMaskEnabled",0);
            foreach(var material in new[]{brushMaterial,borderMaterial,portraitMaterial,textMaterial})
            {material.SetTexture("_NoiseTex",noise);material.SetFloat("_NoiseScale",320);EditorUtility.SetDirty(material);}
            // Build in an isolated scene so recreating the prefab never dirties the user's scene.
            var original=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var root=CrownUiEditor.Rect("CrownTurnBanner",null,0,0,1920,1080);
                var view=root.gameObject.AddComponent<CrownTurnBannerView>();view.DefaultShow=true;
                var content=CrownUiEditor.Rect("Content",root,0,0,1920,1080);view.Content=content.gameObject;
                content.anchorMin=Vector2.zero;content.anchorMax=Vector2.one;content.sizeDelta=Vector2.zero;
                view.Banner=CrownUiEditor.Rect("Banner",content,0,0,2240,288);
                view.Animation=content.gameObject.AddComponent<UiTweenGroup>();
                view.Opacity=view.Banner.gameObject.AddComponent<CanvasGroup>();
                view.Opacity.alpha=0;view.Opacity.interactable=false;view.Opacity.blocksRaycasts=false;
                view.PlayerColor=CrownUiEditor.Image("PlayerColorBrush",view.Banner,0,0,2240,288,new Color(.4f,.22f,.26f));
                view.Brush=CrownUiEditor.Image("NavyBrush",view.Banner,0,0,2240,264,CrownUiEditor.Ink);
                foreach(var image in new[]{view.PlayerColor,view.Brush})
                {
                    image.sprite=brush;
                    image.material=brushMaterial;
                    image.rectTransform.anchorMin=new Vector2(0,.5f);image.rectTransform.anchorMax=new Vector2(1,.5f);
                    image.rectTransform.sizeDelta=new Vector2(0,image.rectTransform.sizeDelta.y);
                }
                view.PlayerColor.material=borderMaterial;
                view.Fade=view.Banner.gameObject.AddComponent<UiTweenAlpha>();
                var fade=view.Fade;fade.AutoSearch=false;fade.TweenTargets.Add(view.Opacity);
                fade.SearchType=UiTweenAlpha.ESearchType.CanvasGroup;fade.MinValue=0;fade.MaxValue=1;
                ConfigureTiming(fade);
                view.Animation.Tweens.Add(fade);
                // A separate invisible native UI mask keeps stencil writing independent
                // of animated noise material instances and clips the portrait to the brush.
                var mask=CrownUiEditor.Image("PortraitBrushMask",view.Banner,0,0,2240,264,Color.white);
                mask.sprite=brush;mask.rectTransform.anchorMin=new Vector2(0,.5f);mask.rectTransform.anchorMax=new Vector2(1,.5f);
                mask.rectTransform.sizeDelta=new Vector2(0,264);
                view.PortraitMask=mask.gameObject.AddComponent<Mask>();view.PortraitMask.showMaskGraphic=false;
                view.IdentityRoot=CrownUiEditor.Rect("Identity",mask.transform,0,0,1000,308);
                var identity=view.IdentityRoot;
                view.Portrait=CrownUiEditor.Image("Portrait",identity,-350,0,308,308,Color.black);
                view.Portrait.preserveAspect=true;
                view.Portrait.material=portraitMaterial;
                view.PlayerName=CrownUiEditor.Text("PlayerName",identity,"",260,0,820,128,64);
                view.PlayerName.richText=false;view.PlayerName.enableWordWrapping=false;
                view.PlayerName.enableAutoSizing=true;view.PlayerName.fontSizeMin=28;view.PlayerName.fontSizeMax=64;
                view.PlayerName.overflowMode=TextOverflowModes.Ellipsis;
                view.PlayerName.fontSharedMaterial=textMaterial;
                // Draw only the transparent-center rim above the masked portrait.
                view.PlayerColor.transform.SetAsLastSibling();
                content.gameObject.SetActive(false);
                CrownUiEditor.Save(view,"CrownTurnBanner");
                AssetDatabase.SaveAssets();
            }
            finally{SceneManager.SetActiveScene(original);EditorSceneManager.CloseScene(scene,true);}
        }
        public static void UpdateTiming()
        {
            const string path="Assets/Resources/Crown/UI/CrownTurnBanner.prefab";
            var prefab=PrefabUtility.LoadPrefabContents(path);
            try
            {
                ConfigureTiming(prefab.GetComponent<CrownTurnBannerView>().Fade);
                PrefabUtility.SaveAsPrefabAsset(prefab,path,out bool saved);
                if(!saved)throw new System.InvalidOperationException("Failed to save turn banner timing.");
            }
            finally{PrefabUtility.UnloadPrefabContents(prefab);}
        }

        private static void ConfigureTiming(UiTweenAlpha fade)
        {
            fade.Duration=1f;
            fade.Curve=new AnimationCurve(new Keyframe(0,0,0,0),new Keyframe(.2f,1,0,0),
                new Keyframe(.8f,1,0,0),new Keyframe(1,0,0,0));
        }

        private static Material SweepMaterial(string name,string shaderName)
        {
            var shader=Shader.Find(shaderName);
            if(shader==null || !shader.isSupported)throw new System.InvalidOperationException("Unavailable banner shader: "+shaderName);
            string path=CrownUiEditor.Folder+name+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null){material=new Material(shader);AssetDatabase.CreateAsset(material,path);}
            material.shader=shader;material.SetFloat("_SweepPosition",-700);
            material.SetFloat("_SweepWidth",92);material.SetFloat("_SweepStrength",.85f);
            material.SetColor("_SweepColor",new Color(1,.96f,.8f));
            EditorUtility.SetDirty(material);return material;
        }
        public static void ConfigureSampling(TextureImporter importer)
        {
            if(importer.assetPath==NoisePath)
            {
                importer.textureType=TextureImporterType.Default;importer.sRGBTexture=false;
                importer.alphaIsTransparency=false;importer.mipmapEnabled=false;importer.maxTextureSize=1024;
                importer.npotScale=TextureImporterNPOTScale.None;importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Repeat;return;
            }
            if(importer.assetPath!=ArtPath)return;
            // Crop only the Sprite's source rect. The generated transparent PNG stays intact.
            var source=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                source.LoadImage(System.IO.File.ReadAllBytes(importer.assetPath));
                var pixels=source.GetPixels32();int left=source.width,right=-1,bottom=source.height,top=-1;
                for(int y=0;y<source.height;y++)for(int x=0;x<source.width;x++)
                    if(pixels[y*source.width+x].a>4){left=Mathf.Min(left,x);right=Mathf.Max(right,x);bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);}
                if(right<left || top<bottom)throw new System.InvalidOperationException("Empty turn brush");
                left=Mathf.Max(0,left-3);bottom=Mathf.Max(0,bottom-3);right=Mathf.Min(source.width-1,right+3);top=Mathf.Min(source.height-1,top+3);
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
                importer.spritesheet=new[]{new SpriteMetaData{name="Crown_UI_TurnBannerBrush",rect=new Rect(left,bottom,right-left+1,top-bottom+1),alignment=(int)SpriteAlignment.Center,pivot=new Vector2(.5f,.5f)}};
                var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);
                settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
            }
            finally{Object.DestroyImmediate(source);}
            importer.alphaIsTransparency=true;
            importer.mipmapEnabled=false;importer.maxTextureSize=2048;importer.npotScale=TextureImporterNPOTScale.None;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;
        }
    }
}
