using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownSetupPlayerRowView : UiViewBase
    {
        public TextMeshProUGUI Number,Spawn,Error;
        public UiChoiceButton Control,Faction,Color,Team;
        public CanvasGroup Identity;
        public override Type GetControllerType()=>typeof(CrownSetupPlayerRowController);
    }
}
