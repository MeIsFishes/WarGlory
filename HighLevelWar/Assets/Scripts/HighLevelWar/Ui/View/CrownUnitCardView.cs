using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownUnitCardView : UiViewBase
    {
        public Image Portrait,PortraitBackdrop;
        public RawImage LockIcon;
        public TextMeshProUGUI Name,Cost;
        public UnityEngine.GameObject ResourceRow;
        public TextMeshProUGUI[] ResourceValues;
        public RawImage[] ResourceIcons;
        public Button Select;
        public UiEventListener Hover;
        public Outline Selection;
        public override Type GetControllerType()=>typeof(CrownUnitCardController);
    }
}
