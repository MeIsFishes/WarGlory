using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownProductionView : UiViewBase
    {
        public UiList Units;
        public Image Portrait,BuildingPortrait,PortraitBackdrop;
        public Material MatteBuildingSurface;
        public RectTransform DetailContent,Panel,DetailPaper,CostFrame;
        public ScrollRect DetailScroll,RosterScroll;
        public TextMeshProUGUI Title,UnitName,Metadata,Cost,Supply,Description,Reasons;
        public TextMeshProUGUI[] ResourceAmounts,AttributeValues,AttributeLabels,TierLabels;
        public RawImage[] AttributeIcons,CostIcons;
        public Button Start,Back,CancelOrder;
        public UiEventListener[] AttributeHover;
        public override Type GetControllerType()=>typeof(CrownProductionController);
    }
}
