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
        public Button Select,Recruit;
        public Outline Selection;
        public UiList Slots;
        public ScrollRect SlotScroll;
        public override Type GetControllerType()=>typeof(CrownUnitBonusRowController);
    }
}
