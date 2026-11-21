using System;
using BbxCommon.Ui;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownTechnologyConnectionView : UiViewBase
    {
        public Image Line;
        public override Type GetControllerType()=>typeof(CrownTechnologyConnectionController);
    }
}
