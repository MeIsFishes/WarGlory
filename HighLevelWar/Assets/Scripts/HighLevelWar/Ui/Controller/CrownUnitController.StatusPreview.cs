using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    public sealed partial class CrownUnitController
    {
        private float statusPreviewTime;
        private const float StatusBarSeconds=.6f;
        private struct StatusBarTransition
        {
            public bool Initialized,Available;
            public int Maximum;
            public float Fill,Trail,Target,FromFill,FromTrail,Time;
        }
        private readonly StatusBarTransition[] statusBars=new StatusBarTransition[3];
        private Image StatusTrack(int row)=>row==0?m_View.HealthTrack:row==1?m_View.ShieldTrack:m_View.SpTrack;
        private Image StatusFill(int row)=>row==0?m_View.HealthFill:row==1?m_View.ShieldFill:m_View.SpFill;
        private Image StatusTrail(int row)=>row==0?m_View.HealthTrail:row==1?m_View.ShieldTrail:m_View.SpTrail;
        private void ClearStatusBars()
        {
            for(int row=0;row<statusBars.Length;row++)
            {statusBars[row]=default;StatusTrail(row).enabled=false;}
        }
        private void RefreshStatusBar(int row,int value,int maximum,bool available,bool unitChanged)
        {
            ref var bar=ref statusBars[row];
            available&=maximum>0;
            float target=available?Mathf.Clamp01((float)value/maximum):0;
            if(unitChanged || !bar.Initialized || !available)
            {
                bar=new StatusBarTransition{Initialized=true,Available=available,Maximum=maximum,
                    Fill=target,Trail=target,Target=target,FromFill=target,FromTrail=target,Time=StatusBarSeconds};
            }
            else
            {
                if(maximum!=bar.Maximum)
                {
                    // Preserve displayed amounts when capacity changes, then animate the actual delta.
                    float scale=(float)Mathf.Max(0,bar.Maximum)/maximum;
                    bar.Fill=Mathf.Clamp01(bar.Fill*scale);bar.Trail=Mathf.Clamp01(bar.Trail*scale);
                    bar.FromFill=Mathf.Clamp01(bar.FromFill*scale);bar.FromTrail=Mathf.Clamp01(bar.FromTrail*scale);
                    bar.Target=Mathf.Clamp01(bar.Target*scale);
                }
                bar.Available=true;bar.Maximum=maximum;
                if(target!=bar.Target)
                {
                    // Loss is immediate; gains grow from the visible fill. Reversals never jump upward.
                    if(target>bar.Target)bar.Trail=bar.Fill;
                    else {bar.Trail=Mathf.Max(bar.Trail,bar.Fill);bar.Fill=Mathf.Min(bar.Fill,target);}
                    bar.FromFill=bar.Fill;bar.FromTrail=bar.Trail;bar.Target=target;bar.Time=0;
                }
            }
            DrawStatusBar(row);
        }
        // Driven by the board's existing presentation update, including its modal pause and skip.
        public void UpdateStatusBars(float deltaTime,bool snap=false)
        {
            for(int row=0;row<statusBars.Length;row++)
            {
                ref var bar=ref statusBars[row];if(!bar.Initialized)continue;
                bar.Time=snap?StatusBarSeconds:Mathf.Min(StatusBarSeconds,bar.Time+Mathf.Max(0,deltaTime));
                float t=Mathf.SmoothStep(0,1,bar.Time/StatusBarSeconds);
                bar.Fill=Mathf.Lerp(bar.FromFill,bar.Target,t);bar.Trail=Mathf.Lerp(bar.FromTrail,bar.Target,t);
                DrawStatusBar(row);
            }
        }
        private void DrawStatusBar(int row)
        {
            ref var bar=ref statusBars[row];var track=StatusTrack(row);var fill=StatusFill(row);var trail=StatusTrail(row);
            float width=Mathf.Max(0,track.rectTransform.rect.width-2);
            fill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width*bar.Fill);
            trail.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width*bar.Trail);
            trail.enabled=bar.Available && bar.Trail>bar.Fill+.0001f;
            track.enabled=fill.enabled=bar.Available;
            // Keep an exhausted shield row until its loss trail reaches zero.
            track.gameObject.SetActive(bar.Available && (row!=1 || Mathf.Max(bar.Target,Mathf.Max(bar.Fill,bar.Trail))>0));
        }
        public void PreviewStatusLoss(int row,int current,int maximum,int minimumLoss,int maximumLoss)
        {
            current=Mathf.Max(0,current);minimumLoss=Mathf.Clamp(minimumLoss,0,current);maximumLoss=Mathf.Clamp(maximumLoss,minimumLoss,current);
            var track=row==0?m_View.HealthTrack:row==1?m_View.ShieldTrack:m_View.SpTrack;
            float unitWidth=maximum>0?(track.rectTransform.rect.width-2)/maximum:0;
            Set(m_View.PreviewGuaranteed[row],current-minimumLoss,minimumLoss);
            Set(m_View.PreviewPossible[row],current-maximumLoss,maximumLoss-minimumLoss);
            void Set(Image image,int left,int amount)
            {
                image.enabled=amount>0 && unitWidth>0;
                image.rectTransform.anchoredPosition=new Vector2(1+left*unitWidth,0);
                image.rectTransform.sizeDelta=new Vector2(amount*unitWidth,1);
            }
        }
        public void ClearStatusPreview(int row)
        {m_View.PreviewGuaranteed[row].enabled=m_View.PreviewPossible[row].enabled=false;}
        public void PreviewSp()
        {
            var image=m_View.PreviewGuaranteed[2];image.enabled=true;
            image.rectTransform.anchoredPosition=new Vector2(1,0);
            image.rectTransform.sizeDelta=new Vector2(m_View.SpTrack.rectTransform.rect.width-2,1);
            m_View.PreviewPossible[2].enabled=false;
        }
        private void ClearStatusPreview()
        {for(int row=0;row<3;row++)ClearStatusPreview(row);statusPreviewTime=0;}
        private void UpdateStatusPreview(float deltaTime)
        {
            statusPreviewTime+=deltaTime;
            float flash=Mathf.Lerp(.2f,.85f,(Mathf.Sin(statusPreviewTime*Mathf.PI*2/.9f)+1)*.5f)*CrownPreferences.Current.Flash;
            for(int row=0;row<3;row++)
            {
                if(m_View.PreviewGuaranteed[row].enabled)m_View.PreviewGuaranteed[row].color=row==2?new Color(.02f,.12f,.4f,flash):new Color(.55f,.08f,.06f,flash);
                if(m_View.PreviewPossible[row].enabled)m_View.PreviewPossible[row].color=new Color(1,.6f,.45f,flash*.8f);
            }
        }
    }
}
