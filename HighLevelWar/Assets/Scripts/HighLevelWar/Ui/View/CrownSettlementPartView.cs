using System;
using BbxCommon.Ui;
using UnityEngine;

namespace HighLevelWar
{
    public sealed class CrownSettlementPartView : UiViewBase
    {
        public RectTransform Drawing;
        public CrownSpriteVisual Body, Smoke, Mallet;
        public UnityEngine.Rendering.SortingGroup DrawingGroup;
        public override Type GetControllerType() => typeof(CrownSettlementPartController);
    }
}
