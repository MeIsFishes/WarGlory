using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownConfirmationView : UiViewBase
    {
        public TextMeshProUGUI Message;public Button Confirm,Back;
        public UnityEngine.Color NormalConfirmTint=UnityEngine.Color.white;
        public UnityEngine.Color DangerConfirmTint=CrownUiColors.Danger;
        public override Type GetControllerType()=>typeof(CrownConfirmationController);
    }
}
