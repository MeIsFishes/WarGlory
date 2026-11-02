using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownPauseView : UiViewBase
    {
        public TextMeshProUGUI Objective;public Button Resume,Settings,Menu,Surrender;
        public override Type GetControllerType()=>typeof(CrownPauseController);
    }
}
