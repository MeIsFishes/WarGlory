using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using BbxCommon.Internal;

namespace BbxCommon
{
    public static partial class ResourceApi
    {
        public static UniTask<AnimationLease> AcquireAnimationAsync(string resourceKey, CancellationToken cancellationToken = default)
            => ResourceManager.AcquireAnimationAsync(resourceKey, cancellationToken);
        public static bool TryAcquirePreparedAnimation(string resourceKey, out AnimationLease lease)
            => ResourceManager.TryAcquirePreparedAnimation(resourceKey, out lease);
        public static void TrimUnusedAnimations(bool clearAllUnused = false) => ResourceManager.TrimUnusedAnimations(clearAllUnused);
        public static AnimationCacheStats GetAnimationCacheStats() => ResourceManager.GetAnimationStats();
        public static void ConfigureAnimationCache(FrameAnimationCacheSettings settings) => ResourceManager.ConfigureAnimationCache(settings);
        public static void RetireAnimation(string resourceKey) => ResourceManager.RetireAnimation(resourceKey);
        public static void RegisterAnimationDefinition(FrameAnimationAsset asset) => ResourceManager.RegisterAnimationDefinition(asset);
        public static bool IsAnimationSprite(string key) => ResourceManager.IsAnimationSprite(key);
        public static bool TryGetPreparedAnimationSprite(string key, out Sprite sprite) => ResourceManager.TryGetPreparedAnimationSprite(key, out sprite);
        public static UniTask<AnimationSpriteLease> AcquireAnimationSpriteAsync(string key)
            => ResourceManager.AcquireAnimationSpriteAsync(key);
        public static AnimationSpriteLease RetainAnimationSprite(Sprite sprite) => ResourceManager.RetainAnimationSprite(sprite);
        public static bool TryGetPreparedAnimationSequence(string key, out FrameAnimationSequence sequence)
            => ResourceManager.TryGetAnimationSequence(key, out sequence);
        public static UniTask YieldAnimationPreparation() => ResourceManager.NextAnimationTick();
    }
}
