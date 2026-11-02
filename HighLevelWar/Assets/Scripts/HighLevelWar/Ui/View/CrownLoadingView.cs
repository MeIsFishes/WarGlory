using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownLoadingView : UiViewBase
    {
        public TextMeshProUGUI Title,Objective,Progress;
        public Image Fill,Preview;
        public Button Retry,Back;
        public CrownMapPreviewMaterials PreviewMaterials;
        public override Type GetControllerType()=>typeof(CrownLoadingController);
    }
}
