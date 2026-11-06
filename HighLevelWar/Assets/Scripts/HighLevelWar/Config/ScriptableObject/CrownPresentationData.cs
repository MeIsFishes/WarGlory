using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;
namespace HighLevelWar
{
    [Serializable] public sealed class CrownAttackAnimation
    {
        public string Script;
        public FrameAnimationFrame[] Frames=Array.Empty<FrameAnimationFrame>();
        public float FrameSeconds=.09f;
        public string ProjectileKey;
        public bool ReturnProjectile;
        public bool Beam;
        public float BeamHoldSeconds;
        public float ProjectileSpeed=7,ArcHeight=.25f,ProjectileSize=32;
        public float ProjectileSpinSpeed;
        public string ProjectileTaskKey,ProjectileTaskParameters;
        [NonSerialized] private TaskBlackboardInjection projectileInjection;
        public TaskBlackboardInjection ProjectileInjection
        {
            get
            {
                if(projectileInjection==null && !TaskBlackboardInjection.TryParse(ProjectileTaskParameters,out projectileInjection,out var error))
                    throw new InvalidOperationException("Invalid projectile Task parameters: "+error);
                return projectileInjection;
            }
        }
        [Tooltip("发射帧武器口相对逻辑格中心的位置，地图像素；朝左时围绕主体中心镜像。")]
        public Vector2 LaunchOffset;
        public float ContactTime=>0;
        public float Duration=>Frames[0].Seconds>0?Frames[0].Seconds:FrameSeconds;
        public void Validate(string unitId)
        {
            if(BeamHoldSeconds<0 || float.IsNaN(BeamHoldSeconds) || float.IsInfinity(BeamHoldSeconds) ||
                Beam && (string.IsNullOrEmpty(ProjectileKey) || ReturnProjectile || ArcHeight!=0))
                throw new InvalidOperationException(unitId+": invalid beam configuration");
            if(ReturnProjectile && (string.IsNullOrWhiteSpace(ProjectileKey) || Frames==null || Frames.Length!=1))throw new InvalidOperationException(unitId+": returning projectile requires one release pose");
            if(float.IsNaN(ProjectileSpinSpeed) || float.IsInfinity(ProjectileSpinSpeed))throw new InvalidOperationException(unitId+": invalid projectile spin speed");
            projectileInjection=null;
            if(!string.IsNullOrWhiteSpace(ProjectileTaskKey))
            {
                if(string.IsNullOrWhiteSpace(ProjectileKey))throw new InvalidOperationException(unitId+": projectile Task requires a projectile action");
                _=ProjectileInjection;
            }
            if(string.IsNullOrWhiteSpace(Script) || Frames==null || Frames.Length==0 || !CrownUnitPoses.PositiveFinite(FrameSeconds))throw new InvalidOperationException(unitId+": valid action poses and script required");
            // Complete frames may reuse a sprite; validate their registration independently.
            foreach(var frame in Frames)
                if(frame==null || string.IsNullOrWhiteSpace(frame.SpriteKey) || !CrownUnitPoses.PositiveFinite(frame.Scale) || float.IsNaN(frame.Offset.x) || float.IsInfinity(frame.Offset.x) || float.IsNaN(frame.Offset.y) || float.IsInfinity(frame.Offset.y))throw new InvalidOperationException(unitId+": invalid attack pose registration");
            if(!string.IsNullOrEmpty(ProjectileKey) && (!CrownUnitPoses.PositiveFinite(ProjectileSpeed) || !CrownUnitPoses.PositiveFinite(ProjectileSize) || ArcHeight<0 || float.IsNaN(ArcHeight) || float.IsInfinity(ArcHeight) || float.IsNaN(LaunchOffset.x) || float.IsNaN(LaunchOffset.y) || float.IsInfinity(LaunchOffset.x) || float.IsInfinity(LaunchOffset.y)))throw new InvalidOperationException(unitId+": invalid projectile trajectory");
        }
    }
    [Serializable] public sealed class CrownUnitPoses
    {
        public string UnitId;
        public const float InfantryMoveSpeed=2.5f;
        public float MovementSpeed=>InfantryMoveSpeed;
        public string PreviewSpriteKey;
        public float PreviewScale=1;
        public Vector2 PreviewOffset;
        public float MapSize=46;
        public Vector2 MapOffset=new(0,3);
        [Tooltip("主体镜像中心相对逻辑占格中心的横向偏移；由人体/马身/车架中心配准，不取长武器包围框。")]
        public float FacingCenterX;
        [Range(0,1), Tooltip("治疗叠层透明度；保留原特效并避免高亮遮住主体。")]
        public float HealingEffectOpacity=1;
        [Tooltip("Whether the unmirrored unit artwork faces left; includes all poses and launch offsets.")]
        public bool SpriteFacesLeft;
        [Tooltip("模型是否允许随目标转向；关闭时始终保持原画的初始方向。")]
        public bool CanTurn=true;
        public bool ResolveFacing(bool left)=>CanTurn?left:SpriteFacesLeft;
        public bool MirrorForFacing(bool left)=>ResolveFacing(left)!=SpriteFacesLeft;
        [Tooltip("信息卡取景：归一化坐标，原点左下；宽高为零时完整显示。")]
        public Rect InfoPortrait;
        public static bool PositiveFinite(float value)=>value>0 && !float.IsNaN(value) && !float.IsInfinity(value);
        public void ValidateMovement()
        {
            if(float.IsNaN(FacingCenterX) || float.IsInfinity(FacingCenterX))throw new InvalidOperationException(UnitId+": invalid facing centre");
            if(float.IsNaN(HealingEffectOpacity) || float.IsInfinity(HealingEffectOpacity) || HealingEffectOpacity<0 || HealingEffectOpacity>1)throw new InvalidOperationException(UnitId+": invalid healing opacity");
            if(!PositiveFinite(MovementSpeed) || !PositiveFinite(1/MovementSpeed))throw new InvalidOperationException(UnitId+": movement speed must give positive finite timing");

        }
    }
    [CreateAssetMenu(fileName="CrownPresentationData",menuName="HighLevelWar/Crown Presentation")]
    public sealed class CrownPresentationData : BbxScriptableObject
    {
        [UnityEngine.Serialization.FormerlySerializedAs("TerritoryTransitionSeconds")]
        [Min(.01f), Tooltip("疆域蔓延每个地图格距离所需秒数；变化范围越大，总耗时越长。")]
        public float TerritorySecondsPerCell=.8f;
        [Min(.01f)] public float CaptureFlagDropSeconds=.45f;
        [Min(0)] public float CaptureFlagDropHeight=120;
        public string CaptureFlagLandSound="impactWood_heavy_000";
        public string Slash="Crown_FX_Slash",Spear="Crown_FX_Spear",Arrow="Crown_FX_Arrow",Spell="Crown_FX_Spell",Smash="Crown_FX_Smash";
        public string Stone="Crown_Projectile_Stone";
        [Min(1), Tooltip("飞行箭矢的画布尺寸，单位为地图逻辑像素；保持素材宽高比。")]
        public float ArrowSize=48;
        [Range(.30f,.36f)] public float PathWidth=.3333333f;
        public Color PathColor=new(112f/255,204f/255,250f/255);
        public Color PathHighlight=new(199f/255,240f/255,1);
        public Color PathOutline=new(57f/255,122f/255,165f/255);
        [Tooltip("脚底向上散发的暖白柔光画布，脚边较亮，向上及横向边缘平滑衰减。")]
        public Vector2 HeroHaloSize=new(52,52),HeroHaloOffset=Vector2.zero;
        public Color HeroHaloColor=new(1,.96f,.78f,.85f);
        [Min(.01f)] public float HeroHaloPeriod=2,HeroHaloUpgradeSeconds=.6f;
        [Range(0,1)] public float HeroHaloActedBrightness=.65f;
        [Range(.35f,.45f)] public float DestinationAlpha=.4f;
        public List<CrownUnitPoses> Units=new();
        public CrownUnitPoses Find(string unitId)
        {
            var model=DataApi.GetData<CrownUnitModelCsvData>(unitId);
            return Units.Find(u=>u.UnitId==(model?.VisualId??unitId));
        }
        public string Impact(CrownUnitState unit)
        {
            if(unit==null)return Smash;
            switch(unit.UnitId)
            {
                case "Empire_PeasantLevy":case "Empire_Spearman":case "Republic_SpearMilitia":case "Republic_Halberdier":case "Empire_Knight":case "Empire_ScoutCavalry":case "Republic_CitizenCavalry":return Spear;
                case "Empire_Archer":case "Republic_CrossbowMilitia":case "Republic_Ballista":return Arrow;
                case "Empire_Mage":case "Shared_Priest":return Spell;
                case "Empire_Catapult":case "Republic_WarhammerInfantry":return Smash;
                default:return Slash;
            }
        }
        public void ValidateMovement(){foreach(var unit in Units)unit.ValidateMovement();}
        public void ValidateHeroHalo()
        {
            if(!CrownUnitPoses.PositiveFinite(HeroHaloSize.x) || !CrownUnitPoses.PositiveFinite(HeroHaloSize.y) ||
                !CrownUnitPoses.PositiveFinite(HeroHaloPeriod) || !CrownUnitPoses.PositiveFinite(HeroHaloUpgradeSeconds) ||
                !Finite(HeroHaloOffset.x) || !Finite(HeroHaloOffset.y) || !Finite(HeroHaloActedBrightness) ||
                HeroHaloActedBrightness<0 || HeroHaloActedBrightness>1 ||
                !Finite(HeroHaloColor.r) || !Finite(HeroHaloColor.g) || !Finite(HeroHaloColor.b) || !Finite(HeroHaloColor.a) ||
                HeroHaloColor.a<0 || HeroHaloColor.a>1)throw new InvalidOperationException("Invalid hero halo presentation");
            bool Finite(float value)=>!float.IsNaN(value) && !float.IsInfinity(value);
        }
        private void OnValidate()
        {
            foreach(var unit in Units)
            {
                if(!CrownUnitPoses.PositiveFinite(unit.MovementSpeed))Debug.LogError(unit.UnitId+": invalid movement speed",this);
                if(!CrownUnitPoses.PositiveFinite(unit.MapSize))Debug.LogError(unit.UnitId+": invalid model size",this);
            }
        }
        protected override void OnLoad()
        {
            if(!CrownUnitPoses.PositiveFinite(TerritorySecondsPerCell) || !CrownUnitPoses.PositiveFinite(CaptureFlagDropSeconds) ||
                float.IsNaN(CaptureFlagDropHeight) || float.IsInfinity(CaptureFlagDropHeight) || CaptureFlagDropHeight<0)
                throw new InvalidOperationException("Invalid territory transition or capture flag timing");
            ValidateHeroHalo();
            // Unit animation frames, timing, sounds and conditions are owned by CrownAnimationData assets.
            foreach(var unit in Units)
            {
                unit.ValidateMovement();
                if(!CrownUnitPoses.PositiveFinite(unit.MapSize) || !CrownUnitPoses.PositiveFinite(unit.MovementSpeed))throw new InvalidOperationException(unit.UnitId+": invalid model layout");
            }
            DataApi.SetData(this);
        }
        protected override void OnUnload()=>DataApi.ReleaseData<CrownPresentationData>();
    }
}
