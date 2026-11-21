using System;
using BbxCommon.Ui;
using TMPro;

namespace HighLevelWar
{
    public sealed class CrownBattleMessageView : UiViewBase
    {
        public TextMeshProUGUI Message;
        public override Type GetControllerType()=>typeof(CrownBattleMessageController);
    }
}
