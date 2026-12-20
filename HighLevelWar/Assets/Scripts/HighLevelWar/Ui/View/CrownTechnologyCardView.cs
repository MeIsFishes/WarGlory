using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownTechnologyCardView : UiViewBase
    {
        public Image Icon,LockMask;
        public UnityEngine.Material Grayscale;
        public RawImage Lock,Hourglass;
        public UnityEngine.RectTransform CompletedMark;
        public TextMeshProUGUI Name;
        public Button Select;
        public Outline Selection;
        public UiEventListener Hover;
        public UiPreviewFocus Focus;
        public override Type GetControllerType()=>typeof(CrownTechnologyCardController);
    }
}
