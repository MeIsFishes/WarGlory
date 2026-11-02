using UnityEngine;
namespace HighLevelWar
{
    public sealed partial class CrownUnitController
    {
        private readonly Vector3[] m_FeedbackCorners=new Vector3[4];
        private CrownBattleSpriteViewport m_FeedbackWorld;
        private Rect m_WorldFeedbackRegion;
        public void SetFeedbackRegion(CrownBattleSpriteViewport viewport,Rect safe)
        {m_FeedbackWorld=viewport;m_WorldFeedbackRegion=safe;}
        private void ClampFeedbackToScreen()
        {
            if(m_FeedbackWorld!=null)
            {
                var worldRect=m_View.Feedback.rectTransform;worldRect.GetWorldCorners(m_FeedbackCorners);
                var a=m_FeedbackWorld.ViewportToMap(m_WorldFeedbackRegion.min);var b=m_FeedbackWorld.ViewportToMap(m_WorldFeedbackRegion.max);
                var lowWorld=(Vector2)m_FeedbackWorld.Board.InverseTransformPoint(m_FeedbackCorners[0]);var highWorld=(Vector2)m_FeedbackWorld.Board.InverseTransformPoint(m_FeedbackCorners[2]);
                var worldShift=new Vector2(lowWorld.x<a.x?a.x-lowWorld.x:highWorld.x>b.x?b.x-highWorld.x:0,lowWorld.y<a.y?a.y-lowWorld.y:highWorld.y>b.y?b.y-highWorld.y:0);
                worldRect.anchoredPosition+=worldShift;return;
            }
            var rect=m_View.Feedback.rectTransform;
            var canvas=m_View.Feedback.canvas;
            Camera camera=canvas!=null && canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
            rect.GetWorldCorners(m_FeedbackCorners);
            Vector2 low=RectTransformUtility.WorldToScreenPoint(camera,m_FeedbackCorners[0]);
            Vector2 high=RectTransformUtility.WorldToScreenPoint(camera,m_FeedbackCorners[2]);
            var safe=Screen.safeArea;
            if(safe.width<=0 || safe.height<=0)return;
            Vector2 shift=Vector2.zero;
            if(low.x<safe.xMin)shift.x=safe.xMin-low.x;
            else if(high.x>safe.xMax)shift.x=safe.xMax-high.x;
            if(low.y<safe.yMin)shift.y=safe.yMin-low.y;
            else if(high.y>safe.yMax)shift.y=safe.yMax-high.y;
            if(shift==Vector2.zero)return;
            var parent=(RectTransform)rect.parent;
            Vector2 point=RectTransformUtility.WorldToScreenPoint(camera,rect.position);
            if(RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,point+shift,camera,out var adjusted))
                rect.anchoredPosition+=adjusted-(Vector2)parent.InverseTransformPoint(rect.position);
        }
    }
}
