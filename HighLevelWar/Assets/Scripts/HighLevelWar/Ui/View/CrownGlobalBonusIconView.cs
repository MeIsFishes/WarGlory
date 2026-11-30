using System;
using BbxCommon.Ui;
using UnityEngine.UI;

namespace HighLevelWar
{
    public sealed class CrownGlobalBonusIconView : UiViewBase
    {
        public Image Icon;
        public override Type GetControllerType()=>typeof(CrownGlobalBonusIconController);
    }
}
