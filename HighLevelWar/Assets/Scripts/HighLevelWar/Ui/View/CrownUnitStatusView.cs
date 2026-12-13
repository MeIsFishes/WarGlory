using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;

namespace HighLevelWar
{
    public sealed class CrownUnitStatusView : UiViewBase
    {
        public const int Size=27,Stride=33;
        public Image Frame,Icon,Badge,Highlight;
        public TextMeshProUGUI Count;
        public UiEventListener Hover;
        public override System.Type GetControllerType()=>typeof(CrownUnitStatusController);
    }
}
