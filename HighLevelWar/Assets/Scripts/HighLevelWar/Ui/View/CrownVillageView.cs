using System;
using BbxCommon.Ui;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownVillageView : UiViewBase
    {
        public CrownSpriteVisual Ground;
        public Image Flag,BusyIcon;
        public TMPro.TextMeshProUGUI Order;
        public UnityEngine.Material MatteSurface,CaptureMaterial;
        public UiVillagePips CapturePips,ProsperityPips;
        public UnityEngine.Sprite[] EmpireFlagFrames,RepublicFlagFrames;
        public UnityEngine.Sprite[] BusyFrames;
        public override Type GetControllerType()=>typeof(CrownVillageController);
    }
}
