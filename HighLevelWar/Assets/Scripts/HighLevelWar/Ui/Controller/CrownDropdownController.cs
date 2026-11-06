using UnityEngine;

namespace HighLevelWar
{
    // Shared presentation state for both standalone pages and panels owned by the board.
    // The owning UiController remains responsible for framework Show/Hide and gameplay data.
    public sealed class CrownDropdownController
    {
        public const float TransitionSeconds=.18f;
        public const float HoverExitSeconds=.3f;
        private float progress,outsideSeconds;
        private bool closing,dismissing;
        private int openFrame;
        public float Reveal=>Mathf.SmoothStep(0,1,progress);
        public bool IsClosing=>closing;
        public void Open(bool restart=false)
        {
            if(restart)progress=0;
            closing=dismissing=false;outsideSeconds=0;openFrame=Time.frameCount;
        }
        public void Dismiss(){dismissing=closing=true;}
        public void Reset(){progress=outsideSeconds=0;closing=dismissing=false;openFrame=-1;}
        // Returns true when the close transition has reached its end; the owner then hides/resets it.
        public bool Update(float deltaTime,bool inside,bool hoverDismiss,bool forceDismiss=false,bool outsideClick=false)
        {
            outsideSeconds=inside?0:outsideSeconds+Mathf.Max(0,deltaTime);
            if(forceDismiss || outsideClick && !inside && Time.frameCount>openFrame)Dismiss();
            if(hoverDismiss && !dismissing)closing=!inside && outsideSeconds>HoverExitSeconds;
            progress=Mathf.MoveTowards(progress,closing?0:1,Mathf.Max(0,deltaTime)/TransitionSeconds);
            return closing && progress<=0;
        }
        // Keep the upper edge fixed while unfolding embedded/unclipped panels.
        // Layout must supply the fully open position each frame; offsets never accumulate.
        public void Apply(RectTransform panel,Vector2 openPosition)
        {
            float reveal=Mathf.Max(.001f,Reveal);
            panel.localScale=new Vector3(1,reveal,1);
            panel.anchoredPosition=openPosition+Vector2.up*(panel.rect.height*(1-panel.pivot.y)*(1-reveal));
        }
        public static void Restore(RectTransform panel)
        {
            var scale=panel.localScale;scale.y=1;panel.localScale=scale;
        }
    }
}
