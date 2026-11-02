using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownSetupView : UiViewBase
    {
        public Button Start,Back;
        public UiChoiceButton First,Fog;
        public UiChoicePopup Popup;
        public UiList Players,Maps;
        public ScrollRect PlayerScroll,MapScroll,ErrorScroll,DetailScroll;
        public TextMeshProUGUI Count,Details,Error,PreviewStatus,EmptyMaps;
        public RectTransform[] SpawnRoots;
        public Image[] SpawnColors,SpawnPortraits;
        public TextMeshProUGUI[] SpawnNumbers,SpawnTeams;
        public Image Preview;
        public override Type GetControllerType()=>typeof(CrownSetupController);
    }
}
