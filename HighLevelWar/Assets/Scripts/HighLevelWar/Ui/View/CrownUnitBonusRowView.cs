using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownUnitBonusRowView : UiViewBase
    {
        public Image Portrait,Background;
        public TextMeshProUGUI Name,Reason,Count;
        public Button Select;
        public Outline Selection;
        public UiList Slots;
        public ScrollRect SlotScroll;
        public override Type GetControllerType()=>typeof(CrownUnitBonusRowController);
    }
}
