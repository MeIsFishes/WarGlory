using System;
using System.Collections.Generic;
using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace HighLevelWar
{
    public sealed class UiChoiceOption
    {
        public string Label,Reason;
        public string PreviewTitle,Description;
        public Sprite Icon;
        public Vector2 IconSize=new Vector2(24,32);
        public Color Color=Color.clear;
        public bool Enabled=true;
        public bool IsColorOnly=>string.IsNullOrEmpty(Label) && string.IsNullOrEmpty(Reason) && string.IsNullOrEmpty(Description) && Icon==null && Color.a>0;
        public UiChoiceOption(string label){Label=label;}
    }

    /// <summary>A page-owned selector overlay; business values stay with the caller.</summary>
    public sealed class UiChoicePopup : BbxUiItem,IUiInit,IUiHide,IUiClose,IUiUpdate
    {
        public GameObject Overlay;
        public RectTransform Bounds,Panel;
        public Button Dismiss;
        public ScrollRect Scroll;
        public UiList Options;
        public float MinimumWidth=310,MaximumHeight=330;
        public RectTransform PreviewPanel,PreviewBounds;
        public Image PreviewIcon;
        public RectTransform PreviewPortraitFrame;
        public TextMeshProUGUI PreviewTitle,PreviewBody;
        public ScrollRect PreviewScroll;
        public float PreviewDelay=>(float)UiHoverDelay<int>.DelaySeconds;
        public float PreviewGrace=.15f,PreviewWidth=620,PreviewHeight=380,PreviewGap=12;
        private readonly List<UiChoiceButton> m_Buttons=new();
        private IReadOnlyList<UiChoiceOption> m_Options;
        private Action<int> m_Submit;
        private UiChoiceButton m_Owner;
        private int m_Focus;
        private float m_RowStep=54;
        private int m_Preview=-1;
        private UiHoverDelay<int> m_HoverDelay;
        private float m_ExitTime;
        private bool m_KeyboardPreview,m_HasPreview;
        private Vector2 m_LastPointer;
        private readonly Vector3[] m_Corners=new Vector3[4];
        public bool IsOpen=>Overlay!=null && Overlay.activeSelf;
        void IUiInit.OnUiInit(UiControllerBase controller){Dismiss.onClick.AddListener(()=>DismissAt(Input.mousePosition));Overlay.SetActive(false);}
        void IUiHide.OnUiHide(UiControllerBase controller)=>Cancel(false);
        void IUiClose.OnUiClose(UiControllerBase controller){Cancel(false);m_Buttons.Clear();}
        public void Register(UiChoiceButton button){if(button!=null && !m_Buttons.Contains(button))m_Buttons.Add(button);}
        public void ClearButtons(){Cancel(false);m_Buttons.Clear();}
        public void DismissAt(Vector2 screen)
        {
            var canvas=Bounds.GetComponentInParent<Canvas>();var camera=canvas!=null && canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
            UiChoiceButton next=null;
            foreach(var button in m_Buttons)if(button!=null && button.Contains(screen,camera)){next=button;break;}
            Cancel(next==null);next?.Request();
        }
        public void Open(UiChoiceButton owner,IReadOnlyList<UiChoiceOption> options,int selected,Action<int> submit)
        {
            Cancel(false);if(owner==null || !owner.Available || options==null || options.Count==0)return;
            m_Owner=owner;m_Options=options;m_Submit=submit;m_Focus=Mathf.Clamp(selected,0,options.Count-1);
            Overlay.SetActive(true);Overlay.transform.SetAsLastSibling();
            m_Preview=-1;m_HoverDelay.Reset();m_ExitTime=0;m_KeyboardPreview=false;m_LastPointer=Input.mousePosition;
            m_HasPreview=false;foreach(var option in options)if(!string.IsNullOrEmpty(option.Description))m_HasPreview=true;
            if(PreviewPanel!=null)PreviewPanel.gameObject.SetActive(false);
            var origin=(RectTransform)owner.Button.transform;origin.GetWorldCorners(m_Corners);
            Vector2 lower=Bounds.InverseTransformPoint(m_Corners[0]),upper=Bounds.InverseTransformPoint(m_Corners[2]);
            float inset=Mathf.Clamp(owner.PopupHorizontalInset,0,Mathf.Max(0,origin.rect.width*.5f-1));
            float edge=(upper.x-lower.x)*inset/Mathf.Max(1,origin.rect.width);lower.x+=edge;upper.x-=edge;
            bool colorsOnly=true;float colorSize=0;foreach(var option in options){if(!option.IsColorOnly)colorsOnly=false;colorSize=Mathf.Max(colorSize,Mathf.Min(40,option.IconSize.y));}
            Rect area=Bounds.rect;float width=Mathf.Min(area.width-24,colorsOnly?upper.x-lower.x:Mathf.Max(MinimumWidth,upper.x-lower.x));
            float padding=colorsOnly?1:12;m_RowStep=colorsOnly?colorSize+12:54;
            var scrollRect=(RectTransform)Scroll.transform;scrollRect.offsetMin=new Vector2(padding,8);scrollRect.offsetMax=new Vector2(-padding,-8);
            float height=Mathf.Min(MaximumHeight,options.Count*m_RowStep+16);
            float below=lower.y-area.yMin-12,above=area.yMax-upper.y-12;
            bool upwards=below<height && above>below;height=Mathf.Min(height,Mathf.Max(m_RowStep,upwards?above:below));
            Panel.anchorMin=Panel.anchorMax=new Vector2(.5f,.5f);Panel.pivot=new Vector2(0,upwards?0:1);
            Panel.sizeDelta=new Vector2(width,height);
            Panel.anchoredPosition=new Vector2(Mathf.Clamp(lower.x,area.xMin+12,area.xMax-width-12),upwards?upper.y+2:lower.y-2);
            if(m_HasPreview && PreviewPanel!=null)
            {
                Rect previewArea=PreviewArea();float previewWidth=Mathf.Clamp(PreviewWidth,380,620);
                float right=previewArea.xMax-width-previewWidth-PreviewGap;
                Panel.anchoredPosition=new Vector2(Mathf.Clamp(Panel.anchoredPosition.x,previewArea.xMin,Mathf.Max(previewArea.xMin,right)),Panel.anchoredPosition.y);
            }
            Scroll.content.sizeDelta=new Vector2(0,options.Count*m_RowStep);
            Options.ModifyCount<CrownChoiceOptionController>(options.Count);
            for(int i=0;i<options.Count;i++)Options.GetItem<CrownChoiceOptionController>(i).Bind(options[i],i,i==selected,width-padding*2,Submit,colorsOnly,m_RowStep);
            Scroll.verticalNormalizedPosition=1;
            Canvas.ForceUpdateCanvases();
            Focus(false);
        }
        public bool Cancel(bool restoreFocus=true)
        {
            if(!IsOpen)return false;
            var owner=m_Owner;m_Owner=null;m_Options=null;m_Submit=null;Overlay.SetActive(false);
            if(PreviewPanel!=null)PreviewPanel.gameObject.SetActive(false);
            m_Preview=-1;m_HoverDelay.Reset();m_KeyboardPreview=m_HasPreview=false;
            if(restoreFocus && owner!=null && owner.Available && UnityEngine.EventSystems.EventSystem.current!=null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(owner.Button.gameObject);
            return true;
        }
        private void Submit(int index)
        {
            if(!IsOpen || m_Options==null || index<0 || index>=m_Options.Count || !m_Options[index].Enabled)return;
            var submit=m_Submit;Cancel();submit?.Invoke(index);
        }
        private void MoveFocus(int direction)
        {
            if(m_Options==null)return;
            for(int step=0;step<m_Options.Count;step++)
            {
                m_Focus=(m_Focus+direction+m_Options.Count)%m_Options.Count;
                if(m_Options[m_Focus].Enabled){Focus();return;}
            }
        }
        private void Focus(bool preview=true)
        {
            Options.GetItem<CrownChoiceOptionController>(m_Focus).Focus();
            float viewport=Scroll.viewport.rect.height,content=Scroll.content.rect.height;
            float offset=Mathf.Clamp(m_Focus*m_RowStep-(viewport-m_RowStep)*.5f,0,Mathf.Max(0,content-viewport));
            Scroll.content.anchoredPosition=new Vector2(0,offset);
            if(preview){m_KeyboardPreview=true;ShowPreview(m_Focus);}
        }
        private Rect PreviewArea()
        {
            if(PreviewBounds==null)return Bounds.rect;
            PreviewBounds.GetWorldCorners(m_Corners);
            Vector2 lower=Bounds.InverseTransformPoint(m_Corners[0]),upper=Bounds.InverseTransformPoint(m_Corners[2]);
            return Rect.MinMaxRect(lower.x,lower.y,upper.x,upper.y);
        }
        private void ShowPreview(int index)
        {
            if(PreviewPanel==null || m_Options==null)return;
            if(index<0 || index>=m_Options.Count || string.IsNullOrEmpty(m_Options[index].Description))
            {PreviewPanel.gameObject.SetActive(false);m_Preview=-1;return;}
            var option=m_Options[index];bool changed=m_Preview!=index;m_Preview=index;
            PreviewPanel.gameObject.SetActive(true);
            Rect area=PreviewArea();float width=Mathf.Min(Mathf.Clamp(PreviewWidth,380,620),area.width-Panel.rect.width-PreviewGap);
            float height=Mathf.Min(PreviewHeight,area.height);
            Options.GetItem<CrownChoiceOptionController>(index).ChoiceRect.GetWorldCorners(m_Corners);
            float top=Bounds.InverseTransformPoint(m_Corners[1]).y;
            float x=Panel.anchoredPosition.x+Panel.rect.width+PreviewGap;
            PreviewPanel.anchorMin=PreviewPanel.anchorMax=new Vector2(.5f,.5f);PreviewPanel.pivot=new Vector2(0,1);
            PreviewPanel.sizeDelta=new Vector2(width,height);
            PreviewPanel.anchoredPosition=new Vector2(Mathf.Clamp(x,area.xMin,area.xMax-width),Mathf.Clamp(top,area.yMin+height,area.yMax));
            PreviewTitle.text=option.PreviewTitle??option.Label;PreviewIcon.sprite=option.Icon;PreviewIcon.enabled=option.Icon!=null;
            PreviewIcon.color=Color.white;
            if(PreviewPortraitFrame!=null)
            {
                float portrait=Mathf.Clamp(height-112,48,148);
                PreviewPortraitFrame.sizeDelta=Vector2.one*(portrait+8);
                PreviewPortraitFrame.anchoredPosition=new Vector2(24+(portrait+8)*.5f,-84-(portrait+8)*.5f);
                PreviewIcon.rectTransform.sizeDelta=Vector2.one*portrait;
            }
            PreviewBody.text=option.Description;
            float bodyWidth=width-206,bodyHeight=Mathf.Max(height-90,PreviewBody.GetPreferredValues(option.Description,bodyWidth,0).y+12);
            PreviewScroll.content.sizeDelta=new Vector2(0,bodyHeight);
            PreviewBody.rectTransform.sizeDelta=new Vector2(bodyWidth,bodyHeight);
            PreviewBody.rectTransform.anchoredPosition=new Vector2(0,-bodyHeight*.5f);
            if(changed)PreviewScroll.verticalNormalizedPosition=1;
        }
        private void UpdatePreview(float deltaTime)
        {
            if(!m_HasPreview || PreviewPanel==null)return;
            Vector2 pointer=Input.mousePosition;
            if((pointer-m_LastPointer).sqrMagnitude>1){m_KeyboardPreview=false;m_LastPointer=pointer;}
            if(m_KeyboardPreview)return;
            var canvas=Bounds.GetComponentInParent<Canvas>();var camera=canvas!=null && canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
            int hovered=-1;
            if(RectTransformUtility.RectangleContainsScreenPoint(Scroll.viewport,pointer,camera))
                for(int i=0;i<m_Options.Count;i++)if(Options.GetItem<CrownChoiceOptionController>(i).Contains(pointer,camera)){hovered=i;break;}
            if(hovered>=0)
            {
                m_ExitTime=0;
                if(Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2))m_HoverDelay.Reset();
                else if(m_HoverDelay.IsReady(hovered,Time.unscaledTimeAsDouble))ShowPreview(hovered);
            }
            else if(PreviewPanel.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(PreviewPanel,pointer,camera)){m_HoverDelay.Reset();m_ExitTime=0;}
            else
            {
                m_HoverDelay.Reset();m_ExitTime+=deltaTime;
                if(m_ExitTime>=PreviewGrace){PreviewPanel.gameObject.SetActive(false);m_Preview=-1;}
            }
        }
        void IUiUpdate.OnUiUpdate(UiControllerBase controller,float deltaTime)
        {
            if(!IsOpen)return;
            if(Input.GetKeyDown(KeyCode.UpArrow))MoveFocus(-1);
            else if(Input.GetKeyDown(KeyCode.DownArrow))MoveFocus(1);
            else if(Input.GetKeyDown(KeyCode.Tab))MoveFocus(Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)?-1:1);
            UpdatePreview(deltaTime);
        }
    }
}
