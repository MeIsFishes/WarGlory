using System;
using UnityEngine;

namespace BbxCommon
{
    [CreateAssetMenu(fileName = "FrameAnimationCacheSettings", menuName = "BbxCommon/Frame Animation Cache Settings")]
    public sealed class FrameAnimationCacheSettings : BbxScriptableObject
    {
        // Project-configurable soft budget; active work can exceed this value.
        public long BudgetBytes = 256L * 1024 * 1024;
        [Range(.1f, 1)] public float TrimTargetRatio = .8f;
        [Min(1)] public int MaxPrepareOperationsPerTick = 4;
        public void Validate()
        {
            if (BudgetBytes < 0 || !float.IsFinite(TrimTargetRatio) || TrimTargetRatio <= 0 || TrimTargetRatio > 1 ||
                MaxPrepareOperationsPerTick < 1) throw new ArgumentException("Invalid animation cache budget settings");
        }
        protected override void OnLoad() { Validate(); DataApi.SetData(this); ResourceApi.ConfigureAnimationCache(this); }
        protected override void OnUnload() { DataApi.ReleaseData<FrameAnimationCacheSettings>(); }
    }

    [Serializable]
    public sealed class FrameAnimationDocument
    {
        public string Format = "BbxCommon.FrameAnimation";
        public int Version = 1;
        public string Id;
        public FrameAnimationSequence Sequence;
        public void Validate()
        {
            if (Format != "BbxCommon.FrameAnimation" || Version != 1 || string.IsNullOrWhiteSpace(Id) || Sequence == null)
                throw new ArgumentException("Unsupported animation document");
            Sequence.Validate(Id);
        }
    }
}
