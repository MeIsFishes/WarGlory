using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;

namespace HighLevelWar
{
    public sealed class CrownGlobalSkillView : UiViewBase
    {
        public const float Stride=104;
        public Button Select;
        public UiEventListener Hover;
        public Image Icon,Rim,Shade,Stud,Counter;
        public TextMeshProUGUI Turns;
        public override System.Type GetControllerType()=>typeof(CrownGlobalSkillController);
    }
}
