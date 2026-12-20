using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownUnitOverviewView : UiViewBase
    {
        public RectTransform Panel,Paper,SlideClip;
        public TextMeshProUGUI Title;
        public UiList Groups,BonusIcons;
        public RectTransform BonusBar;
        public ScrollRect Scroll;
        public override Type GetControllerType()=>typeof(CrownUnitOverviewController);
    }
}
