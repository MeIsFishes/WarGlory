using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownResultView : UiViewBase
    {
        public UnityEngine.RectTransform FinalMapViewport;
        public TextMeshProUGUI Result,Stats,Meta,Reason;
        public Image Tint,Laurel,LeftFlag,RightFlag;
        public UnityEngine.CanvasGroup Report;
        public Button Map,Inspect,Retry,Setup,Menu;
        public UiList Players;
        public ScrollRect PlayerScroll;
        public override Type GetControllerType()=>typeof(CrownResultController);
    }
}
