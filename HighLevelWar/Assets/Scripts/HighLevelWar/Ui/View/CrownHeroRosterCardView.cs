using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownHeroRosterCardView : UiViewBase
    {
        public const int PortraitColumns=4;
        public const float PortraitSize=88,PortraitStride=96;
        public Button Select;
        public Image Portrait;
        public UnityEngine.GameObject RecruitedCheck;
        public TextMeshProUGUI Name,Title,Status;
        public UiEventListener Hover;
        public override Type GetControllerType()=>typeof(CrownHeroRosterCardController);
    }
}
