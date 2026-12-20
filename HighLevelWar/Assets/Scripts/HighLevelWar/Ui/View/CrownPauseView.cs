using System;
using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    public sealed class CrownPauseView : UiViewBase
    {
        public RectTransform Clip, Panel;
        public Button Outside, Log, Settings, Surrender, Menu;
        public override Type GetControllerType()=>typeof(CrownPauseController);
    }
}
