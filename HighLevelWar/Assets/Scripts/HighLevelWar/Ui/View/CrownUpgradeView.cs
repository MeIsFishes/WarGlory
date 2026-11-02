using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownUpgradeView : UiViewBase
    {
        public TextMeshProUGUI Title,Progress,Cost,Unlocks,Reasons;
        public Image[] Tiers,UnlockPortraits,TierBadges,UnlockFrames;
        public UnityEngine.RectTransform Panel,Paper,BodyContent,SlideClip;
        public ScrollRect BodyScroll;
        public RawImage[] ResourceIcons;
        public TextMeshProUGUI[] TierLabels,TierStates;
        public TextMeshProUGUI[] ResourceValues,UnlockNames;
        public TextMeshProUGUI BalanceCaption;
        public UnityEngine.GameObject FeeGroup;
        public Button Upgrade,CancelOrder,Back;
        public override Type GetControllerType()=>typeof(CrownUpgradeController);
    }
}
