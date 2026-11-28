using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownCellHintView : UiViewBase
    {
        public Image Ghost,DestinationFrame;
        public Image[] DestinationEdges;
        public TextMeshProUGUI TargetMark;
        public RectTransform PathRoot;
        public UiPathShape PathShape;
        public override Type GetControllerType()=>typeof(CrownCellHintController);
    }
}
