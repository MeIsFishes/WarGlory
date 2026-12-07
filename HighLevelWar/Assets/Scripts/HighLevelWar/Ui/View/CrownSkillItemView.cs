using System;
using BbxCommon.Ui;
using UnityEngine.UI;
using UnityEngine;
using TMPro;
namespace HighLevelWar
{
    public sealed class CrownSkillItemView : UiViewBase
    {
        public Button Select;
        public RawImage Icon;
        public Image Selection;
        public UiList Costs;
        public Texture2D SpCostTexture,ResourceCostAtlas;
        public TextMeshProUGUI Hotkey;
        public Image DurationBackground;
        public TextMeshProUGUI DurationText;
        public Material Grayscale;
        public const float ButtonSize=100,IconSize=76,Spacing=12,Padding=20,GroupGap=24,Stride=ButtonSize+Spacing;
        public UiEventListener Hover;
        public override Type GetControllerType()=>typeof(CrownSkillItemController);
    }
}
