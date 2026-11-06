using System;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    [Serializable]
    public sealed class CrownAnimationActionSettings
    {
        public bool ReturnProjectile;
        public bool Beam;
        public float BeamHoldSeconds;
        public string ProjectileKey;
        public string ProjectileTaskKey,ProjectileTaskParameters;
        public float ProjectileSpeed,ProjectileSize,ArcHeight;
        public float ProjectileSpinSpeed;
        public Vector2 LaunchOffset;
    }

    /// <summary>Authoritative candidate asset. Frames and sound cues share one serialized sequence.</summary>
    [CreateAssetMenu(fileName="CrownAnimation",menuName="HighLevelWar/Animation")]
    public sealed class CrownAnimationData : FrameAnimationAsset
    {
        public string GroupId,VisualId,ConditionTask;
        public CrownAnimationKind Kind;
        [Tooltip("待机每帧随机停留秒数的最小值与最大值；相同值表示固定间隔。")]
        public Vector2 IdleFrameInterval=new(2,3);
        [SerializeReference] public CrownSettlementBodyTrack SettlementBody;
        public override Type EventContextType=>typeof(TaskContextCrownAnimationEvent);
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
            ProjectileKey=ActionSettings.ProjectileKey,ProjectileSpeed=ActionSettings.ProjectileSpeed,
            ProjectileTaskKey=ActionSettings.ProjectileTaskKey,ProjectileTaskParameters=ActionSettings.ProjectileTaskParameters,
            ReturnProjectile=ActionSettings.ReturnProjectile,
            Beam=ActionSettings.Beam,BeamHoldSeconds=ActionSettings.BeamHoldSeconds,
            ProjectileSpinSpeed=ActionSettings.ProjectileSpinSpeed,
            ProjectileSize=ActionSettings.ProjectileSize,ArcHeight=ActionSettings.ArcHeight,LaunchOffset=ActionSettings.LaunchOffset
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
            if((Kind==CrownAnimationKind.Action || Kind==CrownAnimationKind.Hit) && count!=1 ||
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
