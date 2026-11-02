using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownResultView : UiViewBase
    {
        public UnityEngine.RectTransform FinalMapViewport;
        public TextMeshProUGUI Result,Stats;
        public Button Inspect,Retry,Setup,Menu;
        public UiList Players;
        public ScrollRect PlayerScroll;
        public override Type GetControllerType()=>typeof(CrownResultController);
    }
}
