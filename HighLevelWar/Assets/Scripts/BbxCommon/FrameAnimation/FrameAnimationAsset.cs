using System;
using UnityEngine;

namespace BbxCommon
{
    [CreateAssetMenu(fileName = "FrameAnimation", menuName = "BbxCommon/Frame Animation")]
    public class FrameAnimationAsset : BbxScriptableObject
    {
        public string Id;
        [TextArea] public string Script;
        public FrameAnimationSequence Sequence = new();
        [NonSerialized] private string resourceKey;
        [NonSerialized] private FrameAnimationRuntime prepared;
        public string ResourceKey => resourceKey ??= name;
#if UNITY_EDITOR
        protected virtual void OnValidate() { resourceKey = null; Sequence?.InvalidateTimeIndex(); }
#endif
        public virtual Type EventContextType => typeof(TaskContextFrameAnimationEvent);
        public virtual System.Collections.Generic.IEnumerable<FrameAnimationDependency> AdditionalDependencies=>Array.Empty<FrameAnimationDependency>();
        public FrameAnimationSequence PlaybackSequence => prepared?.Sequence ?? Sequence;
        public FrameAnimationFrame[] Frames => PlaybackSequence.Frames;
        public float FrameSeconds => PlaybackSequence.DefaultFrameSeconds;
        public float Duration => prepared?.Duration ?? Sequence.Duration;
        public FrameAnimationEvent[] Events => PlaybackSequence.Events;
        public int FrameAt(float seconds) => prepared!=null?prepared.FrameAt(seconds):Sequence.FrameAt(seconds);
        internal void BindPreparedRuntime(FrameAnimationRuntime runtime)=>prepared=runtime;
        internal void ClearPreparedRuntime(FrameAnimationRuntime runtime){if(ReferenceEquals(prepared,runtime))prepared=null;}
        public virtual void ValidatePreparedSequence(FrameAnimationSequence sequence) => sequence.Validate(Id);

        public virtual void Validate()
        {
            if (string.IsNullOrWhiteSpace(Id) || Sequence == null) throw new ArgumentException("Invalid animation asset: " + name);
            Sequence.Validate(Id);
        }

        protected override void OnLoad()
        {
            Validate();
            ResourceApi.RegisterAnimationDefinition(this);
            DataApi.SetData<FrameAnimationAsset>(Id, this);
        }
        protected override void OnUnload()
        {
            if (ReferenceEquals(DataApi.GetData<FrameAnimationAsset>(Id), this)) DataApi.ReleaseData<FrameAnimationAsset>(Id);
            ResourceApi.RetireAnimation(ResourceKey);
        }
    }
}
