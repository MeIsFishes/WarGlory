using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;

namespace HighLevelWar
{
    public sealed class CrownSkillCostBadgeView : UiViewBase
    {
        public RawImage Icon;
        public TextMeshProUGUI Amount;

        public override Type GetControllerType()=>typeof(CrownSkillCostBadgeController);
    }
}
