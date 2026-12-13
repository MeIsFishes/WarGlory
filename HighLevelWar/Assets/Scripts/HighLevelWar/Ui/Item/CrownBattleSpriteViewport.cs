using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace HighLevelWar
{
    /// <summary>A stationary world, navigated by orthographic cameras and composited into a UI viewport.</summary>
    public sealed class CrownBattleSpriteViewport : BbxUiItem,IUiOpen,IUiShow,IUiHide,IUiClose,IUiDestroy
    {
        private static readonly Unity.Profiling.ProfilerMarker viewportSyncMarker=new("HighLevelWar.Board.ViewportSync");
        public const int Layer=31,ForegroundLayer=30,HudIconLayer=29,ShadowLayer=28;
        private static readonly int BoardShadowMask=Shader.PropertyToID("_CrownBoardShadowMask");
        private static readonly int BoardShadowActive=Shader.PropertyToID("_CrownBoardShadowActive");
        public Camera Camera,ForegroundCamera;
        public RawImage Surface,ForegroundSurface;
        public RectTransform Viewport,Board,ForegroundWorld;
        public Canvas WorldCanvas,ForegroundCanvas;
        private RenderTexture target,foregroundTarget,shadowTarget;
        private Camera shadowCamera;
        private CommandBuffer bindShadows,unbindShadows;
        private Transform boardOwner,foregroundOwner;
        private Camera mainCamera;
        private int removedMainLayers;
        private bool foregroundVisible,shown;
        private Matrix4x4 lastMatrix;
        private Vector2 lastSize,pan;
        private float zoom=2.4f;
        private int lastWidth,lastHeight;
        private readonly Vector3[] corners=new Vector3[4];
        public Vector2 Pan {get=>pan;set {if(pan==value)return;pan=value;ApplyProjection();}}
        public float Zoom {get=>zoom;set {value=Mathf.Max(.001f,value);if(zoom==value)return;zoom=value;ApplyProjection();}}
        public void OnUiOpen(UiControllerBase controller)
        {
            boardOwner=Board.parent;foregroundOwner=ForegroundWorld.parent;
            Board.SetParent(null,false);ForegroundWorld.SetParent(null,false);
            Board.SetPositionAndRotation(Vector3.zero,Quaternion.identity);Board.localScale=Vector3.one;
            ForegroundWorld.SetPositionAndRotation(Vector3.zero,Quaternion.identity);ForegroundWorld.localScale=Vector3.one;
            Board.gameObject.SetActive(false);ForegroundWorld.gameObject.SetActive(false);
        }
        public void OnUiShow(UiControllerBase controller)
        {
            shown=true;Board.gameObject.SetActive(true);ForegroundWorld.gameObject.SetActive(true);
            mainCamera=UnityEngine.Camera.main;
            removedMainLayers=mainCamera!=null?mainCamera.cullingMask&((1<<Layer)|(1<<ForegroundLayer)|(1<<ShadowLayer)):0;
            if(mainCamera!=null)mainCamera.cullingMask&=~removedMainLayers;
            Synchronize(true);shadowCamera.enabled=true;Camera.enabled=true;Surface.enabled=true;RefreshForeground();
            Canvas.preWillRenderCanvases+=BeforeCanvasRender;
        }
        private void BeforeCanvasRender()=>Synchronize();
        public void UseViewport(RectTransform viewport)
        {
            Viewport=viewport;
            foreach(var surface in new[]{Surface,ForegroundSurface})
            {
                var rect=surface.rectTransform;rect.SetParent(viewport,false);
                rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
                rect.localScale=Vector3.one;rect.localRotation=Quaternion.identity;
            }
            ForegroundSurface.transform.SetSiblingIndex(Surface.transform.GetSiblingIndex()+1);Synchronize(true);
        }
        public Vector2 MapToViewport(Vector2 point)=>Viewport.rect.center+pan+point*zoom;
        public Vector2 ViewportToMap(Vector2 point)=>(point-Viewport.rect.center-pan)/zoom;
        public Vector3 WorldToUi(Vector3 point)=>Viewport.TransformPoint(MapToViewport(Board.InverseTransformPoint(point)));
        private Camera UiCamera
        {
            get{var canvas=Viewport.GetComponentInParent<Canvas>().rootCanvas;return canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;}
        }
        public Vector2 MapToScreen(Vector2 point)=>RectTransformUtility.WorldToScreenPoint(UiCamera,Viewport.TransformPoint(MapToViewport(point)));
        public bool ScreenToMap(Vector2 screen,Camera eventCamera,out Vector2 point)
        {
            bool valid=RectTransformUtility.ScreenPointToLocalPointInRectangle(Viewport,screen,eventCamera,out var local);
            point=ViewportToMap(local);return valid;
        }
        public void SetForegroundVisible(bool visible)
        {
            if(foregroundVisible==visible)return;
            foregroundVisible=visible;RefreshForeground();
        }
        private void RefreshForeground()
        {
            bool active=shown && foregroundVisible;
            if(active && target!=null && foregroundTarget==null)AllocateForeground(target.width,target.height);
            ForegroundCamera.enabled=ForegroundSurface.enabled=active;
        }
        public void Synchronize(bool force=false)
        {
            using var profile=viewportSyncMarker.Auto();
            if(Camera==null || Surface==null || Viewport==null)return;
            var matrix=Viewport.localToWorldMatrix;var size=Viewport.rect.size;
            bool texturesReady=target!=null && target.IsCreated() && shadowTarget!=null && shadowTarget.IsCreated() &&
                (foregroundTarget==null || foregroundTarget.IsCreated());
            if(!force && texturesReady && matrix==lastMatrix && size==lastSize && Screen.width==lastWidth && Screen.height==lastHeight)return;
            lastMatrix=matrix;lastSize=size;lastWidth=Screen.width;lastHeight=Screen.height;
            Viewport.GetWorldCorners(corners);var eventCamera=UiCamera;
            var a=RectTransformUtility.WorldToScreenPoint(eventCamera,corners[0]);var b=RectTransformUtility.WorldToScreenPoint(eventCamera,corners[2]);
            int width=Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(b.x-a.x)),1,SystemInfo.maxTextureSize);
            int height=Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(b.y-a.y)),1,SystemInfo.maxTextureSize);
            if(shown && (!texturesReady || target.width!=width || target.height!=height))
            {
                ReleaseTargets();target=CreateTarget("Crown battlefield",width,height);Camera.targetTexture=target;Surface.texture=target;
                AllocateShadows(width,height);
            }
            ApplyProjection();RefreshForeground();
        }
        private void ApplyProjection()
        {
            if(Camera==null || Viewport==null)return;
            var center=-pan/zoom;
            Camera.transform.SetPositionAndRotation(new Vector3(center.x,center.y,-100),Quaternion.identity);
            ForegroundCamera.transform.SetPositionAndRotation(Camera.transform.position,Quaternion.identity);
            Camera.orthographicSize=ForegroundCamera.orthographicSize=Mathf.Max(.001f,Viewport.rect.height/(2*zoom));
            Camera.aspect=ForegroundCamera.aspect=Viewport.rect.width/Mathf.Max(.001f,Viewport.rect.height);
            if(shadowCamera!=null)
            {
                shadowCamera.orthographicSize=Camera.orthographicSize;
                shadowCamera.aspect=Camera.aspect;
            }
        }
        private static RenderTexture CreateTarget(string name,int width,int height)
        {
            var texture=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32){name=name,filterMode=FilterMode.Bilinear};texture.Create();return texture;
        }
        private void AllocateForeground(int width,int height)
        {
            foregroundTarget=CreateTarget("Crown foreground",width,height);ForegroundCamera.targetTexture=foregroundTarget;ForegroundSurface.texture=foregroundTarget;
        }
        private void AllocateShadows(int width,int height)
        {
            if(shadowCamera==null)
            {
                var node=new GameObject("Crown shadow mask",typeof(Camera));
                node.transform.SetParent(Camera.transform,false);
                shadowCamera=node.GetComponent<Camera>();
                shadowCamera.CopyFrom(Camera);
                shadowCamera.enabled=false;
                shadowCamera.cullingMask=1<<ShadowLayer;
                shadowCamera.clearFlags=CameraClearFlags.SolidColor;
                shadowCamera.backgroundColor=Color.clear;
                shadowCamera.useOcclusionCulling=false;
            }
            GraphicsFormat format=SystemInfo.IsFormatSupported(GraphicsFormat.R8_UNorm,FormatUsage.Blend)
                ?GraphicsFormat.R8_UNorm:GraphicsFormat.R8G8B8A8_UNorm;
            shadowTarget=new RenderTexture(width,height,0,format){name="Crown shadow strength",filterMode=FilterMode.Point};
            shadowTarget.Create();
            shadowCamera.targetTexture=shadowTarget;
            shadowCamera.depth=Camera.depth-1;
            shadowCamera.enabled=shown;

            // The mask belongs to this camera. Terrain baking and other views see no board shadow.
            bindShadows=new CommandBuffer{name="Bind Crown board shadows"};
            bindShadows.SetGlobalTexture(BoardShadowMask,shadowTarget);
            bindShadows.SetGlobalFloat(BoardShadowActive,1);
            Camera.AddCommandBuffer(CameraEvent.BeforeForwardAlpha,bindShadows);
            unbindShadows=new CommandBuffer{name="Clear Crown board shadows"};
            unbindShadows.SetGlobalFloat(BoardShadowActive,0);
            unbindShadows.SetGlobalTexture(BoardShadowMask,Texture2D.blackTexture);
            Camera.AddCommandBuffer(CameraEvent.AfterForwardAlpha,unbindShadows);
        }
        public void OnUiHide(UiControllerBase controller)
        {
            shown=false;Canvas.preWillRenderCanvases-=BeforeCanvasRender;
            if(shadowCamera!=null)shadowCamera.enabled=false;
            if(Camera!=null)Camera.enabled=false;
            if(ForegroundCamera!=null)ForegroundCamera.enabled=false;
            if(Surface!=null)Surface.enabled=false;
            if(ForegroundSurface!=null)ForegroundSurface.enabled=false;
            if(Board!=null)Board.gameObject.SetActive(false);
            if(ForegroundWorld!=null)ForegroundWorld.gameObject.SetActive(false);
            if(mainCamera!=null)mainCamera.cullingMask|=removedMainLayers;removedMainLayers=0;mainCamera=null;
        }
        public void OnUiClose(UiControllerBase controller)
        {
            OnUiHide(controller);ReleaseTargets();foregroundVisible=false;
            if(boardOwner!=null && Board!=null)Board.SetParent(boardOwner,false);
            if(foregroundOwner!=null && ForegroundWorld!=null)ForegroundWorld.SetParent(foregroundOwner,false);
        }
        public void OnUiDestroy(UiControllerBase controller)
        {
            OnUiHide(controller);ReleaseTargets();
            // Detached world roots are owned by this View even when Unity destroys its original hierarchy.
            if(Board!=null && Board.parent==null)DestroyWorld(Board.gameObject);
            if(ForegroundWorld!=null && ForegroundWorld.parent==null)DestroyWorld(ForegroundWorld.gameObject);
        }
        private static void DestroyWorld(GameObject root){if(Application.isPlaying)Destroy(root);else DestroyImmediate(root);}
        private void ReleaseTargets()
        {
            if(shadowCamera!=null)shadowCamera.targetTexture=null;
            if(bindShadows!=null)
            {
                if(Camera!=null)
                {
                    Camera.RemoveCommandBuffer(CameraEvent.BeforeForwardAlpha,bindShadows);
                    Camera.RemoveCommandBuffer(CameraEvent.AfterForwardAlpha,unbindShadows);
                }
                bindShadows.Release();unbindShadows.Release();
                bindShadows=unbindShadows=null;
            }
            if(Camera!=null)Camera.targetTexture=null;
            if(ForegroundCamera!=null)ForegroundCamera.targetTexture=null;
            if(Surface!=null)Surface.texture=null;
            if(ForegroundSurface!=null)ForegroundSurface.texture=null;
            Release(target);Release(foregroundTarget);target=foregroundTarget=null;
            Release(shadowTarget);shadowTarget=null;
        }
        private static void Release(RenderTexture texture)
        {
            if(texture==null)return;
            if(RenderTexture.active==texture)RenderTexture.active=null;
            texture.Release();if(Application.isPlaying)Destroy(texture);else DestroyImmediate(texture);
        }
    }
}
