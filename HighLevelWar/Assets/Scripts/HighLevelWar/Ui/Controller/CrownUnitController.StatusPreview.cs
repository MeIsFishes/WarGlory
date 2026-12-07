using UnityEngine;

namespace HighLevelWar
{
    public static class CrownShieldBar
    {
        public static readonly Color Universal=new Color32(67,93,224,255);
        public static readonly Color Track=new(.19f,.36f,.48f);
        public static readonly Color Physical=new Color32(216,72,58,255);
        public static readonly Color Magical=new Color32(178,99,218,255);
        public static void Layout(RectTransform universal,RectTransform physical,RectTransform magical,int total,int red,int blue,
            ECrownAttackTag incoming,float unitWidth,float limit)
        {
            float cursor=0;
            bool magicalHit=(incoming&ECrownAttackTag.Magical)!=0;
            Place(magicalHit?physical:magical,magicalHit?red:blue);
            Place(universal,Mathf.Max(0,total-red-blue));
            Place(magicalHit?magical:physical,magicalHit?blue:red);
            void Place(RectTransform rect,int value)
            {
                float start=Mathf.Min(cursor,limit);
                cursor+=value*unitWidth;
                rect.anchoredPosition=new Vector2(1+start,0);
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,Mathf.Max(0,Mathf.Min(cursor,limit)-start));
            }
        }
    }
    public sealed partial class CrownUnitController
    {
        private int physicalBarrier,magicalBarrier;
        private ECrownAttackTag incomingBarrierTags;
        private float statusPreviewTime;
        private const float StatusBarSeconds=.6f;
        private const float StatusRevealSeconds=1f;
        private bool showUnitUi=true;
        private struct StatusBarTransition
        {
            public bool Initialized,Available;
            public int Maximum,RestingMaximum,Value;
            public float RevealRemaining;
            public float Fill,Trail,Target,FromFill,FromTrail,Time;
        }
        private readonly StatusBarTransition[] statusBars=new StatusBarTransition[3];
        private static readonly Unity.Profiling.ProfilerMarker statusUpdateMarker=new("HighLevelWar.Board.UpdateStatusBars");
        private static readonly Unity.Profiling.ProfilerMarker statusDrawMarker=new("HighLevelWar.Board.DrawStatusBar");
        private CrownBoardController statusBarBoard;
        private int activeStatusRows;
        private bool statusBarsHidden;
        private void SetActiveStatusRows(int rows)
        {
            bool wasActive=activeStatusRows!=0;
            activeStatusRows=rows;
            if(wasActive!=(rows!=0))statusBarBoard?.SetStatusBarsActive(this,rows!=0);
        }
        private CrownSpriteVisual StatusTrack(int row)=>row==0?m_View.HealthTrack:row==1?m_View.ShieldTrack:m_View.SpTrack;
        private CrownSpriteVisual StatusFill(int row)=>row==0?m_View.HealthFill:row==1?m_View.ShieldFill:m_View.SpFill;
        private CrownSpriteVisual StatusTrail(int row)=>row==0?m_View.HealthTrail:row==1?m_View.ShieldTrail:m_View.SpTrail;
        private void ClearStatusBars()
        {
            SetActiveStatusRows(0);
            for(int row=0;row<statusBars.Length;row++)
            {
                statusBars[row]=default;
                StatusTrail(row).enabled=false;
                StatusTrack(row).gameObject.SetActive(false);
            }
        }
        private void RefreshStatusBar(int row,int value,int maximum,bool available,bool unitChanged,bool snap=false)
        {
            ref var bar=ref statusBars[row];
            int bit=1<<row;
            unitChanged|=statusBarsHidden;
            bool changed=!unitChanged && bar.Initialized && value!=bar.Value;
            float reveal=unitChanged || !available ? 0 : changed ? StatusRevealSeconds : bar.RevealRemaining;
            int restingMaximum=maximum;
            // A spent temporary shield can lose both its points and its capacity at impact.
            if(row==1 && reveal>0 && (value<bar.Value || (!changed && bar.Maximum>bar.RestingMaximum)))
                maximum=Mathf.Max(maximum,bar.Maximum);
            available&=maximum>0;
            float target=available?Mathf.Clamp01((float)value/maximum):0;
            if(!unitChanged && bar.Initialized && value==bar.Value && available==bar.Available && maximum==bar.Maximum && restingMaximum==bar.RestingMaximum && target==bar.Target &&
                (!snap || (activeStatusRows&bit)==0))return;
            if(snap || unitChanged || !bar.Initialized || !available)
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
            bar.RestingMaximum=restingMaximum;
            bar.Value=value;
            bar.RevealRemaining=reveal;
            bool moving=bar.Fill!=bar.Target || bar.Trail!=bar.Target;
            SetActiveStatusRows(moving || reveal>0?activeStatusRows|bit:activeStatusRows&~bit);
            DrawStatusBar(row);
        }
        // Driven by the board's existing presentation update, including its modal pause and skip.
        public void UpdateStatusBars(float deltaTime,bool snap=false)
        {
            using var profile=statusUpdateMarker.Auto();
            if(activeStatusRows==0 || (!snap && deltaTime<=0))return;
            int remaining=activeStatusRows;
            for(int row=0;row<statusBars.Length;row++)
            {
                int bit=1<<row;
                if((remaining&bit)==0)continue;
                ref var bar=ref statusBars[row];
                bool wasRevealed=bar.RevealRemaining>0;
                bar.RevealRemaining=statusBarsHidden?0:Mathf.Max(0,bar.RevealRemaining-deltaTime);
                if(bar.RevealRemaining<=0 && bar.Maximum!=bar.RestingMaximum)
                {
                    bar.Maximum=bar.RestingMaximum;
                    bar.Available=bar.Maximum>0;
                    bar.Fill=bar.Trail=bar.Target=bar.Available?Mathf.Clamp01((float)bar.Value/bar.Maximum):0;
                    bar.Time=StatusBarSeconds;
                    DrawStatusBar(row);
                }
                if(bar.Time>=StatusBarSeconds)
                {
                    if(bar.RevealRemaining<=0)
                    {
                        remaining&=~bit;
                        if(wasRevealed)UpdateStatusTrackVisibility(row);
                    }
                    continue;
                }
                bar.Time=snap?StatusBarSeconds:Mathf.Min(StatusBarSeconds,bar.Time+deltaTime);
                if(bar.Time>=StatusBarSeconds)
                {
                    bar.Fill=bar.Trail=bar.Target;
                    if(bar.RevealRemaining<=0)remaining&=~bit;
                }
                else
                {
                    float t=Mathf.SmoothStep(0,1,bar.Time/StatusBarSeconds);
                    bar.Fill=Mathf.Lerp(bar.FromFill,bar.Target,t);bar.Trail=Mathf.Lerp(bar.FromTrail,bar.Target,t);
                }
                DrawStatusBar(row);
            }
            SetActiveStatusRows(remaining);
        }
        private void DrawStatusBar(int row)
        {
            using var profile=statusDrawMarker.Auto();
            ref var bar=ref statusBars[row];var track=StatusTrack(row);var fill=StatusFill(row);var trail=StatusTrail(row);
            float width=Mathf.Max(0,track.rectTransform.rect.width-2);
            fill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width*bar.Fill);
            trail.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width*bar.Trail);
            trail.enabled=bar.Available && bar.Trail>bar.Fill+.0001f;
            track.enabled=fill.enabled=bar.Available;
            if(row==1)
            {
                m_View.PhysicalBarrierFill.enabled=bar.Available && physicalBarrier>0;
                m_View.MagicalBarrierFill.enabled=bar.Available && magicalBarrier>0;
                float unitWidth=bar.Value>0?width*bar.Fill/bar.Value:0;
                CrownShieldBar.Layout(fill.rectTransform,m_View.PhysicalBarrierFill.rectTransform,m_View.MagicalBarrierFill.rectTransform,
                    bar.Value,physicalBarrier,magicalBarrier,incomingBarrierTags,unitWidth,width*bar.Fill);
            }
            UpdateStatusTrackVisibility(row);
        }
        private void UpdateStatusTrackVisibility(int row)
        {
            ref var bar=ref statusBars[row];
            bool visible=bar.Available && (showUnitUi
                ? row!=1 || Mathf.Max(bar.Target,Mathf.Max(bar.Fill,bar.Trail))>0
                : bar.RevealRemaining>0);
            var track=StatusTrack(row).gameObject;
            if(track.activeSelf!=visible)track.SetActive(visible);
        }
        // A shared impact can transfer HP between two visible units in one board update.
        public void ShowImmediateHealth(CrownUnitState unit)
        {
            if(unit.Id==DrawnUnitId)RefreshStatusBar(0,unit.Hp,CrownBoardRules.UnitData(unit).Hp,true,false,showUnitUi);
        }
        public void PreviewStatusLoss(int row,int current,int maximum,int minimumLoss,int maximumLoss,ECrownAttackTag incoming=0)
        {
            if(row==1){incomingBarrierTags=incoming;DrawStatusBar(1);}
            current=Mathf.Max(0,current);minimumLoss=Mathf.Clamp(minimumLoss,0,current);maximumLoss=Mathf.Clamp(maximumLoss,minimumLoss,current);
            var track=row==0?m_View.HealthTrack:row==1?m_View.ShieldTrack:m_View.SpTrack;
            float unitWidth=maximum>0?(track.rectTransform.rect.width-2)/maximum:0;
            Set(m_View.PreviewGuaranteed[row],current-minimumLoss,minimumLoss);
            Set(m_View.PreviewPossible[row],current-maximumLoss,maximumLoss-minimumLoss);
            void Set(CrownSpriteVisual image,int left,int amount)
            {
                image.enabled=amount>0 && unitWidth>0;
                image.rectTransform.anchoredPosition=new Vector2(1+left*unitWidth,0);
                image.rectTransform.sizeDelta=new Vector2(amount*unitWidth,1);
            }
        }
        public void ClearStatusPreview(int row)
        {m_View.PreviewGuaranteed[row].enabled=m_View.PreviewPossible[row].enabled=false;if(row==1 && incomingBarrierTags!=0){incomingBarrierTags=0;DrawStatusBar(1);}}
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
