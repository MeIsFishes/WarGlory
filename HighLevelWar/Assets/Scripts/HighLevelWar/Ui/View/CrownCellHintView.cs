using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownCellHintView : UiViewBase
    {
        public CrownSpriteVisual Ghost;
        public CrownSpriteVisual[] DestinationEdges;
        public RectTransform DestinationEdgesRoot;
        public SpriteRenderer DestinationFrame,TargetIcon;
        public TextMeshProUGUI TargetMark;
        public RectTransform PathRoot;
        public UiPathShape PathShape;
        public override Type GetControllerType()=>typeof(CrownCellHintController);
    }
}
