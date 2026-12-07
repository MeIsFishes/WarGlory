using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownAttributeTooltipView : UiViewBase
    {
        public RectTransform Panel, Paper, Header, PageTitleViewport;
        public Image Icon;
        public TextMeshProUGUI Title;
        public TextMeshProUGUI MapOwner;
        public CanvasGroup InputGroup;
        public TMP_SpriteAsset MapIcons;
        public ScrollRect Scroll;
        public UiList Sections, PageTitles;
        public override Type GetControllerType()=>typeof(CrownAttributeTooltipController);
    }
}
