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
        public Image LockMask;
        public Material Grayscale;
        public TextMeshProUGUI Name;
        public UiEventListener Hover, SelectHover;
        public const int Columns=8, MaxRows=3;
        public const float Width=100, Height=84, IconSize=60, Spacing=10, RowSpacing=4, Stride=Width+Spacing;
        public override Type GetControllerType()=>typeof(CrownHeroUpgradeChoiceController);
    }
}
