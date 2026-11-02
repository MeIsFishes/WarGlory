using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownUnitBonusTooltipView : UiViewBase
    {
        public RectTransform Panel;
        public Image Icon;
        public TextMeshProUGUI Title,Effect,Source,Target,Note;
        public override Type GetControllerType()=>typeof(CrownUnitBonusTooltipController);
    }
}
