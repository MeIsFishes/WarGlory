using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownUnitView : UiViewBase
    {
        public RectTransform UnitLayer,OverlayLayer,OcclusionLayer,GroundLayer,UnitFooter,UnitBounds;
        public CrownSpriteVisual Unit,HitFlash,Effect,PoseEcho;
        public Image ReloadIcon;
        public UnityEngine.Rendering.SortingGroup DrawingGroup,OcclusionGroup;
        public Image HealthTrack,HealthFill,HealthTrail,ShieldTrack,ShieldFill,ShieldTrail,StatusBacking;
        public CrownSpriteVisual OcclusionBody;
        public RawImage ShieldPulse;
        public RawImage TemporaryShieldIcon;
        public TextMeshProUGUI TemporaryShieldValue;
        public RectTransform TemporaryShieldBadge;
        public CrownSpriteVisual TemporaryShieldGlow;
        public CrownSpriteVisual HeroHalo,HeroRing;
        public TextMeshProUGUI Status,Feedback;
        public Image SpTrack,SpFill,SpTrail;
        public Image[] PreviewGuaranteed,PreviewPossible;
        public GameObject AltStats;
        public RawImage[] StatIcons;
        public TextMeshProUGUI[] StatValues;
        public override Type GetControllerType()=>typeof(CrownUnitController);
    }
}
