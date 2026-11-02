using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownResultPlayerRowView : UiViewBase
    {
        public Image Flag,Color;
        public TextMeshProUGUI Identity,Result;
        public override Type GetControllerType()=>typeof(CrownResultPlayerRowController);
    }
}
