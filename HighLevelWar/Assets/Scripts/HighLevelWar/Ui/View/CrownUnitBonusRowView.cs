using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownUnitBonusRowView : UiViewBase
    {
        public Image Portrait,Background;
        public TextMeshProUGUI Name,Reason;
        public TextMeshProUGUI[] Prices;
        public RectTransform PriceRow,Divider;
        public Button Recruit;
        public UiEventListener Hover;
        public override Type GetControllerType()=>typeof(CrownUnitBonusRowController);
    }
}
