using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;
namespace HighLevelWar
{
    [Serializable] public sealed class CrownAttackAnimation : CrownAnimationActionSettings
    {
        public string Script;
        public FrameAnimationFrame[] Frames=Array.Empty<FrameAnimationFrame>();
        public float FrameSeconds=.09f;
        public float ContactTime=>ContactSeconds;
        public float Duration=>Frames[0].Seconds>0?Frames[0].Seconds:FrameSeconds;
        public void Validate(string unitId)
        {
            if(string.IsNullOrWhiteSpace(Script) || Frames==null || Frames.Length==0 || !CrownUnitPoses.PositiveFinite(FrameSeconds))throw new InvalidOperationException(unitId+": valid action poses and script required");
            // Complete frames may reuse a sprite; validate their registration independently.
            foreach(var frame in Frames)
                if(frame==null || string.IsNullOrWhiteSpace(frame.SpriteKey) || !CrownUnitPoses.PositiveFinite(frame.Scale) || float.IsNaN(frame.Offset.x) || float.IsInfinity(frame.Offset.x) || float.IsNaN(frame.Offset.y) || float.IsInfinity(frame.Offset.y))throw new InvalidOperationException(unitId+": invalid attack pose registration");
            if(!CrownProjectileStyle.Finite(LaunchOffset.x) || !CrownProjectileStyle.Finite(LaunchOffset.y))throw new InvalidOperationException(unitId+": invalid launch offset");
            if(OverrideTetherOrigin && (!CrownProjectileStyle.Finite(TetherOriginOffset.x) || !CrownProjectileStyle.Finite(TetherOriginOffset.y)))
                throw new InvalidOperationException(unitId+": invalid tether origin");
            if(!CrownProjectileStyle.Finite(ContactSeconds) || ContactSeconds<0)throw new InvalidOperationException(unitId+": invalid contact time");
        }
    }
    [Serializable] public sealed class CrownUnitPoses
    {
        public string UnitId;
        public const float InfantryMoveSpeed=2.5f;
        public float MovementSpeed=>DataApi.GetData<CrownPresentationData>()?.MovementCellsPerSecond??InfantryMoveSpeed;
        public string PreviewSpriteKey;
        public float PreviewScale=1;
        public Vector2 PreviewOffset;
        [Tooltip("站立预览原画幅每边新增的透明像素边距。")]
        public float PreviewRasterPadding;
        [Tooltip("站立预览的脚底标注，使用与动画帧 Foot 相同的坐标。")]
        public Vector4 PreviewFoot;
        [Tooltip("站立预览的左右接地点相对 PreviewFoot.Y 的高度差，单位为预览画布高。")]
        public Vector2 PreviewFootEdgeYOffsets;
        public float PreviewRasterExtent=>1+2*PreviewRasterPadding;
        // Foot.y is the near contact. Average it with the two endpoints in frame space.
        public static float GroundContactOffset(Vector2 edgeYOffsets)=>(edgeYOffsets.x+edgeYOffsets.y)/3f;
        public float MapSize=46;
        public Vector2 MapOffset=new(0,3);
        [Tooltip("主体镜像中心相对逻辑占格中心的横向偏移；按人体、坐骑躯干或车架配准。")]
        public float FacingCenterX;
        [Tooltip("模型是否允许随战斗朝向转向；关闭时保留素材方向。")]
        public bool CanTurn=true;
        public bool ResolveFacing(bool left)=>CanTurn && left;
        public bool MirrorForFacing(bool left)=>ResolveFacing(left);
        public Vector2 EffectPoint(Vector2 local,bool left)=>EffectPoint(local,FacingCenterX,MirrorForFacing(left));
        public static Vector2 EffectPoint(Vector2 local,float facingCenter,bool mirror)
        {
            if(mirror)local.x=2*facingCenter-local.x;
            return local;
        }
        public Vector2 RegisteredCenter(Vector2 frameOffset,bool left)
            =>RegisteredCenter(MapOffset,frameOffset,MapSize,FacingCenterX,ResolveFacing(left));
        public static Vector2 RegisteredCenter(Vector2 modelOffset,Vector2 frameOffset,float size,float facingCenter,bool mirror)
        {
            var center=modelOffset+frameOffset*(size/46);
            return EffectPoint(center,facingCenter,mirror);
        }
        [Range(0,1), Tooltip("治疗叠层透明度；保留原特效并避免高亮遮住主体。")]
        public float HealingEffectOpacity=1;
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
    [Serializable] public sealed class CrownDyeExclusion
    {
        public const int MaximumRegions=4;
        public string SpriteKey;
        public Rect[] Regions=Array.Empty<Rect>();
    }
    [CreateAssetMenu(fileName="CrownPresentationData",menuName="HighLevelWar/Crown Presentation")]
    public sealed class CrownPresentationData : BbxScriptableObject
    {
        [Min(.01f), Tooltip("普通移动表现每秒经过的格数。")]
        public float MovementCellsPerSecond=CrownUnitPoses.InfantryMoveSpeed;
        [Range(0,1), Tooltip("启用移动缓动时，起步与收步瞬时速度相对正常速度的比例。")]
        public float MovementEndpointSpeedRatio;
        [UnityEngine.Serialization.FormerlySerializedAs("TerritoryTransitionSeconds")]
        [Min(.01f), Tooltip("疆域渐显每格距离的总耗时；按半格分圈，每圈用该值的一半整体渐显。变化范围越大，总耗时越长。")]
        public float TerritorySecondsPerCell=.8f;
        [Min(.01f)] public float CaptureFlagDropSeconds=.45f;
        [Min(0)] public float CaptureFlagDropHeight=120;
        public string CaptureFlagLandSoundTask;
        [Serializable] public sealed class BattleSound
        {
            public string EventKind,TaskKey;
        }
        public List<BattleSound> BattleSounds=new();
        [Serializable] public sealed class ChannelLinkStyle
        {
            public string SkillId;
            public Material Material;
            public Vector2 CasterOffset,TargetOffset;
            [Min(1)] public float Width;
        }
        [Serializable] public sealed class PropagatingCellStyle
        {
            public string SkillId;
            public Material Material;
            public Vector2 Size,Offset;
            [Min(0)] public float SecondsPerLayer;
            [Min(.01f)] public float FadeSeconds;
        }
        public ChannelLinkStyle[] ChannelLinks=Array.Empty<ChannelLinkStyle>();
        public PropagatingCellStyle PropagationStyle(string skillId)
            =>Array.Find(PropagatingCells,style=>style.SkillId==skillId) ??
                throw new InvalidOperationException("Missing propagation style for "+skillId);
        public PropagatingCellStyle[] PropagatingCells=Array.Empty<PropagatingCellStyle>();
        public string Slash="Crown_FX_Slash",Spear="Crown_FX_Spear",Arrow="Crown_FX_Arrow",Spell="Crown_FX_Spell",Smash="Crown_FX_Smash";
        public string Stone="Crown_Projectile_Stone";
        [Range(.30f,.36f)] public float PathWidth=.3333333f;
        public Color PathColor=new(112f/255,204f/255,250f/255);
        public Color PathHighlight=new(199f/255,240f/255,1);
        public Color PathOutline=new(57f/255,122f/255,165f/255);
        [Tooltip("脚底向上散发的暖白柔光画布，脚边较亮，向上及横向边缘平滑衰减。")]
        public Vector2 HeroHaloSize=new(52,52),HeroHaloOffset=Vector2.zero;
        public Color HeroHaloColor=new(1,.96f,.78f,.85f);
        [Range(0,1)] public float HeroHaloActedBrightness=.65f;
        [Range(.35f,.45f)] public float DestinationAlpha=.4f;
        public List<CrownUnitPoses> Units=new();
        public List<CrownDyeExclusion> DyeExclusions=new();
        private Dictionary<string,CrownDyeExclusion> dyeExclusionIndex;
        public CrownDyeExclusion DyeExclusion(string spriteKey)
        {
            if(string.IsNullOrEmpty(spriteKey))return null;
            if(dyeExclusionIndex==null)ValidateDyeExclusions();
            return dyeExclusionIndex.TryGetValue(spriteKey,out var result)?result:null;
        }
        public void ValidateDyeExclusions()
        {
            var index=new Dictionary<string,CrownDyeExclusion>(StringComparer.Ordinal);
            if(DyeExclusions!=null)foreach(var entry in DyeExclusions)
            {
                if(entry==null || string.IsNullOrWhiteSpace(entry.SpriteKey) || index.ContainsKey(entry.SpriteKey) ||
                    entry.Regions==null || entry.Regions.Length==0 || entry.Regions.Length>CrownDyeExclusion.MaximumRegions)
                    throw new InvalidOperationException("Invalid or duplicate sprite dye exclusion");
                foreach(var region in entry.Regions)
                    if(!Finite(region.x) || !Finite(region.y) || !Finite(region.width) || !Finite(region.height) ||
                        region.x<0 || region.y<0 || region.width<=0 || region.height<=0 || region.xMax>1 || region.yMax>1)
                        throw new InvalidOperationException(entry.SpriteKey+": dye exclusion must be within the frame UV rectangle");
                index.Add(entry.SpriteKey,entry);
            }
            dyeExclusionIndex=index;
            bool Finite(float value)=>!float.IsNaN(value) && !float.IsInfinity(value);
        }
        public CrownUnitPoses Find(string unitId)
        {
            var model=DataApi.GetData<CrownUnitModelCsvData>(unitId);
            return Units.Find(u=>u.UnitId==(model?.VisualId??unitId));
        }
        public string Impact(CrownUnitState unit)
        {
            if(unit==null)return Smash;
            return DataApi.GetData<CrownUnitCsvData>(unit.UnitId)?.ImpactStyle switch
            {
                ECrownImpactStyle.Spear=>Spear,
                ECrownImpactStyle.Arrow=>Arrow,
                ECrownImpactStyle.Spell=>Spell,
                ECrownImpactStyle.Smash=>Smash,
                _=>Slash
            };
        }
        private bool MovementTimingValid=>CrownUnitPoses.PositiveFinite(MovementCellsPerSecond) &&
            CrownUnitPoses.PositiveFinite(1f/MovementCellsPerSecond) &&
            float.IsFinite(MovementEndpointSpeedRatio) && MovementEndpointSpeedRatio>=0f && MovementEndpointSpeedRatio<=1f;
        public void ValidateMovement()
        {
            if(!MovementTimingValid)throw new InvalidOperationException("Invalid ordinary movement presentation timing");
            foreach(var unit in Units)unit.ValidateMovement();
        }
        public void ValidateHeroHalo()
        {
            if(!CrownUnitPoses.PositiveFinite(HeroHaloSize.x) || !CrownUnitPoses.PositiveFinite(HeroHaloSize.y) ||
                !Finite(HeroHaloOffset.x) || !Finite(HeroHaloOffset.y) || !Finite(HeroHaloActedBrightness) ||
                HeroHaloActedBrightness<0 || HeroHaloActedBrightness>1 ||
                !Finite(HeroHaloColor.r) || !Finite(HeroHaloColor.g) || !Finite(HeroHaloColor.b) || !Finite(HeroHaloColor.a) ||
                HeroHaloColor.a<0 || HeroHaloColor.a>1)throw new InvalidOperationException("Invalid hero halo presentation");
            bool Finite(float value)=>!float.IsNaN(value) && !float.IsInfinity(value);
        }
        private void OnValidate()
        {
            dyeExclusionIndex=null;
            if(!MovementTimingValid)Debug.LogError("Invalid ordinary movement presentation timing",this);
            foreach(var unit in Units)
            {
                if(!CrownUnitPoses.PositiveFinite(unit.MapSize))Debug.LogError(unit.UnitId+": invalid model size",this);
            }
        }
        protected override void OnLoad()
        {
            if(!CrownUnitPoses.PositiveFinite(TerritorySecondsPerCell) || !CrownUnitPoses.PositiveFinite(CaptureFlagDropSeconds) ||
                float.IsNaN(CaptureFlagDropHeight) || float.IsInfinity(CaptureFlagDropHeight) || CaptureFlagDropHeight<0)
                throw new InvalidOperationException("Invalid territory transition or capture flag timing");
            ValidateHeroHalo();
            ValidateDyeExclusions();
            ValidateMovement();
            // Unit animation frames, timing, sounds and conditions are owned by CrownAnimationData assets.
            foreach(var unit in Units)
                if(!CrownUnitPoses.PositiveFinite(unit.MapSize))throw new InvalidOperationException(unit.UnitId+": invalid model layout");
            DataApi.SetData(this);
        }
        protected override void OnUnload(){dyeExclusionIndex=null;DataApi.ReleaseData<CrownPresentationData>();}
    }
}
