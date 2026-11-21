using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownTechnologyView : UiViewBase
    {
        public RectTransform Panel,SlideClip;
        public RectTransform Paper,Content;
        public ScrollRect Scroll;
        public UiList Connections;
        public RectTransform[] ColumnLines,RowLines;
        public UiList Technologies;
        public TextMeshProUGUI[] TierLabels,BuildingLabels;
        public Image[] TierPanels,TierHeaders;
        public override Type GetControllerType()=>typeof(CrownTechnologyController);
    }
}
