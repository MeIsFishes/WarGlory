using BbxCommon.Ui;
using UnityEngine;

namespace HighLevelWar
{
    public abstract class CrownDropdownControllerBase<TView> : CrownUiControllerBase<TView> where TView : UiViewBase
    {
        protected readonly CrownDropdownController Dropdown=new();
        protected virtual CrownDropdownController ActiveDropdown=>Dropdown;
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
            RectTransform clip=null,float scale=1)
        {
            const float edge=12;
            const float gap=8;
            var frame=clip!=null?clip:panel;
            var parent=(RectTransform)frame.parent;
            var anchorRect=toolbar;
            if(anchorRect==null)
            {
                var canvas=parent.GetComponentInParent<Canvas>();
                anchorRect=UiCanvasViewport.GetContentRoot(canvas.gameObject);
            }
            float anchorY=toolbar!=null?toolbar.rect.yMin-gap:anchorRect.rect.yMax-edge;
            var anchor=parent.InverseTransformPoint(anchorRect.TransformPoint(new Vector2(anchorRect.rect.xMin+edge,anchorY)));
            float left=anchor.x;
            float top=anchor.y;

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
