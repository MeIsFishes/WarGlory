using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using BbxCommon.Ui;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HighLevelWar.Editor
{
    /// <summary>Time-driven native unit preview through the production controller, without changing authored parameters.</summary>
    public static class CrownAnimationReviewAssets
    {
        private static Session m_Session;
        private static string m_Status="idle";
        public static string Status()=>m_Session==null?m_Status:m_Session.Status;
        public static string Start(string[] visuals,string outputFolder,int colorRgb=0,float pixelsPerUnit=3,string onlyGroup=null,float viewport=160)
        {
            if(m_Session!=null)return m_Session.Status;
            ValidateRequest(visuals,outputFolder,pixelsPerUnit,viewport);
            m_Session=new Session(visuals,outputFolder,colorRgb,pixelsPerUnit,onlyGroup,viewport);
            EditorApplication.update+=Tick;AssemblyReloadEvents.beforeAssemblyReload+=Cancel;
            return m_Session.Status;
        }
        // A bounded sweep avoids losing a complete review to a reload between Editor updates.
        // It uses exactly the same time sampler, controller pose, capture and cleanup as Start.
        public static string Capture(string[] visuals,string outputFolder,int colorRgb=0,float pixelsPerUnit=3,string onlyGroup=null,float viewport=160)
        {
            if(m_Session!=null)throw new InvalidOperationException("A native animation review is already running.");
            ValidateRequest(visuals,outputFolder,pixelsPerUnit,viewport);
            Directory.CreateDirectory(outputFolder);
            string receipt=Path.Combine(outputFolder,"native-capture-completion.txt");
            File.WriteAllText(receipt,"running");
            try
            {
                m_Session=new Session(visuals,outputFolder,colorRgb,pixelsPerUnit,onlyGroup,viewport);
                bool complete=false;
                for(int tick=0;tick<100000;tick++)
                    if(m_Session.Advance(float.MaxValue)){complete=true;break;}
                if(!complete)throw new InvalidOperationException("Native review exceeded its bounded sampling budget.");
                m_Status="complete: "+m_Session.Status;
            }
            catch(Exception error){m_Status="failed: "+error;File.WriteAllText(receipt,m_Status);throw;}
            finally{Close();}
            File.WriteAllText(receipt,m_Status);
            return m_Status;
        }
        private static void ValidateRequest(string[] visuals,string outputFolder,float pixelsPerUnit,float viewport)
        {
            if(EditorApplication.isPlaying || EditorApplication.isCompiling)throw new InvalidOperationException("Idle Edit Mode required.");
            if(visuals==null || visuals.Length==0 || pixelsPerUnit<=0 || pixelsPerUnit>8 || float.IsNaN(viewport) || viewport<1 || viewport>512)throw new ArgumentException("Valid visuals, display scale and viewport required.");
            string root=Path.GetFullPath("AutoDoc").TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
            if(!Path.GetFullPath(outputFolder).StartsWith(root,StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Preview evidence must stay in AutoDoc.");
        }
        public static string CaptureEffect(string visual,string bodyGroup,string effectId,float[] seconds,string outputFolder,float pixelsPerUnit=3,float viewport=160,float opacity=1)
        {
            if(m_Session!=null)throw new InvalidOperationException("A native review is already running");
            ValidateRequest(new[]{visual},outputFolder,pixelsPerUnit,viewport);
            using var session=new Session(new[]{visual},outputFolder,0,pixelsPerUnit,bodyGroup,viewport);
            return session.CaptureEffect(effectId,seconds,opacity);
        }
        private static void Tick()
        {
            try
            {
                if(EditorApplication.isPlaying)throw new InvalidOperationException("Preview interrupted by Play Mode.");
                if(!m_Session.Update())return;
                m_Status="complete: "+m_Session.Status;Close();
            }
            catch(Exception error){m_Status="failed: "+error;Debug.LogException(error);Close();}
        }
        public static void Cancel(){m_Status="cancelled";Close();}
        private static void Close()
        {
            EditorApplication.update-=Tick;AssemblyReloadEvents.beforeAssemblyReload-=Cancel;
            var session=m_Session;m_Session=null;session?.Dispose();
        }

        private sealed class Session : IDisposable
        {
            private readonly CrownVerificationDataScope m_Data;
            private readonly List<CrownAnimationData> m_Clips;
            private readonly List<string> m_Log=new();
            private readonly List<Color32[]> m_Frames=new();
            private readonly string m_Output;
            private readonly int m_Pixels,m_Color;
            private readonly float m_Viewport;
            private readonly Scene m_Original;
            private Scene m_Scene;
            private Camera m_Camera;
            private RenderTexture m_Target;
            private Texture2D m_Readback;
            private Material m_Neutral,m_PreviousUnitMaterial;
            private HighLevelWarGameEngine m_Engine;
            private CrownUnitView m_View;
            private CrownUnitController m_Controller;
            private IDisposable m_Ui;
            private int m_Clip,m_LastFrame=-1,m_Captured;
            private float m_Time;
            private double m_LastTick;
            public string Status=>m_Clip+"/"+m_Clips.Count+" clips; "+m_Captured+" native frames; "+m_Output;
            public Session(string[] visuals,string output,int color,float pixelsPerUnit,string onlyGroup,float viewport)
            {
                m_Output=output;m_Color=color;m_Viewport=viewport;m_Pixels=Mathf.RoundToInt(m_Viewport*pixelsPerUnit);
                m_Original=SceneManager.GetActiveScene();ResourceApi.Initialize();
                m_Data=new CrownVerificationDataScope();
                try
                {
                    var requested=new HashSet<string>(visuals,StringComparer.Ordinal);
                    m_Clips=AssetDatabase.FindAssets("t:CrownAnimationData",new[]{CrownAnimationResolutionAssets.AnimationFolder.TrimEnd('/')})
                        .Select(g=>AssetDatabase.LoadAssetAtPath<CrownAnimationData>(AssetDatabase.GUIDToAssetPath(g)))
                        .Where(c=>requested.Contains(c.VisualId) && (c.Kind<=CrownAnimationKind.Move || c.Kind==CrownAnimationKind.SkillAction) && (onlyGroup==null || c.GroupId==onlyGroup))
                        .OrderBy(c=>c.VisualId,StringComparer.Ordinal).ThenBy(c=>c.Kind==CrownAnimationKind.Idle?0:1).ThenBy(c=>c.Id,StringComparer.Ordinal).ToList();
                    if(m_Clips.Count==0)throw new InvalidOperationException("No authored unit animations found.");
                    Directory.CreateDirectory(output);
                    m_Scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
                    SceneManager.SetActiveScene(m_Scene);m_Ui=UiApi.EditorOperation.BeginPreloadedViewValidationScope();
                    m_Engine=UnityEngine.Object.FindObjectOfType<HighLevelWarGameEngine>(true);
                    if(m_Engine!=null){m_PreviousUnitMaterial=m_Engine.UnitColorMaterial;m_Engine.UnitColorMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_UnitDye.mat");}
                    m_Camera=new GameObject("Native animation review camera",typeof(Camera)).GetComponent<Camera>();
                    m_Camera.orthographic=true;m_Camera.orthographicSize=m_Viewport*.5f;m_Camera.transform.position=new Vector3(0,20,-10);
                    m_Camera.clearFlags=CameraClearFlags.SolidColor;m_Camera.backgroundColor=new Color(.10f,.13f,.16f,1);m_Camera.cullingMask=1<<30;m_Camera.allowHDR=false;
                    new GameObject("Review light",typeof(Light));
                    var canvas=new GameObject("Native animation review canvas",typeof(Canvas)).GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=m_Camera;
                    canvas.gameObject.layer=30;
                    var ground=new GameObject("Ground baseline",typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
                    ground.transform.SetParent(canvas.transform,false);ground.gameObject.layer=30;
                    ground.rectTransform.sizeDelta=new Vector2(m_Viewport,.5f);ground.rectTransform.anchoredPosition=new Vector2(0,-19);
                    ground.color=new Color(.4f,.48f,.5f,.8f);
                    var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownUnit.prefab").GetComponent<CrownUnitView>();
                    m_Controller=(CrownUnitController)UiApi.OpenUiController(source,UiApi.GetUiControllerTypeId(source),canvas.transform,true);m_Controller.Show();
                    var root=m_Controller.gameObject;
                    root.transform.SetParent(canvas.transform,false);root.transform.localScale=Vector3.one;
                    foreach(var child in root.GetComponentsInChildren<Transform>(true))child.gameObject.layer=30;
                    m_View=root.GetComponentInChildren<CrownUnitView>(true);m_Controller.Bind();m_Controller.UnitStatus(null,false);
                    m_View.OverlayLayer.gameObject.SetActive(false);m_View.OcclusionLayer.gameObject.SetActive(false);m_View.GroundLayer.gameObject.SetActive(false);
                    m_Neutral=m_Color==0?new Material(Shader.Find("Sprites/Default")):
                        new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_UnitDye.mat"));
                    if(m_Color!=0)m_Neutral.SetColor("_TeamColor",CrownPlayerColors.Color(m_Color));
                    m_Target=new RenderTexture(m_Pixels,m_Pixels,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);m_Target.Create();m_Camera.targetTexture=m_Target;
                    m_Readback=new Texture2D(m_Pixels,m_Pixels,TextureFormat.RGBA32,false,true);
                    SceneManager.SetActiveScene(m_Original);m_LastTick=EditorApplication.timeSinceStartup;
                m_Log.Add("Native controller preview; common camera viewport="+m_Viewport+", center=(0,20), pixels/map-unit="+pixelsPerUnit+", color="+color+"; no per-frame fitting/scaling.");
                }
                catch{Dispose();throw;}
            }
            public bool Update()
            {
                if(m_Clip>=m_Clips.Count)return true;
                double now=EditorApplication.timeSinceStartup;
                float delta=(float)(now-m_LastTick);m_LastTick=now;
                return Advance(delta);
            }
            public bool Advance(float delta)
            {
                if(m_Clip>=m_Clips.Count)return true;
                var clip=m_Clips[m_Clip];clip.Validate();
                // Keep even the shortest authored frame observable when the Editor is busy.
                float maximumDelta=Mathf.Min(.035f,clip.Sequence.Frames.Min(f=>f.Seconds)*.9f);
                delta=Mathf.Clamp(delta,0,maximumDelta);
                int frame=clip.FrameAt(Mathf.Min(m_Time,Mathf.Max(0,clip.Duration-.00001f)));
                if(frame!=m_LastFrame)
                {
                    if(frame!=m_LastFrame+1)throw new InvalidOperationException("Preview skipped a frame in "+clip.Id);
                    Capture(clip,frame,false);Capture(clip,frame,true);m_LastFrame=frame;m_Captured+=2;
                }
                m_Time+=delta;
                if(m_Time<clip.Duration)return false;
                if(m_Frames.Count!=clip.Frames.Length*2)throw new InvalidOperationException("Incomplete native capture: "+clip.Id);
                WriteSheet(clip);m_Frames.Clear();m_Clip++;m_LastFrame=-1;m_Time=0;
                File.WriteAllLines(Path.Combine(m_Output,"native-playback-sampling.log"),m_Log);
                return m_Clip>=m_Clips.Count;
            }
            public string CaptureEffect(string effectId,float[] seconds,float opacity)
            {
                if(seconds==null || seconds.Length==0)throw new ArgumentException("Effect sample times required");
                var effect=DataApi.GetData<CrownAnimationData>(effectId)??throw new ArgumentException("Missing effect "+effectId);
                if(effect.Kind!=CrownAnimationKind.Impact)throw new ArgumentException("An independent effect is required");
                effect.Validate();var body=m_Clips[0];body.Validate();
                for(int i=0;i<seconds.Length;i++)
                {
                    if(float.IsNaN(seconds[i]) || float.IsInfinity(seconds[i]) || seconds[i]<0)throw new ArgumentException("Invalid effect sample time");
                    Capture(body,0,false,effect,seconds[i],"sample-"+i+"-right",opacity);
                    Capture(body,0,true,effect,seconds[i],"sample-"+i+"-left",opacity);
                }
                WriteSheet(body);File.WriteAllLines(Path.Combine(m_Output,"native-effect-sampling.log"),m_Log);
                string result="complete: "+seconds.Length+" effect samples, both facings; body="+body.Id+"; effect="+effect.Id;
                File.WriteAllText(Path.Combine(m_Output,"native-effect-completion.txt"),result);return result;
            }
            private void Capture(CrownAnimationData clip,int index,bool left,CrownAnimationData effect=null,float effectSeconds=0,string sampleName=null,float effectOpacity=1)
            {
                var frame=clip.Frames[index];
                var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(CrownAnimationResolutionAssets.RuntimePath(frame.SpriteKey));
                if(sprite==null)throw new InvalidOperationException("Missing runtime sprite "+frame.SpriteKey);
                var layout=DataApi.GetData<CrownPresentationData>().Units.Find(u=>u.UnitId==clip.VisualId);
                if(layout==null)throw new InvalidOperationException("Missing native layout "+clip.VisualId);
                m_Controller.SetPoseLayout(layout);m_Controller.Paint(sprite,m_Color);m_Controller.Animate(Vector2.zero,1,"",0);m_Controller.Pose(sprite,frame,left);
                if(effect!=null)
                {
                    m_View.OverlayLayer.gameObject.SetActive(true);
                    int effectFrame=effect.FrameAt(effectSeconds);
                    var effectSprite=effectSeconds<effect.Duration?AssetDatabase.LoadAssetAtPath<Sprite>(CrownAnimationResolutionAssets.RuntimePath(effect.Frames[effectFrame].SpriteKey)):null;
                    m_Controller.AnimationEffect(effectSprite,effect,effectSeconds,effectOpacity);
                    if(effectSprite!=null && !m_View.Effect.gameObject.activeInHierarchy)throw new InvalidOperationException("Effect review layer is hidden");
                    m_Log.Add("effect="+effect.Id+" time="+effectSeconds+" frame="+effectFrame+" y="+m_View.Effect.rectTransform.anchoredPosition.y+" alpha="+m_View.Effect.color.a+" active="+m_View.Effect.enabled);
                }
                if(m_Color!=0)m_Neutral.SetFloat("_SourceProfile",CrownPlayerColors.SourceProfile(sprite.name));
                m_View.Unit.material=m_Neutral;
                m_View.HitFlash.enabled=false;Canvas.ForceUpdateCanvases();UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();m_Camera.Render();
                var previous=RenderTexture.active;
                try{RenderTexture.active=m_Target;m_Readback.ReadPixels(new Rect(0,0,m_Pixels,m_Pixels),0,0);m_Readback.Apply();}
                finally{RenderTexture.active=previous;}
                var pixels=m_Readback.GetPixels32();m_Frames.Add(pixels);
                string folder=Path.Combine(m_Output,clip.Id);Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder,(sampleName??("frame-"+(index+1).ToString("00")+(left?"-left":"-right")))+".png"),m_Readback.EncodeToPNG());
                m_Log.Add(DateTime.UtcNow.ToString("O")+" clip="+clip.Id+" logical-time="+m_Time+" frame="+index+" left="+left+" key="+frame.SpriteKey+" scale="+frame.Scale+" offset="+frame.Offset+" events="+string.Join(",",clip.Events.Where(e=>e.Frame==index).Select(e=>e.TaskKey)));
            }
            private void WriteSheet(CrownAnimationData clip)
            {
                int columns=Math.Min(4,m_Frames.Count),rows=(m_Frames.Count+columns-1)/columns;
                var sheet=new Texture2D(m_Pixels*columns,m_Pixels*rows,TextureFormat.RGBA32,false,true);
                try
                {
                    var background=Enumerable.Repeat((Color32)m_Camera.backgroundColor,sheet.width*sheet.height).ToArray();sheet.SetPixels32(background);
                    for(int i=0;i<m_Frames.Count;i++)sheet.SetPixels32(i%columns*m_Pixels,(rows-1-i/columns)*m_Pixels,m_Pixels,m_Pixels,m_Frames[i]);
                    sheet.Apply();File.WriteAllBytes(Path.Combine(m_Output,clip.Id+"-native-frames.png"),sheet.EncodeToPNG());
                }
                finally{UnityEngine.Object.DestroyImmediate(sheet);}
            }
            public void Dispose()
            {
                if(m_Controller!=null){m_Controller.Close();m_Controller.Destroy();m_Controller=null;m_View=null;}
                if(m_Engine!=null)m_Engine.UnitColorMaterial=m_PreviousUnitMaterial;
                if(m_Camera!=null)m_Camera.targetTexture=null;
                if(m_Readback!=null)UnityEngine.Object.DestroyImmediate(m_Readback);
                if(m_Target!=null){m_Target.Release();UnityEngine.Object.DestroyImmediate(m_Target);}
                if(m_Neutral!=null)UnityEngine.Object.DestroyImmediate(m_Neutral);
                if(m_Original.IsValid() && m_Original.isLoaded)SceneManager.SetActiveScene(m_Original);
                if(m_Scene.IsValid() && m_Scene.isLoaded)EditorSceneManager.CloseScene(m_Scene,true);
                m_Ui?.Dispose();m_Ui=null;m_Data?.Dispose();
            }
        }
    }
}
