using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    public sealed class CrownHeroUpgradeChoiceView : UiViewBase
    {
        public Button Select;
        public RawImage Icon;
        public RawImage Lock;
        public Material Grayscale;
        public TextMeshProUGUI Name;
        public UiEventListener Hover, SelectHover;
        public const float Width=100, Height=124, Spacing=10, Stride=Width+Spacing;
        public override Type GetControllerType()=>typeof(CrownHeroUpgradeChoiceController);
    }
}
