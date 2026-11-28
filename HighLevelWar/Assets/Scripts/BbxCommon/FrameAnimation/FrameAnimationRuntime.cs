using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace BbxCommon
{
    /// <summary>Prepared immutable-by-contract data. Lifetime is owned by AnimationLease, not a player.</summary>
    public sealed class FrameAnimationRuntime
    {
        public string ResourceKey { get; }
        public string Id { get; }
        public string Source { get; }
        public int Generation { get; }
        public FrameAnimationSequence Sequence { get; }
        private readonly Sprite[] sprites;
        private readonly Func<float,int> sample;
        private readonly IReadOnlyList<FrameAnimationEvent>[] frameEvents;
        public int FrameCount => sprites.Length;
        public float Duration { get; }
        public Sprite SpriteAt(int frame) => sprites[frame];
        public int FrameAt(float seconds) => sample(seconds);
        public IReadOnlyList<FrameAnimationEvent> EventsAt(int frame)=>frameEvents[frame];
        internal FrameAnimationRuntime(string key, string id, string source, int generation,
            FrameAnimationSequence sequence, Sprite[] images)
        {
            ResourceKey = key; Id = id; Source = source; Generation = generation; Sequence = sequence; sprites = images;
            Duration=sequence.Duration;sample=FrameAnimationTiming.CompileSampler(sequence.Frames,sequence.DefaultFrameSeconds);
            frameEvents=new IReadOnlyList<FrameAnimationEvent>[images.Length];
            for(int i=0;i<frameEvents.Length;i++)
            {
                List<FrameAnimationEvent> events=null;
                foreach(var entry in sequence.Events)if(entry.Frame==i)(events??=new()).Add(entry);
                frameEvents[i]=events==null?Array.Empty<FrameAnimationEvent>():events.AsReadOnly();
            }
        }
    }

    public sealed class AnimationLease : IDisposable
    {
        private Action release;
        private FrameAnimationRuntime runtime;
        public FrameAnimationRuntime Runtime => release != null ? runtime : throw new ObjectDisposedException(nameof(AnimationLease));
        internal AnimationLease(FrameAnimationRuntime value, Action release) { runtime = value; this.release = release; }
        public void Dispose() { var action = release; release = null; runtime=null;action?.Invoke(); }
    }

    /// <summary>A lease for a visible/static frame, including copies in UI materials or occlusion images.</summary>
    public sealed class AnimationSpriteLease : IDisposable
    {
        private Action release;
        public Sprite Sprite { get; private set; }
        internal AnimationSpriteLease(Sprite sprite, Action release) { Sprite = sprite; this.release = release; }
        public void Dispose() { var action = release; release = null; Sprite = null; action?.Invoke(); }
    }

    public sealed class AnimationCacheStats
    {
        public long BudgetBytes, UsedBytes, ReservedBytes, PendingReleaseBytes, ExternalBytes;
        public int Animations, ActiveAnimations, IdleAnimations, SpriteRecords, TextureRecords;
        public long Hits, Loads, Evictions, SpriteLoads;
        public bool OverBudget => UsedBytes + ReservedBytes > BudgetBytes;
    }

    /// <summary>A caller-owned preparation scope; disposing a request never cancels other consumers.</summary>
    public sealed class FrameAnimationResourceScope : IDisposable
    {
        private readonly Dictionary<string, AnimationLease> leases = new(StringComparer.Ordinal);
        private readonly Dictionary<string, AnimationSpriteLease> spriteLeases = new(StringComparer.Ordinal);
        private readonly Dictionary<string, Exception> spriteErrors = new(StringComparer.Ordinal);
        private readonly HashSet<string> pendingSprites = new(StringComparer.Ordinal);
        private readonly Dictionary<string, Exception> errors = new(StringComparer.Ordinal);
        private readonly HashSet<string> pending = new(StringComparer.Ordinal);
        private readonly CancellationTokenSource cancellation = new();
        private bool disposed;
        public bool IsLoading => pending.Count > 0 || pendingSprites.Count > 0;
        public int Count => leases.Count;

        public bool Request(FrameAnimationAsset asset)
        {
            if (disposed) throw new ObjectDisposedException(nameof(FrameAnimationResourceScope));
            if (asset == null) return true;
            string key = asset.ResourceKey;
            if (errors.TryGetValue(key, out var error)) throw new InvalidOperationException("Cannot prepare animation " + key, error);
            if (leases.ContainsKey(key)) return true;
            if (pending.Contains(key)) return false;
            if (ResourceApi.TryAcquirePreparedAnimation(key, out var lease)) { leases.Add(key, lease); return true; }
            if (pending.Add(key)) Load(asset).Forget();
            return false;
        }

        private async UniTaskVoid Load(FrameAnimationAsset asset)
        {
            string key = asset.ResourceKey;
            try
            {
                var lease = await ResourceApi.AcquireAnimationAsync(key, cancellation.Token);
                if (disposed) lease.Dispose();
                else leases.Add(key, lease);
            }
            catch (OperationCanceledException) { }
            catch (Exception error) { if (!disposed) errors[key] = error; }
            finally { pending.Remove(key); }
        }

        public void RequestSprite(string key)
        {
            if (disposed) throw new ObjectDisposedException(nameof(FrameAnimationResourceScope));
            if (string.IsNullOrEmpty(key) || spriteLeases.ContainsKey(key)) return;
            if (spriteErrors.TryGetValue(key,out var error)) throw new InvalidOperationException("Cannot prepare animation sprite " + key,error);
            if (pendingSprites.Add(key)) LoadSprite(key).Forget();
        }

        private async UniTaskVoid LoadSprite(string key)
        {
            try
            {
                var lease=await ResourceApi.AcquireAnimationSpriteAsync(key);
                if (disposed) lease.Dispose();
                else spriteLeases.Add(key,lease);
            }
            catch (Exception error) { if (!disposed) spriteErrors[key]=error; }
            finally { pendingSprites.Remove(key); }
        }

        public async UniTask PrepareAsync(FrameAnimationAsset asset, CancellationToken token = default)
        {
            if (disposed) throw new ObjectDisposedException(nameof(FrameAnimationResourceScope));
            if (!Request(asset))
                while (!Request(asset)) { token.ThrowIfCancellationRequested(); await ResourceApi.YieldAnimationPreparation(); }
        }

        public FrameAnimationRuntime Get(FrameAnimationAsset asset)
            => asset!=null && Request(asset) ? leases[asset.ResourceKey].Runtime : null;

        public void Dispose()
        {
            if (disposed) return;
            disposed = true; cancellation.Cancel();
            foreach (var lease in leases.Values) lease.Dispose();
            foreach (var lease in spriteLeases.Values) lease.Dispose();
            spriteLeases.Clear(); spriteErrors.Clear();
            leases.Clear(); errors.Clear(); cancellation.Dispose();
        }
    }
}
