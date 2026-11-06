using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    public sealed class UiChoiceButton : BbxUiItem,IUiInit,IUiClose
    {
        public Button Button;
        public TextMeshProUGUI Label;
        public Image Icon;
        public TextMeshProUGUI Arrow;
        public RectTransform ClipViewport;
        [Min(0)] public float PopupHorizontalInset;
        public Action<UiChoiceButton> Requested;
        public bool Available=>Button!=null && Button.IsInteractable() && Button.gameObject.activeInHierarchy;
        void IUiInit.OnUiInit(UiControllerBase controller)=>Button.onClick.AddListener(Request);
        void IUiClose.OnUiClose(UiControllerBase controller)=>Requested=null;
        public void Request(){if(Available)Requested?.Invoke(this);}
        public void SetSelectable(bool selectable)
        {
            Button.interactable=selectable;
            Button.targetGraphic.enabled=selectable;
            if(Arrow!=null)Arrow.gameObject.SetActive(selectable);
        }
        public void Set(string label,Sprite icon,Color color,bool enabled=true,Vector2? iconSize=null)
        {
            if(Label!=null)Label.text=label;
            Icon.sprite=icon;Icon.color=color;Icon.enabled=icon!=null || color.a>0;
            Icon.preserveAspect=icon!=null;Button.interactable=enabled;
            Icon.rectTransform.sizeDelta=iconSize??(icon!=null?new Vector2(24,30):new Vector2(22,22));
        }
        public bool Contains(Vector2 screen,Camera camera)
            =>Available && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)Button.transform,screen,camera) &&
                (ClipViewport==null || RectTransformUtility.RectangleContainsScreenPoint(ClipViewport,screen,camera));
    }
}
