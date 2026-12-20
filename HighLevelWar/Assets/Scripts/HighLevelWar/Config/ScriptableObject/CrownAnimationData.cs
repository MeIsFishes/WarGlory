using System;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    [Serializable]
    public class CrownAnimationActionSettings
    {
        public string ProjectileId;
        [Tooltip("动作的默认特效挂点，相对单位绘制锚点的地图像素坐标，向右、向上为正。")]
        public Vector2 LaunchOffset;
        public bool OverrideTetherOrigin;
        public Vector2 TetherOriginOffset;
        [Tooltip("可选的逐帧特效挂点，相对单位绘制锚点。留空时沿用该特效的原挂点。")]
        public Vector2[] FrameEffectOrigins=Array.Empty<Vector2>();
        public Vector2? FrameEffectOrigin(int frame)=>FrameEffectOrigins!=null && (uint)frame<(uint)FrameEffectOrigins.Length
            ?FrameEffectOrigins[frame]:null;
        public Vector2 EffectOrigin(int frame,Vector2 effectOffset,bool tether=false)
        {
            var anchor=tether && OverrideTetherOrigin?TetherOriginOffset:FrameEffectOrigin(frame)??LaunchOffset;
            return anchor+effectOffset;
        }
        [Tooltip("动作开始后到接触或投射物发射的表现秒数；零表示立即生效。")]
        public float ContactSeconds;
        [Min(0),Tooltip("施法姿态独立显示的秒数；后续事件继续使用原动作时序。零表示随事件结束。")]
        public float ConcurrentPoseSeconds;
        [Tooltip("技能动画事件按配置的帧时长播放完整序列。")]
        public bool PlaySkillFrameSequence;
        [Tooltip("召唤入场现身的开始和结束秒数。零向量表示立即显示。")]
        public Vector2 SpawnReveal;
        private CrownProjectileCsvData Definition=>string.IsNullOrEmpty(ProjectileId)?null:CrownProjectileCsvData.Require(ProjectileId);
        public string ProjectileKey=>Definition?.SpriteKey;
        public bool ReturnProjectile=>Definition?.ReturnProjectile??false;
        public bool Beam=>Definition?.Beam??false;
        public float BeamHoldSeconds=>Definition?.BeamHoldSeconds??0;
        public float ProjectileSpeed=>Definition?.Speed??0;
        public float ProjectileSize=>Definition?.Size??0;
        public float ArcHeight=>Definition?.ArcHeight??0;
        public float ProjectileSpinSpeed=>Definition?.SpinSpeed??0;
        public string ProjectileTaskKey=>string.IsNullOrEmpty(ProjectileId)?null:"CrownProjectileStyle";
        public string ProjectileTaskParameters=>string.Empty;
    }

    /// <summary>Authoritative candidate asset. Frames and sound cues share one serialized sequence.</summary>
    [CreateAssetMenu(fileName="CrownAnimation",menuName="HighLevelWar/Animation")]
    public sealed class CrownAnimationData : FrameAnimationAsset
    {
        public string GroupId,VisualId,ConditionTask;
        public CrownAnimationKind Kind;
        public string CompanionTaskKey,InteractionTaskKey;
        [Tooltip("交互时播放的独立动画；与 InteractionTaskKey 使用同一次交互时钟。")]
        public string InteractionAnimationKey;
        [Tooltip("待机每帧随机停留秒数的最小值与最大值；相同值表示固定间隔。")]
        public Vector2 IdleFrameInterval=new(2,3);
        [Tooltip("普通移动的起步和收步沿原路径缓动，连续跨格维持原节奏。")]
        public bool EaseMovementEndpoints;
        [SerializeReference] public CrownSettlementBodyTrack SettlementBody;
        public override Type EventContextType=>typeof(TaskContextCrownAnimationEvent);
        public System.Collections.Generic.IEnumerable<(string Key,FrameAnimationFrame Frame)> ModuleSprites()
        {
            var model=string.IsNullOrEmpty(VisualId)?null:DataApi.GetData<CrownUnitModelCsvData>(VisualId);
            if(model==null)yield break;
            foreach(var module in model.Modules)
            {
                if(Kind==CrownAnimationKind.Action)
                {
                    bool owns=false;
                    foreach(var id in module.AttackIds)
                        if(model.Group(CrownAttackCsvData.Find(id).AnimationGroupId)==GroupId){owns=true;break;}
                    if(!owns)continue;
                    foreach(var other in model.Modules)
                        if(other.RespondTo==module.Id)
                            foreach(var frame in Sequence.Frames)yield return (other.ResponseSprite,frame);
                }
                foreach(var frame in Sequence.Frames)yield return (module.SpriteKey(frame.SpriteKey),frame);
            }
        }
        public override System.Collections.Generic.IEnumerable<FrameAnimationDependency> AdditionalDependencies
        {
            get
            {
                foreach(var part in ModuleSprites())
                    yield return new FrameAnimationDependency{Kind=FrameAnimationDependencyKind.Sprite,Key=part.Key};
                foreach(var dependency in EffectDependencies)yield return dependency;
            }
        }
        public System.Collections.Generic.IEnumerable<FrameAnimationDependency> EffectDependencies
        {
            get
            {
                if(!string.IsNullOrWhiteSpace(CompanionTaskKey))yield return new FrameAnimationDependency{Kind=FrameAnimationDependencyKind.Task,Key=CompanionTaskKey};
                if(!string.IsNullOrWhiteSpace(InteractionTaskKey))yield return new FrameAnimationDependency{Kind=FrameAnimationDependencyKind.Task,Key=InteractionTaskKey};
                if(!string.IsNullOrWhiteSpace(ImpactShaderTask) || !string.IsNullOrWhiteSpace(ImpactShaderConfig))
                    yield return new FrameAnimationDependency{Kind=FrameAnimationDependencyKind.Task,Key=string.IsNullOrWhiteSpace(ImpactShaderTask)?CrownShaderPresentation.ConfigTaskKey:ImpactShaderTask};
                if(!string.IsNullOrWhiteSpace(OverlayShaderConfig))
                    yield return new FrameAnimationDependency{Kind=FrameAnimationDependencyKind.Task,Key=CrownShaderPresentation.ConfigTaskKey};
            if(!string.IsNullOrWhiteSpace(GroundTetherSpriteKey))
                yield return new FrameAnimationDependency{Kind=FrameAnimationDependencyKind.Sprite,Key=GroundTetherSpriteKey};
                if(string.IsNullOrEmpty(ActionSettings.ProjectileId))yield break;
                var row=CrownProjectileCsvData.Require(ActionSettings.ProjectileId);
                yield return new FrameAnimationDependency{Kind=FrameAnimationDependencyKind.Task,Key="CrownProjectileStyle"};
                foreach(var d in row.Dependencies())yield return d;
                if(!ReferenceEquals(row,row.Strong))foreach(var d in row.Strong.Dependencies())yield return d;
            }
        }
        public CrownAnimationActionSettings ActionSettings=new();
        public string PresentationTaskKey,PresentationTaskParameters;
        internal static void ValidateEffectParameters(string id,TaskBlackboardInjection input,bool hasTask)
        {
            for(int i=0;i<input.Count;i++)
            {
                var entry=input[i];
                if(entry.Key is "EffectOffsetX" or "EffectOffsetY")
                {
                    if(entry.ValueType is not (ETaskBlackboardInjectionValueType.Float or ETaskBlackboardInjectionValueType.Double) ||
                        !float.IsFinite((float)entry.DoubleValue))throw new ArgumentException(id+": invalid "+entry.Key);
                }
                else if(!hasTask)throw new ArgumentException(id+": parameter requires a Task key: "+entry.Key);
            }
        }
        public Vector2 EffectOffset(TaskBlackboardInjection overrides=null)
        {
            var input=PresentationInjection;
            var x=input.GetDouble("EffectOffsetX");
            var y=input.GetDouble("EffectOffsetY");
            var offset=new Vector2((float)(overrides?.GetDouble("EffectOffsetX",x)??x),
                (float)(overrides?.GetDouble("EffectOffsetY",y)??y));
            if(!float.IsFinite(offset.x) || !float.IsFinite(offset.y))throw new ArgumentException(Id+": invalid effect offset");
            return offset;
        }
        [NonSerialized] private TaskBlackboardInjection presentationInjection;
        [NonSerialized] private string presentationInjectionText;
        public TaskBlackboardInjection PresentationInjection
        {
            get
            {
                if(presentationInjection==null || presentationInjectionText!=PresentationTaskParameters)
                {
                    if(!TaskBlackboardInjection.TryParse(PresentationTaskParameters,out presentationInjection,out var error))
                        throw new ArgumentException(Id+": "+error);
                    presentationInjectionText=PresentationTaskParameters;
                }
                return presentationInjection;
            }
        }
        public float EffectSize;
        [Tooltip("可选的程序化命中或动作叠加材质，使用动画的播放时钟。")]
        public Material ImpactSurface;
        [Tooltip("程序化材质的宽高倍率。零值沿用该类特效的默认比例。")]
        public Vector2 ImpactSurfaceSize;
        public string ImpactShaderTask;
        [TextArea] public string ImpactShaderConfig;
        [NonSerialized] private CrownShaderPresentation impactShader;
        public CrownShaderPresentation ImpactShader=>impactShader??=CrownShaderPresentation.Resolve(ImpactShaderTask,ImpactShaderConfig);
        public float ImpactDuration=>ImpactShader is { Duration: >0 } shader?shader.Duration:Duration;
        [Tooltip("按当前攻击姿态覆盖独立叠加特效的 Shader 材质、尺寸与参数。")]
        [TextArea] public string OverlayShaderConfig;
        public CrownShaderPresentation OverlayShader=>CrownShaderPresentation.Resolve(null,OverlayShaderConfig);
        public bool EffectScaleWithModel=true;
        [Min(0)] public float EffectFootprintGrowth=1;
        [Tooltip("将地面特效锚点对齐当前目标的脚底基线。")]
        public bool AlignImpactToFootBaseline;
        public Vector2 GroundAnchor;
        [Tooltip("施法姿态中掌心或杖尖相对完整帧中心的位置，按帧宽高归一化，Y 向上。")]
        public Vector2 SpellFocusPoint;
        [Tooltip("可选的插地特效锁链贴图。")]
        public string GroundTetherSpriteKey;
        [Tooltip("锁链在插地贴图上的归一化连接点。")]
        public Vector2 GroundTetherAttachment;
        [Tooltip("锁链贴图的重复间距与绘制高度，单位为地图显示像素。")]
        public Vector2 GroundTetherLinkSize=new(8,5);
        [NonSerialized] private CrownAttackAnimation action;
        public CrownAttackAnimation Action=>action!=null && ReferenceEquals(action.Frames,Frames)?action:action=CreateAction(Frames,FrameSeconds);
        private CrownAttackAnimation CreateAction(FrameAnimationFrame[] frames,float seconds)=>new CrownAttackAnimation
        {
            Script=Script,Frames=frames,FrameSeconds=seconds,
            ProjectileId=ActionSettings.ProjectileId,LaunchOffset=ActionSettings.LaunchOffset,ContactSeconds=ActionSettings.ContactSeconds,
            OverrideTetherOrigin=ActionSettings.OverrideTetherOrigin,TetherOriginOffset=ActionSettings.TetherOriginOffset,
            FrameEffectOrigins=ActionSettings.FrameEffectOrigins
        };
        public override void Validate()
        {
            action=null;
            if(string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(GroupId) || string.IsNullOrWhiteSpace(VisualId) ||
                string.IsNullOrWhiteSpace(ConditionTask) || string.IsNullOrWhiteSpace(Script) || Sequence==null || ActionSettings==null ||
                !Enum.IsDefined(typeof(CrownAnimationKind),Kind))throw new ArgumentException("Invalid animation asset: "+Id);
            base.Validate();
            if(!CrownProjectileStyle.Finite(ActionSettings.ConcurrentPoseSeconds) || ActionSettings.ConcurrentPoseSeconds<0)
                throw new ArgumentException(Id+": invalid concurrent pose duration");
            var reveal=ActionSettings.SpawnReveal;
            if(reveal!=Vector2.zero && (!float.IsFinite(reveal.x) || !float.IsFinite(reveal.y) ||
                reveal.x<0 || reveal.y<=reveal.x || reveal.y>Sequence.Duration))
                throw new ArgumentException(Id+": invalid summon reveal interval");
            if(Kind==CrownAnimationKind.Idle && (!CrownUnitPoses.PositiveFinite(IdleFrameInterval.x) ||
                    !CrownUnitPoses.PositiveFinite(IdleFrameInterval.y) || IdleFrameInterval.y<IdleFrameInterval.x))
                throw new ArgumentException(Id+": invalid idle interval");
            if(!string.IsNullOrWhiteSpace(PresentationTaskParameters))
                ValidateEffectParameters(Id,PresentationInjection,!string.IsNullOrWhiteSpace(PresentationTaskKey));
            SettlementBody?.Validate(Id,Sequence.Frames.Length);
            if(SettlementBody!=null && Kind!=CrownAnimationKind.Presentation)
                throw new ArgumentException(Id+": complete settlement subject requires Presentation kind");
            ValidatePoseSequence(Sequence);
            if(Kind==CrownAnimationKind.Action && Sequence.Frames.Length>1 && string.IsNullOrWhiteSpace(PresentationTaskKey))
                throw new ArgumentException(Id+": attack candidate list requires a frame-selection presentation Task");
            if(Kind==CrownAnimationKind.Action || Kind==CrownAnimationKind.SkillAction)CreateAction(Sequence.Frames,Sequence.DefaultFrameSeconds).Validate(Id);
            if(Kind==CrownAnimationKind.Impact && (!CrownUnitPoses.PositiveFinite(EffectSize) ||
                !CrownProjectileStyle.Finite(EffectFootprintGrowth) || EffectFootprintGrowth<0))
                throw new ArgumentException(Id+": invalid effect size or footprint growth");
            if(!string.IsNullOrWhiteSpace(GroundTetherSpriteKey) &&
                (Kind!=CrownAnimationKind.Impact || string.IsNullOrWhiteSpace(PresentationTaskKey) || EffectScaleWithModel ||
                !float.IsFinite(GroundTetherAttachment.x) || !float.IsFinite(GroundTetherAttachment.y) ||
                GroundTetherAttachment.x<0 || GroundTetherAttachment.x>1 || GroundTetherAttachment.y<0 || GroundTetherAttachment.y>1 ||
                !CrownUnitPoses.PositiveFinite(GroundTetherLinkSize.x) || !CrownUnitPoses.PositiveFinite(GroundTetherLinkSize.y)))
                throw new ArgumentException(Id+": ground tether requires a fixed-size impact, valid attachment and positive link size");
        }
        public override void ValidatePreparedSequence(FrameAnimationSequence sequence)
        {
            base.ValidatePreparedSequence(sequence);
            int count=sequence.Frames.Length;
            if(ActionSettings.ReturnProjectile && count!=1)throw new ArgumentException(Id+": returning projectile requires one release pose");
            ValidatePoseSequence(sequence);
            SettlementBody?.Validate(Id,count);
        }
        private void ValidatePoseSequence(FrameAnimationSequence sequence)
        {
            int count=sequence.Frames.Length;
            var origins=ActionSettings.FrameEffectOrigins;
            if(origins!=null && origins.Length!=0)
            {
                if(origins.Length!=count)throw new ArgumentException(Id+": effect origin count must match pose count");
                foreach(var origin in origins)
                    if(!float.IsFinite(origin.x) || !float.IsFinite(origin.y))
                        throw new ArgumentException(Id+": invalid frame effect origin");
            }
            if(Kind==CrownAnimationKind.Hit && count!=1 ||
                Kind==CrownAnimationKind.Idle && count!=2)
                throw new ArgumentException(Id+": animation does not match its required pose count");
            if(Kind==CrownAnimationKind.Move)
            {
                if(count<2)throw new ArgumentException(Id+": movement requires distinct poses");
                for(int i=0;i<count;i++)
                    for(int j=0;j<i;j++)
                        if(sequence.Frames[i].SpriteKey==sequence.Frames[j].SpriteKey)
                            throw new ArgumentException(Id+": movement repeats a pose");
            }
        }
        public float PoseSeconds(int frame=0)
        {
            if(frame<0 || frame>=Frames.Length)throw new ArgumentOutOfRangeException(nameof(frame));
            return Frames[frame].Seconds>0?Frames[frame].Seconds:FrameSeconds;
        }
#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            CrownAnimationRules.MarkCandidatesDirty();
        }
#endif
        protected override void OnLoad()
        {
            base.OnLoad();DataApi.SetData(Id,this);DataApi.SetData(ResourceKey,this);
        }
        protected override void OnUnload()
        {
            CrownAnimationRules.ReleaseCandidates();
            if(ReferenceEquals(DataApi.GetData<CrownAnimationData>(Id),this))DataApi.ReleaseData<CrownAnimationData>(Id);
            if(ReferenceEquals(DataApi.GetData<CrownAnimationData>(ResourceKey),this))DataApi.ReleaseData<CrownAnimationData>(ResourceKey);
            base.OnUnload();
            action=null;presentationInjection=null;presentationInjectionText=null;
        }
    }
}
