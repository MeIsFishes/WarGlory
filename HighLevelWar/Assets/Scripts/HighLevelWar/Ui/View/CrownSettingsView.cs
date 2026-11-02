using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownSettingsView : UiViewBase
    {
        public Button[] Options,Keys;
        public Button[] Tabs;
        public UnityEngine.GameObject[] Pages;
        public Button Back,Reset,Replace,CancelRebind;
        public TextMeshProUGUI Status;
        public Image[] FactionEmblems;
        public Slider[] Values;
        public TextMeshProUGUI[] ValueLabels;
        public UnityEngine.GameObject DisplayPreview;
        public TextMeshProUGUI DisplayMessage;
        public Button KeepDisplay,RevertDisplay;
        public override Type GetControllerType()=>typeof(CrownSettingsController);
    }
}
