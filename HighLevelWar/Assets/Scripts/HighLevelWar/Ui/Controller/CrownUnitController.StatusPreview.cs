using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    public sealed partial class CrownUnitController
    {
        private float statusPreviewTime;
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
