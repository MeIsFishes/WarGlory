using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;

namespace HighLevelWar
{
    /// <summary>Native battlefield drawing with RectTransform layout; contains no Graphic or CanvasRenderer.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class CrownSpriteVisual : BbxUiItem,IUiOpen,IUiClose,IUiDestroy
    {
        public SpriteRenderer Renderer;
        public Material DefaultMaterial;
        public Sprite DefaultSprite;
        public bool PremultipliedTexture;
        [Tooltip("Keep prefab artwork across pool reuse and use the shared quad for fixed texture regions.")]
        public bool FixedArtwork;
        [SerializeField] private Sprite frame;
        [SerializeField] private Texture sourceTexture;
        [SerializeField] private bool raw,visible=true,aspect;
        [SerializeField] private Rect uv=new(0,0,1,1);
        [SerializeField] private Color tint=Color.white;
        [SerializeField] private Material surface;
        private Sprite textureSprite;
        private Sprite textureFrame;
        private MaterialPropertyBlock properties;
        public RectTransform rectTransform=>(RectTransform)transform;
        public Sprite sprite {get=>frame;set {if(frame==value && !raw)return;raw=false;frame=value;textureFrame=null;ReleaseTextureSprite();Refresh();}}
        public Texture texture {get=>sourceTexture;set {if(sourceTexture==value && raw && textureFrame==null)return;raw=true;sourceTexture=value;textureFrame=null;ReleaseTextureSprite();Refresh();}}
        public bool IsTextureVisual=>raw;
        public Rect uvRect {get=>uv;set {if(uv==value)return;uv=value;RefreshProperties();}}
        public Color color {get=>tint;set {if(tint==value)return;tint=value;if(Renderer!=null)Renderer.color=value;}}
        public Material material {get=>surface;set {if(surface==value)return;surface=value;RefreshMaterial();}}
        public new bool enabled {get=>visible;set {visible=value;if(Renderer!=null){if(value && Renderer.sprite==null)Refresh();Renderer.enabled=value;}}}
        public bool preserveAspect {get=>aspect;set {if(aspect==value)return;aspect=value;RefreshGeometry();}}
        private void OnEnable()=>Refresh();
        public void OnUiOpen(UiControllerBase controller)=>Refresh();
        private void OnRectTransformDimensionsChange()=>RefreshGeometry();
        private void OnDestroy()=>OnUiClose(null);
        public void OnUiClose(UiControllerBase controller)
        {
            if(!FixedArtwork){frame=textureFrame=null;sourceTexture=null;}
            if(Renderer!=null){Renderer.sprite=null;Renderer.SetPropertyBlock(null);}
            properties?.Clear();
            ReleaseTextureSprite();
        }
        public void OnUiDestroy(UiControllerBase controller)=>OnUiClose(controller);
        private void ReleaseTextureSprite()
        {
            if(textureSprite==null)return;
            if(Application.isPlaying)Destroy(textureSprite);else DestroyImmediate(textureSprite);
            textureSprite=null;
        }
        private void RefreshMaterial()
        {
            if(Renderer==null)return;
            Renderer.sharedMaterial=surface!=null?surface:DefaultMaterial;
            RefreshProperties();
        }
        public void Refresh()
        {
            if(Renderer==null)return;
            if(raw && textureFrame==null && textureSprite==null && !(FixedArtwork && DefaultSprite!=null) && (sourceTexture is Texture2D || DefaultSprite==null))
            {
                var tex=sourceTexture as Texture2D;
                if(tex==null)tex=Texture2D.whiteTexture;
                textureSprite=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
                textureSprite.name="Battle texture quad";
                textureSprite.hideFlags=HideFlags.HideAndDontSave;
            }
            Renderer.sprite=raw?(textureFrame!=null?textureFrame:textureSprite!=null?textureSprite:DefaultSprite):frame;
            Renderer.color=tint;Renderer.enabled=visible;
            RefreshMaterial();RefreshGeometry();
        }
        private void RefreshProperties()
        {
            if(Renderer==null)return;
            var rectangle=raw?new Vector4(uv.x,uv.y,uv.width,uv.height):new Vector4(0,0,1,1);
            if(raw && textureFrame!=null)
            {
                var rect=textureFrame.rect;var tex=textureFrame.texture;
                rectangle.z*=tex.width/rect.width;rectangle.w*=tex.height/rect.height;
                rectangle.x-=rect.x/tex.width*rectangle.z;rectangle.y-=rect.y/tex.height*rectangle.w;
            }
            // SpriteRenderer owns _MainTex and rewrites it on later frame updates.
            // Keep raw GPU contents in a separate binding from the carrier sprite.
            bool externalTexture=raw && textureFrame==null && (sourceTexture is RenderTexture || (FixedArtwork && sourceTexture!=null));
            if(!externalTexture && rectangle==new Vector4(0,0,1,1)){Renderer.SetPropertyBlock(null);return;}
            properties??=new MaterialPropertyBlock();
            properties.Clear();
            properties.SetTexture("_MainTex",Renderer.sprite!=null?Renderer.sprite.texture:Texture2D.whiteTexture);
            if(externalTexture)
            {
                properties.SetTexture("_CrownRawTex",sourceTexture);
                properties.SetFloat("_CrownUseRawTex",1);
                properties.SetFloat("_CrownPremultiplied",PremultipliedTexture?1:0);
            }
            properties.SetVector("_CrownUvRect",rectangle);
            Renderer.SetPropertyBlock(properties);
        }
        internal void RefreshGeometry()
        {
            if(Renderer==null || Renderer.sprite==null)return;
            var spriteBounds=Renderer.sprite.bounds;var rect=rectTransform.rect;
            Vector2 size=rect.size;
            if(aspect && spriteBounds.size.x>0 && spriteBounds.size.y>0)
            {
                float ratio=raw && textureFrame==null && sourceTexture is RenderTexture
                    ?sourceTexture.width/(float)Mathf.Max(1,sourceTexture.height):spriteBounds.size.x/spriteBounds.size.y;
                if(size.x/Mathf.Max(size.y,.001f)>ratio)size.x=size.y*ratio;else size.y=size.x/ratio;
            }
            var scale=new Vector3(size.x/Mathf.Max(spriteBounds.size.x,.001f),size.y/Mathf.Max(spriteBounds.size.y,.001f),1);
            Renderer.transform.localScale=scale;
            Renderer.transform.localPosition=(Vector3)rect.center-Vector3.Scale(spriteBounds.center,scale);
        }
        public void SetTextureFrame(Sprite sprite)
        {
            if(raw && textureFrame==sprite && textureSprite==null)return;
            raw=true;textureFrame=sprite;sourceTexture=sprite?.texture;ReleaseTextureSprite();Refresh();
        }
    }

    public static class CrownSpriteAnimationBinding
    {
        public static void Bind(this FrameAnimationViewResources resources,CrownSpriteVisual visual,Sprite sprite)
        {
            if(visual==null)return;
            // Retain the frame before releasing the previous one, exactly as the UI binding does.
            bool raw=visual.IsTextureVisual;
            resources.Bind(visual.Renderer,sprite);
            if(raw)visual.SetTextureFrame(sprite);else visual.sprite=sprite;
        }
    }
}
