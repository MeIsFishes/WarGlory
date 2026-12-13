using UnityEngine;

namespace HighLevelWar
{
    internal static class CrownGroundShadow
    {
        // The directional masks share a contact point and a nominal tip along their local X axis.
        private const float ContactU=.25f, TipU=.90f;
        private static readonly Quaternion Rotation=Quaternion.Euler(0,0,-32);
        public static readonly Vector2 Direction=(Vector2)(Rotation*Vector3.right);

        public static float Length(float height,float maximumLength)=>Mathf.Clamp(height*.52f,8,maximumLength);

        public static Vector2 Project(CrownSpriteVisual shadow,Vector2 foot,float height,float thickness,float maximumLength)
        {
            float length=Length(height,maximumLength);
            float width=length/(TipU-ContactU);
            shadow.rectTransform.sizeDelta=new Vector2(width,thickness);
            shadow.rectTransform.localRotation=Rotation;
            return foot+Direction*(width*(.5f-ContactU));
        }
    }
}
