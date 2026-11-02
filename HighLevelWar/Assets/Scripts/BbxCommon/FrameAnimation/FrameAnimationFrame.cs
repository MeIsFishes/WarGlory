using System;
using UnityEngine;

namespace BbxCommon
{
    [Serializable]
    public sealed class FrameAnimationFrame
    {
        public string SpriteKey;
        public Vector2 Offset;
        public Vector2 GroundMotion;
        public float Scale = 1;
        public float Seconds;
        public Rect SourceUv = new(0, 0, 1, 1);

        internal FrameAnimationFrame Copy() => (FrameAnimationFrame)MemberwiseClone();
    }
}
