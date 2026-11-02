using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownConstructionCardView : UiViewBase
    {
        public Image Model, Surface;
        public TextMeshProUGUI Title, Status;
        public Button Action;
        public UiEventListener Hover;
        public override Type GetControllerType()=>typeof(CrownConstructionCardController);
    }
}
