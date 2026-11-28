using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    public sealed class CrownBattleMessageView : UiViewBase
    {
        public const float CardWidth=416f, SingleLineHeight=38f, SingleLinePadding=5f;
        public TextMeshProUGUI Message;
        public RawImage Background;
        public CanvasGroup Fade;
        public override Type GetControllerType()=>typeof(CrownBattleMessageController);
    }
}
