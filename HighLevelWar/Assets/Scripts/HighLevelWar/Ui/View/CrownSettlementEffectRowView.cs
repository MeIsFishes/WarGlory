using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownSettlementEffectRowView : UiViewBase
    {
        public Button Select, Delete;
        public Image Selection;
        public RawImage ResourceIcon;
        public TextMeshProUGUI Name, Details;
        public override Type GetControllerType()=>typeof(CrownSettlementEffectRowController);
    }
}
