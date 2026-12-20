using BbxCommon;
using System;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed partial class CrownUnitController : CrownUiControllerBase<CrownUnitView>
    {
        private Sprite standing;
        private Sprite m_ReloadStatusSprite;
        private AnimationSpriteLease standingLease;
        private int playerColor;
        private bool dimmed;
        private const float FlyingShadowOffset=2;
        private const float GroundShadowFeatherScale=1.65f;
        private const float GroundShadowDepthFeatherScale=3f;
        private bool hasSp,numbersShown,foreground,isFlying;
        private int cellDrawOrder,foregroundPriority;
        private SpriteRenderer[] bodyRenderers,footerRenderers;
        private UnityEngine.UI.Graphic[] overlayGraphics;
        private RectTransform foregroundStatusParent;
        private int normalGraphicLayer;
        private int normalSpriteLayer,normalEffectLayer;
        private void SetNativeForeground(bool active)
        {
            bodyRenderers??=new[]{m_View.Unit.Renderer,m_View.PoseEcho.Renderer,m_View.HitFlash.Renderer,m_View.TemporaryShieldGlow.Renderer,m_View.HeroHalo.Renderer,m_View.HeroRing.Renderer};
            footerRenderers??=m_View.UnitFooter.GetComponentsInChildren<SpriteRenderer>(true);
            overlayGraphics??=m_View.StatusTextLayer.GetComponentsInChildren<UnityEngine.UI.Graphic>(true);
            if(active){normalSpriteLayer=m_View.Unit.Renderer.gameObject.layer;normalEffectLayer=m_View.Effect.Renderer.gameObject.layer;normalGraphicLayer=overlayGraphics.Length>0?overlayGraphics[0].gameObject.layer:CrownBattleSpriteViewport.Layer;}
            foreach(var renderer in bodyRenderers)renderer.gameObject.layer=active?CrownBattleSpriteViewport.ForegroundLayer:normalSpriteLayer;
            m_View.Effect.Renderer.gameObject.layer=active?CrownBattleSpriteViewport.ForegroundLayer:normalEffectLayer;
            m_View.Effect.Renderer.sortingOrder=active?CrownSpriteOrder.Projectile+100: CrownSpriteOrder.Effects;
            foreach(var renderer in footerRenderers)renderer.gameObject.layer=active?CrownBattleSpriteViewport.ForegroundLayer:normalSpriteLayer;
            foreach(var graphic in overlayGraphics)graphic.gameObject.layer=active?CrownBattleSpriteViewport.ForegroundLayer:normalGraphicLayer;
            // TMP can create inline sprite submeshes after the status graphics were cached.
            var feedback=m_View.Feedback.rectTransform;
            for(int i=0;i<feedback.childCount;i++)feedback.GetChild(i).gameObject.layer=feedback.gameObject.layer;
        }
        public void SetDrawOrder(int order)
        {cellDrawOrder=order;if(!foreground && m_View.DrawingGroup.sortingOrder!=order)m_View.DrawingGroup.sortingOrder=order;}
        public Action<CrownUnitController> DepthChanged {get;set;}
        public Action<CrownUnitController> VisualChanged {get;set;}
        private int lastDepthUnit=-1;
        private bool buildingOcclusion=true;
        public int FootprintWidth {get;private set;}=1;
        public int FootprintHeight {get;private set;}=1;
        public Rect DrawingRect=>new Rect(DrawRoot.anchoredPosition+DrawBounds.anchoredPosition-DrawBounds.sizeDelta*.5f,DrawBounds.sizeDelta);
        private Vector2 lastDrawPosition;
        private Sprite copiedSprite;
        private Material copiedMaterial;
        private Color copiedColor;
        private Vector2 copiedPosition,copiedSize;
        private Vector3 copiedScale;
        private Quaternion copiedRotation;
        private bool copiedEnabled,copiedForeground;
        private bool facingLeft,canTurn=true;
        private Vector2 motion,modelOffset=new(0,3);
        private float modelSize=46;
        private float healingEffectOpacity=1;
        private float facingCenterX,poseScale=1,poseRasterPadding;
        private Vector2 poseOffset;
        private CrownPresentationData m_HaloPresentation;
        private bool m_Hero,m_HeroAlive;
        private CrownAnimationData m_HaloIdle;
        private FrameAnimationResourceScope m_HaloIdleResources;
        private Vector2? m_HaloIdleSole;
        private float shieldPulseSeconds;
        private bool shieldBreaking;
        // Presentation-only randomness must not consume the battle's random stream.
        private static readonly System.Random breathingRandom=new();
        private int breathingFrame;
        private float breathingRemaining;
        private bool breathingActive;
        private bool idlePoseDirty=true,emptyUnitStatus;
        private CrownUnitPoses breathingPoses;
        private readonly FrameAnimationViewResources animationImages=new();
        private FrameAnimationRuntime breathingRuntime;
        private FrameAnimationResourceScope breathingResources,pendingBreathingResources;
        private CrownAnimationData pendingBreathing;
        private CrownAnimationData breathingClip;
        private readonly Vector3[] boundsCorners=new Vector3[4];
        public int DrawnUnitId {get;private set;}=-1;
        public RectTransform DrawRoot=>m_View.UnitLayer;
        public RectTransform DrawBounds=>m_View.UnitBounds;
        public RectTransform OcclusionRoot=>m_View.OcclusionLayer;
        public bool HasDrawnUnit=>m_View.Unit.enabled && m_View.Unit.sprite!=null;
        public bool HasHeroDrawing=>m_Hero;
        internal CrownUnitPoses DrawLayout=>breathingPoses;
        internal bool DrawFacingLeft=>facingLeft;
        public Vector2 DrawPosition=>m_View.UnitLayer.anchoredPosition+SharedMotion;
        protected override void OnCrownInit()
        {m_View.Status.enabled=m_View.Feedback.enabled=false;m_ReloadStatusSprite=m_View.ReloadIcon.sprite;}

        public void ShowShieldPulse(bool breaking)
        {
            if(!HasDrawnUnit || !m_View.ShieldTrack.enabled)return;
            shieldBreaking=breaking;shieldPulseSeconds=breaking?.35f:.7f;
            UpdateShieldPulse(0);
        }
        protected override void OnCrownUpdate(float deltaTime)
        {
            UpdateImpactOverlay(deltaTime);
            UpdateTemporaryShield(deltaTime);UpdateShieldPulse(deltaTime);
            if(m_HaloIdleResources!=null)RefreshHeroHaloEligibility();
            UpdateDisplayVisibility(CrownPreferences.BattleDetailsHeld);
            UpdateStatusPreview(deltaTime);
        }
        private void UpdateDisplayVisibility(bool alt)
        {
            if(alt!=numbersShown){numbersShown=alt;RefreshNumbers();}
            bool show=alt || CrownPreferences.Current.BattleDisplayMode==CrownBattleDisplayMode.Standard;
            if(show==showUnitUi)return;
            showUnitUi=show;
            m_View.StatusTextFooter.gameObject.SetActive(show);
            m_View.ReloadIcon.gameObject.SetActive(show);
            m_View.ShieldPulse.gameObject.SetActive(show);
            m_View.TemporaryShieldIcon.gameObject.SetActive(show);
            for(int row=0;row<statusBars.Length;row++)UpdateStatusTrackVisibility(row);
            RefreshStatusTextLayer();
        }
        // Gameplay and visibility remain authoritative in the battle; this is only drawing eligibility.
        public void SetHeroHaloEligibility(bool aliveAndVisible)
        {
            if(m_HeroAlive==aliveAndVisible)return;
            m_HeroAlive=aliveAndVisible;RefreshHeroHaloEligibility();
        }
        private void ClearHeroHalo()
        {
            m_HaloPresentation=null;m_Hero=m_HeroAlive=false;
            ResetHeroHaloAnchor();
            m_View.HeroHalo.enabled=false;
            m_View.HeroRing.enabled=false;
        }
        private void ResetHeroHaloAnchor()
        {
            m_HaloIdle=null;m_HaloIdleSole=null;
            m_HaloIdleResources?.Dispose();m_HaloIdleResources=null;
        }

        private bool PrepareHeroHaloAnchor()
        {
            if(!m_Hero || breathingPoses==null || m_HaloIdleSole.HasValue)return true;
            m_HaloIdle??=m_IdleGroup=="Idle" && breathingClip!=null
                ?breathingClip:CrownAnimationRules.Select("Idle",m_IdleModelId,random:breathingRandom);
            var runtime=breathingClip==m_HaloIdle
                ?breathingRuntime:(m_HaloIdleResources??=new FrameAnimationResourceScope()).Get(m_HaloIdle);
            if(runtime==null)return false;

            var frame=runtime.Sequence.Frames[0];var sprite=runtime.SpriteAt(0);
            var foot=frame.Foot;
            if(foot.w>foot.z)
            {
                if(!isFlying)foot.y+=CrownUnitPoses.GroundContactOffset(frame.FootEdgeYOffsets);
                var bounds=sprite.bounds;
                float size=breathingPoses.MapSize*frame.Scale*(1+2*frame.RasterPadding);
                float scale=size/Mathf.Max(.001f,Mathf.Max(bounds.size.x,bounds.size.y));
                m_HaloIdleSole=breathingPoses.RegisteredCenter(frame.Offset,false)+
                    Vector2.Scale(new Vector2(foot.x-.5f,foot.y-.5f),bounds.size)*scale;
            }
            else m_HaloIdleSole=statusFooterOffset+Vector2.down*19;
            m_HaloIdleResources?.Dispose();m_HaloIdleResources=null;
            return true;
        }

        private void RefreshHeroHaloEligibility()
        {
            bool ready=PrepareHeroHaloAnchor();
            m_View.HeroHalo.enabled=m_HeroAlive && ready && m_HaloIdleSole.HasValue &&
                HasDrawnUnit && m_HaloPresentation!=null;
            m_View.HeroRing.enabled=m_View.HeroHalo.enabled;UpdateHeroHalo();
        }
        private static readonly int FootEllipse=Shader.PropertyToID("_FootEllipse");
        private Vector2 FootBaseline=>SharedMotion+statusFooterOffset+Vector2.down*19;
        private void UpdateHeroHalo()
        {
            var data=m_HaloPresentation;
            var halo=m_View.HeroHalo;
            if(!halo.enabled)return;
            var color=data.HeroHaloColor;
            color.a=Mathf.Clamp01(color.a*(dimmed?data.HeroHaloActedBrightness:1))*m_View.Unit.color.a;
            var auraColor=color;auraColor.a*=.8f;
            halo.color=auraColor;
            var size=Vector2.Scale(data.HeroHaloSize,new Vector2(FootprintWidth,FootprintHeight));
            var ellipse=halo.material.GetVector(FootEllipse);
            // Keep the ellipse centre on the sole as its canvas stretches.
            var canvasOffset=Vector2.Scale(new Vector2(.5f-ellipse.x,.5f-ellipse.y),size);
            halo.rectTransform.sizeDelta=size;
            var sole=m_HaloIdleSole.Value;
            if(breathingPoses.ResolveFacing(facingLeft))sole.x=2*breathingPoses.FacingCenterX-sole.x;
            halo.rectTransform.anchoredPosition=SharedMotion+sole+data.HeroHaloOffset+canvasOffset;
            m_View.HeroRing.color=color;
            m_View.HeroRing.rectTransform.sizeDelta=halo.rectTransform.sizeDelta;
            m_View.HeroRing.rectTransform.anchoredPosition=halo.rectTransform.anchoredPosition;
        }
        private void RefreshNumbers()
        {
            bool visible=numbersShown && DrawnUnitId>=0;
            m_View.StatIcons[2].gameObject.SetActive(hasSp);
            m_View.StatValues[2].gameObject.SetActive(hasSp);
            if(m_View.AltStats.activeSelf==visible)return;
            m_View.AltStats.SetActive(visible);m_View.AltValuesRoot.gameObject.SetActive(visible);
            RefreshStatusTextLayer();
        }
        private void ClearShieldPulse(){shieldPulseSeconds=0;m_View.ShieldPulse.enabled=false;}
        private void UpdateShieldPulse(float deltaTime)
        {
            if(shieldPulseSeconds<=0)return;
            shieldPulseSeconds=Mathf.Max(0,shieldPulseSeconds-deltaTime);
            var pulse=m_View.ShieldPulse;
            pulse.enabled=shieldPulseSeconds>0 && HasDrawnUnit && m_View.ShieldTrack.enabled;
            if(!pulse.enabled)return;
            float t=1-shieldPulseSeconds/(shieldBreaking?.35f:.7f);
            float fade=shieldBreaking?1-t:Mathf.Min(t*6,1)*Mathf.Min((1-t)*4,1);
            pulse.color=new Color(1,1,1,fade*Mathf.Lerp(.45f,1,CrownPreferences.Current.Flash));
            pulse.rectTransform.localScale=Vector3.one*(shieldBreaking?Mathf.Lerp(1,1.45f,t):Mathf.Lerp(.8f,1,t));
            pulse.rectTransform.anchoredPosition=(Vector2)m_View.UnitFooter.InverseTransformPoint(m_View.StatIcons[1].rectTransform.position)+new Vector2(0,shieldBreaking?4*t:0);
        }
        protected override void OnTypographyChanged()
        {
            float scale=1f;
            m_View.Status.rectTransform.sizeDelta=new Vector2(14*scale,16*scale);
            m_View.StatusBacking.rectTransform.sizeDelta=new Vector2(14*scale,11*scale);
            var position=new Vector2(16,-14+8*(scale-1));
            m_View.Status.rectTransform.anchoredPosition=position;m_View.StatusBacking.rectTransform.anchoredPosition=position;
            m_View.Feedback.rectTransform.sizeDelta=new Vector2(64*scale,28*scale);
        }
        public void Bind()=>Bind(null);
        internal void Bind(CrownBoardController board)
        {
            ClearStatusBars();
            statusBarBoard=board;
            m_View.ReloadIcon.sprite=m_ReloadStatusSprite;m_View.ReloadIcon.enabled=false;
            m_FeedbackWorld=null;
            ReleaseForeground();foregroundStatusParent=null;DepthChanged=VisualChanged=null;lastDepthUnit=-1;buildingOcclusion=true;
            ClearPoseEcho();
            ClearAnimationEffect();ClearAnimationBackdrop();
            ClearHeroHalo();ClearTemporaryShield();
            hasSp=false;isFlying=false;numbersShown=CrownPreferences.BattleDetailsHeld;
            m_View.AltStats.SetActive(false);m_View.AltValuesRoot.gameObject.SetActive(false);
            ClearStatusPreview();foreground=false;emptyUnitStatus=false;idlePoseDirty=true;occlusionDirty=true;
            m_View.Feedback.text="";m_View.Feedback.enabled=false;
            breathingActive=false;
            StopImpactOverlay();ClearElementalHit();stunSurfaceStart=frozenSurfaceStart=thawSurfaceStart=-1;standing=null;DrawnUnitId=-1;m_View.Unit.enabled=false;m_View.Effect.enabled=false;motion=Vector2.zero;modelOffset=new Vector2(0,3);modelSize=46;
            healingEffectOpacity=1;
            facingLeft=false;canTurn=true;facingCenterX=0;poseScale=1;poseRasterPadding=0;poseOffset=Vector2.zero;poseHead=Vector3.zero;
            idleShadowContact=default;SetPoseFoot(null,default);ClearShieldPulse();
            m_View.Unit.rectTransform.localScale=Vector3.one;m_View.Unit.color=Color.white;
            SetStatusLayout(new CrownUnitFootprint(default));m_View.HitFlash.enabled=false;
            m_View.GroundShadow.enabled=false;
            UpdateDisplayVisibility(numbersShown);
        }
        public void Paint(Sprite sprite,int color)
        {
            if(standing==sprite && playerColor==color && HasDrawnUnit)return;
            var priorStanding=standingLease;standingLease=ResourceApi.RetainAnimationSprite(sprite);
            standing=sprite;playerColor=color;priorStanding?.Dispose();
            animationImages.Bind(m_View.Unit,sprite);m_View.Unit.enabled=sprite!=null;
            RegisterStandingPreview();
            CrownPlayerColors.Apply(m_View.Unit,color,false,CrownDyePass.WorldUnit);
            idlePoseDirty=true;occlusionDirty=true;SyncUnitParts();
        }
        
        
        public void AttachLayers(RectTransform units,RectTransform overlays,Vector2 offset,RectTransform occludedUnits,RectTransform foregroundStatus=null)
        {
            foregroundStatusParent=foregroundStatus;
            Attach(m_View.UnitLayer,units,offset);
            Attach(m_View.OverlayLayer,overlays,offset);
            RefreshStatusTextLayer();
            Attach(m_View.OcclusionLayer,occludedUnits,offset);
            Attach(m_View.GroundLayer,m_View.UnitLayer,Vector2.zero);
            NotifyDepthChanged();
        }
        public void SetForeground(RectTransform units,RectTransform overlays,RectTransform foregroundStatus,bool active,int priority=0)
        {
            if(m_Destroying || m_View==null || m_View.UnitLayer==null)return;
            foregroundStatusParent=foregroundStatus;
            if(active && !IsShown())return;
            if(foreground==active){if(active && foregroundPriority!=priority){foregroundPriority=priority;m_View.DrawingGroup.sortingOrder=CrownSpriteOrder.Foreground+priority;}return;}
            SetNativeForeground(active);foreground=active;
            if(active)
            {
                foregroundPriority=priority;m_View.DrawingGroup.sortingOrder=CrownSpriteOrder.Foreground+priority;
            }
            else m_View.DrawingGroup.sortingOrder=cellDrawOrder;
            RefreshStatusTextLayer();
            occlusionDirty=true;SyncOcclusion();
        }
        private void ReleaseForeground()
        {
            if(foreground && !m_Destroying)SetNativeForeground(false);
            foreground=false;foregroundPriority=0;
            if(m_View.StatusTextLayer!=null && m_View.OverlayLayer!=null)RefreshStatusTextLayer();
            if(!m_Destroying && m_View.DrawingGroup!=null)m_View.DrawingGroup.sortingOrder=cellDrawOrder;
        }
        private void RefreshStatusTextLayer()
        {
            bool raised=foreground && foregroundStatusParent!=null &&
                (m_View.Feedback.enabled || m_View.AltValuesRoot.gameObject.activeSelf || (showUnitUi && m_View.TemporaryShieldTextBadge.gameObject.activeSelf));
            Attach(m_View.StatusTextLayer,raised?foregroundStatusParent:m_View.OverlayLayer,raised?m_View.OverlayLayer.anchoredPosition:Vector2.zero);
        }
        private static void Attach(RectTransform layer,Transform parent,Vector2 offset)
        {if(layer.parent!=parent)layer.SetParent(parent,false);if(layer.anchoredPosition!=offset)layer.anchoredPosition=offset;}
        public void SetBuildingOcclusion(bool eligible)
        {
            if(buildingOcclusion==eligible)return;buildingOcclusion=eligible;occlusionDirty=true;SyncOcclusion();
        }
        private bool occlusionDirty=true;
        private Vector2 statusFooterOffset;
        private void SyncStatusFooterPosition()
        {
            var offset=SharedMotion+statusFooterOffset;
            if(m_View.UnitFooter.anchoredPosition!=offset)m_View.UnitFooter.anchoredPosition=offset;
            if(m_View.StatusTextFooter.anchoredPosition!=offset)m_View.StatusTextFooter.anchoredPosition=offset;
        }
        private float statusTrackWidth;
        private void SetStatusLayout(CrownUnitFootprint footprint)
        {
            if(FootprintWidth!=footprint.Width || FootprintHeight!=footprint.Height)lastDepthUnit=-1;
            FootprintWidth=footprint.Width;FootprintHeight=footprint.Height;
            statusFooterOffset=new Vector2(0,-(footprint.Height-1)*24);
            SyncStatusFooterPosition();
            float width=footprint.Width==1?32:footprint.Width*48*.75f;
            if(statusTrackWidth==width)return;
            statusTrackWidth=width;
            for(int row=0;row<statusBars.Length;row++)
            {
                StatusTrack(row).rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width);
                if(statusBars[row].Initialized)DrawStatusBar(row);
            }
        }
        private void SyncUnitParts()
        {
            SyncModules();
            SyncGroundShadow();
            RefreshHeroHaloEligibility();NotifyDepthChanged();
            if(!HasDrawnUnit){occlusionDirty=true;SyncOcclusion();return;}
            SyncStatusFooterPosition();
            var body=m_View.Unit;var rect=body.rectTransform;
            if(copiedSprite==body.sprite && copiedMaterial==body.material && copiedColor==body.color &&
                copiedPosition==rect.anchoredPosition && copiedSize==rect.sizeDelta && copiedScale==rect.localScale &&
                copiedRotation==rect.localRotation && copiedEnabled==body.enabled && copiedForeground==foreground && !occlusionDirty)return;
            copiedSprite=body.sprite;copiedMaterial=body.material;copiedColor=body.color;
            copiedPosition=rect.anchoredPosition;copiedSize=rect.sizeDelta;copiedScale=rect.localScale;
            copiedRotation=rect.localRotation;copiedEnabled=body.enabled;copiedForeground=foreground;
            occlusionDirty=true;UpdateDrawBounds();VisualChanged?.Invoke(this);SyncOcclusion();
        }
        private void SyncGroundShadow()
        {
            var shadow=m_View.GroundShadow;
            float opacity=m_View.Unit.color.a;
            shadow.enabled=HasDrawnUnit && opacity>0;
            if(!shadow.enabled)return;

            var size=new Vector2(
                Mathf.Clamp(modelSize*.78f+(FootprintWidth-1)*31,22,120),
                Mathf.Clamp(modelSize*.34f+(FootprintHeight-1)*14,10,54));
            float centerY=-size.y*.10f;
            float centerX=2;
            if(!isFlying && poseFootWidthRatio>0)
            {
                float frameWidth=modelSize*(1+2*poseRasterPadding)*Mathf.Abs(poseScale)*poseFootWidthRatio;
                size.x=Mathf.Max(size.x,(poseFoot.w-poseFoot.z)*frameWidth*GroundShadowFeatherScale);
                var center=CrownUnitPoses.RegisteredCenter(modelOffset,poseOffset,modelSize,facingCenterX,facingLeft);
                float localCenter=(poseFoot.z+poseFoot.w)*.5f-.5f;
                centerX=center.x+localCenter*frameWidth*(facingLeft?-1:1);
                var contact=(poseShadowContact.y>0?poseShadowContact:idleShadowContact)*modelSize;
                // Keep shallow contacts close to the baseline. A deeper footprint replaces the soft mask's downward bias.
                float fit=Mathf.Clamp01(4*contact.y/size.y);
                centerY+=(contact.x+Mathf.Min(-centerY,contact.y*.3f))*fit;
                size.y=Mathf.Max(size.y,contact.y*GroundShadowDepthFeatherScale);
            }
            var position=FootBaseline+new Vector2(centerX,centerY);
            if(isFlying)position.y-=FlyingShadowOffset;
            if(shadow.rectTransform.anchoredPosition!=position)shadow.rectTransform.anchoredPosition=position;
            if(shadow.rectTransform.sizeDelta!=size)
            {
                shadow.rectTransform.sizeDelta=size;
                shadow.Refresh();
            }
            shadow.color=new Color(.06f,.09f,.12f,.72f*opacity);
        }
        private void NotifyDepthChanged()
        {
            if(DepthChanged==null)return;
            var position=DrawPosition;if(position==lastDrawPosition && lastDepthUnit==DrawnUnitId)return;
            lastDrawPosition=position;lastDepthUnit=DrawnUnitId;DepthChanged?.Invoke(this);
        }
        public void SyncOcclusion()
        {
            if(!occlusionDirty)return;occlusionDirty=false;
#if UNITY_EDITOR
            OcclusionSyncCount++;
#endif
            bool active=HasDrawnUnit && !foreground && buildingOcclusion;
            if(m_View.OcclusionLayer.gameObject.activeSelf!=active)m_View.OcclusionLayer.gameObject.SetActive(active);
            if(!active){m_View.OcclusionBody.enabled=false;SyncModules();return;}
            var front=BbxCommon.EcsApi.GetSingletonRawComponent<CrownFrontEndComponent>();
            var material=HasDrawnUnit && front!=null?front.DyeMaterial(m_View.Unit.sprite.name,playerColor,false,CrownDyePass.OccludedUnit):null;
            SyncOcclusion(material);
            SyncModules();
        }
#if UNITY_EDITOR
        internal int OcclusionSyncCount;
#endif
        private void SyncOcclusion(Material material)
        {
            bool visible=HasDrawnUnit && !foreground && material!=null;
            // Roofs use the owner's color too: a dark team-colored ghost disappears into them.
            // Keep only a small team tint on a bright silhouette so the covered body remains legible.
            var tint=Color.Lerp(CrownPlayerColors.Color(playerColor),Color.white,.85f);tint.a=.7f*m_View.Unit.color.a;
            Copy(m_View.Unit,m_View.OcclusionBody);
            if(Morphing && m_View.Unit.sprite==m_View.Unit.DefaultSprite)m_View.OcclusionBody.Renderer.SetPropertyBlock(formProperties);
            void Copy(CrownSpriteVisual source,CrownSpriteVisual target)
            {
                animationImages.Bind(target,source.sprite);target.preserveAspect=source.preserveAspect;
                Sync(source,target);
            }
            void Sync(CrownSpriteVisual source,CrownSpriteVisual target)
            {
                target.enabled=visible && source.enabled;target.material=material;target.color=tint;
                var a=source.rectTransform;var b=target.rectTransform;
                b.anchorMin=a.anchorMin;b.anchorMax=a.anchorMax;b.pivot=a.pivot;b.sizeDelta=a.sizeDelta;
                b.anchoredPosition=a.anchoredPosition;b.localScale=a.localScale;b.localRotation=a.localRotation;
            }
        }
        private void UpdateDrawBounds()
        {
            var min=new Vector2(float.PositiveInfinity,float.PositiveInfinity);var max=new Vector2(float.NegativeInfinity,float.NegativeInfinity);
            Include(m_View.Unit.rectTransform);
            if(m_DrawingModules && m_AttackingModule>=0 && m_ModuleModel.Modules.Length>1)
                Include(m_View.Modules.GetItem<CrownUnitModuleController>(0).BodyRect);
            m_View.UnitBounds.anchoredPosition=(min+max)*.5f;m_View.UnitBounds.sizeDelta=max-min;
            void Include(RectTransform rect)
            {
                rect.GetWorldCorners(boundsCorners);
                for(int i=0;i<4;i++){Vector2 p=m_View.UnitLayer.InverseTransformPoint(boundsCorners[i]);min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
            }
        }
        protected override void OnUiClose()
        {
            ClearModules();
            ReleaseForm(false);
            SetActiveStatusRows(0);statusBarBoard=null;
            m_FeedbackWorld=null;
            ReleaseForeground();DepthChanged=VisualChanged=null;lastDepthUnit=-1;buildingOcclusion=true;
            copiedSprite=null;copiedMaterial=null;
            if(!m_Destroying){ClearAnimationBackdrop();StopImpactOverlay();ClearElementalHit();ClearPoseEcho();ClearHeroHalo();ClearTemporaryShield();ClearStatusPreview();ClearStatusBars();}
            foreground=false;emptyUnitStatus=false;idlePoseDirty=true;occlusionDirty=true;
            breathingActive=false;
            breathingPoses=null;ResetBreathingResources();
            standing=null;animationImages.Dispose();standingLease?.Dispose();standingLease=null;
            DrawnUnitId=-1;
            if(!m_Destroying)
            {
                m_View.ReloadIcon.enabled=false;ClearShieldPulse();
                m_View.GroundShadow.enabled=false;
                foreach(var graphic in m_View.OcclusionLayer.GetComponentsInChildren<CrownSpriteVisual>()){graphic.enabled=false;graphic.material=null;}
            }
            if(!m_Destroying)foreach(var layer in new[]{m_View.UnitLayer,m_View.OverlayLayer,m_View.OcclusionLayer})Attach(layer,m_View.transform,Vector2.zero);
            foregroundStatusParent=null;
        }
        protected override void OnCrownShow()
        {
            statusBarsHidden=false;
            UpdateDisplayVisibility(CrownPreferences.BattleDetailsHeld);
            foreach(var layer in new[]{m_View.UnitLayer,m_View.OverlayLayer,m_View.OcclusionLayer,m_View.GroundLayer})layer.gameObject.SetActive(true);
            occlusionDirty=true;SyncUnitParts();
        }
        protected override void OnUiHide()
        {
            ReleaseForm(true);
            statusBarsHidden=true;
            ReleaseForeground();
            if(m_Destroying){SetActiveStatusRows(0);return;}
            if(activeStatusRows!=0)UpdateStatusBars(0,true);
            ClearPoseEcho();
            foreach(var layer in new[]{m_View.UnitLayer,m_View.OverlayLayer,m_View.OcclusionLayer,m_View.GroundLayer})layer.gameObject.SetActive(false);
        }
        protected override void OnCrownDestroy()
        {
            ReleaseForm(false);
            SetActiveStatusRows(0);statusBarBoard=null;
            m_FeedbackWorld=null;
            ReleaseForeground();DepthChanged=VisualChanged=null;lastDepthUnit=-1;buildingOcclusion=true;
            animationImages.Dispose();ResetBreathingResources();ResetHeroHaloAnchor();standingLease?.Dispose();standingLease=null;standing=null;
            // Return detached drawing roots to their owning View; the framework destroys the hierarchy once.
            foreach(var layer in new[]{m_View.UnitLayer,m_View.OverlayLayer,m_View.OcclusionLayer})
                if(layer!=null)Attach(layer,m_View.transform,Vector2.zero);
            foregroundStatusParent=null;
        }
        // Keep breathing in the old form until the front reaches the first occupied cell.
        private CrownFactionTerrainLayout.TerrainWave formWave;
        private float formArrival;
        private bool returningForm;
        private MaterialPropertyBlock formProperties;
        private AnimationSpriteLease sourceLease,targetLease;
        private FrameAnimationResourceScope formResources;
        private CrownAnimationData formClip;
        private Sprite targetPose;
        internal bool Morphing=>targetPose!=null;
        internal bool FormDue=>formWave!=null && (!formWave.Active || formWave.Time>=formArrival);

        internal bool ScheduleForm(CrownFactionTerrainLayout.TerrainWave wave,CrownUnitState unit)
        {
            if(wave?.Active!=true || DrawnUnitId!=unit.Id || !HasDrawnUnit || unit.Hp<=0)
            {
                ReleaseForm(true);
                return false;
            }
            string model=CrownBoardRules.UnitData(unit).VisualId;
            if(formWave==wave && returningForm==wave.Returning && (Morphing?model==m_IdleModelId:model!=m_IdleModelId))
                return true;
            ReleaseForm(true);
            if(model==m_IdleModelId)return false;
            formArrival=wave.FirstArrival(CrownBoardRules.Footprint(unit));
            float end=formArrival+CrownFactionTerrainLayout.TerrainWave.FormSeconds;
            if(wave.Time>=end)return false;
            wave.End=Mathf.Max(wave.End,end);
            formWave=wave;returningForm=wave.Returning;
            // Expiry already changed the logical model. Apply fatigue to the visible model first.
            if(returningForm)
            {
                SetIdleModel(unit,m_IdleModelId);
                Breathe(0,false,unit);
            }
            // Prepare the destination separately so it cannot replace the source before arrival.
            formClip=CrownAnimationRules.Select(CrownAnimationRules.IdleGroup(unit,model),model,random:breathingRandom);
            formResources=new FrameAnimationResourceScope();
            formResources.Request(formClip);
            return true;
        }

        internal bool HoldReturnPose(float deltaTime,CrownUnitState unit,IFrameAnimationAudioOutput audio)
        {
            if(!returningForm || formWave?.Active!=true || Morphing)return false;
            // A turn banner can pause ordinary idle updates. Even a zero-distance return
            // needs its fatigue frame before CaptureForm snapshots the source.
            Breathe(deltaTime,false,unit,audio);
            return !FormDue || !breathingActive || !formResources.Request(formClip);
        }

        // Both sprites have independent raster padding, registration, facing and atlas rectangles.
        private void SetFormFrame(bool target)
        {
            var body=m_View.Unit;
            var sprite=body.sprite;
            var rect=body.rectTransform;
            Vector2 extent=Vector2.Scale(sprite.bounds.size,body.Renderer.transform.localScale);
            extent=Vector2.Scale(extent,rect.localScale);
            var center=rect.anchoredPosition-motion;
            var uv=sprite.rect;var texture=sprite.texture;
            formProperties.SetTexture(target?"_FormTo":"_FormFrom",texture);
            formProperties.SetVector(target?"_ToPose":"_FromPose",new Vector4(center.x,center.y,extent.x,extent.y));
            formProperties.SetVector(target?"_ToUV":"_FromUV",new Vector4(uv.x/texture.width,uv.y/texture.height,uv.width/texture.width,uv.height/texture.height));
        }

        internal void CaptureForm()
        {
            CombinedFormFrame();
            formProperties??=new MaterialPropertyBlock();
            sourceLease=ResourceApi.RetainAnimationSprite(m_View.Unit.sprite);
            SetFormFrame(false);
        }

        internal void BindTargetForm()
        {
            CombinedFormFrame();
            m_View.Unit.Refresh();
            targetPose=m_View.Unit.sprite;
            targetLease=ResourceApi.RetainAnimationSprite(targetPose);
            SetFormFrame(true);
            var a=formProperties.GetVector("_FromPose");var b=formProperties.GetVector("_ToPose");
            float extent=Mathf.Max(Mathf.Max(Mathf.Abs(a.z),a.w),Mathf.Max(Mathf.Abs(b.z),b.w));
            formProperties.SetVector("_FormCanvas",new Vector4((a.x+b.x)*.5f,(a.y+b.y)*.5f+extent*.16f,
                extent*1.4f+Mathf.Abs(a.x-b.x),extent*1.72f+Mathf.Abs(a.y-b.y)));
        }

        internal void SampleForm()
        {
            float progress=(formWave.Time-formArrival)/CrownFactionTerrainLayout.TerrainWave.FormSeconds;
            if(!formWave.Active || progress>=1){ReleaseForm(true);return;}
            var body=m_View.Unit;
            var canvas=formProperties.GetVector("_FormCanvas");
            body.preserveAspect=false;
            body.rectTransform.sizeDelta=new Vector2(canvas.z,canvas.w);
            body.rectTransform.anchoredPosition=motion+new Vector2(canvas.x,canvas.y);
            body.rectTransform.localScale=Vector3.one;
            body.rectTransform.localRotation=Quaternion.identity;
            if(body.sprite!=body.DefaultSprite)animationImages.Bind(body,body.DefaultSprite);
            formProperties.SetVector("_FormPhase",new Vector4(1,Mathf.Clamp01(progress),returningForm?1:0,DrawnUnitId));
            SyncUnitParts();
            body.Renderer.SetPropertyBlock(formProperties);
            if(m_View.OcclusionBody.enabled)m_View.OcclusionBody.Renderer.SetPropertyBlock(formProperties);
        }

        private void ReleaseForm(bool restore)
        {
            if(formWave==null)return;
            formWave=null;
            if(Morphing && !m_Destroying)
            {
                var body=m_View.Unit;
                body.Renderer.SetPropertyBlock(null);
                m_View.OcclusionBody.Renderer.SetPropertyBlock(null);
                body.preserveAspect=true;
                if(restore)
                {
                    ApplyRegistration(facingLeft,poseScale,poseOffset);
                    animationImages.Bind(body,targetPose);
                    CrownPlayerColors.Apply(body,playerColor,dimmed,CrownDyePass.WorldUnit);
                    SyncUnitParts();
                }
            }
            targetPose=null;
            sourceLease?.Dispose();sourceLease=null;targetLease?.Dispose();targetLease=null;
            formResources?.Dispose();formResources=null;formClip=null;
            formProperties?.Clear();
        }

        private string m_IdleModelId,m_IdleGroup="Idle";
        private void SetIdleModel(CrownUnitState unit,string modelId)
        {
            string group=CrownAnimationRules.IdleGroup(unit,modelId);
            if(modelId==m_IdleModelId && group==m_IdleGroup)return;
            if(modelId!=m_IdleModelId)idleShadowContact=default;
            breathingActive=false;
            ResetBreathingResources();
            idlePoseDirty=true;
            m_IdleModelId=modelId;m_IdleGroup=group;
        }
        public void UnitStatus(CrownUnitState unit,bool reloading,bool unavailableThisTurn=false)
        {
            if(unit==null && emptyUnitStatus)return;
            bool unitChanged=unit?.Id!=DrawnUnitId;
            if(unitChanged || unit==null)ClearPoseEcho();
            if(unitChanged){StopImpactOverlay();ClearStatusPreview();stunSurfaceStart=-1;}
            emptyUnitStatus=unit==null;
            idlePoseDirty=true;
            if(unit==null || unit.Id!=DrawnUnitId)breathingActive=false;
            if(unit==null || unit.Id!=DrawnUnitId)ClearShieldPulse();
            DrawnUnitId=unit?.Id??-1;
            SetStatusLayout(unit==null?new CrownUnitFootprint(default):CrownBoardRules.Footprint(unit));
            m_HaloPresentation=BbxCommon.DataApi.GetData<CrownPresentationData>();
            var data=unit==null?null:CrownBoardRules.UnitData(unit);
            isFlying=data!=null && (data.Tags&ECrownUnitTag.Flying)!=0;
            m_Hero=data!=null && CrownHeroRules.IsHero(data);
            m_HeroAlive=unit!=null && unit.Hp>0;
            string modelId=data?.VisualId;
            if(unitChanged || modelId!=m_IdleModelId || !m_Hero)ResetHeroHaloAnchor();
            SetIdleModel(unit,modelId);
            BindModules(modelId,unitChanged);
            var layout=unit==null?null:BbxCommon.DataApi.GetData<CrownPresentationData>()?.Find(modelId);
            if(layout!=breathingPoses)
            {
                ResetHeroHaloAnchor();
                breathingActive=false;
                idleShadowContact=default;
                breathingPoses=layout;
                ResetBreathingResources();
            }
            // A group change can keep the same layout. Resolve its pose now so
            // presentation gaps never draw the standing sprite at default registration.
            if(layout==null)ResetBreathingResources();
            else if(breathingClip==null)
            {
                if(formClip!=null && FormDue)
                {
                    pendingBreathing=formClip;pendingBreathingResources=formResources;
                    formClip=null;formResources=null;
                }
                ChooseBreathing();
            }
            SetPoseLayout(layout);
            if(unitChanged || m_View.Unit.sprite==standing)RegisterStandingPreview();
            if(!elementalActive)m_View.HitFlash.rectTransform.sizeDelta=m_View.Unit.rectTransform.sizeDelta;
            SyncUnitParts();
            RefreshTemporaryShield(unit,unitChanged);
            bool visible=unit!=null;dimmed=visible && unavailableThisTurn;
            UpdateHeroHalo();
            m_View.StatusBacking.enabled=false;
            m_View.ReloadIcon.sprite=m_ReloadStatusSprite;
            m_View.ReloadIcon.enabled=visible && unit.Hp>0 && reloading;
            int maxShield=visible?checked(CrownBoardRules.UnitData(unit).Shield+unit.GrantedShieldCapacity):0;
            m_View.Status.enabled=false;
            hasSp=visible && CrownSkillRules.HasSpResource(unit);RefreshNumbers();
            if(!visible){ClearStatusBars();m_View.Status.text="";return;}
            RefreshStatusBar(0,unit.Hp,data.Hp,true,unitChanged);
            physicalBarrier=unit.PhysicalBarrier;magicalBarrier=unit.MagicalBarrier;
            RefreshStatusBar(1,unit.Shield+unit.TemporaryShield,maxShield+unit.TemporaryShield,true,unitChanged);
            RefreshStatusBar(2,unit.Sp,data.SpMax,hasSp,unitChanged);
            m_View.Status.text="";
            m_View.StatValues[0].text=unit.Hp.ToString();m_View.StatValues[1].text=(unit.Shield+unit.TemporaryShield).ToString();m_View.StatValues[2].text=unit.Sp.ToString();
            var battle=BbxCommon.EcsApi.GetSingletonRawComponent<CrownBattleComponent>()?.State;
            m_View.StatValues[3].text=(battle==null?data.Armor:CrownCombatRules.Armor(battle,unit)).ToString();
            CrownPlayerColors.Apply(m_View.Unit,playerColor,dimmed,CrownDyePass.WorldUnit);
            SyncUnitParts();
        }
        
        
        public void Animate(Vector2 offset,float alpha,string feedback,float progress,bool flash=false,bool empowered=false,bool blueFlash=false,bool holdIdle=false,bool elemental=false,bool shake=true)
        {
            ClearAnimationBackdrop();
            if(!elemental)ClearElementalHit();
            m_View.PoseEcho.enabled=false;
            ClearPreviousSpellEcho();
            idlePoseDirty=true;
            m_View.Unit.rectTransform.localRotation=Quaternion.identity;
            animationImages.Bind(m_View.Unit,standing);CrownPlayerColors.Apply(m_View.Unit,playerColor,dimmed,CrownDyePass.WorldUnit);m_View.Effect.enabled=false;
            motion=offset;RegisterStandingPreview();
            // Presentation gaps and feedback use the current authored idle pose.
            if(breathingRuntime!=null)
            {
                int idleFrame=holdIdle?Mathf.Clamp(breathingFrame,0,breathingRuntime.FrameCount-1):0;
                Pose(breathingRuntime.SpriteAt(idleFrame),breathingRuntime.Sequence.Frames[idleFrame],facingLeft);
            }
            float intensity=flash?CrownPreferences.Current.Flash:0;
            m_View.Unit.color=new Color(1,1,1,alpha);
            if(intensity>0 && shake && !blueFlash && CrownPreferences.Current.Shake)
                m_View.Unit.rectTransform.anchoredPosition+=new Vector2(Mathf.Sin(progress*60)*2,0);
            if(!elementalActive)animationImages.Bind(m_View.HitFlash,m_View.Unit.sprite);
            m_View.HitFlash.enabled=intensity>0 && m_View.Unit.sprite!=null;
            m_View.HitFlash.color=blueFlash?new Color(.25f,.65f,1,alpha*intensity*.8f):new Color(1,1,1,alpha*intensity*.8f);
            m_View.HitFlash.rectTransform.anchoredPosition=m_View.Unit.rectTransform.anchoredPosition;
            m_View.HitFlash.rectTransform.localScale=m_View.Unit.rectTransform.localScale;
            ShowFeedback(feedback,progress,empowered);
            SyncUnitParts();
        }

        internal void ShowFeedback(string feedback,float progress,bool empowered,bool riseFromBody=false)
        {
            // Keep feedback between this tile's badges and the health row of the tile above.
            float feedbackScale=empowered?1.5f:1;
            m_View.Feedback.enableAutoSizing=false;m_View.Feedback.fontSize=16*feedbackScale;
            m_View.Feedback.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,42);
            float height=riseFromBody?Mathf.Lerp(0,32,progress*(2-progress)):23+10*feedbackScale*progress;
            m_View.Feedback.text=feedback;m_View.Feedback.rectTransform.anchoredPosition=new Vector2(0,height);
            bool showFeedback=!string.IsNullOrEmpty(feedback);
            if(m_View.Feedback.enabled!=showFeedback)
            {
                m_View.Feedback.enabled=showFeedback;
                RefreshStatusTextLayer();
            }
            // Shield overflow plus counter damage must remain readable at the authored font size.
            float textScale=1f;
            m_View.Feedback.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                Mathf.Max(46*textScale,string.IsNullOrEmpty(feedback)?0:m_View.Feedback.preferredWidth+2*textScale));
            if(m_View.Feedback.enabled)ClampFeedbackToScreen();
            float alpha=riseFromBody?Mathf.SmoothStep(1,0,Mathf.InverseLerp(.35f,1,progress)):1;
            m_View.Feedback.color=feedback.StartsWith("+")?new Color(.6f,1,.8f,alpha):new Color(1,.9f,.6f,alpha);
        }
        private CrownShaderPresentation impactOverlayStyle;
        private CrownSpriteVisual animationBackdrop;
        private CrownSpriteVisual impactOverlayLight;
        private CrownBattleComponent impactOverlayBattle;
        private MaterialPropertyBlock impactOverlayProperties;
        private float impactOverlayAge;

        internal void StartImpactOverlay(CrownBattleComponent battle,CrownShaderPresentation style)
        {
            if(!HasDrawnUnit || style.Duration<=0)return;
            impactOverlayStyle=style;
            if(impactOverlayLight==null)
            {
                impactOverlayLight=Instantiate(m_View.HitFlash,m_View.HitFlash.transform.parent,false);
                impactOverlayProperties=new MaterialPropertyBlock();
            }
            impactOverlayLight.sprite=m_View.HitFlash.DefaultSprite;
            impactOverlayLight.preserveAspect=false;
            impactOverlayLight.material=style.Material;
            impactOverlayProperties.Clear();style.Apply(impactOverlayProperties);
            impactOverlayLight.color=Color.white;
            impactOverlayLight.rectTransform.localScale=Vector3.one;
            impactOverlayLight.rectTransform.localRotation=Quaternion.identity;
            impactOverlayLight.Renderer.sortingOrder=m_View.HitFlash.Renderer.sortingOrder+1;
            impactOverlayLight.enabled=true;
            impactOverlayBattle=battle;impactOverlayAge=0;
            UpdateImpactOverlay(0);
        }

        private void UpdateImpactOverlay(float deltaTime)
        {
            if(impactOverlayBattle==null)return;
            if(!impactOverlayBattle.PresentationBlocked)impactOverlayAge+=deltaTime;
            if(impactOverlayAge>=impactOverlayStyle.Duration){StopImpactOverlay();return;}
            var rect=impactOverlayLight.rectTransform;
            rect.sizeDelta=impactOverlayStyle.Size*modelSize;
            rect.anchoredPosition=ModelGeometryCenter(impactOverlayLight)+Vector2.up*(rect.sizeDelta.y*impactOverlayStyle.VerticalOffset);
            impactOverlayLight.Renderer.gameObject.layer=m_View.HitFlash.Renderer.gameObject.layer;
            impactOverlayProperties.SetFloat("_Progress",impactOverlayAge/impactOverlayStyle.Duration);
            impactOverlayProperties.SetFloat("_Flash",CrownPreferences.Current.Flash);
            impactOverlayLight.Renderer.SetPropertyBlock(impactOverlayProperties);
        }

        private void StopImpactOverlay()
        {
            impactOverlayBattle=null;impactOverlayStyle=null;
            if(impactOverlayLight!=null)impactOverlayLight.enabled=false;
        }

        private static Material elementalSurface;
        internal static Material ElementalSurface=>elementalSurface??=Array.Find(
            ResourceApi.LoadNativeMaterials("Crown/Art/Effects/ElementalHit"),material=>material.name=="Crown_ElementalHit");
        private Material flashSurface;
        private MaterialPropertyBlock elementalProperties;
        private bool elementalActive;
        private bool burningSurface;
        private float stunSurfaceStart=-1;
        private Vector3 poseHead;
        private Vector4 poseFoot;
        private float poseFootWidthRatio;
        private Vector2 poseShadowContact,idleShadowContact;
        private CrownSpriteVisual previousSpellEcho;
        private static readonly int ReactionTex=Shader.PropertyToID("_ReactionTex");
        private static readonly int ReactionRect=Shader.PropertyToID("_ReactionRect");
        private static readonly int ReactionLayout=Shader.PropertyToID("_ReactionLayout");
        private static readonly int Reaction=Shader.PropertyToID("_Reaction");
        private static readonly int ReactionFlash=Shader.PropertyToID("_Flash");
        private static readonly int ReactionSeed=Shader.PropertyToID("_Seed");
        private static readonly int SlowFrost=Shader.PropertyToID("_SlowFrost");
        private const float FrozenHoldSeconds=1.4f,FrozenSurfaceSeconds=2f;
        private float frozenSurfaceStart=-1,thawSurfaceStart=-1,thawSurfaceAge;
        private bool frozenSurface;
        private static readonly int CenterFireBurst=Shader.PropertyToID("_CenterFireBurst");
        private static readonly int FireburstLayout=Shader.PropertyToID("_FireburstLayout");

        public void ShowElementalHit(CrownHitType hitType,float seconds,float duration,float alpha,
            CrownShaderPresentation shader=null,bool centeredFireBurst=false,bool persistentFire=false,bool persistentFreeze=false)
        {
            var body=m_View.Unit;
            var frame=body.sprite;
            var flash=m_View.HitFlash;
            if(frame==null || flash.DefaultSprite==null || alpha<=0)
            {
                ClearElementalHit();return;
            }
            if(!elementalActive)
            {
                flashSurface=flash.material;
                animationImages.Bind(flash,null);
                flash.sprite=flash.DefaultSprite;
                flash.preserveAspect=false;
                elementalActive=true;
            }
            var material=shader?.Material??ElementalSurface;
            if(material==null){ClearElementalHit();return;}
            flash.material=material;

            var bodyRect=body.rectTransform;var flashRect=flash.rectTransform;
            // Resolve the fitted sprite, including narrow poses, before sampling it in the same frame.
            body.RefreshGeometry();
            Vector2 size=Vector3.Scale(frame.bounds.size,body.Renderer.transform.localScale);
            Vector2 drawn=Vector2.Scale(size,new Vector2(Mathf.Abs(bodyRect.localScale.x),Mathf.Abs(bodyRect.localScale.y)));
            if(drawn.x<.001f || drawn.y<.001f){ClearElementalHit();return;}
            float diameter=Mathf.Max(size.x,size.y);
            var padding=shader?.Size??Vector2.one*1.6f;
            // Leave space for detached particles in board units, independently of the sprite's aspect.
            const float margin=20f;
            padding.x=Mathf.Max(padding.x,1+2*margin/drawn.x);
            padding.y=Mathf.Max(padding.y,1+2*margin/drawn.y);
            flashRect.sizeDelta=centeredFireBurst?Vector2.one*diameter*1.52f:Vector2.Scale(size,padding);
            flashRect.anchoredPosition=centeredFireBurst?ModelGeometryCenter(flash):bodyRect.anchoredPosition;
            flashRect.localScale=bodyRect.localScale;
            flashRect.localRotation=bodyRect.localRotation;
            flash.RefreshGeometry();
            flash.color=Color.white;

            var texture=frame.texture;
            var rect=frame.packed?frame.textureRect:frame.rect;
            elementalProperties??=new MaterialPropertyBlock();
            elementalProperties.Clear();
            shader?.Apply(elementalProperties);
            if(persistentFreeze)elementalProperties.SetFloat(SlowFrost,1);
            elementalProperties.SetTexture(ReactionTex,texture);
            elementalProperties.SetVector(ReactionLayout,new Vector4(padding.x,padding.y,drawn.x,drawn.y));
            elementalProperties.SetVector(ReactionRect,new Vector4(rect.x/texture.width,rect.y/texture.height,
                rect.width/texture.width,rect.height/texture.height));
            elementalProperties.SetVector(Reaction,new Vector4((int)hitType,seconds,seconds/duration,
                alpha*(shader?.Opacity??1)*((shader?.UseHealingOpacity??(hitType==CrownHitType.HealingLight))?healingEffectOpacity:1)));
            elementalProperties.SetFloat(ReactionFlash,CrownPreferences.Current.Flash);
            elementalProperties.SetFloat(ReactionSeed,DrawnUnitId%31);
            elementalProperties.SetFloat(CenterFireBurst,centeredFireBurst?1:0);
            burningSurface=persistentFire;
            frozenSurface=persistentFreeze;
            if(persistentFire)elementalProperties.SetVector("_Effect",new Vector4(-5,0,0,0));
            if(centeredFireBurst)
                elementalProperties.SetVector(FireburstLayout,new Vector4(diameter/Mathf.Max(size.x,.001f),
                    diameter/Mathf.Max(size.y,.001f),Mathf.Sign(bodyRect.localScale.x),0));
            flash.Renderer.SetPropertyBlock(elementalProperties);
            flash.enabled=true;
        }

        private void ClearElementalHit()
        {
            if(!elementalActive)return;
            elementalActive=false;
            burningSurface=false;
            frozenSurface=false;
            var flash=m_View.HitFlash;
            flash.enabled=false;
            flash.material=flashSurface;
            flash.preserveAspect=true;
            flash.sprite=null;
            flash.rectTransform.sizeDelta=m_View.Unit.rectTransform.sizeDelta;
            flash.rectTransform.localRotation=Quaternion.identity;
        }

        public void ClearPoseEcho()
        {
            m_View.PoseEcho.enabled=false;
            animationImages.Bind(m_View.PoseEcho,null);m_View.PoseEcho.material=null;
            ClearPreviousSpellEcho();
        }
        private void ClearPreviousSpellEcho()
        {
            if(previousSpellEcho==null || !previousSpellEcho.enabled)return;
            previousSpellEcho.enabled=false;
            animationImages.Bind(previousSpellEcho,null);previousSpellEcho.material=null;
        }

        internal void ShowPreviousSpellEcho(Sprite sprite,FrameAnimationFrame frame,bool left,CrownAnimationEcho style,float seconds)
        {
            if(!style.Sample(seconds,out float scale,out float alpha)){ClearPreviousSpellEcho();return;}
            var source=m_View.Unit;
            if(previousSpellEcho==null)
                previousSpellEcho=Instantiate(m_View.PoseEcho,m_View.PoseEcho.transform.parent,false);
            var echo=previousSpellEcho;
            echo.Renderer.gameObject.layer=m_View.PoseEcho.Renderer.gameObject.layer;
            animationImages.Bind(echo,sprite);echo.material=source.material;echo.preserveAspect=source.preserveAspect;
            var rect=echo.rectTransform;
            rect.sizeDelta=Vector2.one*(modelSize*frame.RasterExtent);
            rect.anchoredPosition=CrownUnitPoses.RegisteredCenter(modelOffset,frame.Offset,modelSize,facingCenterX,canTurn && left);
            rect.localRotation=Quaternion.identity;
            rect.localScale=new Vector3(canTurn && left?-1:1,1,1)*frame.Scale*scale;
            echo.color=new Color(1,1,1,alpha);echo.enabled=true;
        }

        internal Vector2 SpellGeometryCenter
            =>DrawRoot.parent.InverseTransformPoint(m_View.Unit.Renderer.bounds.center);

        internal Vector2 SpellFramePoint(Sprite sprite,FrameAnimationFrame pose,bool left,CrownAnimationData clip,Vector2 pointShift=default)
        {
            var point=clip.SpellFocusPoint+pointShift;
            float longest=Mathf.Max(sprite.rect.width,sprite.rect.height);
            var size=sprite.rect.size*(modelSize*pose.Scale*pose.RasterExtent/longest);
            var center=CrownUnitPoses.RegisteredCenter(modelOffset,pose.Offset,modelSize,facingCenterX,false);
            var local=CrownUnitPoses.EffectPoint(center+Vector2.Scale(size,point)+clip.EffectOffset(),facingCenterX,canTurn && left);
            return DrawRoot.parent.InverseTransformPoint(DrawRoot.TransformPoint(local));
        }

        internal void SetBurningSurface(bool burning,float seconds)
        {
            if(!burning){if(burningSurface)ClearElementalHit();return;}
            if(elementalActive && !burningSurface)return;
            ShowElementalHit(CrownHitType.FireLight,seconds%.9f,.9f,m_View.Unit.color.a,persistentFire:true);
        }

        internal void SetFrozenSurface(bool frozen,float seconds)
        {
            float age;
            if(frozen)
            {
                if(frozenSurfaceStart<0)frozenSurfaceStart=seconds;
                thawSurfaceStart=-1;
                age=Mathf.Min(FrozenHoldSeconds,Mathf.Max(0,seconds-frozenSurfaceStart));
            }
            else
            {
                if(frozenSurfaceStart>=0)
                {
                    thawSurfaceStart=seconds;
                    thawSurfaceAge=Mathf.Min(FrozenHoldSeconds,Mathf.Max(0,seconds-frozenSurfaceStart));
                    frozenSurfaceStart=-1;
                }
                age=thawSurfaceStart<0?FrozenSurfaceSeconds:thawSurfaceAge+seconds-thawSurfaceStart;
                if(age>=FrozenSurfaceSeconds)
                {
                    thawSurfaceStart=-1;
                    if(frozenSurface)ClearElementalHit();
                    return;
                }
            }
            ShowElementalHit(CrownHitType.FrostHeavy,age,FrozenSurfaceSeconds,m_View.Unit.color.a,persistentFreeze:true);
        }

        internal bool SpellBodySurface(out Sprite frame,out Rect rect,out bool mirrored)
        {
            var body=m_View.Unit;
            frame=body.sprite;mirrored=facingLeft;rect=default;
            if(frame==null)return false;
            body.RefreshGeometry();
            var bounds=body.Renderer.bounds;
            var parent=DrawRoot.parent;
            var size=(Vector2)(parent.InverseTransformPoint(bounds.max)-parent.InverseTransformPoint(bounds.min))*1.6f;
            rect=new Rect((Vector2)parent.InverseTransformPoint(bounds.center)-size*.5f,size);
            return size.x>0 && size.y>0;
        }

        internal bool StunSurface(bool stunned,float seconds,out Sprite frame,out Rect rect,out Vector4 parameters,out Vector4 head)
        {
            frame=null;rect=default;parameters=default;head=default;
            if(!stunned){stunSurfaceStart=-1;return false;}
            if(stunSurfaceStart<0)stunSurfaceStart=seconds;
            float age=seconds-stunSurfaceStart-CrownPresentation.StunDelay;
            if(age<0 || ElementalSurface==null)return false;
            if(!SpellBodySurface(out frame,out rect,out var mirrored))return false;
            parameters=new Vector4(-4,age+DrawnUnitId%17*.96f,mirrored?-1:1,CrownPreferences.Current.Flash);
            if(poseHead.z>0)
            {
                const float bodyPadding=1.6f;
                float horizontal=Mathf.Abs(poseHead.x-.5f)+1.25f*poseHead.z;
                float top=poseHead.y-.5f+1.8f*poseHead.z*rect.width/rect.height;
                float padding=Mathf.Max(bodyPadding,2*Mathf.Max(horizontal,top)+.04f);
                var center=rect.center;
                rect.size*=padding/bodyPadding;
                rect.center=center;
                head=new Vector4(poseHead.x,poseHead.y,poseHead.z,padding);
            }
            return true;
        }
        public void Present(CrownAnimationPresentationStyle style,float seconds,CrownUnitState owner,CrownUnitState interaction,float motionSeconds=-1,Vector2 displacement=default,bool echoOnly=false)
        {
            var retreat=style.Motion.At(motionSeconds>=0?motionSeconds:seconds,facingLeft,owner,interaction)*48;
            motion=displacement+(echoOnly?Vector2.zero:retreat);
            ApplyRegistration(facingLeft,poseScale,poseOffset);
            m_View.HitFlash.rectTransform.anchoredPosition=m_View.Unit.rectTransform.anchoredPosition;
            m_View.HitFlash.rectTransform.localScale=m_View.Unit.rectTransform.localScale;
            SyncUnitParts();
            ShowPoseEcho(style.Echo,seconds,echoOnly?retreat:Vector2.zero);
        }
        /// <summary>Sample only the submitted Task style on the caller's presentation clock.</summary>
        public void ShowPoseEcho(CrownAnimationEcho style,float seconds,Vector2 displacement=default)
        {
            if(!HasDrawnUnit || !style.Sample(seconds,out float scale,out float alpha))
            {ClearPoseEcho();return;}
            var source=m_View.Unit;var echo=m_View.PoseEcho;
            animationImages.Bind(echo,source.sprite);echo.material=source.material;echo.preserveAspect=source.preserveAspect;
            var a=source.rectTransform;var b=echo.rectTransform;
            b.anchorMin=a.anchorMin;b.anchorMax=a.anchorMax;b.pivot=a.pivot;b.sizeDelta=a.sizeDelta;
            b.anchoredPosition=a.anchoredPosition+displacement;b.localRotation=a.localRotation;b.localScale=a.localScale*scale;
            var color=source.color;color.a*=alpha;echo.color=color;echo.enabled=true;
        }
        public void SetPoseLayout(CrownUnitPoses layout)
        {
            modelSize=layout?.MapSize??46;
            healingEffectOpacity=layout?.HealingEffectOpacity??1;
            modelOffset=layout?.MapOffset??new Vector2(0,3);
            facingCenterX=layout?.FacingCenterX??0;
            canTurn=layout?.CanTurn??true;
            ApplyRegistration(facingLeft,poseScale,poseOffset);
        }
        public void Pose(Sprite sprite,FrameAnimationFrame frame,bool left)
            =>Pose(sprite,frame,left,-1);

        private void Pose(Sprite sprite,FrameAnimationFrame frame,bool left,int attacking,CrownAnimationData walk=null,float seconds=0)
        {
            if(sprite==null || frame==null)return;
            m_AttackingModule=-1;
            if(m_ModuleModel!=null)
            {
                m_DrawingModules=(breathingRuntime!=null || ChooseBreathing()) &&
                    frame.SpriteKey.StartsWith(m_ModuleModel.VisualId,StringComparison.Ordinal) &&
                    frame.SpriteKey.Length>m_ModuleModel.VisualId.Length && frame.SpriteKey[m_ModuleModel.VisualId.Length]=='-';
                if(attacking==LegacyCombinedPose)m_DrawingModules=false;
                if(m_DrawingModules)
                {
                    m_AttackingModule=attacking;
                    bool idle=false;
                    foreach(var candidate in breathingRuntime.Sequence.Frames)
                        if(candidate.SpriteKey==frame.SpriteKey){idle=true;break;}
                    if(idle)frame=ModuleIdleFrame(0);
                    sprite=ModuleSprite(Math.Max(0,m_AttackingModule),frame);
                    DrawOtherModules(idle || m_AttackingModule>=0?null:frame,walk,seconds);
                }
            }
            m_View.Unit.rectTransform.localRotation=Quaternion.identity;
            poseHead=frame.Head;
            SetPoseFoot(sprite,frame.Foot,frame.FootEdgeYOffsets,frame.Scale*frame.RasterExtent);
            poseRasterPadding=frame.RasterPadding;
            animationImages.Bind(m_View.Unit,sprite);CrownPlayerColors.Apply(m_View.Unit,playerColor,dimmed,CrownDyePass.WorldUnit);
            ApplyRegistration(left,frame.Scale,frame.Offset);
            if(!elementalActive)animationImages.Bind(m_View.HitFlash,sprite);
            m_View.HitFlash.rectTransform.anchoredPosition=m_View.Unit.rectTransform.anchoredPosition;
            m_View.HitFlash.rectTransform.localScale=m_View.Unit.rectTransform.localScale;
            SyncUnitParts();
        }
        public void Face(bool left)
        {
            if(!HasDrawnUnit)return;
            left=canTurn && left;
            bool changed=facingLeft!=left;
            if(ApplyRegistration(left,poseScale,poseOffset)||changed){idlePoseDirty=true;SyncUnitParts();}
        }
        public void Breathe(float deltaTime,bool presenting,CrownUnitState actor=null,IFrameAnimationAudioOutput audioOutput=null)
        {
            if(TickModuleIdles(deltaTime))
            {
                if(presenting && m_AttackingModule>=0 && m_DrawingModules)
                {
                    DrawOtherModules(null);
                    SyncModules();
                }
                idlePoseDirty=true;
            }
            if(presenting || DrawnUnitId<0 || !HasDrawnUnit || breathingPoses==null)
            {breathingActive=false;return;}
            bool changed=false;
            if(!breathingActive)
            {
                changed=true;
                // A new idle interval and every completed cycle use the same generic candidates.
                if(!ChooseBreathing())return;
                breathingActive=true;breathingFrame=0;
                breathingRemaining=0;
                EnterBreathingFrame(actor,audioOutput);
            }
            else
            {
                breathingRemaining-=Mathf.Max(0,deltaTime);
                while(breathingRemaining<=0)
                {
                    changed=true;
                    breathingFrame=(breathingFrame+1)%breathingRuntime.FrameCount;
                    if(breathingFrame==0)ChooseBreathing();
                    EnterBreathingFrame(actor,audioOutput);
                }
            }
            // Each pose is an independently drawn sprite; registration does not scale with breathing.
            if(changed || idlePoseDirty || m_AttackingModule>=0)
            {
                if(m_ModuleModel!=null && m_AttackingModule>=0){motion=Vector2.zero;ClearPoseEcho();}
                Pose(breathingRuntime.SpriteAt(breathingFrame),breathingRuntime.Sequence.Frames[breathingFrame],facingLeft);
                idlePoseDirty=false;
            }
        }
        private void EnterBreathingFrame(CrownUnitState actor,IFrameAnimationAudioOutput audioOutput)
        {
            var interval=breathingClip.IdleFrameInterval;
            breathingRemaining+=interval.x+(interval.y-interval.x)*(float)breathingRandom.NextDouble();
            // Preview callers omit the output. The board owns real one-shot handles,
            // so changing poses or ending idle never cuts off an issued sound.
            if(audioOutput==null || actor==null || actor.Id!=DrawnUnitId)return;
            foreach(var entry in breathingRuntime.Sequence.Events)
                if(entry.Frame==breathingFrame)
                    CrownAnimationEvents.Trigger(breathingClip,entry,actor,null,null,audioOutput);
        }
        private bool ChooseBreathing()
        {
            var selected=pendingBreathing??CrownAnimationRules.Select(m_IdleGroup,m_IdleModelId??breathingPoses.UnitId,random:breathingRandom);
            if(selected==breathingClip && breathingRuntime!=null)return true;
            pendingBreathing=selected;pendingBreathingResources??=new FrameAnimationResourceScope();
            var prepared=pendingBreathingResources.Get(selected);
            if(prepared==null)return breathingRuntime!=null;
            var previous=breathingResources;
            breathingClip=selected;breathingRuntime=prepared;breathingResources=pendingBreathingResources;
            pendingBreathing=null;pendingBreathingResources=null;previous?.Dispose();
            if(m_IdleGroup=="Idle")idleShadowContact=ReadIdleShadowContact(prepared);
            return true;
        }
        private static Vector2 ReadIdleShadowContact(FrameAnimationRuntime idle)
        {
            for(int i=0;i<idle.FrameCount;i++)
            {
                var frame=idle.Sequence.Frames[i];
                if(frame.FootEdgeYOffsets==Vector2.zero)continue;
                var sprite=idle.SpriteAt(i);
                if(sprite==null)continue;
                var size=sprite.bounds.size;
                float heightRatio=size.y/Mathf.Max(.001f,Mathf.Max(size.x,size.y));
                return ProjectShadowContact(frame.FootEdgeYOffsets,frame.Scale*frame.RasterExtent*heightRatio);
            }
            return default;
        }
        private void ResetBreathingResources()
        {
            breathingResourceRevision++;
            breathingClip=pendingBreathing=null;breathingRuntime=null;
            breathingResources?.Dispose();pendingBreathingResources?.Dispose();
            breathingResources=pendingBreathingResources=null;
        }
        public async Cysharp.Threading.Tasks.UniTask PrepareIdleAnimationAsync()
        {
            if(breathingPoses==null)return;
            int revision=breathingResourceRevision;
            while(revision==breathingResourceRevision)
            {
                if(ChooseBreathing() && PrepareHeroHaloAnchor())
                {
                    RefreshHeroHaloEligibility();
                    return;
                }
                await ResourceApi.YieldAnimationPreparation();
            }
        }
        private int breathingResourceRevision;
        private void RegisterStandingPreview()
        {
            poseHead=Vector3.zero;
            bool registered=standing!=null && standing.name==breathingPoses?.PreviewSpriteKey;
            poseRasterPadding=registered?breathingPoses.PreviewRasterPadding:0;
            float scale=registered?breathingPoses.PreviewScale:1;
            SetPoseFoot(standing,registered?breathingPoses.PreviewFoot:default,
                registered?breathingPoses.PreviewFootEdgeYOffsets:default,scale*(1+2*poseRasterPadding));
            ApplyRegistration(facingLeft,scale,registered?breathingPoses.PreviewOffset:Vector2.zero);
        }
        private void SetPoseFoot(Sprite sprite,Vector4 foot,Vector2 footEdgeYOffsets=default,float rasterScale=1)
        {
            poseFoot=foot;
            poseShadowContact=default;
            poseFootWidthRatio=0;
            if(foot.w<=foot.z || sprite==null)return;
            if(!isFlying)poseFoot.y+=CrownUnitPoses.GroundContactOffset(footEdgeYOffsets);
            var size=sprite.bounds.size;
            float extent=Mathf.Max(.001f,Mathf.Max(size.x,size.y));
            poseFootWidthRatio=size.x/extent;
            if(footEdgeYOffsets!=Vector2.zero)
                poseShadowContact=ProjectShadowContact(footEdgeYOffsets,rasterScale*size.y/extent);
        }
        // Include the main support height (zero) so the shadow reaches both the near and far contacts.
        private static Vector2 ProjectShadowContact(Vector2 offsets,float heightRatio)
        {
            float low=Mathf.Min(0,Mathf.Min(offsets.x,offsets.y));
            float high=Mathf.Max(0,Mathf.Max(offsets.x,offsets.y));
            return new Vector2(CrownUnitPoses.GroundContactOffset(offsets),high-low)*heightRatio;
        }
        private bool ApplyRegistration(bool left,float scale,Vector2 offset)
        {
            facingLeft=canTurn && left;
            poseScale=scale;poseOffset=offset;
            var registered=CrownUnitPoses.RegisteredCenter(modelOffset,offset,modelSize,facingCenterX,facingLeft);
            var rect=m_View.Unit.rectTransform;var position=motion+registered;var size=new Vector3(facingLeft?-scale:scale,scale,1);
            var canvas=Vector2.one*(modelSize*(1+2*poseRasterPadding));
            bool changed=rect.anchoredPosition!=position||rect.localScale!=size||rect.sizeDelta!=canvas;
            if(changed){rect.anchoredPosition=position;rect.localScale=size;rect.sizeDelta=canvas;}
            // A live reaction owns its padded quad even when Face runs again after the combat pose.
            var flash=m_View.HitFlash.rectTransform;
            if(!elementalActive && flash.sizeDelta!=canvas)flash.sizeDelta=canvas;
            if(elementalActive)flash.localScale=rect.localScale;
            return changed;
        }
        public void Impact(Sprite sprite,float progress,float angle,Color tint)
        {
            RestoreImpactMaterial();
            m_View.Effect.sprite=sprite;
            m_View.Effect.preserveAspect=true;
            animationImages.Bind(m_View.Effect,sprite);m_View.Effect.enabled=sprite!=null;
            m_View.Effect.rectTransform.sizeDelta=Vector2.one*48;
            m_View.Effect.rectTransform.anchoredPosition=Vector2.zero;
            float brightness=Mathf.Lerp(.3f,1,CrownPreferences.Current.Flash);
            tint.a=(1-progress)*brightness;m_View.Effect.color=tint;
            m_View.Effect.rectTransform.localScale=Vector3.one*Mathf.Lerp(.85f,1.15f,progress);
            m_View.Effect.rectTransform.localRotation=Quaternion.Euler(0,0,angle);
        }
        public void ClearAnimationEffect()
        {RestoreImpactMaterial();animationImages.Bind(m_View.Effect,null);m_View.Effect.enabled=false;}
        public void PlaceAnimationEffect(Vector2 origin,float angle,bool reflectOffset=false,bool followMotion=false,bool mirrorWithPose=false)
        {
            var image=m_View.Effect;if(!image.enabled)return;
            origin=CrownUnitPoses.EffectPoint(origin,facingCenterX,facingLeft);
            if(facingLeft && mirrorWithPose)
            {
                reflectOffset=!reflectOffset;
                var scale=image.rectTransform.localScale;
                scale.x=-scale.x;
                image.rectTransform.localScale=scale;
            }
            if(followMotion)origin+=motion;
            var rotation=Quaternion.Euler(0,0,angle);
            var offset=image.rectTransform.anchoredPosition-new Vector2(0,-19);
            if(reflectOffset)offset.x=-offset.x;
            image.rectTransform.anchoredPosition=origin+(Vector2)(rotation*offset);
            image.rectTransform.localRotation=rotation;
            // The procedural surface is already bound. Refresh would clear its sampled property block.
            if(!followMotion || !impactMaterialActive)image.Refresh();
        }
        public void PlaceAnimationEffectToArea(Vector2 mouth,Vector2 center,Vector2 areaSize,Vector2 anchor,float scale,bool mirror)
        {
            var image=m_View.Effect;if(!image.enabled)return;
            image.preserveAspect=false;
            mouth=CrownUnitPoses.EffectPoint(mouth,facingCenterX,facingLeft)+motion;
            var delta=center-mouth;
            var forward=delta.sqrMagnitude>.0001f?delta.normalized:(mirror?Vector2.left:Vector2.right);
            var side=new Vector2(-forward.y,forward.x);
            float reach=delta.magnitude+(Mathf.Abs(forward.x)*areaSize.x+Mathf.Abs(forward.y)*areaSize.y)*.5f;
            float width=Mathf.Max(1,reach)/Mathf.Max(.01f,1-anchor.x)*scale;
            float height=Mathf.Max(1,Mathf.Abs(side.x)*areaSize.x+Mathf.Abs(side.y)*areaSize.y)*scale;
            var up=mirror?-side:side;
            image.rectTransform.anchoredPosition=mouth+forward*((.5f-anchor.x)*width)+up*((.5f-anchor.y)*height);
            image.rectTransform.sizeDelta=new Vector2(width,height);
            image.rectTransform.localScale=new Vector3(mirror?-1:1,1,1);
            image.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(forward.y,forward.x)*Mathf.Rad2Deg-(mirror?180:0));image.Refresh();
        }
        private Vector2 ImpactFootPosition(bool supportCenter=false,Transform space=null)
        {
            var renderer=m_View.Unit.Renderer;
            var sprite=renderer.sprite;
            if(sprite==null || poseFootWidthRatio<=0)return FootBaseline;
            var bounds=sprite.bounds;
            float x=supportCenter?Mathf.Lerp(bounds.min.x,bounds.max.x,poseFoot.x):0;
            float y=Mathf.Lerp(bounds.min.y,bounds.max.y,poseFoot.y);
            var sole=renderer.transform.TransformPoint(x,y,0);
            return (space??m_View.Effect.rectTransform.parent).InverseTransformPoint(sole);
        }

        internal Vector2 SpellFootPoint()
        {
            var sole=ImpactFootPosition(supportCenter:true,space:DrawRoot);
            return DrawRoot.parent.InverseTransformPoint(DrawRoot.TransformPoint(sole));
        }

        internal bool DewAnchors(out Vector2 head,out Vector2 foot)
        {
            head=foot=default;
            var body=m_View.Unit.Renderer;
            if(body.sprite==null)return false;
            var bounds=body.bounds;
            var parent=DrawRoot.parent;
            var top=poseHead.z>0
                ?new Vector2(facingLeft?1-poseHead.x:poseHead.x,
                    Mathf.Clamp01(poseHead.y+poseHead.z*bounds.size.x/Mathf.Max(.001f,bounds.size.y)))
                :new Vector2(.5f,.96f);
            head=parent.InverseTransformPoint(new Vector3(Mathf.Lerp(bounds.min.x,bounds.max.x,top.x),
                Mathf.Lerp(bounds.min.y,bounds.max.y,top.y),bounds.center.z));
            foot=SpellFootPoint();
            return true;
        }

        private float ImpactFootY()=>ImpactFootPosition().y;
        // The target centre or sole already follows facing. Mirror only the adjustment about that point.
        private Vector2 EffectAdjustment(CrownAnimationData clip,int frame)
            =>frame<0?Vector2.zero:CrownUnitPoses.EffectPoint(clip.ActionSettings.EffectOrigin(frame,clip.EffectOffset()),0,facingLeft);
        public void AnimationEffect(Sprite sprite,CrownAnimationData effect,float seconds,float opacity=1,bool healing=false,float fadeSeconds=-1,bool fadeLastFrame=true,float sizeMultiplier=1,bool alignToFeet=false,bool alignToTargetCenter=false,Vector2? groundPoint=null,bool mirror=false,bool actorSurface=false,CrownShaderPresentation surfaceOverride=null,int unitFrame=-1)
        {
            if(sprite==null || opacity<=0){ClearAnimationEffect();return;}
            var adjustment=EffectAdjustment(effect,unitFrame);
            bool useFootBaseline=effect.AlignImpactToFootBaseline && !actorSurface;
            if(useFootBaseline)alignToTargetCenter=false;
            var shader=alignToTargetCenter || actorSurface?surfaceOverride??effect.ImpactShader:null;
            var surface=shader?.Material??effect.ImpactSurface;
            if((alignToTargetCenter || actorSurface) && surface!=null && surface.shader.isSupported)
            {
                DrawImpactSurface(effect,surface,shader,seconds,opacity,sizeMultiplier,actorSurface,adjustment);
                return;
            }
            RestoreImpactMaterial();
            DrawEffectSprite(m_View.Effect,sprite,effect,seconds,opacity,healing,fadeSeconds,fadeLastFrame,
                sizeMultiplier,alignToFeet,alignToTargetCenter,groundPoint,mirror,useFootBaseline,1,adjustment);
        }
        public void ClearAnimationBackdrop()
        {
            if(animationBackdrop==null || !animationBackdrop.enabled)return;
            animationImages.Bind(animationBackdrop,null);
            animationBackdrop.enabled=false;
        }
        public void AnimationBackdrop(Sprite sprite,CrownAnimationOverlay layer,float localTime,float opacity)
        {
            if(sprite==null || opacity<=0){ClearAnimationBackdrop();return;}
            var front=m_View.Effect;
            if(animationBackdrop==null)
            {
                animationBackdrop=Instantiate(front,front.transform.parent,false);
                animationBackdrop.material=impactMaterialActive?previousImpactMaterial:front.material;
            }
            animationBackdrop.Renderer.gameObject.layer=front.Renderer.gameObject.layer;
            animationBackdrop.Renderer.sortingOrder=front.Renderer.sortingOrder-1;
            var anchor=new Vector2(0,ImpactFootY()-2)+CrownUnitPoses.EffectPoint(layer.OriginOffset,0,facingLeft);
            DrawEffectSprite(animationBackdrop,sprite,layer.Animation,layer.VisualTime(localTime,false),opacity,
                false,localTime,layer.FadeOutSeconds<=0,1,true,false,anchor,false,false,layer.UniformScale);
        }
        private void DrawEffectSprite(CrownSpriteVisual image,Sprite sprite,CrownAnimationData effect,float seconds,
            float opacity,bool healing,float fadeSeconds,bool fadeLastFrame,float sizeMultiplier,bool alignToFeet,
            bool alignToTargetCenter,Vector2? groundPoint,bool mirror,bool useFootBaseline,float uniformScale,Vector2 adjustment=default)
        {
            image.preserveAspect=true;animationImages.Bind(image,sprite);image.enabled=sprite!=null;
            int index=effect.FrameAt(seconds);var frame=effect.Frames[index];
            if(frame.SourceUv!=new Rect(0,0,1,1))
            {
                image.SetTextureFrame(sprite);
                image.uvRect=frame.SourceUv;
            }
            else image.sprite=sprite;
            var next=effect.Frames[Mathf.Min(index+1,effect.Frames.Length-1)];
            float hold=frame.Seconds>0?frame.Seconds:effect.FrameSeconds;
            float phase=Mathf.Clamp01((seconds-effect.PlaybackSequence.TimeAt(index))/hold);
            float layoutScale=alignToFeet?1+(sizeMultiplier-1)*effect.EffectFootprintGrowth:
                sizeMultiplier*(effect.EffectScaleWithModel?modelSize/46:1);
            float size=effect.EffectSize*layoutScale*uniformScale*Mathf.Lerp(frame.Scale,next.Scale,phase);
            image.rectTransform.sizeDelta=Vector2.one*size;
            Vector2 anchor=groundPoint??(alignToTargetCenter
                ?ModelGeometryCenter(image)
                :new Vector2(0,useFootBaseline?ImpactFootY():alignToFeet?ImpactFootY()-2:-19));
            anchor+=adjustment;
            var spriteAnchor=effect.GroundAnchor;
            if(mirror)spriteAnchor.x=1-spriteAnchor.x;
            image.rectTransform.anchoredPosition=alignToTargetCenter?anchor:
                anchor+(Vector2.one*.5f-spriteAnchor)*size+
                    Vector2.Lerp(frame.Offset,next.Offset,phase)*(effect.EffectSize*layoutScale*uniformScale/46);
            image.rectTransform.localScale=new Vector3(mirror?-1:1,1,1);image.rectTransform.localRotation=Quaternion.identity;
            // Native sprite geometry must follow layout changes made after the frame was bound.
            image.Refresh();
            float fadeTime=fadeSeconds<0?seconds:fadeSeconds;
            int fadeIndex=effect.FrameAt(fadeTime);
            float fadeHold=effect.PoseSeconds(fadeIndex);
            float fade=fadeLastFrame && fadeIndex==effect.Frames.Length-1?1-Mathf.Clamp01((fadeTime-effect.PlaybackSequence.TimeAt(fadeIndex))/fadeHold):1;
            image.color=new Color(1,1,1,Mathf.Lerp(.3f,1,CrownPreferences.Current.Flash)*(healing?healingEffectOpacity:1)*opacity*fade);
        }
        private bool impactMaterialActive;
        private Material previousImpactMaterial;
        private MaterialPropertyBlock impactSurfaceProperties;
        private static readonly int ImpactPlayback=Shader.PropertyToID("_Playback"), ImpactPhase=Shader.PropertyToID("_Impact");
        private void RestoreImpactMaterial()
        {
            if(!impactMaterialActive)return;
            var image=m_View.Effect;
            image.Renderer.SetPropertyBlock(null);
            image.material=previousImpactMaterial;
            previousImpactMaterial=null;
            impactMaterialActive=false;
        }
        internal void ShowTravelSurface(CrownAnimationData clip,int frame,Vector2 direction,float seconds,float opacity)
        {
            if(opacity>0 && clip.ImpactSurface!=null && clip.ImpactSurface.shader.isSupported)
                DrawImpactSurface(clip,clip.ImpactSurface,null,seconds,opacity,1,true,EffectAdjustment(clip,frame),direction);
        }

        private static readonly int travelDirectionProperty=Shader.PropertyToID("_TravelDirection");
        private void DrawImpactSurface(CrownAnimationData effect,Material surface,CrownShaderPresentation shader,float seconds,float opacity,float scale,bool actorSurface,Vector2 adjustment,Vector2 travelDirection=default)
        {
            var image=m_View.Effect;
            if(!impactMaterialActive)
            {
                previousImpactMaterial=image.material;
                impactMaterialActive=true;
            }
            if(image.material!=surface)
            {
                animationImages.Bind(image,null);
                image.material=surface;
                image.texture=Texture2D.whiteTexture;
            }
            float size=effect.EffectSize*scale*(effect.EffectScaleWithModel?modelSize/46:1);
            var rect=image.rectTransform;
            var surfaceSize=effect.ImpactSurfaceSize;
            if(surfaceSize==Vector2.zero)surfaceSize=actorSurface?Vector2.one:new Vector2(2.16f,1.35f);
            rect.sizeDelta=size*(shader?.Size??surfaceSize);
            rect.localScale=Vector3.one;
            if(travelDirection!=Vector2.zero)
            {
                var ground=effect.AlignImpactToFootBaseline?ImpactFootPosition():FootBaseline;
                // For a broad mount the centre of the sole lies under its belly. Emit at the trailing paw.
                var body=m_View.Unit.Renderer;
                var halfWidth=image.rectTransform.parent.InverseTransformVector(Vector3.right*body.bounds.extents.x).magnitude;
                // North/south movement still uses side-on art: keep the emitter at the visible hindquarters.
                float hindPawSide=facingLeft?1:-1;
                ground+=new Vector2(hindPawSide*halfWidth*.70f,-travelDirection.y*4);
                rect.anchoredPosition=ground+Vector2.Scale(Vector2.up*.13f-travelDirection*.28f,rect.sizeDelta);
            }
            else if(actorSurface)
            {
                var anchor=effect.GroundAnchor;
                if(facingLeft)anchor.x=1-anchor.x;
                var ground=effect.AlignImpactToFootBaseline?ImpactFootPosition(supportCenter:true):new Vector2(0,-19);
                rect.anchoredPosition=ground+Vector2.Scale(Vector2.one*.5f-anchor,rect.sizeDelta);
                if(facingLeft)rect.localScale=new Vector3(-1,1,1);
            }
            else rect.anchoredPosition=ModelGeometryCenter(image);
            rect.anchoredPosition+=adjustment;
            rect.localRotation=Quaternion.identity;
            image.preserveAspect=false;image.color=Color.white;image.enabled=true;image.Refresh();
            impactSurfaceProperties??=new MaterialPropertyBlock();
            impactSurfaceProperties.Clear();
            shader?.Apply(impactSurfaceProperties);
            float visibility=travelDirection!=Vector2.zero?1:Mathf.Lerp(.3f,1,CrownPreferences.Current.Flash);
            impactSurfaceProperties.SetVector(ImpactPlayback,new Vector4(seconds,0,visibility*opacity*(shader?.Opacity??1),0));
            impactSurfaceProperties.SetFloat(ImpactPhase,Mathf.Clamp01(seconds/effect.ImpactDuration));
            if(travelDirection!=Vector2.zero)impactSurfaceProperties.SetVector(travelDirectionProperty,travelDirection);
            image.Renderer.SetPropertyBlock(impactSurfaceProperties);
        }
        private Vector2 ModelGeometryCenter(CrownSpriteVisual layer)
            =>layer.rectTransform.parent.InverseTransformPoint(m_View.Unit.Renderer.bounds.center);
    }
}
