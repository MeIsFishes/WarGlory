using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownUnitView : UiViewBase
    {
        public RectTransform UnitLayer,OverlayLayer,OcclusionLayer,GroundLayer,UnitFooter,UnitBounds;
        public RectTransform StatusTextLayer,StatusTextFooter,AltValuesRoot,TemporaryShieldTextBadge;
        public CrownSpriteVisual Unit,HitFlash,Effect,PoseEcho;
        public UiList Modules;
        public CrownSpriteVisual GroundShadow;
        public CrownSpriteVisual ReloadIcon;
        public UnityEngine.Rendering.SortingGroup DrawingGroup,OcclusionGroup;
        public CrownSpriteVisual PhysicalBarrierFill,MagicalBarrierFill;
        public CrownSpriteVisual HealthTrack,HealthFill,HealthTrail,ShieldTrack,ShieldFill,ShieldTrail,StatusBacking;
        public CrownSpriteVisual OcclusionBody;
        public CrownSpriteVisual ShieldPulse;
        public CrownSpriteVisual TemporaryShieldIcon;
        public TextMeshProUGUI TemporaryShieldValue;
        public RectTransform TemporaryShieldBadge;
        public CrownSpriteVisual TemporaryShieldGlow;
        public CrownSpriteVisual HeroHalo,HeroRing;
        public TextMeshProUGUI Status,Feedback;
        public CrownSpriteVisual SpTrack,SpFill,SpTrail;
        public CrownSpriteVisual[] PreviewGuaranteed,PreviewPossible;
        public GameObject AltStats;
        public CrownSpriteVisual[] StatIcons;
        public TextMeshProUGUI[] StatValues;
        public override Type GetControllerType()=>typeof(CrownUnitController);
    }
}
