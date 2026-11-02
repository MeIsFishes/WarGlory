using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownHeroUpgradeCardView : UiViewBase
    {
        public Image Icon;
        public TextMeshProUGUI Name;
        public UiEventListener Hover;
        public override Type GetControllerType()=>typeof(CrownHeroUpgradeCardController);
    }
}
