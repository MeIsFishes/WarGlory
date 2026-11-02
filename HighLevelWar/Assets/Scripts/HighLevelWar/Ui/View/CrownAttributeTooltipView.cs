using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownAttributeTooltipView : UiViewBase
    {
        public RectTransform Panel;
        public TextMeshProUGUI Title, Details;
        public ScrollRect Scroll;
        public UiList AttackColumns;
        public override Type GetControllerType()=>typeof(CrownAttributeTooltipController);
    }
}
