using System;
using BbxCommon.Ui;
namespace HighLevelWar
{
    public sealed class CrownAreaEffectView : UiViewBase
    {
        public CrownSpriteVisual Sprite;
        public override Type GetControllerType()=>typeof(CrownAreaEffectController);
    }
}
