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
        [Tooltip("脚底标注：X/Y 为支撑中心与脚底高度，Z/W 为接地左/右边界。坐标以帧左下为原点归一化。零向量表示未标注。")]
        public Vector4 Foot;
        [Tooltip("脚底跨度左右端点相对 Foot.Y 的高度差，单位为帧高。两个端点都填零时显示水平线。")]
        public Vector2 FootEdgeYOffsets;

        public void GetFootSpan(bool mirrored, out Vector2 left, out Vector2 right)
        {
            left = new Vector2(Foot.z, Foot.y + FootEdgeYOffsets.x);
            right = new Vector2(Foot.w, Foot.y + FootEdgeYOffsets.y);
            if (mirrored)
                (left, right) = (new Vector2(1 - right.x, right.y), new Vector2(1 - left.x, left.y));
        }

        internal FrameAnimationFrame Copy() => (FrameAnimationFrame)MemberwiseClone();
    }
}
