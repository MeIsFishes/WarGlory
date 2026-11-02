using System;
using BbxCommon.Ui;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownMapEditorMarkView : UiViewBase
    {
        public Image Fill;
        public Image[] Borders;
        public override Type GetControllerType() => typeof(CrownMapEditorMarkController);
    }
}
