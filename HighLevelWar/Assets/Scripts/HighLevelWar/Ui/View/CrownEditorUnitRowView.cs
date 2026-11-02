using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownEditorUnitRowView : UiViewBase
    {
        public Button Button;
        public Image Portrait, Selection;
        public TextMeshProUGUI Name, Details;
        public UiEventListener Events;
        public override Type GetControllerType()=>typeof(CrownEditorUnitRowController);
    }
}
