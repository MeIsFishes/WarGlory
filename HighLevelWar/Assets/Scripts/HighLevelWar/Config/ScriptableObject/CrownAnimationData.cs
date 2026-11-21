using System;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    [Serializable]
    public class CrownAnimationActionSettings
    {
        public string ProjectileId;
        public Vector2 LaunchOffset;
        [Tooltip("动作开始后到接触或投射物发射的表现秒数；零表示立即生效。")]
        public float ContactSeconds;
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
        [SerializeReference] public CrownSettlementBodyTrack SettlementBody;
        public override Type EventContextType=>typeof(TaskContextCrownAnimationEvent);
        public override System.Collections.Generic.IEnumerable<FrameAnimationDependency> AdditionalDependencies
        {
            get
            {
                if(!string.IsNullOrWhiteSpace(CompanionTaskKey))yield return new FrameAnimationDependency{Kind=FrameAnimationDependencyKind.Task,Key=CompanionTaskKey};
                if(!string.IsNullOrWhiteSpace(InteractionTaskKey))yield return new FrameAnimationDependency{Kind=FrameAnimationDependencyKind.Task,Key=InteractionTaskKey};
                if(string.IsNullOrEmpty(ActionSettings.ProjectileId))yield break;
                var row=CrownProjectileCsvData.Require(ActionSettings.ProjectileId);
                yield return new FrameAnimationDependency{Kind=FrameAnimationDependencyKind.Task,Key="CrownProjectileStyle"};
                foreach(var d in row.Dependencies())yield return d;
                if(!ReferenceEquals(row,row.Strong))foreach(var d in row.Strong.Dependencies())yield return d;
            }
        }
        public CrownAnimationActionSettings ActionSettings=new();
        public string PresentationTaskKey,PresentationTaskParameters;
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
        public bool EffectScaleWithModel=true;
        public Vector2 GroundAnchor;
        [NonSerialized] private CrownAttackAnimation action;
        public CrownAttackAnimation Action=>action!=null && ReferenceEquals(action.Frames,Frames)?action:action=CreateAction(Frames,FrameSeconds);
        private CrownAttackAnimation CreateAction(FrameAnimationFrame[] frames,float seconds)=>new CrownAttackAnimation
        {
            Script=Script,Frames=frames,FrameSeconds=seconds,
            ProjectileId=ActionSettings.ProjectileId,LaunchOffset=ActionSettings.LaunchOffset,ContactSeconds=ActionSettings.ContactSeconds
        };
        public override void Validate()
        {
            action=null;
            if(string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(GroupId) || string.IsNullOrWhiteSpace(VisualId) ||
                string.IsNullOrWhiteSpace(ConditionTask) || string.IsNullOrWhiteSpace(Script) || Sequence==null || ActionSettings==null ||
                !Enum.IsDefined(typeof(CrownAnimationKind),Kind))throw new ArgumentException("Invalid animation asset: "+Id);
            base.Validate();
            if(Kind==CrownAnimationKind.Idle && (!CrownUnitPoses.PositiveFinite(IdleFrameInterval.x) ||
                    !CrownUnitPoses.PositiveFinite(IdleFrameInterval.y) || IdleFrameInterval.y<IdleFrameInterval.x))
                throw new ArgumentException(Id+": invalid idle interval");
            if(!string.IsNullOrWhiteSpace(PresentationTaskKey))_=PresentationInjection;
            else if(!string.IsNullOrWhiteSpace(PresentationTaskParameters))throw new ArgumentException(Id+": presentation parameters require a Task key");
            SettlementBody?.Validate(Id,Sequence.Frames.Length);
            if(SettlementBody!=null && Kind!=CrownAnimationKind.Presentation)
                throw new ArgumentException(Id+": complete settlement subject requires Presentation kind");
            ValidatePoseSequence(Sequence);
            if(Kind==CrownAnimationKind.Action && Sequence.Frames.Length>1 && string.IsNullOrWhiteSpace(PresentationTaskKey))
                throw new ArgumentException(Id+": attack candidate list requires a frame-selection presentation Task");
            if(Kind==CrownAnimationKind.Action || Kind==CrownAnimationKind.SkillAction)CreateAction(Sequence.Frames,Sequence.DefaultFrameSeconds).Validate(Id);
            if(Kind==CrownAnimationKind.Impact && !CrownUnitPoses.PositiveFinite(EffectSize))throw new ArgumentException(Id+": invalid effect size");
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
        protected override void OnLoad()
        {
            base.OnLoad();DataApi.SetData(Id,this);DataApi.SetData(ResourceKey,this);
        }
        protected override void OnUnload()
        {
            if(ReferenceEquals(DataApi.GetData<CrownAnimationData>(Id),this))DataApi.ReleaseData<CrownAnimationData>(Id);
            if(ReferenceEquals(DataApi.GetData<CrownAnimationData>(ResourceKey),this))DataApi.ReleaseData<CrownAnimationData>(ResourceKey);
            base.OnUnload();
            action=null;presentationInjection=null;presentationInjectionText=null;
        }
    }
}
