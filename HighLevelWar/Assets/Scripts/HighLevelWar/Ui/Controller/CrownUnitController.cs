using BbxCommon;
using System;
using System.Collections.Generic;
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
        private bool hasSp,numbersShown,foreground;
        private int cellDrawOrder,foregroundPriority;
        private SpriteRenderer[] bodyRenderers;
        private UnityEngine.UI.Graphic[] overlayGraphics;
        private RectTransform normalOverlayParent;
        private int normalGraphicLayer;
        private int normalSpriteLayer,normalEffectLayer;
        private void SetNativeForeground(bool active)
        {
            bodyRenderers??=new[]{m_View.Unit.Renderer,m_View.PoseEcho.Renderer,m_View.HitFlash.Renderer,m_View.TemporaryShieldGlow.Renderer,m_View.HeroHalo.Renderer,m_View.HeroRing.Renderer};
            overlayGraphics??=m_View.OverlayLayer.GetComponentsInChildren<UnityEngine.UI.Graphic>(true);
            if(active){normalSpriteLayer=m_View.Unit.Renderer.gameObject.layer;normalEffectLayer=m_View.Effect.Renderer.gameObject.layer;normalGraphicLayer=overlayGraphics.Length>0?overlayGraphics[0].gameObject.layer:CrownBattleSpriteViewport.Layer;}
            foreach(var renderer in bodyRenderers)renderer.gameObject.layer=active?CrownBattleSpriteViewport.ForegroundLayer:normalSpriteLayer;
            m_View.Effect.Renderer.gameObject.layer=active?CrownBattleSpriteViewport.ForegroundLayer:normalEffectLayer;
            m_View.Effect.Renderer.sortingOrder=active?CrownSpriteOrder.Projectile+100: CrownSpriteOrder.Effects;
            foreach(var graphic in overlayGraphics)graphic.gameObject.layer=active?CrownBattleSpriteViewport.ForegroundLayer:normalGraphicLayer;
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
        private Sprite impactGroundSprite;
        private float impactGroundLocalY;
        private float facingCenterX,poseScale=1;
        private Vector2 poseOffset;
        private CrownPresentationData m_HaloPresentation;
        private bool m_Hero,m_HeroAlive;
        private int m_HeroLevel;
        private float m_HaloPhase,m_HaloUpgradeRemaining;
        private Vector2 m_GroundMotion;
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
        public Vector2 DrawPosition=>m_View.UnitLayer.anchoredPosition+motion;
        protected override void OnCrownInit()
        {m_View.Status.enabled=m_View.Feedback.enabled=false;m_ReloadStatusSprite=m_View.ReloadIcon.sprite;}

        public void ShowShieldPulse(bool breaking)
        {
            if(!HasDrawnUnit || !m_View.ShieldTrack.enabled)return;
            shieldBreaking=breaking;shieldPulseSeconds=breaking?.35f:.7f;
            UpdateShieldPulse(0);
        }
        protected override void OnCrownUpdate(float deltaTime)
        {UpdateTemporaryShield(deltaTime);UpdateShieldPulse(deltaTime);UpdateHeroHalo(deltaTime);bool alt=Input.GetKey(KeyCode.LeftAlt)||Input.GetKey(KeyCode.RightAlt);if(alt!=numbersShown){numbersShown=alt;RefreshNumbers();}UpdateStatusPreview(deltaTime);}
        // Gameplay and visibility remain authoritative in the battle; this is only drawing eligibility.
        public void SetHeroHaloEligibility(bool aliveAndVisible)
        {
            if(m_HeroAlive==aliveAndVisible)return;
            m_HeroAlive=aliveAndVisible;RefreshHeroHaloEligibility();
        }
        private void ClearHeroHalo()
        {
            m_HaloPresentation=null;m_Hero=m_HeroAlive=false;m_HeroLevel=0;
            m_HaloPhase=m_HaloUpgradeRemaining=0;m_GroundMotion=Vector2.zero;
            m_View.HeroHalo.enabled=false;
            m_View.HeroRing.enabled=false;
        }
        private void RefreshHeroHaloEligibility()
        {
            m_View.HeroHalo.enabled=m_Hero && m_HeroAlive && HasDrawnUnit && m_HaloPresentation!=null;
            m_View.HeroRing.enabled=m_View.HeroHalo.enabled;UpdateHeroHalo(0);
        }
        private void UpdateHeroHalo(float deltaTime)
        {
            var data=m_HaloPresentation;
            var halo=m_View.HeroHalo;
            if(!halo.enabled)return;
            m_HaloPhase=Mathf.Repeat(m_HaloPhase+deltaTime/data.HeroHaloPeriod,1);
            m_HaloUpgradeRemaining=Mathf.Max(0,m_HaloUpgradeRemaining-deltaTime);
            float pulse=m_HaloUpgradeRemaining/data.HeroHaloUpgradeSeconds;
            var color=data.HeroHaloColor;
            float brightness=(dimmed?data.HeroHaloActedBrightness:1)*(.85f+.15f*Mathf.Cos(m_HaloPhase*Mathf.PI*2));
            color.a=Mathf.Clamp01(color.a*brightness+Mathf.Sin(pulse*Mathf.PI)*.3f)*m_View.Unit.color.a;
            var auraColor=data.HeroHaloColor;
            auraColor.a=Mathf.Clamp01(auraColor.a*(dimmed?data.HeroHaloActedBrightness:1)+Mathf.Sin(pulse*Mathf.PI)*.3f)*m_View.Unit.color.a*.8f;
            halo.color=auraColor;
            halo.rectTransform.sizeDelta=data.HeroHaloSize;
            var ground=m_GroundMotion*(modelSize/46);
            if(facingLeft)ground.x=-ground.x;
            halo.rectTransform.anchoredPosition=data.HeroHaloOffset+motion+ground;
            m_View.HeroRing.color=color;
            m_View.HeroRing.rectTransform.sizeDelta=halo.rectTransform.sizeDelta;
            m_View.HeroRing.rectTransform.anchoredPosition=halo.rectTransform.anchoredPosition;
        }
        private void RefreshNumbers()
        {m_View.AltStats.SetActive(numbersShown && DrawnUnitId>=0);m_View.StatIcons[2].gameObject.SetActive(hasSp);}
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
        public void Bind()
        {
            ClearStatusBars();
            m_View.ReloadIcon.sprite=m_ReloadStatusSprite;m_View.ReloadIcon.enabled=false;
            m_FeedbackWorld=null;
            ReleaseForeground();normalOverlayParent=null;DepthChanged=VisualChanged=null;lastDepthUnit=-1;buildingOcclusion=true;
            ClearPoseEcho();
            ClearAnimationEffect();
            impactGroundSprite=null;
            ClearHeroHalo();ClearTemporaryShield();
            hasSp=false;numbersShown=Input.GetKey(KeyCode.LeftAlt)||Input.GetKey(KeyCode.RightAlt);m_View.AltStats.SetActive(false);
            ClearStatusPreview();foreground=false;emptyUnitStatus=false;idlePoseDirty=true;occlusionDirty=true;
            m_View.Feedback.text="";m_View.Feedback.enabled=false;
            breathingActive=false;
            standing=null;DrawnUnitId=-1;m_View.Unit.enabled=false;m_View.Effect.enabled=false;motion=Vector2.zero;modelOffset=new Vector2(0,3);modelSize=46;
            healingEffectOpacity=1;
            facingLeft=false;canTurn=true;facingCenterX=0;poseScale=1;poseOffset=Vector2.zero;ClearShieldPulse();
            m_View.Unit.rectTransform.localScale=Vector3.one;m_View.Unit.color=Color.white;
            SetStatusLayout(new CrownUnitFootprint(default));m_View.HitFlash.enabled=false;
        }
        public void Paint(Sprite sprite,int color)
        {
            if(standing==sprite && playerColor==color && HasDrawnUnit)return;
            var priorStanding=standingLease;standingLease=ResourceApi.RetainAnimationSprite(sprite);
            standing=sprite;playerColor=color;priorStanding?.Dispose();
            animationImages.Bind(m_View.Unit,sprite);m_View.Unit.enabled=sprite!=null;
            CrownPlayerColors.Apply(m_View.Unit,color,false,CrownDyePass.WorldUnit);
            idlePoseDirty=true;occlusionDirty=true;SyncUnitParts();
        }
        
        
        public void AttachLayers(RectTransform units,RectTransform overlays,Vector2 offset,RectTransform occludedUnits,RectTransform foregroundStatus=null)
        {
            normalOverlayParent=overlays;
            Attach(m_View.UnitLayer,units,offset);
            Attach(m_View.OverlayLayer,foreground && foregroundStatus!=null?foregroundStatus:overlays,offset);
            Attach(m_View.OcclusionLayer,occludedUnits,offset);
            Attach(m_View.GroundLayer,m_View.UnitLayer,Vector2.zero);
            NotifyDepthChanged();
        }
        public void SetForeground(RectTransform units,RectTransform overlays,RectTransform foregroundStatus,bool active,int priority=0)
        {
            if(m_Destroying || m_View==null || m_View.UnitLayer==null)return;
            normalOverlayParent=overlays;
            if(active && !IsShown())return;
            if(foreground==active){if(active && foregroundPriority!=priority){foregroundPriority=priority;m_View.DrawingGroup.sortingOrder=CrownSpriteOrder.Foreground+priority;}return;}
            var offset=m_View.UnitLayer.anchoredPosition;
            SetNativeForeground(active);foreground=active;
            if(active)
            {
                foregroundPriority=priority;m_View.DrawingGroup.sortingOrder=CrownSpriteOrder.Foreground+priority;
                Attach(m_View.OverlayLayer,foregroundStatus,offset);
            }
            else
            {
                m_View.DrawingGroup.sortingOrder=cellDrawOrder;
                Attach(m_View.UnitLayer,units,offset);Attach(m_View.OverlayLayer,overlays,offset);
            }
            occlusionDirty=true;SyncOcclusion();
        }
        private void ReleaseForeground()
        {
            if(foreground && !m_Destroying)
            {
                SetNativeForeground(false);
                if(!m_Destroying && normalOverlayParent!=null)Attach(m_View.OverlayLayer,normalOverlayParent,m_View.UnitLayer.anchoredPosition);
            }
            foreground=false;foregroundPriority=0;
            if(!m_Destroying && m_View.DrawingGroup!=null)m_View.DrawingGroup.sortingOrder=cellDrawOrder;
        }
        private static void Attach(RectTransform layer,Transform parent,Vector2 offset)
        {if(layer.parent!=parent)layer.SetParent(parent,false);if(layer.anchoredPosition!=offset)layer.anchoredPosition=offset;}
        public void SetBuildingOcclusion(bool eligible)
        {
            if(buildingOcclusion==eligible)return;buildingOcclusion=eligible;occlusionDirty=true;SyncOcclusion();
        }
        private bool occlusionDirty=true;
        private Vector2 statusFooterOffset;
        private void SetStatusLayout(CrownUnitFootprint footprint)
        {
            if(FootprintWidth!=footprint.Width || FootprintHeight!=footprint.Height)lastDepthUnit=-1;
            FootprintWidth=footprint.Width;FootprintHeight=footprint.Height;
            statusFooterOffset=new Vector2(0,-(footprint.Height-1)*24);
            m_View.UnitFooter.anchoredPosition=motion+statusFooterOffset;
            float width=footprint.Width==1?32:footprint.Width*48*.75f;
            m_View.HealthTrack.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width);
            m_View.ShieldTrack.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width);
            m_View.SpTrack.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width);
        }
        private void SyncUnitParts()
        {
            RefreshHeroHaloEligibility();NotifyDepthChanged();
            if(!HasDrawnUnit){occlusionDirty=true;SyncOcclusion();return;}
            m_View.UnitFooter.anchoredPosition=motion+statusFooterOffset;
            var body=m_View.Unit;var rect=body.rectTransform;
            if(copiedSprite==body.sprite && copiedMaterial==body.material && copiedColor==body.color &&
                copiedPosition==rect.anchoredPosition && copiedSize==rect.sizeDelta && copiedScale==rect.localScale &&
                copiedRotation==rect.localRotation && copiedEnabled==body.enabled && copiedForeground==foreground && !occlusionDirty)return;
            copiedSprite=body.sprite;copiedMaterial=body.material;copiedColor=body.color;
            copiedPosition=rect.anchoredPosition;copiedSize=rect.sizeDelta;copiedScale=rect.localScale;
            copiedRotation=rect.localRotation;copiedEnabled=body.enabled;copiedForeground=foreground;
            occlusionDirty=true;UpdateDrawBounds();VisualChanged?.Invoke(this);SyncOcclusion();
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
            if(!active){m_View.OcclusionBody.enabled=false;return;}
            var front=BbxCommon.EcsApi.GetSingletonRawComponent<CrownFrontEndComponent>();
            var material=HasDrawnUnit && front!=null?front.DyeMaterial(m_View.Unit.sprite.name,playerColor,false,CrownDyePass.OccludedUnit):null;
            SyncOcclusion(material);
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
            m_View.UnitBounds.anchoredPosition=(min+max)*.5f;m_View.UnitBounds.sizeDelta=max-min;
            void Include(RectTransform rect)
            {
                rect.GetWorldCorners(boundsCorners);
                for(int i=0;i<4;i++){Vector2 p=m_View.UnitLayer.InverseTransformPoint(boundsCorners[i]);min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
            }
        }
        protected override void OnUiClose()
        {
            m_FeedbackWorld=null;
            ReleaseForeground();DepthChanged=VisualChanged=null;lastDepthUnit=-1;buildingOcclusion=true;
            copiedSprite=null;copiedMaterial=null;impactGroundSprite=null;
            if(!m_Destroying){ClearPoseEcho();ClearHeroHalo();ClearTemporaryShield();ClearStatusPreview();ClearStatusBars();}
            foreground=false;emptyUnitStatus=false;idlePoseDirty=true;occlusionDirty=true;
            breathingActive=false;
            breathingPoses=null;ResetBreathingResources();
            standing=null;animationImages.Dispose();standingLease?.Dispose();standingLease=null;
            DrawnUnitId=-1;
            if(!m_Destroying)
            {
                m_View.ReloadIcon.enabled=false;ClearShieldPulse();
                foreach(var graphic in m_View.OcclusionLayer.GetComponentsInChildren<CrownSpriteVisual>()){graphic.enabled=false;graphic.material=null;}
            }
            if(!m_Destroying)foreach(var layer in new[]{m_View.UnitLayer,m_View.OverlayLayer,m_View.OcclusionLayer})Attach(layer,m_View.transform,Vector2.zero);
            normalOverlayParent=null;
        }
        protected override void OnCrownShow(){foreach(var layer in new[]{m_View.UnitLayer,m_View.OverlayLayer,m_View.OcclusionLayer,m_View.GroundLayer})layer.gameObject.SetActive(true);occlusionDirty=true;SyncUnitParts();}
        protected override void OnUiHide(){ReleaseForeground();if(m_Destroying)return;ClearPoseEcho();ClearStatusBars();foreach(var layer in new[]{m_View.UnitLayer,m_View.OverlayLayer,m_View.OcclusionLayer,m_View.GroundLayer})layer.gameObject.SetActive(false);}
        protected override void OnCrownDestroy()
        {
            m_FeedbackWorld=null;
            ReleaseForeground();DepthChanged=VisualChanged=null;lastDepthUnit=-1;buildingOcclusion=true;
            animationImages.Dispose();ResetBreathingResources();standingLease?.Dispose();standingLease=null;standing=null;
            // Return detached drawing roots to their owning View; the framework destroys the hierarchy once.
            foreach(var layer in new[]{m_View.UnitLayer,m_View.OverlayLayer,m_View.OcclusionLayer})
                if(layer!=null)Attach(layer,m_View.transform,Vector2.zero);
            normalOverlayParent=null;
        }
        private string m_IdleModelId,m_IdleGroup="Idle";
        public void UnitStatus(CrownUnitState unit,bool reloading,bool unavailableThisTurn=false)
        {
            if(unit==null && emptyUnitStatus)return;
            bool unitChanged=unit?.Id!=DrawnUnitId;
            if(unitChanged || unit==null)ClearPoseEcho();
            if(unitChanged)ClearStatusPreview();
            emptyUnitStatus=unit==null;
            idlePoseDirty=true;
            if(unit==null || unit.Id!=DrawnUnitId)breathingActive=false;
            if(unit==null || unit.Id!=DrawnUnitId)ClearShieldPulse();
            DrawnUnitId=unit?.Id??-1;
            SetStatusLayout(unit==null?new CrownUnitFootprint(default):CrownBoardRules.Footprint(unit));
            m_HaloPresentation=BbxCommon.DataApi.GetData<CrownPresentationData>();
            m_Hero=unit!=null && CrownHeroRules.IsHero(CrownBoardRules.UnitData(unit));
            if(unitChanged){m_HaloUpgradeRemaining=m_HaloPhase=0;m_GroundMotion=Vector2.zero;}
            else if(m_Hero && unit.HeroLevel>m_HeroLevel && m_HaloPresentation!=null)
                m_HaloUpgradeRemaining=m_HaloPresentation.HeroHaloUpgradeSeconds;
            m_HeroLevel=m_Hero?unit.HeroLevel:0;m_HeroAlive=unit!=null && unit.Hp>0;
            string modelId=unit==null?null:CrownBoardRules.UnitData(unit).VisualId;
            string idleGroup=CrownAnimationRules.IdleGroup(unit);
            if(modelId!=m_IdleModelId || idleGroup!=m_IdleGroup){breathingActive=false;ResetBreathingResources();idlePoseDirty=true;}
            m_IdleModelId=modelId;m_IdleGroup=idleGroup;
            var layout=unit==null?null:BbxCommon.DataApi.GetData<CrownPresentationData>()?.Find(modelId);
            if(layout!=breathingPoses)
            {
                breathingActive=false;
                breathingPoses=layout;
                ResetBreathingResources();
            }
            // A group change can keep the same layout. Resolve its pose now so
            // presentation gaps never draw the standing sprite at default registration.
            if(layout==null)ResetBreathingResources();
            else if(breathingClip==null)ChooseBreathing();
            SetPoseLayout(layout);
            ApplyRegistration(facingLeft,unitChanged?1:poseScale,unitChanged?Vector2.zero:poseOffset);
            m_View.HitFlash.rectTransform.sizeDelta=Vector2.one*modelSize;
            SyncUnitParts();
            RefreshTemporaryShield(unit,unitChanged);
            bool visible=unit!=null;dimmed=visible && unavailableThisTurn;
            UpdateHeroHalo(0);
            m_View.HealthTrack.enabled=m_View.HealthFill.enabled=visible;m_View.StatusBacking.enabled=false;
            m_View.HealthTrack.gameObject.SetActive(visible);
            m_View.ReloadIcon.sprite=m_ReloadStatusSprite;
            m_View.ReloadIcon.enabled=visible && unit.Hp>0 && reloading;
            int maxShield=visible?checked(CrownBoardRules.UnitData(unit).Shield+unit.GrantedShieldCapacity):0;
            m_View.Status.enabled=false;
            hasSp=visible && CrownSkillRules.HasSpResource(unit);m_View.SpTrack.enabled=m_View.SpFill.enabled=hasSp;RefreshNumbers();
            m_View.SpTrack.gameObject.SetActive(hasSp);
            if(!visible){ClearStatusBars();m_View.ShieldTrack.gameObject.SetActive(false);m_View.Status.text="";return;}
            var data=CrownBoardRules.UnitData(unit);
            RefreshStatusBar(0,unit.Hp,data.Hp,true,unitChanged);
            RefreshStatusBar(1,unit.Shield,maxShield,true,unitChanged);
            RefreshStatusBar(2,unit.Sp,data.SpMax,hasSp,unitChanged);
            m_View.Status.text="";
            m_View.StatValues[0].text=unit.Hp.ToString();m_View.StatValues[1].text=unit.Shield.ToString();m_View.StatValues[2].text=unit.Sp.ToString();
            var battle=BbxCommon.EcsApi.GetSingletonRawComponent<CrownBattleComponent>()?.State;
            m_View.StatValues[3].text=(battle==null?data.Armor:CrownCombatRules.Armor(battle,unit)).ToString();
            CrownPlayerColors.Apply(m_View.Unit,playerColor,dimmed,CrownDyePass.WorldUnit);
            SyncUnitParts();
        }
        
        
        public void Animate(Vector2 offset,float alpha,string feedback,float progress,bool flash=false,bool empowered=false,bool blueFlash=false)
        {
            m_View.PoseEcho.enabled=false;
            idlePoseDirty=true;
            m_View.Unit.rectTransform.localRotation=Quaternion.identity;
            animationImages.Bind(m_View.Unit,standing);CrownPlayerColors.Apply(m_View.Unit,playerColor,dimmed,CrownDyePass.WorldUnit);m_View.Effect.enabled=false;
            motion=offset;m_GroundMotion=Vector2.zero;ApplyRegistration(facingLeft,1,Vector2.zero);
            // Presentation gaps and feedback use the current authored idle pose.
            if(breathingRuntime!=null)Pose(breathingRuntime.SpriteAt(0),breathingRuntime.Sequence.Frames[0],facingLeft);
            float intensity=flash?CrownPreferences.Current.Flash:0;
            m_View.Unit.color=new Color(1,1,1,alpha);
            if(intensity>0 && !blueFlash && CrownPreferences.Current.Shake)
                m_View.Unit.rectTransform.anchoredPosition+=new Vector2(Mathf.Sin(progress*60)*2,0);
            animationImages.Bind(m_View.HitFlash,m_View.Unit.sprite);m_View.HitFlash.enabled=intensity>0 && m_View.Unit.sprite!=null;
            m_View.HitFlash.color=blueFlash?new Color(.25f,.65f,1,alpha*intensity*.8f):new Color(1,1,1,alpha*intensity*.8f);
            m_View.HitFlash.rectTransform.anchoredPosition=m_View.Unit.rectTransform.anchoredPosition;
            m_View.HitFlash.rectTransform.localScale=m_View.Unit.rectTransform.localScale;
            // Keep feedback between this tile's badges and the health row of the tile above.
            float feedbackScale=empowered?1.5f:1;
            m_View.Feedback.enableAutoSizing=false;m_View.Feedback.fontSize=16*feedbackScale;
            m_View.Feedback.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,42);
            m_View.Feedback.text=feedback;m_View.Feedback.rectTransform.anchoredPosition=new Vector2(0,23+10*feedbackScale*progress);
            m_View.Feedback.enabled=!string.IsNullOrEmpty(feedback);
            // Shield overflow plus counter damage must remain readable at the authored font size.
            float textScale=1f;
            m_View.Feedback.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                Mathf.Max(46*textScale,string.IsNullOrEmpty(feedback)?0:m_View.Feedback.preferredWidth+2*textScale));
            if(m_View.Feedback.enabled)ClampFeedbackToScreen();
            m_View.Feedback.color=feedback.StartsWith("+")?new Color(.6f,1,.8f):new Color(1,.9f,.6f);
            SyncUnitParts();
        }
        public void ClearPoseEcho()
        {
            m_View.PoseEcho.enabled=false;
            animationImages.Bind(m_View.PoseEcho,null);m_View.PoseEcho.material=null;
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
            m_View.Unit.rectTransform.sizeDelta=Vector2.one*modelSize;
            m_View.HitFlash.rectTransform.sizeDelta=Vector2.one*modelSize;
            ApplyRegistration(facingLeft,poseScale,poseOffset);
        }
        public void Pose(Sprite sprite,FrameAnimationFrame frame,bool left)
        {
            if(sprite==null || frame==null)return;
            m_View.Unit.rectTransform.localRotation=Quaternion.identity;
            m_GroundMotion=frame.GroundMotion;
            animationImages.Bind(m_View.Unit,sprite);CrownPlayerColors.Apply(m_View.Unit,playerColor,dimmed,CrownDyePass.WorldUnit);
            ApplyRegistration(left,frame.Scale,frame.Offset);
            animationImages.Bind(m_View.HitFlash,sprite);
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
            if(changed || idlePoseDirty){Pose(breathingRuntime.SpriteAt(breathingFrame),breathingRuntime.Sequence.Frames[breathingFrame],facingLeft);idlePoseDirty=false;}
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
            return true;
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
            while(revision==breathingResourceRevision && !ChooseBreathing())await ResourceApi.YieldAnimationPreparation();
        }
        private int breathingResourceRevision;
        private bool ApplyRegistration(bool left,float scale,Vector2 offset)
        {
            facingLeft=canTurn && left;
            poseScale=scale;poseOffset=offset;
            var registered=modelOffset+offset*(modelSize/46);
            if(facingLeft)registered.x=2*facingCenterX-registered.x;
            var rect=m_View.Unit.rectTransform;var position=motion+registered;var size=new Vector3(facingLeft?-scale:scale,scale,1);
            bool changed=rect.anchoredPosition!=position||rect.localScale!=size;
            if(changed){rect.anchoredPosition=position;rect.localScale=size;}
            return changed;
        }
        public void Impact(Sprite sprite,float progress,float angle,Color tint)
        {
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
        {animationImages.Bind(m_View.Effect,null);m_View.Effect.enabled=false;}
        public void PlaceAnimationEffect(Vector2 origin,float angle,bool reflectOffset=false)
        {
            var image=m_View.Effect;if(!image.enabled)return;
            if(facingLeft)origin.x=2*facingCenterX-origin.x;
            var rotation=Quaternion.Euler(0,0,angle);
            var offset=image.rectTransform.anchoredPosition-new Vector2(0,-19);
            if(reflectOffset)offset.x=-offset.x;
            image.rectTransform.anchoredPosition=origin+(Vector2)(rotation*offset);
            image.rectTransform.localRotation=rotation;image.Refresh();
        }
        public void PlaceAnimationEffectToArea(Vector2 mouth,Vector2 center,Vector2 areaSize,Vector2 anchor,float scale,bool mirror)
        {
            var image=m_View.Effect;if(!image.enabled)return;
            image.preserveAspect=false;
            if(facingLeft)mouth.x=2*facingCenterX-mouth.x;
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
        private float ImpactFootY()
        {
            var renderer=m_View.Unit.Renderer;
            var sprite=renderer.sprite;
            if(sprite==null)return motion.y+statusFooterOffset.y-19;
            if(impactGroundSprite!=sprite)
            {
                impactGroundSprite=sprite;
                impactGroundLocalY=float.PositiveInfinity;
                var points=SimplePool<List<Vector2>>.Alloc();
                try
                {
                    // Imported physics outlines follow the silhouette without a CPU texture copy.
                    for(int i=0,count=sprite.GetPhysicsShapeCount();i<count;i++)
                    {
                        points.Clear();
                        sprite.GetPhysicsShape(i,points);
                        foreach(var point in points)impactGroundLocalY=Mathf.Min(impactGroundLocalY,point.y);
                    }
                }
                finally{points.Clear();points.CollectToPool();}
            }
            if(float.IsPositiveInfinity(impactGroundLocalY))return motion.y+statusFooterOffset.y-19;
            var sole=renderer.transform.TransformPoint(0,impactGroundLocalY,0);
            return m_View.Effect.rectTransform.parent.InverseTransformPoint(sole).y;
        }
        public void AnimationEffect(Sprite sprite,CrownAnimationData effect,float seconds,float opacity=1,bool healing=false,float fadeSeconds=-1,bool fadeLastFrame=true,float sizeMultiplier=1,bool alignToFeet=false)
        {
            if(sprite==null || opacity<=0){ClearAnimationEffect();return;}
            var image=m_View.Effect;image.preserveAspect=true;animationImages.Bind(image,sprite);image.enabled=sprite!=null;
            int index=effect.FrameAt(seconds);var frame=effect.Frames[index];
            var next=effect.Frames[Mathf.Min(index+1,effect.Frames.Length-1)];
            float hold=frame.Seconds>0?frame.Seconds:effect.FrameSeconds;
            float phase=Mathf.Clamp01((seconds-effect.PlaybackSequence.TimeAt(index))/hold);
            float layoutScale=sizeMultiplier*(effect.EffectScaleWithModel && !alignToFeet?modelSize/46:1);
            float size=effect.EffectSize*layoutScale*Mathf.Lerp(frame.Scale,next.Scale,phase);
            image.rectTransform.sizeDelta=Vector2.one*size;
            float groundY=alignToFeet?ImpactFootY()-2:-19;
            image.rectTransform.anchoredPosition=new Vector2(0,groundY)+(Vector2.one*.5f-effect.GroundAnchor)*size+
                Vector2.Lerp(frame.Offset,next.Offset,phase)*(effect.EffectSize*layoutScale/46);
            image.rectTransform.localScale=Vector3.one;image.rectTransform.localRotation=Quaternion.identity;
            // Native sprite geometry must follow layout changes made after the frame was bound.
            image.Refresh();
            float fadeTime=fadeSeconds<0?seconds:fadeSeconds;
            int fadeIndex=effect.FrameAt(fadeTime);
            float fadeHold=effect.PoseSeconds(fadeIndex);
            float fade=fadeLastFrame && fadeIndex==effect.Frames.Length-1?1-Mathf.Clamp01((fadeTime-effect.PlaybackSequence.TimeAt(fadeIndex))/fadeHold):1;
            image.color=new Color(1,1,1,Mathf.Lerp(.3f,1,CrownPreferences.Current.Flash)*(healing?healingEffectOpacity:1)*opacity*fade);
        }
    }
}
