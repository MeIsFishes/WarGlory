using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownMenuView : UiViewBase
    {
        public Button Skirmish,MapEditor,Settings,Quit,Language;
        public Image[] FactionEmblems;
        public override Type GetControllerType()=>typeof(CrownMenuController);
    }
}
