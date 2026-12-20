using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownHeroRosterCardView : UiViewBase
    {
        public const int PortraitColumns=4;
        public const float PortraitSize=88,PortraitStride=96;
        public Button Select;
        public Image Portrait;
        public RawImage DeathOverlay;
        public UnityEngine.RectTransform RevivalCost;
        public TextMeshProUGUI RevivalPrice;
        public UnityEngine.GameObject RecruitedCheck;
        public TextMeshProUGUI Name,Title,Status;
        public UiEventListener Hover;
        public UiPreviewFocus Focus;
        public UnityEngine.GameObject RecruitmentPrompt;
        public UnityEngine.RectTransform RecruitmentCost;
        public TextMeshProUGUI RecruitmentCondition,RecruitmentCostPrefix,RecruitmentCostSuffix;
        public RawImage SlotLock;
        public UnityEngine.GameObject Border;
        public override Type GetControllerType()=>typeof(CrownHeroRosterCardController);
    }
}
