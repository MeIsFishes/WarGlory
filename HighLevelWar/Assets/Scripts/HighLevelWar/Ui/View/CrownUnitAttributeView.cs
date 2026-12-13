using System;
using BbxCommon.Ui;
using TMPro;

namespace HighLevelWar
{
    public sealed class CrownUnitAttributeView : UiViewBase
    {
        public CrownSpriteVisual Icon;
        public TextMeshProUGUI Label,Value;
        public UiEventListener Hover;
        public override Type GetControllerType()=>typeof(CrownUnitAttributeController);
    }
}
