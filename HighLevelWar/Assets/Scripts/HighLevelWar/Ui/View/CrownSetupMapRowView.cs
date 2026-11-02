using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownSetupMapRowView : UiViewBase
    {
        public Button Button;
        public TextMeshProUGUI Name,Capacity;
        public Image Selection;
        public override Type GetControllerType()=>typeof(CrownSetupMapRowController);
    }
}
