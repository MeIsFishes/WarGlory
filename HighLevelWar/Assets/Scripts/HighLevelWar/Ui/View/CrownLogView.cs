using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownLogView : UiViewBase
    {
        public TextMeshProUGUI Entries,Page;
        public ScrollRect Scroll;
        public Button Older,Newer,Back;
        public override Type GetControllerType()=>typeof(CrownLogController);
    }
}
