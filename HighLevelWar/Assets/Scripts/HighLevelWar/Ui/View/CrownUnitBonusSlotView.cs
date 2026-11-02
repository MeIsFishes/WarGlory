using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownUnitBonusSlotView : UiViewBase
    {
        public Image Background,Icon;
        public TextMeshProUGUI Level,Empty;
        public UiEventListener Hover;
        public Button Focus;
        public override Type GetControllerType()=>typeof(CrownUnitBonusSlotController);
    }
}
