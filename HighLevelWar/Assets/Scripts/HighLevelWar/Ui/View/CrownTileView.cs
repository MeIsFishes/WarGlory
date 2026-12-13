using System;
using BbxCommon.Ui;
namespace HighLevelWar
{
    public sealed class CrownTileView : UiViewBase
    {
        public CrownSpriteVisual Terrain;
        public CrownSpriteVisual GroundShadow;
        public override Type GetControllerType()=>typeof(CrownTileController);
    }
}
