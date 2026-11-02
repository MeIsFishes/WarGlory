using UnityEngine;
using UnityEngine.UI;

namespace BbxCommon.Ui
{
    /// <summary>Optional canvas content area shared by UI groups and HUDs.</summary>
    [ExecuteAlways]
    public sealed class UiCanvasViewport : BbxUiItem
    {
        public RectTransform ContentRoot;
        public RawImage[] BorderImages;
        public float TextureRepeatSize = 627f;
        private Vector2 lastSize = new Vector2(-1, -1);
        private bool confineCursor;
        private bool cursorReleased;
        private bool ownsCursorClip;
        public bool IsCursorConfinementActive => ownsCursorClip;
        /// <summary>Direction towards the outermost reachable content pixel, in screen axes.</summary>
        public Vector2 CursorEdgeDirection
        {
            get
            {
                if(!Application.isFocused)return Vector2.zero;
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
                if(ownsCursorClip && GetCursorPos(out var point))
                    return GetDesktopEdgeDirection(new Vector2(point.X,point.Y),Rect.MinMaxRect(cursorClip.Left,cursorClip.Top,cursorClip.Right,cursorClip.Bottom));
#endif
                return Vector2.zero;
            }
        }
        private readonly Vector3[] contentCorners = new Vector3[4];

#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct NativeRect { public int Left, Top, Right, Bottom; }
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct NativePoint { public int X, Y; }
        private NativeRect cursorClip;
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool GetCursorPos(out NativePoint point);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool ClipCursor(ref NativeRect rect);
        [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "ClipCursor")]
        private static extern bool ReleaseClip(System.IntPtr rect);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern System.IntPtr GetActiveWindow();
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern System.IntPtr GetForegroundWindow();
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool GetClientRect(System.IntPtr window, out NativeRect rect);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool ClientToScreen(System.IntPtr window, ref NativePoint point);
#endif
#if UNITY_EDITOR
        private static readonly System.Type GameViewType = typeof(UnityEditor.EditorWindow).Assembly.GetType("UnityEditor.GameView");
        private static readonly System.Reflection.PropertyInfo TargetInView = GameViewType?.GetProperty("targetInView", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        private static readonly System.Reflection.PropertyInfo ViewInWindow = GameViewType?.GetProperty("viewInWindow", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        private static readonly System.Reflection.FieldInfo ParentView = typeof(UnityEditor.EditorWindow).GetField("m_Parent", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        private static readonly System.Reflection.PropertyInfo ViewScreenPosition = typeof(UnityEditor.EditorWindow).Assembly.GetType("UnityEditor.GUIView")?.GetProperty("screenPosition", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        private static UnityEditor.EditorWindow cachedGameView;
        private static object cachedParentView;
        private static System.Func<Rect> getTargetInView, getViewInWindow, getViewScreenPosition;
#endif

        private void OnEnable()
        {
            lastSize = new Vector2(-1, -1);
            Canvas.willRenderCanvases += RefreshBorders;
        }

        private void OnDisable()
        {
            Canvas.willRenderCanvases -= RefreshBorders;
            SetCursorConfinement(false);
        }

        /// <summary>Opt in on one persistent canvas. Disabling the component releases the cursor.</summary>
        public void SetCursorConfinement(bool enabled)
        {
            confineCursor = enabled;
            cursorReleased = false;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.update -= ReleaseCursorWhileEditorInactive;
            if (enabled) UnityEditor.EditorApplication.update += ReleaseCursorWhileEditorInactive;
#endif
            if (!enabled) ReleaseCursor();
        }

        private void LateUpdate()
        {
            if (!confineCursor || !Application.isPlaying) return;
            if (!Application.isFocused || ContentRoot == null)
            {
                ReleaseCursor();
                return;
            }
#if UNITY_EDITOR
            if (UnityEditor.EditorApplication.isPaused || !IsGameViewFocused())
            {
                ReleaseCursor();
                return;
            }
            if (Input.GetKeyDown(KeyCode.LeftBracket))
            {
                cursorReleased = true;
                ReleaseCursor();
                return;
            }
#endif
            var canvas = GetComponent<Canvas>();
            if (canvas == null) { ReleaseCursor(); return; }
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            ContentRoot.GetWorldCorners(contentCorners);
            Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, contentCorners[0]);
            Vector2 max = RectTransformUtility.WorldToScreenPoint(camera, contentCorners[2]);
            var content = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            if (cursorReleased)
            {
                if (!Input.GetMouseButtonDown(0) || !content.Contains(Input.mousePosition)) return;
                cursorReleased = false;
            }
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
            if (Screen.width <= 0 || Screen.height <= 0 || !TryGetDisplayRect(out var display, out var visible))
            {
                ReleaseCursor();
                return;
            }
            // Unity uses a bottom-left origin; desktop coordinates start at the top left.
            var clipRect=GetCursorClipRect(content,new Vector2(Screen.width,Screen.height),display,visible);
            var clip=new NativeRect { Left=clipRect.xMin,Right=clipRect.xMax,Top=clipRect.yMin,Bottom=clipRect.yMax };
            if (clip.Right <= clip.Left || clip.Bottom <= clip.Top) { ReleaseCursor(); return; }
            if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
            if (ClipCursor(ref clip)) { cursorClip=clip;ownsCursorClip=true; }
            else ReleaseCursor();
#endif
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused) return;
#if UNITY_EDITOR
            cursorReleased = true;
#endif
            ReleaseCursor();
        }

        private void OnApplicationQuit() => ReleaseCursor();

        internal static RectInt GetCursorClipRect(Rect content,Vector2 screenSize,Rect display,Rect visible)
        {
            if(screenSize.x<=0 || screenSize.y<=0)return default;
            // Snap projected content edges to desktop pixels before clipping to the visible
            // view. Inward rounding can leave a one-pixel gap at the bottom after canvas
            // scaling, even when the projected edge is only a float error short of an integer.
            int left=Mathf.Max(Mathf.CeilToInt(visible.xMin),Mathf.RoundToInt(display.xMin+content.xMin/screenSize.x*display.width));
            int right=Mathf.Min(Mathf.FloorToInt(visible.xMax),Mathf.RoundToInt(display.xMin+content.xMax/screenSize.x*display.width));
            int top=Mathf.Max(Mathf.CeilToInt(visible.yMin),Mathf.RoundToInt(display.yMin+(1-content.yMax/screenSize.y)*display.height));
            int bottom=Mathf.Min(Mathf.FloorToInt(visible.yMax),Mathf.RoundToInt(display.yMin+(1-content.yMin/screenSize.y)*display.height));
            return new RectInt(left,top,Mathf.Max(0,right-left),Mathf.Max(0,bottom-top));
        }

        // Desktop rectangles exclude right/bottom. Use the exact rectangle passed to ClipCursor,
        // not Unity mouse coordinates, so Game View scaling and the inverted Y origin cannot
        // make the last reachable bottom pixel miss the edge test.
        internal static Vector2 GetDesktopEdgeDirection(Vector2 point,Rect bounds)
        {
            if(bounds.width<1 || bounds.height<1 || !bounds.Contains(point))return Vector2.zero;
            float x=point.x==bounds.xMin?-1:point.x==bounds.xMax-1?1:0;
            float y=point.y==bounds.yMin?1:point.y==bounds.yMax-1?-1:0;
            return new Vector2(x,y).normalized;
        }

        private void ReleaseCursor()
        {
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
            if (ownsCursorClip) ReleaseClip(System.IntPtr.Zero);
#endif
            ownsCursorClip = false;
        }

#if UNITY_EDITOR
        private static bool IsGameViewFocused() => GameViewType != null && GameViewType.IsInstanceOfType(UnityEditor.EditorWindow.focusedWindow);

        internal static void GetEditorDisplayRects(Rect hostScreen,Rect windowInHost,Rect area,Rect target,float scale,out Rect display,out Rect visible)
        {
            // HostView draws OnGUI inside rootVisualElement.worldBound. GameView's
            // viewInParent adds docking padding that is not part of that drawn area.
            Vector2 origin=hostScreen.position+windowInHost.position;
            display=new Rect((origin+area.position+target.position)*scale,target.size*scale);
            float left=Mathf.Max(0,area.xMin),top=Mathf.Max(0,area.yMin);
            float right=Mathf.Min(windowInHost.width,area.xMax),bottom=Mathf.Min(windowInHost.height,area.yMax);
            visible=new Rect((origin+new Vector2(left,top))*scale,
                new Vector2(Mathf.Max(0,right-left),Mathf.Max(0,bottom-top))*scale);
        }

        private void ReleaseCursorWhileEditorInactive()
        {
            if (!Application.isPlaying || UnityEditor.EditorApplication.isPaused || !IsGameViewFocused()) ReleaseCursor();
        }
#endif

#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
        private static bool TryGetDisplayRect(out Rect display, out Rect visible)
        {
            display = visible = default;
            var window = GetActiveWindow();
            if (window == System.IntPtr.Zero || window != GetForegroundWindow()) return false;
#if UNITY_EDITOR
            var view = UnityEditor.EditorWindow.focusedWindow;
            if (!IsGameViewFocused() || TargetInView == null || ViewInWindow == null || ParentView == null || ViewScreenPosition == null) return false;
            var parent = ParentView.GetValue(view);
            if (parent == null) return false;
            if (cachedGameView != view || !ReferenceEquals(cachedParentView, parent))
            {
                // Bind once per window, avoiding boxed Rect allocations on every frame.
                getTargetInView = (System.Func<Rect>)System.Delegate.CreateDelegate(typeof(System.Func<Rect>), view, TargetInView.GetGetMethod(true));
                getViewInWindow = (System.Func<Rect>)System.Delegate.CreateDelegate(typeof(System.Func<Rect>), view, ViewInWindow.GetGetMethod(true));
                getViewScreenPosition = (System.Func<Rect>)System.Delegate.CreateDelegate(typeof(System.Func<Rect>), parent, ViewScreenPosition.GetGetMethod(true));
                cachedGameView = view;
                cachedParentView = parent;
            }
            var target = getTargetInView();
            var area = getViewInWindow();
            float scale = UnityEditor.EditorGUIUtility.pixelsPerPoint;
            GetEditorDisplayRects(getViewScreenPosition(),view.rootVisualElement.worldBound,area,target,scale,out display,out visible);
#else
            if (!GetClientRect(window, out var client)) return false;
            var origin = new NativePoint();
            if (!ClientToScreen(window, ref origin)) return false;
            display = visible = new Rect(origin.X, origin.Y, client.Right - client.Left, client.Bottom - client.Top);
#endif
            return display.width > 0 && display.height > 0 && visible.width > 0 && visible.height > 0;
        }
#endif

        public void RefreshBorders()
        {
            if (ContentRoot == null || BorderImages == null || BorderImages.Length != 4) return;
            var size = ((RectTransform)transform).rect.size;
            if (size == lastSize) return;
            lastSize = size;
            float width = Mathf.Min(size.x, size.y * 16f / 9f);
            float height = width * 9f / 16f;
            float x = (size.x - width) * .5f, y = (size.y - height) * .5f;
            SetBorder(BorderImages[0], new Rect(0, 0, x, size.y), size);
            SetBorder(BorderImages[1], new Rect(size.x - x, 0, x, size.y), size);
            SetBorder(BorderImages[2], new Rect(x, 0, width, y), size);
            SetBorder(BorderImages[3], new Rect(x, size.y - y, width, y), size);
        }

        private void SetBorder(RawImage image, Rect area, Vector2 size)
        {
            if (image == null) return;
            image.enabled = area.width > .01f && area.height > .01f;
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = area.position;
            rect.sizeDelta = area.size;
            float repeat = Mathf.Max(1, TextureRepeatSize);
            image.uvRect = new Rect((area.position - size * .5f) / repeat, area.size / repeat);
        }

        public static RectTransform GetContentRoot(GameObject canvasRoot)
        {
            var viewport = canvasRoot.GetComponent<UiCanvasViewport>();
            return viewport != null && viewport.ContentRoot != null
                ? viewport.ContentRoot : canvasRoot.GetComponent<RectTransform>();
        }
    }
}

