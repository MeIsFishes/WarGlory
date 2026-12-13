using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;

namespace HighLevelWar
{
    public sealed class CrownProductionEntryView : UiViewBase
    {
        public UiEventListener Hover;
        public Image HitArea, Frame;
        public RawImage Icon, SkillRange;
        public TextMeshProUGUI Label, Description;
        public override Type GetControllerType()=>typeof(CrownProductionEntryController);
    }
}
