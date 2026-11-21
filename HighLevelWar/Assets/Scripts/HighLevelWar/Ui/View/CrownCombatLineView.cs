using System;
using BbxCommon.Ui;
using TMPro;

namespace HighLevelWar
{
    public sealed class CrownCombatLineView : UiViewBase
    {
        public TextMeshProUGUI Text;
        public override Type GetControllerType()=>typeof(CrownCombatLineController);
    }
}
