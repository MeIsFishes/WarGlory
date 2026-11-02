using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownSettlementStageRowView : UiViewBase
    {
        public Button Select;
        public Toggle Enabled;
        public TextMeshProUGUI Name, Details;
        public Image Selection;
        public override Type GetControllerType()=>typeof(CrownSettlementStageRowController);
    }
}
