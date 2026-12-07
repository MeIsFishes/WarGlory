using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    public sealed class CrownAttackTooltipColumnView : UiViewBase
    {
        public TextMeshProUGUI Body, Value;
        public Image PageDivider, SectionDivider, RollArrow;
        public RectTransform GaugeTrack, GaugeFill;
        public override Type GetControllerType()=>typeof(CrownAttackTooltipColumnController);
    }
}
