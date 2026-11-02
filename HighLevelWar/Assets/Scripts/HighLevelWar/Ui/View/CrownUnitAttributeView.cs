using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;

namespace HighLevelWar
{
    public sealed class CrownUnitAttributeView : UiViewBase
    {
        public RawImage Icon;
        public TextMeshProUGUI Label,Value;
        public UiEventListener Hover;
        public override Type GetControllerType()=>typeof(CrownUnitAttributeController);
    }
}
