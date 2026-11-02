using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BbxCommon
{
    /// <summary>Owns frames referenced by UI images or SpriteRenderers, including hidden drawings and occlusion copies.</summary>
    public sealed class FrameAnimationViewResources : IDisposable
    {
        private readonly Dictionary<UnityEngine.Object, AnimationSpriteLease> frames = new();
        public void Bind(SpriteRenderer renderer, Sprite sprite)
        {
            if (renderer == null) return;
            Replace(renderer, sprite); renderer.sprite = sprite;
        }
        public void Bind(Image image, Sprite sprite)
        {
            if (image == null) return;
            Replace(image, sprite); image.sprite = sprite;
        }
        public void Bind(RawImage image, Sprite sprite)
        {
            if (image == null) return;
            Replace(image, sprite); image.texture = sprite?.texture;
        }
        private void Replace(UnityEngine.Object image, Sprite sprite)
        {
            if (frames.TryGetValue(image, out var previous) && previous.Sprite == sprite) return;
            var next = ResourceApi.RetainAnimationSprite(sprite);
            if (image is Image typed) typed.sprite = sprite;
            else if (image is RawImage raw) raw.texture = sprite?.texture;
            else if (image is SpriteRenderer renderer) renderer.sprite = sprite;
            if (next == null) frames.Remove(image); else frames[image] = next;
            previous?.Dispose();
        }
        public void Dispose()
        {
            foreach (var pair in frames)
            {
                if (pair.Key is Image image && image != null) image.sprite = null;
                else if (pair.Key is RawImage raw && raw != null) raw.texture = null;
                else if (pair.Key is SpriteRenderer renderer && renderer != null) renderer.sprite = null;
                pair.Value.Dispose();
            }
            frames.Clear();
        }
    }
}
