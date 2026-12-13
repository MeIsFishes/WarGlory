using System;
using BbxCommon.Ui;
namespace HighLevelWar
{
    public sealed class CrownVillageView : UiViewBase
    {
        public CrownSpriteVisual Ground,Flag,BusyIcon;
        public CrownSpriteVisual GroundShadow;
        public UnityEngine.Shader ShadowBakeShader;
        public TMPro.TextMeshProUGUI Order;
        public UnityEngine.Material MatteSurface,CaptureMaterial;
        public UiVillagePips CapturePips,ProsperityPips;
        public UnityEngine.Sprite[] FlagFrames;
        public UnityEngine.Sprite[] BusyFrames;
        public override Type GetControllerType()=>typeof(CrownVillageController);
    }
}
