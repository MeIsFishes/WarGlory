using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownTechnologyTooltipView : UiViewBase
    {
        public RectTransform Panel;
        public Image Icon;
        public TextMeshProUGUI Title,Category,Details,FoodCost,GoldCost;
        public ScrollRect Scroll;
        public override Type GetControllerType()=>typeof(CrownTechnologyTooltipController);
    }
}
