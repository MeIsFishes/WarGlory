using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownUnitBonusGroupView : UiViewBase
    {
        public Image Headquarters;
        public TextMeshProUGUI Name,Tier;
        public UiList Rows;
        public RectTransform Divider;
        public override Type GetControllerType()=>typeof(CrownUnitBonusGroupController);
    }
}
