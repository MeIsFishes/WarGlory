using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownChoiceOptionView : UiViewBase
    {
        public Button Button;
        public Image Icon,Selected;
        public TextMeshProUGUI Label,Reason;
        public override Type GetControllerType()=>typeof(CrownChoiceOptionController);
    }
}
