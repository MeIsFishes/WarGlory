using System;
using BbxCommon.Ui;
namespace HighLevelWar
{
    public sealed class CrownTileView : UiViewBase
    {
        public CrownSpriteVisual Terrain;
        public override Type GetControllerType()=>typeof(CrownTileController);
    }
}
