using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownSettlementEffectsView : UiViewBase
    {
        public RectTransform Panel;
        public GameObject Fields, Filters;
        public Image Model;
        public UiList Effects, Tags;
        public ScrollRect EffectScroll, TagScroll, SummaryScroll, DescriptionScroll;
        public TextMeshProUGUI Title, Empty, AmountHelp, Summary, Problem, TargetCaption;
        public UiChoiceButton Kind, Property, Operation, FilterMode;
        public UiChoicePopup Popup;
        public TMP_InputField Amount;
        public TextMeshProUGUI Description;
        public Button Add, Copy, Delete, Apply, Back, ResetFilter;
        public override Type GetControllerType()=>typeof(CrownSettlementEffectsController);
    }
}
