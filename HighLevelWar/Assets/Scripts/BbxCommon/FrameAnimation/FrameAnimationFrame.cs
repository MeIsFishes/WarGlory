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
        [Tooltip("每边新增的透明像素边距，相对于原帧画幅。只扩展纹理绘制范围。")]
        public float RasterPadding;
        public float RasterExtent => 1 + 2 * RasterPadding;
        public float Seconds;
        public Rect SourceUv = new(0, 0, 1, 1);
        [Tooltip("头部圆：X/Y 为帧内 0 到 1 坐标（左下为原点），Z 为半径除以帧宽。零向量表示未标注。")]
        public Vector3 Head;

        internal FrameAnimationFrame Copy() => (FrameAnimationFrame)MemberwiseClone();
    }
}
