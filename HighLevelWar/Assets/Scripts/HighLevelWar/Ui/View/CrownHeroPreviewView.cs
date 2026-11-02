using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownHeroPreviewView : UiViewBase
    {
        public RectTransform Panel,AbilityTooltip;
        public Image Portrait;
        public TextMeshProUGUI Title,Metadata,Tags,Cost,Points,Status,CurrentAbility,AbilityTitle,AbilityDescription;
        public TextMeshProUGUI[] AttributeLabels,AttributeValues;
        public RawImage[] AttributeIcons;
        public UiList Options;
        public ScrollRect OptionScroll,AbilityScroll,CurrentAbilityScroll;
        public override Type GetControllerType()=>typeof(CrownHeroPreviewController);
    }
}
