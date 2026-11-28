using BbxCommon.Ui;
using UnityEngine;

namespace HighLevelWar
{
    public abstract class CrownDropdownControllerBase<TView> : CrownUiControllerBase<TView> where TView : UiViewBase
    {
        internal const float DropdownLeftMargin=12f;
        protected readonly CrownDropdownController Dropdown=new();
        protected virtual CrownDropdownController ActiveDropdown=>Dropdown;
        internal CrownDropdownController VisibleDropdown=>IsShown()?ActiveDropdown:null;
        internal RectTransform VisibleDropdownFrame=>VisibleDropdown?.Frame;
        public void Dismiss(){if(IsShown())ActiveDropdown.Dismiss();}
        protected override void OnCrownShow()
        {
            Dropdown.Open(true);
            OnDropdownShow();
        }
        protected override void OnUiHide()
        {
            Dropdown.Reset();
            OnDropdownHide();
        }
        protected virtual void OnDropdownShow(){}
        protected virtual void OnDropdownHide(){}

        protected void LayoutDropdown(CrownDropdownController dropdown,RectTransform panel,RectTransform toolbar,
            RectTransform clip=null,float scale=1,Vector3? above=null,float bottomInset=0,float maxHeight=float.PositiveInfinity)
        {
            const float gap=8;
            var frame=clip!=null?clip:panel;
            dropdown.Frame=frame;
            dropdown.Panel=panel;
            var parent=(RectTransform)frame.parent;
            var anchorRect=toolbar;
            if(anchorRect==null)
            {
                var canvas=parent.GetComponentInParent<Canvas>();
                anchorRect=UiCanvasViewport.GetContentRoot(canvas.gameObject);
            }
            float leftMargin=DropdownLeftMargin;
            if(toolbar!=null && UiApi.GetUiController<CrownBoardController>() is CrownBoardController board)
                leftMargin=board.DropdownPanelLeft(panel,scale);
            float anchorY=toolbar!=null?toolbar.rect.yMin-gap:anchorRect.rect.yMax-DropdownLeftMargin;
            var anchor=parent.InverseTransformPoint(anchorRect.TransformPoint(new Vector2(anchorRect.rect.xMin+leftMargin,anchorY)));
            float left=anchor.x;
            float top=anchor.y;

            if(above.HasValue)
            {
                const float panelGap=12;
                float floor=parent.InverseTransformPoint(above.Value).y+panelGap;
                float height=Mathf.Clamp((top-floor)/scale+bottomInset,120,maxHeight);
                if(!Mathf.Approximately(panel.rect.height,height))panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);
                if(clip!=null && !Mathf.Approximately(clip.rect.height,height))
                    clip.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);
            }

            if(clip!=null)
            {
                clip.localScale=Vector3.one*scale;
                SetTopLeft(clip,left,top,scale,scale);
                left=clip.rect.xMin;top=clip.rect.yMax;scale=1;
            }
            float verticalScale=scale*Mathf.Max(.001f,dropdown.Reveal);
            panel.localScale=new Vector3(scale,verticalScale,scale);
            SetTopLeft(panel,left,top,scale,verticalScale);
        }

        private static void SetTopLeft(RectTransform panel,float left,float top,float scaleX,float scaleY)
        {
            var position=panel.localPosition;
            position.x=left-panel.rect.xMin*scaleX;
            position.y=top-panel.rect.yMax*scaleY;
            panel.localPosition=position;
        }
    }
}
