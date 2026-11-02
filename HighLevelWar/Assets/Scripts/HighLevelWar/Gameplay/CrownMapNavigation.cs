using UnityEngine;
using BbxCommon.Ui;

namespace HighLevelWar
{
    public static class CrownMapNavigation
    {
        public const float HoldSeconds=.22f;
        // Map movement is opposite to the direction the viewport travels.
        public static Vector2 ScreenEdgeDirection()=>-UiApi.CursorEdgeDirection;
    }
}
