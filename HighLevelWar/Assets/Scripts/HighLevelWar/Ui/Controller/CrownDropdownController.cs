using BbxCommon.Ui;
using UnityEngine;

namespace HighLevelWar
{
    // Shared presentation state for both standalone pages and panels owned by the board.
    // The owning UiController remains responsible for framework Show/Hide and gameplay data.
    public sealed class CrownDropdownController
    {
        private float progress;
        private bool closing;
        private bool followingPointer;
        private float away;
        private int openFrame;
        public float Reveal=>Mathf.SmoothStep(0,1,progress);
        public bool IsClosing=>closing;
        public bool OpenedThisFrame=>Time.frameCount==openFrame;
        internal RectTransform Frame { get; set; }
        internal RectTransform Panel { get; set; }
        public void Open(bool restart=false)
        {
            if(restart)progress=CrownPreferences.Current.ReduceUiMotion?1:0;
            closing=false;away=0;openFrame=Time.frameCount;
        }
        public void Dismiss(){closing=true;}
        public void Reset(){progress=away=0;followingPointer=closing=false;openFrame=-1;Frame=Panel=null;}

        // Only hover-opened menus follow the mouse. Keep the short path below the icon usable.
        internal void TrackPointer(RectTransform trigger,Camera camera,bool inside,float deltaTime)
        {
            if(closing || trigger==null)return;
            var pointer=UiApi.PointerScreenPosition;
            bool over=RectTransformUtility.RectangleContainsScreenPoint(trigger,pointer,camera);
            if(over)followingPointer=true;
            if(!inside && !over && !OpenedThisFrame && Input.GetMouseButtonDown(0)){Dismiss();return;}
            if(!followingPointer)return;
            if(!over && !inside && Frame!=null &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(trigger,pointer,camera,out var point))
            {
                var bridge=trigger.rect;
                bridge.yMin=Mathf.Min(bridge.yMin,trigger.InverseTransformPoint(Frame.TransformPoint(Frame.rect.max)).y);
                inside=bridge.Contains(point);
            }
            away=over || inside?0:away+deltaTime;
            if(away>=.20f)Dismiss();
        }
        // Returns true when the close transition has reached its end; the owner then hides/resets it.
        public bool Update(float deltaTime)
        {
            float target=closing?0:1;
            progress=CrownPreferences.Current.ReduceUiMotion?target:Mathf.MoveTowards(progress,target,Mathf.Max(0,deltaTime)/(closing?.15f:.23f));
            return closing && progress<=0;
        }
        public static void Restore(RectTransform panel)=>panel.localScale=Vector3.one;
    }

    // A new target always starts at zero. Only leaving both rectangles runs the exit.
    internal struct CrownDetailFade
    {
        private float outside;
        public void Begin(CanvasGroup group)
        {
            outside=0;
            group.alpha=CrownPreferences.Current.ReduceUiMotion?1:0;
            group.blocksRaycasts=true;
        }
        public static bool Focused(RectTransform source)
        {
            var events=UnityEngine.EventSystems.EventSystem.current;
            var selected=events!=null?events.currentSelectedGameObject:null;
            return selected!=null && selected.transform.IsChildOf(source)
                && selected.TryGetComponent<UiPreviewFocus>(out var focus) && focus.Active;
        }
        public bool Finished(CanvasGroup group,bool inside,float dt)
        {
            outside=inside?0:outside+dt;
            bool leaving=outside>.13f;
            float target=leaving?0:1;
            group.alpha=CrownPreferences.Current.ReduceUiMotion?target:
                Mathf.MoveTowards(group.alpha,target,dt/(leaving?.12f:.10f));
            return leaving && group.alpha<=0;
        }
    }
}
