using System;
using BbxCommon.Ui;
using TMPro;
namespace HighLevelWar
{
    public sealed class CrownCombatEffectsView : UiViewBase
    {
        public CrownSpriteVisual Projectile,MapImpact;
        public CrownSpriteVisual[] ScatterProjectiles,ScatterImpacts;
        public CrownSpriteVisual[] TetherLinks;
        public TextMeshProUGUI MapFeedback;
        public override Type GetControllerType()=>typeof(CrownCombatEffectsController);
    }
}
