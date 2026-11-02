using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownEditorSpawnLabelView : UiViewBase
    {
        public Image Flag;
        public TextMeshProUGUI Label;
        public override Type GetControllerType() => typeof(CrownEditorSpawnLabelController);
    }
}
