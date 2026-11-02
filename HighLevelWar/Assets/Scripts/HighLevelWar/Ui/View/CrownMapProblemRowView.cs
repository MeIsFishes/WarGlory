using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;

namespace HighLevelWar
{
    public sealed class CrownMapProblemRowView : UiViewBase
    {
        public Button Button;
        public TextMeshProUGUI Message;
        public override Type GetControllerType() => typeof(CrownMapProblemRowController);
    }
}
