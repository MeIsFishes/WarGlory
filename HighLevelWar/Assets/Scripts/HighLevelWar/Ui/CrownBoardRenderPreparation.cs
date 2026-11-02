using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace HighLevelWar
{
    /// <summary>Submit the real board UI materials during Stage loading and wait for their GPU work.</summary>
    public static class CrownBoardRenderPreparation
    {
        // Probe geometry has no View/Controller and never opens a page or changes battle state.
        // Native Canvas and SpriteRenderer draws select the same vertex layouts as gameplay.
        public static IEnumerable<int> WarmShaders(IEnumerable<Material> materials)
        {
            using(var batch=new Batch())
            {
                yield return batch.WarmMaterial(Graphic.defaultGraphicMaterial);
                foreach(var material in materials)
                    if(material!=null)yield return batch.WarmMaterial(material);
            }
        }
        public static int Render(Component root)
        {
            using(var batch=new Batch())return batch.Render(root);
        }
        public sealed class Batch : IDisposable
        {
            private RenderTexture target=RenderTexture.GetTemporary(256,256,24,RenderTextureFormat.ARGB32);
            private Camera spriteCamera;
            private bool submitted;
            private GameObject warmupRoot;
            private Canvas warmupCanvas;
            private Image warmupImage;
            private RectMask2D warmupMask;
            private SpriteRenderer warmupSprite;
            private Sprite whiteSprite;
            private readonly List<Material> warmupMaterials=new();
            public int WarmMaterial(Material source)
            {
                if(source==null || source.shader==null || !source.shader.isSupported)
                    throw new InvalidOperationException("Unsupported warmup material: "+source?.name);
                PrepareWarmupProbe();
                var material=new Material(source){name="CrownShaderWarmup:"+source.name,hideFlags=HideFlags.HideAndDontSave};
                warmupMaterials.Add(material);
                warmupImage.material=material;warmupSprite.sharedMaterial=material;
                var keywords=material.shader.keywordSpace;
                var clip=keywords.FindKeyword("UNITY_UI_CLIP_RECT");
                var alpha=keywords.FindKeyword("UNITY_UI_ALPHACLIP");
                int draws=0;
#if UNITY_EDITOR
                bool asynchronous=UnityEditor.ShaderUtil.allowAsyncCompilation;
                UnityEditor.ShaderUtil.allowAsyncCompilation=false;
#endif
                try
                {
                    for(int c=0;c<(clip.isValid?2:1);c++)
                    for(int a=0;a<(alpha.isValid?2:1);a++)
                    {
                        material.SetKeyword(clip,c!=0);material.SetKeyword(alpha,a!=0);
                        // Font/style shader_feature states come from authored materials;
                        // inventing extra states here would also conflict with build stripping.
                        if(material.HasProperty("_UseUIAlphaClip"))material.SetFloat("_UseUIAlphaClip",a);
                        warmupMask.enabled=c!=0;
                        // Default UI and TMP/world UI use different Canvas vertex streams.
                        for(int layout=0;layout<2;layout++)
                        {
                            warmupCanvas.additionalShaderChannels=layout==0?AdditionalCanvasShaderChannels.None:
                                AdditionalCanvasShaderChannels.TexCoord1|AdditionalCanvasShaderChannels.Normal|AdditionalCanvasShaderChannels.Tangent;
                            warmupImage.SetMaterialDirty();warmupImage.SetVerticesDirty();
                            Canvas.ForceUpdateCanvases();spriteCamera.Render();submitted=true;draws++;
                        }
#if UNITY_EDITOR
                        for(int pass=0;pass<material.passCount;pass++)
                        {
                            if(!UnityEditor.ShaderUtil.IsPassCompiled(material,pass))UnityEditor.ShaderUtil.CompilePass(material,pass,true);
                            if(!UnityEditor.ShaderUtil.IsPassCompiled(material,pass))
                                throw new InvalidOperationException("Shader warmup incomplete: "+material.shader.name+" pass="+pass);
                        }
#endif
                    }
                    return draws;
                }
                finally
                {
                    // No probe geometry can reach the user's cameras between loading frames.
                    warmupRoot.SetActive(false);
#if UNITY_EDITOR
                    UnityEditor.ShaderUtil.allowAsyncCompilation=asynchronous;
#endif
                }
            }
            private void PrepareWarmupProbe()
            {
                if(warmupRoot!=null){warmupRoot.SetActive(true);return;}
                const int layer=31;
                warmupRoot=new GameObject("Crown shader preparation"){hideFlags=HideFlags.HideAndDontSave,layer=layer};
                warmupRoot.transform.position=new Vector3(0,0,-10000);
                var cameraObject=new GameObject("Camera",typeof(Camera)){hideFlags=HideFlags.HideAndDontSave};
                cameraObject.transform.SetParent(warmupRoot.transform,false);cameraObject.transform.localPosition=Vector3.back*10;
                spriteCamera=cameraObject.GetComponent<Camera>();spriteCamera.enabled=false;spriteCamera.orthographic=true;
                spriteCamera.orthographicSize=2;spriteCamera.cullingMask=1<<layer;spriteCamera.clearFlags=CameraClearFlags.SolidColor;
                spriteCamera.backgroundColor=Color.clear;spriteCamera.allowHDR=false;spriteCamera.allowMSAA=false;spriteCamera.targetTexture=target;
                var canvasObject=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas)){layer=layer};
                canvasObject.transform.SetParent(warmupRoot.transform,false);warmupCanvas=canvasObject.GetComponent<Canvas>();
                warmupCanvas.renderMode=RenderMode.ScreenSpaceCamera;warmupCanvas.worldCamera=spriteCamera;warmupCanvas.planeDistance=1;
                var maskObject=new GameObject("Clip",typeof(RectTransform),typeof(RectMask2D)){layer=layer};
                maskObject.transform.SetParent(canvasObject.transform,false);warmupMask=maskObject.GetComponent<RectMask2D>();
                var maskRect=(RectTransform)maskObject.transform;maskRect.anchorMin=Vector2.zero;maskRect.anchorMax=Vector2.one;maskRect.sizeDelta=Vector2.zero;
                var imageObject=new GameObject("Image",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image)){layer=layer};
                imageObject.transform.SetParent(maskObject.transform,false);warmupImage=imageObject.GetComponent<Image>();warmupImage.raycastTarget=false;
                warmupImage.rectTransform.anchorMin=Vector2.zero;warmupImage.rectTransform.anchorMax=Vector2.one;warmupImage.rectTransform.sizeDelta=Vector2.zero;
                var spriteObject=new GameObject("Sprite",typeof(SpriteRenderer)){layer=layer};spriteObject.transform.SetParent(warmupRoot.transform,false);
                whiteSprite=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,Texture2D.whiteTexture.width,Texture2D.whiteTexture.height),Vector2.one*.5f,1);
                whiteSprite.name="Crown shader preparation sprite";whiteSprite.hideFlags=HideFlags.HideAndDontSave;warmupSprite=spriteObject.GetComponent<SpriteRenderer>();warmupSprite.sprite=whiteSprite;
            }
            public int Render(Component root,bool requireGeometry=true)
            {
#if UNITY_EDITOR
                bool asynchronous=UnityEditor.ShaderUtil.allowAsyncCompilation;
                UnityEditor.ShaderUtil.allowAsyncCompilation=false;
                try{return RenderBatch(root,requireGeometry);}
                finally{UnityEditor.ShaderUtil.allowAsyncCompilation=asynchronous;}
#else
                return RenderBatch(root,requireGeometry);
#endif
            }
            private int RenderBatch(Component root,bool requireGeometry)
            {
                int draws=RenderGraphics(root);
                var sprites=root.GetComponentsInChildren<SpriteRenderer>();
                bool any=false;Bounds bounds=default;int mask=0;
                foreach(var sprite in sprites)
                {
                    if(!sprite.enabled || sprite.sprite==null)continue;
                    if(!any){bounds=sprite.bounds;any=true;}else bounds.Encapsulate(sprite.bounds);
                    mask|=1<<sprite.gameObject.layer;draws++;
                }
                if(any)
                {
                    if(spriteCamera==null)
                    {
                        var cameraObject=new GameObject("Crown sprite render preparation",typeof(Camera)){hideFlags=HideFlags.HideAndDontSave};
                        spriteCamera=cameraObject.GetComponent<Camera>();spriteCamera.enabled=false;
                        spriteCamera.orthographic=true;spriteCamera.clearFlags=CameraClearFlags.SolidColor;
                        spriteCamera.backgroundColor=Color.clear;spriteCamera.allowHDR=false;spriteCamera.allowMSAA=false;
                        spriteCamera.targetTexture=target;spriteCamera.nearClipPlane=.1f;spriteCamera.farClipPlane=1000;
                    }
                    spriteCamera.cullingMask=mask;spriteCamera.transform.position=bounds.center+Vector3.back*100;
                    spriteCamera.orthographicSize=Mathf.Max(1,Mathf.Max(bounds.size.x,bounds.size.y)*.55f);
                    spriteCamera.aspect=1;UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();spriteCamera.Render();submitted=true;
                }
                if(draws==0 && requireGeometry)throw new InvalidOperationException("Battle board has no prepared render geometry");
                return draws;
            }
            private int RenderGraphics(Component root)
            {
                if(target==null)throw new ObjectDisposedException(nameof(Batch));
                Canvas.ForceUpdateCanvases();
                var previous=RenderTexture.active;
                bool srgb=GL.sRGBWrite;
#if UNITY_EDITOR
                bool asyncCompilation=UnityEditor.ShaderUtil.allowAsyncCompilation;
                UnityEditor.ShaderUtil.allowAsyncCompilation=false;
#endif
                GL.PushMatrix();
                try
                {
                    RenderTexture.active=target;
                    GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                    GL.Clear(true,true,Color.clear);
                    var canvas=root.GetComponentInParent<Canvas>().rootCanvas;
                    var rect=(RectTransform)canvas.transform;
                    var bounds=rect.rect;
                    GL.LoadProjectionMatrix(Matrix4x4.Ortho(bounds.xMin,bounds.xMax,bounds.yMin,bounds.yMax,-1000,1000));
                    GL.modelview=rect.worldToLocalMatrix;
                    int draws=0;
                    foreach(var graphic in root.GetComponentsInChildren<Graphic>())
                    {
                        if(!graphic.isActiveAndEnabled)continue;
                        var mesh=graphic.canvasRenderer.GetMesh();
                        if(mesh==null || mesh.vertexCount==0)continue;
                        var material=graphic.materialForRendering;
                        if(material==null || material.shader==null || !material.shader.isSupported)
                            throw new InvalidOperationException("Unsupported board material: "+graphic.name);
#if UNITY_EDITOR
                        // Offscreen mesh draws do not necessarily select the RectMask2D
                        // variant that the first Game-view Canvas draw will require.
                        if(material.shader.name=="Crown/VillageForeground")
                        {
                            bool clipped=material.IsKeywordEnabled("UNITY_UI_CLIP_RECT");
                            try
                            {
                                material.DisableKeyword("UNITY_UI_CLIP_RECT");
                                if(!UnityEditor.ShaderUtil.IsPassCompiled(material,0))UnityEditor.ShaderUtil.CompilePass(material,0,true);
                                if(!UnityEditor.ShaderUtil.IsPassCompiled(material,0))
                                    throw new InvalidOperationException("Settlement shader compilation incomplete");
                                material.EnableKeyword("UNITY_UI_CLIP_RECT");
                                if(!UnityEditor.ShaderUtil.IsPassCompiled(material,0))UnityEditor.ShaderUtil.CompilePass(material,0,true);
                                if(!UnityEditor.ShaderUtil.IsPassCompiled(material,0))
                                    throw new InvalidOperationException("Clipped settlement shader compilation incomplete");
                            }
                            finally
                            {
                                if(clipped)material.EnableKeyword("UNITY_UI_CLIP_RECT");
                                else material.DisableKeyword("UNITY_UI_CLIP_RECT");
                            }
                        }
#endif
                        // CanvasRenderer normally supplies the texture separately from its material.
                        var texture=material.mainTexture;
                        try
                        {
                            material.mainTexture=graphic.mainTexture;
                            if(!material.SetPass(0))throw new InvalidOperationException("Board render pass failed: "+graphic.name);
                            Graphics.DrawMeshNow(mesh,graphic.transform.localToWorldMatrix);
                            draws++;
                        }
                        finally { material.mainTexture=texture; }
                    }
                    submitted|=draws>0;
                    return draws;
                }
                finally
                {
                    GL.PopMatrix();GL.sRGBWrite=srgb;RenderTexture.active=previous;
#if UNITY_EDITOR
                    UnityEditor.ShaderUtil.allowAsyncCompilation=asyncCompilation;
#endif
                }
            }
            public void Dispose()
            {
                if(target==null)return;
                var previous=RenderTexture.active;Texture2D completed=null;
                try
                {
                    // One fence for the whole loading batch: all submitted variants and
                    // textures finish before Load exits, without one CPU/GPU stall per pose.
                    if(submitted)
                    {
                        RenderTexture.active=target;completed=new Texture2D(1,1,TextureFormat.RGBA32,false);
                        completed.ReadPixels(new Rect(0,0,1,1),0,0,false);
                    }
                }
                finally
                {
                    if(warmupRoot!=null)warmupRoot.SetActive(false);
                    if(spriteCamera!=null)
                    {
                        spriteCamera.targetTexture=null;
                        if(Application.isPlaying)UnityEngine.Object.Destroy(spriteCamera.gameObject);else UnityEngine.Object.DestroyImmediate(spriteCamera.gameObject);
                        spriteCamera=null;
                    }
                    RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);target=null;
                    if(completed!=null){if(Application.isPlaying)UnityEngine.Object.Destroy(completed);else UnityEngine.Object.DestroyImmediate(completed);}
                    foreach(var material in warmupMaterials)
                    {if(Application.isPlaying)UnityEngine.Object.Destroy(material);else UnityEngine.Object.DestroyImmediate(material);}
                    warmupMaterials.Clear();
                    if(warmupRoot!=null){if(Application.isPlaying)UnityEngine.Object.Destroy(warmupRoot);else UnityEngine.Object.DestroyImmediate(warmupRoot);warmupRoot=null;}
                    if(whiteSprite!=null){if(Application.isPlaying)UnityEngine.Object.Destroy(whiteSprite);else UnityEngine.Object.DestroyImmediate(whiteSprite);whiteSprite=null;}
                }
            }
        }
    }
}
