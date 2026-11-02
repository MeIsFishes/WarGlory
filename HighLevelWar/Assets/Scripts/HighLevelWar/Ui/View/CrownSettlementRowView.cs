using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownSettlementRowView : UiViewBase
    {
        public Button Button;
        public Image Model, Selection;
        public UiEventListener Events;
        public UiList Footprint;
        public TextMeshProUGUI Name, Capacity, Problem;
        public override Type GetControllerType() => typeof(CrownSettlementRowController);
    }
}
