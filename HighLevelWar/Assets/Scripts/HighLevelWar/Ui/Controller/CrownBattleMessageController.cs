using UnityEngine;

namespace HighLevelWar
{
    public sealed class CrownBattleMessageController : CrownUiControllerBase<CrownBattleMessageView>
    {
        internal const float SlideOffset=24f;
        internal const float SlideSpeed=160f;
        internal const float HoldSeconds=5f;
        internal float ExpiresAt { get; private set; }
        internal float Height=>((RectTransform)transform).rect.height;

        internal void Bind(string message,float top,float now)
        {
            var frame=(RectTransform)transform;
            var view=(RectTransform)m_View.transform;
            m_View.Message.text=message;
            float height=Mathf.Max(48f,m_View.Message.GetPreferredValues(message,m_View.Message.rectTransform.rect.width,0).y+20f);
            frame.sizeDelta=view.sizeDelta=new Vector2(view.rect.width,height);
            frame.localPosition=new Vector3(frame.rect.width*.5f,top-height*.5f-SlideOffset,0);
            ExpiresAt=now+SlideOffset/SlideSpeed+HoldSeconds;
        }

        internal bool MoveTo(float top,float seconds)
        {
            var position=transform.localPosition;
            float target=top-Height*.5f;
            position.y=Mathf.MoveTowards(position.y,target,SlideSpeed*seconds);
            transform.localPosition=position;
            return position.y==target;
        }

        protected override void OnUiClose()
        {
            m_View.Message.text=string.Empty;
            ExpiresAt=0;
        }
    }
}
