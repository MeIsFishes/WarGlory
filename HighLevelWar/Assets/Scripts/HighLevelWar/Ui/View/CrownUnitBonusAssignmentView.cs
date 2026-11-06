using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownUnitBonusAssignmentView : UiViewBase
    {
        public RectTransform Panel;
        public TextMeshProUGUI Title,Progress,Source,Effect,UnitName,BeforeCount,AfterCount,Preview,Reason,SourcePreviewTitle,ConfirmLabel;
        public TextMeshProUGUI[] TierLabels;
        public Image Icon,Portrait,SourcePreviewIcon;
        public UiList Rows,Before,After;
        public ScrollRect RosterScroll,BeforeScroll,AfterScroll;
        public Button Confirm,Cancel;
        public override Type GetControllerType()=>typeof(CrownUnitBonusAssignmentController);
    }
}
