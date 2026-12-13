using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public abstract class CrownRecruitDetailView : UiViewBase
    {
        public UiList Entries;
        public Image Portrait,PortraitBackdrop,FactionFlag;
        public RectTransform DetailContent,Panel,DetailPaper,CostFrame,Summary,IntroductionRule;
        public ScrollRect DetailScroll;
        public TextMeshProUGUI UnitName,Metadata,Description,RitualRules;
        public TextMeshProUGUI[] ResourceAmounts,AttributeValues,AttributeLabels,SectionTitles;
        public RawImage[] AttributeIcons,CostIcons;
        public UiEventListener[] AttributeHover;
    }

    public sealed class CrownProductionView : CrownRecruitDetailView
    {
        public UiList Units;
        public Image BuildingPortrait;
        public Material MatteBuildingSurface;
        public ScrollRect RosterScroll;
        public TextMeshProUGUI Title,Reasons;
        public TextMeshProUGUI[] TierLabels;
        public Button Start,Back,CancelOrder;
        public override Type GetControllerType()=>typeof(CrownProductionController);
    }
}
