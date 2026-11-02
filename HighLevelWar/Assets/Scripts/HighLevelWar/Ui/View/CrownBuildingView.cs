using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownBuildingView : UiViewBase
    {
        public TextMeshProUGUI Details;public Button Production,Upgrade,Back;
        public ScrollRect Scroll;
        public RectTransform Panel;
        public Image OwnershipFlag;
        public TextMeshProUGUI OwnershipMark;
        public override Type GetControllerType()=>typeof(CrownBuildingController);
    }
}
