using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;

namespace HighLevelWar
{
    public sealed class CrownAttackTooltipColumnView : UiViewBase
    {
        public TextMeshProUGUI Name, Basic, Sources;
        public Image Divider;
        public override Type GetControllerType()=>typeof(CrownAttackTooltipColumnController);
    }
}
