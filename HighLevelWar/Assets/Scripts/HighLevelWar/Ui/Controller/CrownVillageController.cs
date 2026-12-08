using BbxCommon.Ui;
using UnityEngine;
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
        public void ShowModel(bool visible){m_View.Ground.enabled=visible;NotifyRenderingChanged();}
        public void WholeModel(Sprite sprite)
        {
            if(sprite==null)throw new System.InvalidOperationException("Missing complete settlement sprite");
            m_View.Ground.sprite=sprite;
            // Complete models author their own transparent ground; base road cuts can erase new architecture.
            groundMaterial.SetInt("_GroundCutCount",0);
            groundMaterial.SetFloat("_SettlementTransition",0);
            groundMaterial.SetFloat("_SettlementUpgrade",0);
            groundMaterial.SetTexture("_SettlementTarget",null);
            groundMaterial.SetTexture("_SettlementBase",null);
            groundMaterial.SetTexture("_SettlementFrame",null);
            upgradeFrameLease?.Dispose();upgradeFrameLease=null;
            SyncWholeMaterial();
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
            wholeConstructionPalette=appearance!=null&&appearance.ConstructionTintPalette>0?appearance.ConstructionTintPalette:appearance?.TintPalette??2;
            groundMaterial.SetFloat("_ConstructionAccentPalette",wholeConstructionPalette);
            SyncWholeMaterial();
        }
        public void WholeFrame(CrownAnimationData clip,float seconds)
        {
            var frame=clip.Frames[clip.PlaybackSequence.FrameAt(seconds)];
            if(!BbxCommon.ResourceApi.TryGetPreparedAnimationSprite(frame.SpriteKey,out var sprite)||sprite==null)throw new System.InvalidOperationException("Whole headquarters animation is not prepared: "+frame.SpriteKey);
            if(upgradeFrameLease?.Sprite!=sprite)
            {WholeModel(sprite);upgradeFrameLease=BbxCommon.ResourceApi.RetainAnimationSprite(sprite);}
            var uv=frame.SourceUv;
            var frameAppearance=wholeDocument!=null && frame.SourceUv==new Rect(0,0,1,1)?System.Array.Find(wholeDocument.Models,a=>a.ModelSpriteKey==frame.SpriteKey):null;
            CrownWholeSettlementRules.Configure(groundMaterial,frameAppearance??wholeAppearance);
            groundMaterial.SetFloat("_WholeAccentPalette",frameAppearance?.TintPalette??wholeConstructionPalette);
            groundMaterial.SetVector("_ArchitectureUv",new Vector4(uv.x,uv.y,uv.width,uv.height));
            var size=new Vector2(wholeFrameSize.x,wholeFrameSize.x*sprite.texture.height*uv.height/(sprite.texture.width*uv.width));
            DrawRoot.sizeDelta=size*(48*frame.Scale);DrawRoot.anchoredPosition=wholeFrameCenter+Vector2.Scale(frame.Offset,size)*48;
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
            groundMaterial.SetVector("_ContactUV",new Vector4(1.5f/(template.ModelSize.x*48),1.5f/(template.ModelSize.y*48),0,0));
            m_View.Ground.material=groundMaterial;
            CrownPlayerColors.ConfigureVillage(groundMaterial,template);
            var position=center+new Vector2(template.ModelOffset.x,-template.ModelOffset.y)*48;
            headquartersPipsY=position.y+template.ModelSize.y*24+12;
            var rect=m_View.Ground.rectTransform;rect.SetParent(front,false);
            rect.anchoredPosition=position;rect.sizeDelta=template.ModelSize*48;m_View.Ground.sprite=sprite;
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
                m_View.Flag.sprite=null;
                m_View.Flag.material=null;
                m_View.Flag.enabled=false;
                m_View.Ground.material=surface;
            }
            busyTime=0;
            wholeDocument=null;wholeAppearance=null;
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
