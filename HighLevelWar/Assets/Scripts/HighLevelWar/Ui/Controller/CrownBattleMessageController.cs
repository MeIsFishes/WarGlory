using UnityEngine;

namespace HighLevelWar
{
    public sealed class CrownBattleMessageController : CrownUiControllerBase<CrownBattleMessageView>
    {
        internal const float SlideOffset=24f;
        internal const float SlideSpeed=160f;
        internal const float HoldSeconds=5f;
        private const float ExitSeconds=.25f;
        private const float ExitOffset=72f;
        private float exitAt;
        internal float ExpiresAt=>exitAt+ExitSeconds;
        internal float Height=>((RectTransform)transform).rect.height;

        internal void Bind(string message,float top,float now,bool richText)
        {
            var frame=(RectTransform)transform;
            var view=(RectTransform)m_View.transform;
            var label=m_View.Message;
            var textRect=label.rectTransform;
            label.richText=richText;
            label.text=message;
            float textWidth=textRect.rect.width;
            var preferred=label.GetPreferredValues(message,textWidth,0);
            bool singleLine=preferred.x<=textWidth && !message.Contains('\n') && !message.Contains('\r');
            float padding=singleLine?CrownBattleMessageView.SingleLinePadding:10f;
            float width=view.rect.width;
            float height=singleLine?CrownBattleMessageView.SingleLineHeight:preferred.y+padding*2;
            textRect.offsetMin=new Vector2(textRect.offsetMin.x,padding);
            textRect.offsetMax=new Vector2(textRect.offsetMax.x,-padding);
            frame.sizeDelta=view.sizeDelta=new Vector2(width,height);
            frame.localPosition=new Vector3(width*.5f,top-height*.5f-SlideOffset,0);

            // Sample the panel's center at the card's aspect ratio, leaving its decorative edges outside the crop.
            float aspect=(width-2)/(height-2);
            var crop=new Vector2(Mathf.Min(1,aspect),Mathf.Min(1,1/aspect))/1.36f;
            m_View.Background.uvRect=new Rect((1-crop.x)*.5f,(1-crop.y)*.5f,crop.x,crop.y);
            m_View.Fade.alpha=1;
            exitAt=now+SlideOffset/SlideSpeed+HoldSeconds;
        }

        internal bool UpdatePosition(float top,float seconds,float now,bool first)
        {
            var position=transform.localPosition;
            if(first && now>=exitAt)
            {
                float progress=Mathf.Clamp01((now-exitAt)/ExitSeconds);
                position.x=((RectTransform)transform).rect.width*.5f-ExitOffset*progress;
                transform.localPosition=position;
                m_View.Fade.alpha=1-progress;
                return false;
            }
            float target=top-Height*.5f;
            position.y=Mathf.MoveTowards(position.y,target,SlideSpeed*seconds);
            transform.localPosition=position;
            return position.y==target;
        }

        protected override void OnUiClose()
        {
            m_View.Message.text=string.Empty;
            m_View.Fade.alpha=1;
            exitAt=0;
        }
    }
}
