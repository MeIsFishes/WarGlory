using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownSettlementFilterTagRowView : UiViewBase
    {
        public Toggle Check;
        public TextMeshProUGUI Label;
        public Image Selection;
        public override Type GetControllerType()=>typeof(CrownSettlementFilterTagRowController);
    }
}
