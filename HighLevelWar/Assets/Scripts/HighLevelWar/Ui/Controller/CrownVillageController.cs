using System.Collections.Generic;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownVillageController : CrownUiControllerBase<CrownVillageView>
    {
        internal int DrawOrder=>m_View.Ground.Renderer.sortingOrder;
        public void SetDrawOrder(int order)=>m_View.Ground.Renderer.sortingOrder=order;
        public System.Action<CrownVillageController> RenderingChanged {get;set;}
        public bool IsModelVisible=>m_View.Ground.enabled && m_View.Ground.gameObject.activeSelf && m_View.Ground.sprite!=null;
        public Rect DrawingRect=>new Rect(DrawRoot.anchoredPosition+DrawRoot.rect.position,DrawRoot.rect.size);
        private static readonly int ArchitectureUv=Shader.PropertyToID("_ArchitectureUv");
        private static readonly int ArchitectureMirror=Shader.PropertyToID("_ArchitectureMirrorX");
        private static readonly int ChromaMatte=Shader.PropertyToID("_ChromaMatte");

        internal bool TryGetDefenseFireModel(out Sprite sprite,out Vector4 uv,out float facing)
        {
            sprite=m_View.Ground.sprite;
            uv=default;
            facing=0;
            if(!IsModelVisible || groundMaterial==null)return false;
            uv=groundMaterial.GetVector(ArchitectureUv);
            facing=groundMaterial.GetFloat(ArchitectureMirror)>.5f?-1:1;
            if(groundMaterial.GetFloat(ChromaMatte)>.5f)facing*=2;
            return true;
        }
        private Rect lastDrawingRect;
        private bool lastModelVisible;
        private void NotifyRenderingChanged()
        {
            var rect=DrawingRect;bool visible=IsModelVisible;
            if(lastDrawingRect==rect && lastModelVisible==visible)return;
            lastDrawingRect=rect;lastModelVisible=visible;RenderingChanged?.Invoke(this);
        }
        private Material captureMaterial;
        private Material surface;
        private Material groundMaterial;
        private static readonly System.Random windRandom=new();
        private Sprite[] flagFrames;
        private float windTime,windWait=.8f;
        private int windFrame;
        private bool waving;
        private float headquartersPipsY;
        private float busyTime;
        private Vector2 flagGroundPosition;
        private bool captureDropping;
        private Material orderMaterial,maskedOrderMaterial,maskedPipMaterial,maskedBusyMaterial;
        private int orderLayer;
        private bool maskMarkers;
        public void ShowCaptureDrop(int color,float seconds)
        {
            ShowCapture(color,0,0,true,true);
            m_View.CapturePips.gameObject.SetActive(false);m_View.ProsperityPips.gameObject.SetActive(false);
            float t=Mathf.Clamp01(seconds/CrownPresentation.CaptureFlagDropSeconds);
            float height=BbxCommon.DataApi.GetData<CrownPresentationData>()?.CaptureFlagDropHeight??120;
            FlagDrawRoot.anchoredPosition=flagGroundPosition+Vector2.up*(height*(1-t*t));captureDropping=true;
        }
        public void ResetCaptureDrop()
        {
            if(!captureDropping)return;
            FlagDrawRoot.anchoredPosition=flagGroundPosition;captureDropping=false;
        }
        public void ShowCaptureTint(float progress)
        {
            if(captureMaterial==null)return;
            captureMaterial.SetFloat("_Progress",Mathf.Clamp01(progress));
        }
        public int FlagFrame=>windFrame;
        public float WindWait=>windWait;
        protected override void OnCrownUpdate(float seconds)
        {
            if(shadowTexture!=null && !shadowTexture.IsCreated() && IsModelVisible)BakeShadow();
            TickBusy(seconds);
            var battle=BbxCommon.EcsApi.GetSingletonRawComponent<CrownBattleComponent>();
            if(battle?.PresentationBlocked==true)return;TickFlag(seconds);
        }
        public void TickFlag(float seconds)
        {
            if(flagFrames==null || flagFrames.Length!=4 || !m_View.Flag.gameObject.activeSelf)return;
            windTime+=Mathf.Max(0,seconds);
            if(!waving && windTime>=windWait){windTime-=windWait;waving=true;windFrame=0;}
            if(waving)
                while(windTime>=.12f)
                {
                    windTime-=.12f;windFrame++;
                    if(windFrame<4)continue;
                    windFrame=0;waving=false;windTime=0;windWait=.8f+(float)windRandom.NextDouble()*.7f;break;
                }
            var next=flagFrames[windFrame];
            if(m_View.Flag.sprite==next)return;
            m_View.Flag.sprite=next;
        }
        public void ShowOrder(string text,Vector2 position,RectTransform parent)
        {
            var order=m_View.Order;order.text=text;order.enabled=!string.IsNullOrEmpty(text);
            if(order.rectTransform.parent!=parent)order.rectTransform.SetParent(parent,false);
            order.rectTransform.anchoredPosition=position;
        }
        public void ShowModel(bool visible)
        {
            m_View.Ground.enabled=visible;
            SyncWholeMaterial();
        }
        private Vector2 shadowCenter;
        private Material shadowBakeMaterial;
        private RenderTexture shadowTexture;
        private static readonly int FoundationSource=Shader.PropertyToID("_FoundationSource");
        private Sprite shadowSprite;
        private Rect shadowModelBounds;
        private bool shadowMirrored;
        private float shadowMatte;
        private Rect shadowSourceUv;
        private string shadowAnnotationKey;
        private Vector4[] shadowEdges,shadowRegionStyles;
        private void LayoutGroundShadow(Sprite sprite,bool mirror=false)
        {
            var bounds=DrawingRect;
            float matte=groundMaterial.GetFloat(ChromaMatte);
            var appearance=wholeAppearance?.ModelSpriteKey==sprite.name?wholeAppearance:null;
            Rect sourceUv=appearance?.EffectiveModelUv??new Rect(0,0,1,1);
            string annotationKey=string.IsNullOrEmpty(appearance?.ShadowKey)?sprite.name:appearance.ShadowKey;
            if(shadowSprite==sprite && shadowModelBounds==bounds && shadowMirrored==mirror && shadowMatte==matte &&
                shadowSourceUv==sourceUv && shadowAnnotationKey==annotationKey && shadowTexture!=null && shadowTexture.IsCreated())return;

            var annotation=DataApi.GetData<CrownMapCatalogData>()?.SettlementShadow(annotationKey);
            if(annotation!=null && !annotation.IncludeProjection)LayoutAnnotatedShadow(annotation,bounds,mirror);
            else
            {
                ReadSupportEdge(sprite,out var left,out var right,out float bottom,out float top);
                if(mirror)
                    (left,right)=(new Vector2(1-right.x,right.y),new Vector2(1-left.x,left.y));
                LayoutShadowTexture(sprite,bounds,left,right,bottom,top,mirror,matte,annotation,sourceUv);
            }
            shadowSprite=sprite;shadowModelBounds=bounds;shadowMirrored=mirror;shadowMatte=matte;
            shadowSourceUv=sourceUv;shadowAnnotationKey=annotationKey;
        }
        private static void ReadSupportEdge(Sprite sprite,out Vector2 left,out Vector2 right,out float bottom,out float top)
        {
            left=new Vector2(.10f,.10f);right=new Vector2(.90f,.10f);
            bottom=.10f;top=.92f;
            var points=SimplePool<List<Vector2>>.Alloc();
            var outline=SimplePool<List<Vector2>>.Alloc();
            try
            {
                float low=float.PositiveInfinity,high=float.NegativeInfinity;
                Vector2 spriteRect=sprite.rect.size;
                for(int i=0;i<sprite.GetPhysicsShapeCount();i++)
                {
                    points.Clear();
                    sprite.GetPhysicsShape(i,points);
                    foreach(var point in points)
                    {
                        Vector2 pixel=point*sprite.pixelsPerUnit+sprite.pivot;
                        var uv=new Vector2(Mathf.Clamp01(pixel.x/spriteRect.x),Mathf.Clamp01(pixel.y/spriteRect.y));
                        outline.Add(uv);
                        low=Mathf.Min(low,uv.y);high=Mathf.Max(high,uv.y);
                    }
                }
                if(outline.Count==0)return;

                // Read the full front strip, including lower annexes outside the deepest wall.
                float groundBand=Mathf.Lerp(low,high,.38f);
                float minX=float.PositiveInfinity,maxX=float.NegativeInfinity;
                foreach(var point in outline)
                    if(point.y<=groundBand){minX=Mathf.Min(minX,point.x);maxX=Mathf.Max(maxX,point.x);}
                if(maxX-minX<.12f || low<=.015f && maxX-minX>.98f && high>=.98f)return;

                float leftEdge=Mathf.Lerp(minX,maxX,.14f),rightEdge=Mathf.Lerp(minX,maxX,.86f);
                var leftFoot=new Vector2(minX,float.PositiveInfinity);
                var rightFoot=new Vector2(maxX,float.PositiveInfinity);
                foreach(var point in outline)
                {
                    if(point.x<=leftEdge && point.y<leftFoot.y)leftFoot=point;
                    if(point.x>=rightEdge && point.y<rightFoot.y)rightFoot=point;
                }
                left=new Vector2(Mathf.Lerp(leftFoot.x,minX,.25f),leftFoot.y);
                right=new Vector2(Mathf.Lerp(rightFoot.x,maxX,.25f),rightFoot.y);
                bottom=low;top=high;
            }
            finally
            {
                points.Clear();points.CollectToPool();
                outline.Clear();outline.CollectToPool();
            }
        }
        private void LayoutShadowTexture(Sprite sprite,Rect model,Vector2 left,Vector2 right,float bottom,float top,bool mirror,float matte,
            CrownSettlementShadowAnnotation annotation,Rect sourceUv)
        {
            const float edgeRadius=2,sidePadding=4,bottomPadding=12;
            float visibleHeight=Mathf.Max(.01f,top-bottom);
            float height=model.height*visibleHeight;
            var cast=CrownGroundShadow.Direction*(CrownGroundShadow.Length(height,112)/height);
            float slope=(right.y-left.y)/(right.x-left.x);
            float baseY=left.y-left.x*slope;
            float basePixels=baseY*model.height, slopePixels=slope*model.height;
            var groundStart=model.min+new Vector2(0,basePixels);
            var groundAcross=new Vector2(model.width,slopePixels);
            // Project u along the footing and v from local height into the same ground plane.
            var origin=groundStart-cast*basePixels;
            var axisU=groundAcross-cast*slopePixels;
            var axisV=cast*model.height;
            var diagonal=origin+axisU+axisV;
            var min=Vector2.Min(Vector2.Min(origin,diagonal),Vector2.Min(origin+axisU,origin+axisV));
            var max=Vector2.Max(Vector2.Max(origin,diagonal),Vector2.Max(origin+axisU,origin+axisV));
            // Source pixels at or below the fitted ground line remain at their ground position.
            var padding=Vector2.one*(edgeRadius+2);
            min=Vector2.Min(min,model.min)-padding;
            max=Vector2.Max(max,Vector2.Max(groundStart,groundStart+groundAcross))+padding;
            float contactTop=Mathf.Lerp(bottom,top,.38f);
            var contactMin=new Vector2(-sidePadding/model.width,bottom-bottomPadding/model.height);
            var contactMax=new Vector2(1+sidePadding/model.width,contactTop);
            min=Vector2.Min(min,model.min+Vector2.Scale(model.size,contactMin))-Vector2.one;
            max=Vector2.Max(max,model.min+Vector2.Scale(model.size,contactMax))+Vector2.one;
            if(shadowBakeMaterial==null)shadowBakeMaterial=new Material(m_View.ShadowBakeShader){hideFlags=HideFlags.HideAndDontSave};
            shadowBakeMaterial.SetInt("_IncludeProjection",1);
            if(BindMarkedRegions(annotation,mirror,out var markedMin,out var markedMax))
            {
                min=Vector2.Min(min,model.min+Vector2.Scale(model.size,markedMin));
                max=Vector2.Max(max,model.min+Vector2.Scale(model.size,markedMax));
            }
            var size=max-min;

            float determinant=axisU.x*axisV.y-axisU.y*axisV.x;
            var inverseU=new Vector2(axisV.y,-axisV.x)/determinant;
            var inverseV=new Vector2(-axisU.y,axisU.x)/determinant;
            var localOrigin=origin-min;
            var sourceOrigin=min-model.min;
            shadowBakeMaterial.SetVector("_CastInvU",new Vector4(inverseU.x*size.x,inverseU.y*size.y,-Vector2.Dot(inverseU,localOrigin),0));
            shadowBakeMaterial.SetVector("_CastInvV",new Vector4(inverseV.x*size.x,inverseV.y*size.y,-Vector2.Dot(inverseV,localOrigin),0));
            shadowBakeMaterial.SetVector("_CastEdgeSpread",new Vector4(inverseU.x,inverseV.x,inverseU.y,inverseV.y)*edgeRadius);
            shadowBakeMaterial.SetVector("_CastGround",new Vector4(baseY,slope,visibleHeight,0));
            shadowBakeMaterial.SetVector("_CastUnmovedUv",new Vector4(sourceOrigin.x/model.width,sourceOrigin.y/model.height,size.x/model.width,size.y/model.height));
            shadowBakeMaterial.SetVector("_ContactBounds",new Vector4(contactMin.x,contactMin.y,contactMax.x,contactMax.y));
            shadowBakeMaterial.SetVector("_ContactStep",new Vector4(1/model.width,1/model.height,0,0));
            var texture=sprite.texture;
            var source=sprite.rect;
            source=new Rect(source.x+sourceUv.x*source.width,source.y+sourceUv.y*source.height,
                sourceUv.width*source.width,sourceUv.height*source.height);
            shadowBakeMaterial.SetTexture(FoundationSource,texture);
            shadowBakeMaterial.SetVector("_SourceRect",new Vector4(source.x/texture.width,source.y/texture.height,
                source.width/texture.width,source.height/texture.height));
            shadowBakeMaterial.SetFloat("_MirrorX",mirror?1:0);
            shadowBakeMaterial.SetFloat("_SourceMatte",matte);

            BindShadowTexture(min,max);
        }
        private void LayoutAnnotatedShadow(CrownSettlementShadowAnnotation annotation,Rect model,bool mirror)
        {
            if(shadowBakeMaterial==null)shadowBakeMaterial=new Material(m_View.ShadowBakeShader){hideFlags=HideFlags.HideAndDontSave};
            shadowBakeMaterial.SetInt("_IncludeProjection",0);
            if(!BindMarkedRegions(annotation,mirror,out var min,out var max))
            {
                m_View.GroundShadow.texture=null;
                ReleaseShadowTexture();
                return;
            }
            var extent=max-min;
            shadowBakeMaterial.SetVector("_CastUnmovedUv",new Vector4(min.x,min.y,extent.x,extent.y));
            BindShadowTexture(model.min+Vector2.Scale(model.size,min),model.min+Vector2.Scale(model.size,max));
        }
        private bool BindMarkedRegions(CrownSettlementShadowAnnotation annotation,bool mirror,out Vector2 min,out Vector2 max)
        {
            min=new(float.PositiveInfinity,float.PositiveInfinity);
            max=new(float.NegativeInfinity,float.NegativeInfinity);
            bool hasMirroredRegions=mirror && annotation?.MirroredRegions?.Count>0;
            var regions=hasMirroredRegions?annotation.MirroredRegions:annotation?.Regions;
            if(regions==null || regions.Count==0)
            {
                shadowBakeMaterial.SetInt("_MarkedEdgeCount",0);
                return false;
            }
            shadowEdges??=new Vector4[CrownSettlementShadowAnnotation.MaxEdges];
            shadowRegionStyles??=new Vector4[CrownSettlementShadowAnnotation.MaxRegions];
            int index=0;
            float margin=0;
            for(int no=0;no<regions.Count;no++)
            {
                var region=regions[no];
                shadowRegionStyles[no]=new Vector4(region.Strength,region.Feather,0,0);
                margin=Mathf.Max(margin,region.Feather);
                for(int i=0;i<region.Points.Count;i++)
                {
                    var a=region.Points[i];var b=region.Points[(i+1)%region.Points.Count];
                    if(mirror && !hasMirroredRegions){a.x=1-a.x;b.x=1-b.x;}
                    min=Vector2.Min(min,a);max=Vector2.Max(max,a);
                    // A Y coordinate offset terminates each closed polygon; authorable coordinates are in [-1,2].
                    shadowEdges[index++]=new Vector4(a.x,a.y,b.x,b.y+(i==region.Points.Count-1?4:0));
                }
            }
            min-=Vector2.one*(margin+.01f);max+=Vector2.one*(margin+.01f);
            shadowBakeMaterial.SetInt("_MarkedEdgeCount",index);
            shadowBakeMaterial.SetVectorArray("_MarkedEdges",shadowEdges);
            shadowBakeMaterial.SetVectorArray("_MarkedRegionStyles",shadowRegionStyles);
            return true;
        }
        private void BindShadowTexture(Vector2 min,Vector2 max)
        {
            const float texelsPerMapPixel=2;
            var size=max-min;
            int width=Mathf.Clamp(Mathf.CeilToInt(size.x*texelsPerMapPixel),1,SystemInfo.maxTextureSize);
            int heightInTexels=Mathf.Clamp(Mathf.CeilToInt(size.y*texelsPerMapPixel),1,SystemInfo.maxTextureSize);
            if(shadowTexture==null || shadowTexture.width!=width || shadowTexture.height!=heightInTexels)
            {
                ReleaseShadowTexture();
                var format=SystemInfo.IsFormatSupported(GraphicsFormat.R8_UNorm,FormatUsage.Linear)
                    && SystemInfo.IsFormatSupported(GraphicsFormat.R8_UNorm,FormatUsage.Render)
                    ?GraphicsFormat.R8_UNorm:GraphicsFormat.R8G8B8A8_UNorm;
                shadowTexture=new RenderTexture(width,heightInTexels,0,format)
                {
                    name="Crown settlement shadow",
                    filterMode=FilterMode.Bilinear,
                    wrapMode=TextureWrapMode.Clamp,
                    hideFlags=HideFlags.HideAndDontSave
                };
            }
            BakeShadow();
            var shadow=m_View.GroundShadow;
            shadowCenter=(min+max)*.5f;
            shadow.rectTransform.sizeDelta=size;
            shadow.color=Color.white;
            shadow.texture=shadowTexture;
            shadow.Refresh();
        }
        private void BakeShadow()
        {
            var active=RenderTexture.active;
            try
            {
                Graphics.Blit(m_View.GroundShadow.sprite.texture,shadowTexture,shadowBakeMaterial,0);
            }
            finally { RenderTexture.active=active; }
        }
        private void ReleaseShadowTexture()
        {
            if(shadowTexture==null)return;
            if(RenderTexture.active==shadowTexture)RenderTexture.active=null;
            shadowTexture.Release();
            if(Application.isPlaying)Object.Destroy(shadowTexture);else Object.DestroyImmediate(shadowTexture);
            shadowTexture=null;
        }
        public void WholeModel(Sprite sprite)
        {
            ApplyWholeModel(sprite);
            LayoutGroundShadow(sprite,wholeAppearance?.MirrorX==true);
            SyncWholeMaterial();
        }
        internal void BlendTerrainModel(Sprite target,float progress)
        {
            groundMaterial.SetTexture("_SettlementTarget",target.texture);
            groundMaterial.SetFloat("_SettlementTransition",2);
            groundMaterial.SetFloat("_SettlementProgress",Mathf.SmoothStep(0,1,progress));
        }
        private void ApplyWholeModel(Sprite sprite)
        {
            if(sprite==null)throw new System.InvalidOperationException("Missing complete settlement sprite");
            m_View.Ground.sprite=sprite;
            // Complete models author their own transparent ground; base road cuts can erase new architecture.
            groundMaterial.SetInt("_GroundCutCount",0);
            groundMaterial.SetFloat("_ReceiveGroundShadow",0);
            groundMaterial.SetFloat("_SettlementTransition",0);
            groundMaterial.SetFloat("_SettlementUpgrade",0);
            groundMaterial.SetTexture("_SettlementTarget",null);
            groundMaterial.SetTexture("_SettlementBase",null);
            groundMaterial.SetTexture("_SettlementFrame",null);
            upgradeFrameLease?.Dispose();upgradeFrameLease=null;
        }
        private Vector2 wholeFrameSize,wholeFrameCenter;
        private CrownSettlementLayoutDocument wholeDocument;
        private CrownWholeSettlementAppearance wholeAppearance;
        private int wholeConstructionPalette;
        public void WholeAppearance(CrownSettlementLayoutCsvData layout,CrownBuildingTemplate model,CrownWholeSettlementAppearance appearance,Vector2 center)
        {
            var document=layout.Document;
            wholeDocument=document;wholeAppearance=appearance;
            groundMaterial.SetFloat("_ClothBrightness",model.ClothBrightness);
            DrawRoot.sizeDelta=document.Size(model,appearance)*48;
            groundMaterial.SetVector("_MatteFeatherUv",new Vector4(4/DrawRoot.sizeDelta.x,4/DrawRoot.sizeDelta.y,0,0));
            var offset=document.Offset(model,appearance);DrawRoot.anchoredPosition=center+new Vector2(offset.x,-offset.y)*48;
            wholeFrameSize=document.Size(model,appearance);wholeFrameCenter=DrawRoot.anchoredPosition;
            headquartersPipsY=DrawRoot.anchoredPosition.y+DrawRoot.sizeDelta.y*.5f+12;
            CrownWholeSettlementRules.Configure(groundMaterial,appearance);
            var sprite=m_View.Ground.sprite;
            if(sprite!=null && upgradeFrameLease==null && (appearance==null || sprite.name==appearance.ModelSpriteKey))
                LayoutGroundShadow(sprite,appearance?.MirrorX==true);
            wholeConstructionPalette=appearance!=null&&appearance.ConstructionTintPalette>0?appearance.ConstructionTintPalette:appearance?.TintPalette??2;
            groundMaterial.SetFloat("_ConstructionAccentPalette",wholeConstructionPalette);
            SyncWholeMaterial();
        }
        public void WholeFrame(CrownAnimationData clip,float seconds)
        {
            var frame=clip.Frames[clip.PlaybackSequence.FrameAt(seconds)];
            if(!BbxCommon.ResourceApi.TryGetPreparedAnimationSprite(frame.SpriteKey,out var sprite)||sprite==null)throw new System.InvalidOperationException("Whole headquarters animation is not prepared: "+frame.SpriteKey);
            var uv=frame.SourceUv;
            var frameAppearance=wholeDocument!=null && frame.SourceUv==new Rect(0,0,1,1)?System.Array.Find(wholeDocument.Models,a=>a.ModelSpriteKey==frame.SpriteKey):null;
            CrownWholeSettlementRules.Configure(groundMaterial,frameAppearance??wholeAppearance);
            groundMaterial.SetFloat("_WholeAccentPalette",frameAppearance?.TintPalette??wholeConstructionPalette);
            groundMaterial.SetVector("_ArchitectureUv",new Vector4(uv.x,uv.y,uv.width,uv.height));
            var size=new Vector2(wholeFrameSize.x,wholeFrameSize.x*sprite.texture.height*uv.height/(sprite.texture.width*uv.width));
            DrawRoot.sizeDelta=size*(48*frame.Scale);DrawRoot.anchoredPosition=wholeFrameCenter+Vector2.Scale(frame.Offset,size)*48;
            groundMaterial.SetVector("_MatteFeatherUv",new Vector4(4/DrawRoot.sizeDelta.x,4/DrawRoot.sizeDelta.y,0,0));
            // Bind only after sizing. The first frame can still use the previous tier's canvas.
            if(upgradeFrameLease?.Sprite!=sprite)
            {
                ApplyWholeModel(sprite);
                upgradeFrameLease=BbxCommon.ResourceApi.RetainAnimationSprite(sprite);
            }
            LayoutGroundShadow(sprite,wholeAppearance?.MirrorX==true);
            SyncWholeMaterial();
        }
        public void WholeConstruction(Sprite source,Sprite target,CrownAnimationData clip,float seconds,Rect region,bool fullFrame=false)
        {
            var frame=clip.Frames[clip.PlaybackSequence.FrameAt(seconds)];
            if(!BbxCommon.ResourceApi.TryGetPreparedAnimationSprite(frame.SpriteKey,out var sprite)||sprite==null)throw new System.InvalidOperationException("Whole construction frame is not prepared: "+frame.SpriteKey);
            if(frame.SourceUv==new Rect(0,0,1,1)&&frame.Scale==1&&frame.Offset==Vector2.zero)
            {
                if(sprite.texture==target.texture){WholeModel(target);SyncWholeMaterial();return;}
                if(fullFrame&&sprite.texture==source.texture){WholeModel(source);SyncWholeMaterial();return;}
            }
            m_View.Ground.sprite=source;
            groundMaterial.SetInt("_GroundCutCount",0);groundMaterial.SetFloat("_SettlementTransition",1);
            groundMaterial.SetFloat("_ReceiveGroundShadow",0);
            groundMaterial.SetFloat("_SettlementUpgrade",1);groundMaterial.SetFloat("_SettlementRegisteredFrame",1);
            groundMaterial.SetFloat("_SettlementWholeConstruction",fullFrame?1:0);
            if(fullFrame)region=new Rect(0,0,1,1);
            groundMaterial.SetFloat("_SettlementProgress",Mathf.Clamp01(seconds/clip.Duration));
            groundMaterial.SetTexture("_SettlementTarget",target.texture);groundMaterial.SetTexture("_SettlementBase",source.texture);
            groundMaterial.SetVector("_SettlementRegion",new Vector4(region.xMin,region.yMin,region.xMax,region.yMax));
            groundMaterial.SetTexture("_SettlementFrame",sprite.texture);
            if(upgradeFrameLease?.Sprite!=sprite){var previous=upgradeFrameLease;upgradeFrameLease=BbxCommon.ResourceApi.RetainAnimationSprite(sprite);previous?.Dispose();}
            var uv=frame.SourceUv;groundMaterial.SetVector("_SettlementFrameUv",new Vector4(uv.x,uv.y,uv.width,uv.height));
            var center=Vector2.one*.5f+frame.Offset;var extent=Vector2.one*(frame.Scale*.5f);
            groundMaterial.SetVector("_SettlementFrameRect",new Vector4(center.x-extent.x,center.y-extent.y,center.x+extent.x,center.y+extent.y));
            SyncWholeMaterial();
        }
        private void SyncWholeMaterial()
        {
            var shadow=m_View.GroundShadow;
            Vector2 position=shadowCenter-DrawRoot.anchoredPosition;
            if(shadow.rectTransform.anchoredPosition!=position)shadow.rectTransform.anchoredPosition=position;
            shadow.enabled=shadowTexture!=null && IsModelVisible;
            NotifyRenderingChanged();
        }
        private BbxCommon.AnimationSpriteLease upgradeFrameLease;
        private readonly Vector4[] settlementEdges=new Vector4[16];
        private static readonly int[] settlementSubjectIds={Shader.PropertyToID("_SettlementSubject0"),Shader.PropertyToID("_SettlementSubject1")};
        public void WholeTransition(Sprite source,Sprite target,CrownAnimationData animation,float seconds,Sprite factionBase=null,bool wholeArtwork=false)
        {
            if(source==null || target==null)throw new System.InvalidOperationException("Missing complete settlement transition sprite");
            var track=animation?.SettlementBody??throw new System.InvalidOperationException("Missing complete settlement body animation");
            if(seconds<=0){WholeModel(source);return;}
            if(seconds>=animation.Duration){WholeModel(target);return;}
            var pose=track.Sample(animation.PlaybackSequence,seconds);
            var baseModel=BbxCommon.DataApi.GetData<CrownSettlementModelCsvData>(track.BaseModelId);
            var baseSprite=factionBase??BbxCommon.ResourceApi.LoadSprite(baseModel.ModelSpriteKey);
            if(baseSprite==null)throw new System.InvalidOperationException("Missing complete settlement foundation sprite");
            m_View.Ground.sprite=source;
            groundMaterial.SetInt("_GroundCutCount",0);
            groundMaterial.SetFloat("_ReceiveGroundShadow",0);
            groundMaterial.SetTexture("_SettlementTarget",target.texture);
            groundMaterial.SetTexture("_SettlementBase",baseSprite.texture);
            groundMaterial.SetFloat("_SettlementProgress",Mathf.Clamp01(seconds/animation.Duration));
            groundMaterial.SetFloat("_SettlementReverse",track.Kind==ECrownSettlementTransitionKind.Demolish?1:0);
            groundMaterial.SetVector("_SettlementRegion",new Vector4(track.Region.xMin,track.Region.yMin,track.Region.xMax,track.Region.yMax));
            for(int i=0;i<2;i++)
            {
                var r=i<track.Subjects.Length?track.Subjects[i]:default;
                groundMaterial.SetVector(settlementSubjectIds[i],new Vector4(r.xMin,r.yMin,r.xMax,r.yMax));
                var outline=i==0?track.Outline0:track.Outline1;
                for(int j=0;j<8;j++)
                {
                    if(j>=outline.Length){settlementEdges[i*8+j]=default;continue;}
                    var a=outline[j];var b=outline[(j+1)%outline.Length];
                    settlementEdges[i*8+j]=new Vector4(a.x,a.y,b.x,b.y);
                }
            }
            groundMaterial.SetVectorArray("_SettlementEdges",settlementEdges);
            groundMaterial.SetVector("_SettlementCounts",new Vector4(track.Outline0.Length,track.Outline1.Length,0,0));
            groundMaterial.SetVector("_SettlementBodyPose",new Vector4(pose.Growth,pose.Breakup,pose.Drop,pose.Opacity));
            bool upgrade=!wholeArtwork&&!string.IsNullOrEmpty(track.UpgradeAnimationId);
            groundMaterial.SetFloat("_SettlementUpgrade",upgrade?1:0);
            groundMaterial.SetFloat("_SettlementRegisteredFrame",0);
            groundMaterial.SetFloat("_SettlementWholeConstruction",track.Region==new Rect(0,0,1,1)?1:0);
            if(!upgrade)
            {
                groundMaterial.SetTexture("_SettlementFrame",null);
                upgradeFrameLease?.Dispose();upgradeFrameLease=null;
            }
            if(upgrade)
            {
                var clip=CrownAnimationRules.Presentation(track.UpgradeAnimationId);
                var frame=clip.Frames[clip.PlaybackSequence.FrameAt(seconds)];
                BbxCommon.ResourceApi.TryGetPreparedAnimationSprite(frame.SpriteKey,out var sprite);
                if(sprite==null)throw new System.InvalidOperationException("Missing authored upgrade frame: "+frame.SpriteKey);
                var uv=frame.SourceUv;
                // UpgradeSize is authored against the village canvas width. A square
                // atlas cell must remain square in world pixels on portrait villages.
                var canvas=m_View.Ground.rectTransform.rect.size;
                var scale=new Vector2(track.UpgradeSize,track.UpgradeSize*canvas.x/canvas.y);
                var center=track.UpgradePoint+Vector2.Scale(frame.Offset,scale);
                var extent=scale*(frame.Scale*.5f);
                groundMaterial.SetTexture("_SettlementFrame",sprite.texture);
                if(upgradeFrameLease?.Sprite!=sprite)
                {var prior=upgradeFrameLease;upgradeFrameLease=BbxCommon.ResourceApi.RetainAnimationSprite(sprite);prior?.Dispose();}
                groundMaterial.SetVector("_SettlementFrameUv",new Vector4(uv.x,uv.y,uv.width,uv.height));
                groundMaterial.SetVector("_SettlementFrameRect",new Vector4(center.x-extent.x,center.y-extent.y,center.x+extent.x,center.y+extent.y));
                var roof=track.UpgradeRoofRegion;
                groundMaterial.SetVector("_SettlementFrameRoof",new Vector4(roof.xMin,roof.yMin,roof.xMax,roof.yMax));
                groundMaterial.SetFloat("_SettlementFrameTintProfile",track.UpgradeTintProfile);
            }
            groundMaterial.SetFloat("_SettlementTransition",1);
            SyncWholeMaterial();
        }
        public RectTransform DrawRoot=>m_View.Ground.rectTransform;
        public RectTransform FlagDrawRoot=>m_View.Flag.rectTransform;
        public RectTransform BusyDrawRoot=>m_View.BusyIcon.rectTransform;
        public void ShowBusy(CrownOrderKind order,bool visible,bool headquarters,bool recruitedThisTurn=false)
        {
            bool busy=visible && (order!=CrownOrderKind.None || recruitedThisTurn);
            var position=FlagDrawRoot.anchoredPosition+(headquarters?Vector2.zero:new Vector2(-26,4));
            if(BusyDrawRoot.anchoredPosition!=position)BusyDrawRoot.anchoredPosition=position;
            if(m_View.BusyIcon.gameObject.activeSelf==busy)return;
            busyTime=0;m_View.BusyIcon.gameObject.SetActive(busy);TickBusy(0);
        }
        public void TickBusy(float seconds)
        {
            if(!m_View.BusyIcon.gameObject.activeSelf || m_View.BusyFrames==null || m_View.BusyFrames.Length!=8)return;
            // Drain for 2.4s, hold the empty glass for 1s, then flip in twelve poses over .6s.
            busyTime=Mathf.Repeat(busyTime+Mathf.Max(0,seconds),4f);
            bool flipping=busyTime>=3.4f;
            int frame=Mathf.Min(7,Mathf.FloorToInt(busyTime*7/2.4f));
            var sprite=m_View.BusyFrames[frame];
            var rotation=Quaternion.Euler(0,0,flipping?-15*(1+Mathf.Min(11,Mathf.FloorToInt((busyTime-3.4f)/.05f))):0);
            if(m_View.BusyIcon.sprite==sprite && BusyDrawRoot.localRotation==rotation)return;
            m_View.BusyIcon.sprite=sprite;BusyDrawRoot.localRotation=rotation;
        }
        public RectTransform CaptureDrawRoot=>m_View.CapturePips.rectTransform;
        public RectTransform ProsperityDrawRoot=>m_View.ProsperityPips.rectTransform;
        protected override void OnCrownInit()
        {
            surface=m_View.Ground.material;
            orderMaterial=m_View.Order.fontSharedMaterial;
            orderLayer=m_View.Order.gameObject.layer;
        }
        private static Material MaskMarkerMaterial(Material material)=>StencilMaterial.Add(
            material,CrownSpriteOrder.UnitStencilBit,StencilOp.Keep,CompareFunction.NotEqual,
            ColorWriteMask.All,CrownSpriteOrder.UnitStencilBit,0);
        private void SetMarkerMask(bool enabled)
        {
            if(maskMarkers==enabled)return;
            maskMarkers=enabled;
            // Keep the shared stencil variants for the lifetime of the pooled View.
            if(enabled && maskedBusyMaterial==null)
            {
                maskedBusyMaterial=MaskMarkerMaterial(m_View.BusyIcon.DefaultMaterial);
                maskedPipMaterial=MaskMarkerMaterial(m_View.CaptureMaterial);
                maskedOrderMaterial=MaskMarkerMaterial(orderMaterial);
            }
            m_View.BusyIcon.material=enabled?maskedBusyMaterial:null;
            var pipMaterial=enabled?maskedPipMaterial:m_View.CaptureMaterial;
            m_View.CapturePips.Renderer.sharedMaterial=pipMaterial;
            m_View.ProsperityPips.Renderer.sharedMaterial=pipMaterial;
            m_View.Order.fontSharedMaterial=enabled?maskedOrderMaterial:orderMaterial;
            m_View.Order.gameObject.layer=enabled?CrownBattleSpriteViewport.Layer:orderLayer;
            if(captureMaterial!=null)ConfigureFlagStencil();
        }
        private void ConfigureFlagStencil()
        {
            captureMaterial.SetInt("_Stencil",CrownSpriteOrder.UnitStencilBit);
            captureMaterial.SetInt("_StencilReadMask",CrownSpriteOrder.UnitStencilBit);
            captureMaterial.SetInt("_StencilComp",(int)(maskMarkers?CompareFunction.NotEqual:CompareFunction.Always));
        }
        public void Bind(CrownBuildingTemplate template,Sprite sprite,Vector2 center,RectTransform front)
        {
            wholeDocument=null;wholeAppearance=null;
            template.Validate();
            if(sprite==null)throw new System.InvalidOperationException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0851")+template.SpriteKey);
            if(groundMaterial!=null){groundMaterial.SetTexture("_SettlementFrame",null);ReleaseMaterial(groundMaterial);}
            upgradeFrameLease?.Dispose();upgradeFrameLease=null;
            groundMaterial=new Material(template.UseChromaMatte?m_View.MatteSurface:surface){name="CrownVillageGround:"+template.Id};
            groundMaterial.SetInt("_VillageStencilOp",2);
            // Radius is measured in logical map pixels, independent of source
            // texture resolution and village model dimensions.
            groundMaterial.SetFloat("_ContactShadow",0);
            m_View.Ground.material=groundMaterial;
            CrownPlayerColors.ConfigureVillage(groundMaterial,template);
            var position=center+new Vector2(template.ModelOffset.x,-template.ModelOffset.y)*48;
            headquartersPipsY=position.y+template.ModelSize.y*24+12;
            var rect=m_View.Ground.rectTransform;rect.SetParent(front,false);
            rect.anchoredPosition=position;rect.sizeDelta=template.ModelSize*48;m_View.Ground.sprite=sprite;
            LayoutGroundShadow(sprite);
            ShowModel(true);
        }
        public void PlaceFlag(Vector2 position,RectTransform layer,bool hideBehindUnits=false)
        {
            SetMarkerMask(hideBehindUnits);
            flagGroundPosition=position;captureDropping=false;
            m_View.Flag.rectTransform.SetParent(layer,false);m_View.Flag.rectTransform.anchoredPosition=position;
            BusyDrawRoot.SetParent(layer,false);
            CaptureDrawRoot.SetParent(layer,false);ProsperityDrawRoot.SetParent(layer,false);
            CaptureDrawRoot.anchoredPosition=position+new Vector2(0,-35);
            ProsperityDrawRoot.anchoredPosition=position+new Vector2(22,0);
        }
        public void AdaptRoad(CrownBuildingTemplate template,Material terrain,CrownCell anchor,CrownMapDefinition map)
        {
            CrownTerrainPresentation.ConfigureVillageRoad(groundMaterial,template,terrain,anchor,map);
        }
        public void ShowOwnership(Sprite sprite,int color,bool visible)
        {
            // Caller supplies observer-known ownership.
            if(groundMaterial!=null)
            {
                CrownPlayerColors.ApplyVillage(groundMaterial,color,visible);

            }

        }
        public void ShowCapture(int color,int capture,int prosperity,bool owned,bool visible,bool headquarters=false)
        {
            m_View.Flag.gameObject.SetActive(visible);m_View.Flag.enabled=visible && !headquarters;
            m_View.CapturePips.gameObject.SetActive(visible && (headquarters || !owned));
            m_View.ProsperityPips.gameObject.SetActive(visible && owned && !headquarters);
            // The same pooled pips are reused; size controls radius, width controls spacing.
            m_View.CapturePips.rectTransform.sizeDelta=headquarters?new Vector2(45,11.7f):new Vector2(30,9);
            m_View.CapturePips.rectTransform.anchoredPosition=headquarters?
                new Vector2(FlagDrawRoot.anchoredPosition.x,headquartersPipsY):FlagDrawRoot.anchoredPosition+new Vector2(0,-35);
            var frames=m_View.FlagFrames;
            if(flagFrames!=frames){flagFrames=frames;windFrame=0;waving=false;windTime=0;windWait=.8f+(float)windRandom.NextDouble()*.7f;}
            m_View.Flag.sprite=flagFrames!=null && flagFrames.Length==4?flagFrames[windFrame]:null;
            if(!visible)return;
            if(captureMaterial==null)
            {
                captureMaterial=new Material(m_View.CaptureMaterial);
                ConfigureFlagStencil();
            }
            m_View.Flag.material=captureMaterial;captureMaterial.SetColor("_PlayerColor",CrownPlayerColors.Color(color));
            captureMaterial.SetFloat("_Progress",owned?1:capture/3f);
            m_View.CapturePips.Set(capture,CrownPlayerColors.Color(color));m_View.ProsperityPips.Set(prosperity,CrownPlayerColors.Color(color));
        }
        protected override void OnUiClose()
        {
            if(m_Destroying)captureDropping=false;else ResetCaptureDrop();
            RenderingChanged=null;
            // Normal Close restores the reusable View. During destruction the board
            // may already have destroyed these detached nodes; only release resources.
            if(!m_Destroying)
            {
                SetMarkerMask(false);
                m_View.Order.enabled=false;m_View.Order.rectTransform.SetParent(m_View.transform,false);
                m_View.BusyIcon.gameObject.SetActive(false);BusyDrawRoot.localRotation=Quaternion.identity;
                BusyDrawRoot.SetParent(m_View.transform,false);
                CaptureDrawRoot.SetParent(m_View.transform,false);ProsperityDrawRoot.SetParent(m_View.transform,false);
                m_View.CapturePips.gameObject.SetActive(false);
                m_View.ProsperityPips.gameObject.SetActive(false);
                m_View.Ground.transform.SetParent(m_View.transform,false);
                m_View.Flag.transform.SetParent(m_View.transform,false);
                m_View.Ground.sprite=null;
                m_View.GroundShadow.enabled=false;
                m_View.GroundShadow.texture=null;
                m_View.Flag.sprite=null;
                m_View.Flag.material=null;
                m_View.Flag.enabled=false;
                m_View.Ground.material=surface;
            }
            busyTime=0;
            wholeDocument=null;wholeAppearance=null;
            shadowSprite=null;
            if(shadowBakeMaterial!=null)shadowBakeMaterial.SetTexture(FoundationSource,null);
            ReleaseShadowTexture();
            flagFrames=null;windTime=0;windFrame=0;waving=false;
            if(captureMaterial!=null){ReleaseMaterial(captureMaterial);captureMaterial=null;}
            if(groundMaterial!=null){groundMaterial.SetTexture("_SettlementFrame",null);ReleaseMaterial(groundMaterial);groundMaterial=null;}
            upgradeFrameLease?.Dispose();upgradeFrameLease=null;
        }
        private static void ReleaseMaterial(Material material)
        {
            if(Application.isPlaying)Object.Destroy(material);else Object.DestroyImmediate(material);
        }
        protected override void OnCrownDestroy()
        {
            if(shadowBakeMaterial!=null)ReleaseMaterial(shadowBakeMaterial);
            shadowBakeMaterial=null;
            ReleaseShadowTexture();
            StencilMaterial.Remove(maskedBusyMaterial);
            StencilMaterial.Remove(maskedPipMaterial);
            StencilMaterial.Remove(maskedOrderMaterial);
            // Still-live detached nodes remain owned by this controller. Do not
            // reparent anything into a hierarchy Unity is currently destroying.
            foreach(var item in new Component[]{m_View.Order,m_View.BusyIcon,m_View.CapturePips,m_View.ProsperityPips,m_View.Ground,m_View.Flag})
            {
                if(item==null || item.transform.IsChildOf(transform))continue;
                if(Application.isPlaying)Object.Destroy(item.gameObject);else Object.DestroyImmediate(item.gameObject);
            }
        }
    }
}
