using System;
using TMPro;
namespace HighLevelWar
{
    public sealed class CrownHeroPreviewView : CrownRecruitDetailView
    {
        public TextMeshProUGUI Status;
        public override Type GetControllerType()=>typeof(CrownHeroPreviewController);
    }
}
