using System;
using BbxCommon.Ui;

namespace HighLevelWar
{
    public sealed class CrownUnitModuleView : UiViewBase
    {
        public CrownSpriteVisual Body, Flash, Occlusion;
        public override Type GetControllerType()=>typeof(CrownUnitModuleController);
    }
}
