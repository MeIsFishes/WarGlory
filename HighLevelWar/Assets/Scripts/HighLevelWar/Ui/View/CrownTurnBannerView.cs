using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    public sealed class CrownTurnBannerView : UiViewBase
    {
        public GameObject Content;
        public RectTransform Banner,IdentityRoot;
        public Image PlayerColor;
        public Image Brush;
        public Image Portrait;
        public TextMeshProUGUI PlayerName;
        public CanvasGroup Opacity;
        public Mask PortraitMask;
        public UiTweenAlpha Fade;
        public UiTweenGroup Animation;
        public override Type GetControllerType()=>typeof(CrownTurnBannerController);
    }
}
