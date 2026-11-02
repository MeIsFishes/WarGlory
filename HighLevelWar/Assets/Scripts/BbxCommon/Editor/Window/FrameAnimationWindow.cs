#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace BbxCommon.Editor
{
    public interface IFrameAnimationPreviewExtension : IDisposable
    {
        bool CanPreview(FrameAnimationAsset asset);
        bool Draw(Rect area, FrameAnimationAsset asset, FrameAnimationRuntime runtime, float seconds);
    }

    /// <summary>A single view transform for every frame, including authored scale and motion.</summary>
    internal readonly struct FrameAnimationPreviewLayout
    {
        internal readonly float Scale;
        internal readonly Vector2 Origin;

        internal FrameAnimationPreviewLayout(Rect area, Rect bounds, float zoom, Vector2 pan)
        {
            Scale = Mathf.Min(Mathf.Max(1, area.width - 24) / Mathf.Max(.0001f, bounds.width),
                Mathf.Max(1, area.height - 24) / Mathf.Max(.0001f, bounds.height)) * zoom;
            Origin = area.center + pan - bounds.center * Scale;
        }

        internal Rect Transform(Rect frame) => new(Origin + frame.position * Scale, frame.size * Scale);

        internal static Rect FrameBounds(Vector2 spriteSize, FrameAnimationFrame frame)
        {
            var size = spriteSize * frame.Scale;
            var center = frame.Offset + frame.GroundMotion;
            center.y = -center.y;
            return new Rect(center - size * .5f, size);
        }

        internal static Rect Bounds(FrameAnimationRuntime runtime)
        {
            Rect bounds = default;
            bool found = false;
            for (int i = 0; i < runtime.FrameCount; i++)
            {
                var sprite = runtime.SpriteAt(i);
                if (sprite == null) continue;
                var frame = FrameBounds(sprite.rect.size, runtime.Sequence.Frames[i]);
                bounds = found ? Rect.MinMaxRect(Mathf.Min(bounds.xMin, frame.xMin), Mathf.Min(bounds.yMin, frame.yMin),
                    Mathf.Max(bounds.xMax, frame.xMax), Mathf.Max(bounds.yMax, frame.yMax)) : frame;
                found = true;
            }
            return found ? bounds : new Rect(-.5f, -.5f, 1, 1);
        }
    }

    public sealed class FrameAnimationWindow : EditorWindow
    {
        private sealed class Entry
        {
            internal string Key, Id, Path, Source;
            internal FrameAnimationAsset Asset;
            internal GUIContent Label;
            internal string SearchText;
        }
        private readonly List<Entry> entries = new();
        private readonly List<IFrameAnimationPreviewExtension> extensions = new();
        private string search = "", error;
        private Vector2 listScroll, detailScroll;
        private Entry selected;
        private AnimationLease lease;
        private CancellationTokenSource cancellation;
        private int requestVersion;
        private bool playing, loop = true, showOrigin = true;
        private float seconds, speed = 1, zoom = 1;
        private Vector2 pan;
        private Rect previewBounds;
        private double previous;
        private long budget;
        private bool loading;
        private GUIStyle rowStyle;

        [MenuItem("BbxCommon/Frame Animation")]
        public static void Open() => GetWindow<FrameAnimationWindow>("Frame Animation").Show();

        private void OnEnable()
        {
            minSize = new Vector2(760, 420); previous = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
            EditorApplication.projectChanged += ProjectChanged;
            EditorApplication.playModeStateChanged += PlayModeChanged;
            AssemblyReloadEvents.beforeAssemblyReload += Release;
            foreach (var type in TypeCache.GetTypesDerivedFrom<IFrameAnimationPreviewExtension>())
                if (!type.IsAbstract && !type.IsInterface)
                    extensions.Add((IFrameAnimationPreviewExtension)Activator.CreateInstance(type));
            if(!EditorApplication.isPlayingOrWillChangePlaymode)RefreshEntries();
        }
        private void OnDisable()
        {
            EditorApplication.update -= Tick; EditorApplication.projectChanged -= ProjectChanged;
            EditorApplication.playModeStateChanged -= PlayModeChanged; AssemblyReloadEvents.beforeAssemblyReload -= Release;
            Release(); foreach (var extension in extensions) extension.Dispose(); extensions.Clear();
        }
        private void ProjectChanged()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            string key=selected?.Key;
            Release(); selected=null;ResourceApi.EditorOperation.RefreshResourcesIndex(); RefreshEntries();
            if(key!=null){var entry=entries.Find(e=>e.Key==key);if(entry!=null)Select(entry);}
        }
        private void PlayModeChanged(PlayModeStateChange state)
        {
            Release();selected=null;
            if(state==PlayModeStateChange.EnteredEditMode)RefreshEntries();
            Repaint();
        }
        private void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            if (playing && lease != null)
            {
                seconds += (float)(now - previous) * speed;
                if (seconds >= lease.Runtime.Duration)
                {
                    if (loop) seconds = Mathf.Repeat(seconds, lease.Runtime.Duration);
                    else { seconds = lease.Runtime.Duration; playing = false; }
                }
                Repaint();
            }
            previous = now;
        }

        private void RefreshEntries()
        {
            ResourceApi.Initialize(); entries.Clear();
            foreach (string guid in AssetDatabase.FindAssets("t:FrameAnimationAsset", new[] { "Assets/Resources" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.IndexOf("/Editor/", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                var asset = AssetDatabase.LoadAssetAtPath<FrameAnimationAsset>(path);
                if (asset == null) continue;
                var sources = ResourceApi.GetAllFile(asset.ResourceKey);
                entries.Add(new Entry { Key = asset.ResourceKey, Id = asset.Id, Asset = asset, Path = path,
                    Source = sources == null || sources.Count == 0 ? "Resources" : sources[0].FileSource + ": " + sources[0].Path });
            }
            if (Directory.Exists("Mods"))
                foreach (string path in Directory.EnumerateFiles("Mods", "*.json", SearchOption.AllDirectories))
                {
                    try
                    {
                        string text = File.ReadAllText(path);
                        if (text.IndexOf("BbxCommon.FrameAnimation", StringComparison.Ordinal) < 0) continue;
                        var doc = JsonUtility.FromJson<FrameAnimationDocument>(text); doc.Validate();
                        string key = System.IO.Path.GetFileNameWithoutExtension(path);
                        var indexed=ResourceApi.GetAllFile(key);bool present=false;
                        if(indexed!=null)foreach(var source in indexed)
                            if(source.FileSource==Internal.ResourceManager.EFileSource.Directory &&
                                string.Equals(System.IO.Path.GetFullPath(source.Path),System.IO.Path.GetFullPath(path),StringComparison.OrdinalIgnoreCase)){present=true;break;}
                        if(!present)continue;
                        if(entries.Exists(e=>e.Key==key))continue;
                        entries.Add(new Entry { Key = key, Id = doc.Id, Path = path, Source = "Directory: " + path });
                    }
                    catch (Exception exception) { Debug.LogWarning("Animation preview index: " + path + ": " + exception.Message); }
                }
            entries.Sort((a, b) => string.Compare(a.Key, b.Key, StringComparison.OrdinalIgnoreCase));
            foreach(var entry in entries)
            {
                entry.Label=new GUIContent(string.IsNullOrEmpty(entry.Id)?entry.Key:entry.Id,entry.Key+"\n"+entry.Path);
                entry.SearchText=entry.Key+" "+entry.Id+" "+entry.Path;
            }
            budget = ResourceApi.GetAnimationCacheStats().BudgetBytes;
            Repaint();
        }

        private void Release()
        {
            requestVersion++; cancellation?.Cancel(); cancellation?.Dispose(); cancellation = null;
            foreach (var extension in extensions) extension.Dispose();
            lease?.Dispose(); lease = null; playing = loading = false; seconds = 0;
            previewBounds = default;
        }
        private void Select(Entry entry)
        {
            Release(); selected = entry; error = null; loading = true; ResetView();
            cancellation = new CancellationTokenSource();
            Load(entry, ++requestVersion, cancellation.Token).Forget();
        }
        private async UniTaskVoid Load(Entry entry, int version, CancellationToken token)
        {
            try
            {
                var acquired = await ResourceApi.AcquireAnimationAsync(entry.Key, token);
                if (version != requestVersion || this == null || token.IsCancellationRequested) { acquired.Dispose(); return; }
                lease = acquired; previewBounds = FrameAnimationPreviewLayout.Bounds(acquired.Runtime);
                loading = false; Repaint();
            }
            catch (OperationCanceledException) { }
            catch (Exception exception)
            { if (version == requestVersion && this != null) { error = exception.Message; loading = false; Repaint(); } }
        }

        private void OnGUI()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)
            {EditorGUILayout.HelpBox("Animation preview is available in Edit Mode.",MessageType.Info);return;}
            rowStyle??=new GUIStyle(EditorStyles.miniButton){alignment=TextAnchor.MiddleLeft,clipping=TextClipping.Clip};
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                search = GUILayout.TextField(search, EditorStyles.toolbarSearchField);
                if (GUILayout.Button("Refresh", EditorStyles.toolbarButton, GUILayout.Width(60))) ProjectChanged();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(265)))
                {
                    listScroll = EditorGUILayout.BeginScrollView(listScroll,false,true,GUILayout.Width(265));
                    foreach (var entry in entries)
                        if (Matches(entry))
                        {
                            bool active = selected == entry;
                            if (GUILayout.Toggle(active, entry.Label,rowStyle,GUILayout.Width(245),GUILayout.Height(22)) && !active) Select(entry);
                        }
                    EditorGUILayout.EndScrollView();
                    EditorGUILayout.LabelField(entries.Count + " indexed animations");
                }
                using (new EditorGUILayout.VerticalScope())
                {
                    detailScroll = EditorGUILayout.BeginScrollView(detailScroll);
                    DrawSelection(); DrawCache();
                    EditorGUILayout.EndScrollView();
                }
            }
        }
        private bool Matches(Entry entry) => string.IsNullOrWhiteSpace(search) ||
            entry.SearchText.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;

        private void DrawSelection()
        {
            if (selected == null) { EditorGUILayout.HelpBox("Search and select an animation. Preview does not execute event Tasks.", MessageType.Info); return; }
            EditorGUILayout.LabelField(selected.Key, EditorStyles.boldLabel);
            EditorGUILayout.LabelField("ID", selected.Id);
            EditorGUILayout.LabelField("Effective source", selected.Source, EditorStyles.wordWrappedLabel);
            var sources = ResourceApi.GetAllFile(selected.Key);
            if (sources != null && sources.Count > 1)
            {
                EditorGUILayout.HelpBox("Resources with the same key are loaded by index priority.", MessageType.Info);
                foreach (var source in sources) EditorGUILayout.LabelField(source.FileSource + ": " + source.Path, EditorStyles.miniLabel);
            }
            if (selected.Asset != null && GUILayout.Button("Locate Asset")) EditorGUIUtility.PingObject(selected.Asset);
            if (loading) { EditorGUILayout.HelpBox("Preparing animation resources...", MessageType.Info); return; }
            if (!string.IsNullOrEmpty(error)) { EditorGUILayout.HelpBox(error, MessageType.Error); return; }
            if (lease == null) return;
            var runtime = lease.Runtime;
            EditorGUILayout.LabelField("Loaded source", runtime.Source, EditorStyles.wordWrappedMiniLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(playing ? "Pause" : "Play")) { playing = !playing; previous = EditorApplication.timeSinceStartup; }
                if (GUILayout.Button("Stop")) { playing = false; seconds = 0; }
                if (GUILayout.Button("Previous Frame")) Step(-1);
                if (GUILayout.Button("Next Frame")) Step(1);
                loop = GUILayout.Toggle(loop, "Loop");
            }
            speed = EditorGUILayout.Slider("Speed", speed, .1f, 3);
            seconds = EditorGUILayout.Slider("Time", seconds, 0, runtime.Duration);
            zoom = EditorGUILayout.Slider("Zoom", zoom, .1f, 3);
            showOrigin = EditorGUILayout.Toggle("Show Origin", showOrigin);
            int frameIndex = runtime.FrameAt(seconds);
            EditorGUILayout.LabelField($"Frame {frameIndex + 1}/{runtime.FrameCount} (index {frameIndex})  {seconds:F3}/{runtime.Duration:F3} s");
            Rect area = GUILayoutUtility.GetRect(260, Mathf.Clamp(position.height * .5f, 180, 600), GUILayout.ExpandWidth(true));
            var pointer=Event.current;
            if(area.Contains(pointer.mousePosition) && pointer.type==EventType.MouseDrag && pointer.button==0)
            {pan+=pointer.delta;pointer.Use();Repaint();}
            bool drawn = false;
            foreach (var extension in extensions)
                if (extension.CanPreview(selected.Asset))
                {
                    GUI.BeginGroup(area);
                    try
                    {
                        var size=area.size*zoom;
                        drawn=extension.Draw(new Rect((area.size-size)*.5f+pan,size),selected.Asset,runtime,seconds);
                    }
                    catch(Exception exception){error=exception.Message;extension.Dispose();EditorGUI.HelpBox(new Rect(Vector2.zero,area.size),error,MessageType.Error);drawn=true;}
                    finally{GUI.EndGroup();}
                    break;
                }
            if (!drawn) DrawFrame(area, runtime, frameIndex);
            EditorGUILayout.LabelField("Frame Events (display only)", EditorStyles.boldLabel);
            foreach (var evt in runtime.Sequence.Events)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Frame " + evt.Frame, GUILayout.Width(75))) { playing = false; seconds = runtime.Sequence.TimeAt(evt.Frame); }
                    EditorGUILayout.LabelField(evt.TaskKey);
                }
                EditorGUILayout.SelectableLabel(evt.Parameters ?? "", EditorStyles.wordWrappedLabel, GUILayout.Height(32));
                foreach (var pool in evt.RandomStrings)
                    EditorGUILayout.LabelField(pool.Key + " ∈ " + string.Join(", ", pool.Values ?? Array.Empty<string>()), EditorStyles.wordWrappedMiniLabel);
            }
        }

        private void Step(int delta)
        {
            playing = false; var runtime = lease.Runtime;
            seconds = runtime.Sequence.TimeAt(Mathf.Clamp(runtime.FrameAt(seconds) + delta, 0, runtime.FrameCount - 1));
        }
        private void ResetView() { zoom = 1; pan = Vector2.zero; Repaint(); }

        private void DrawFrame(Rect area, FrameAnimationRuntime runtime, int index)
        {
            GUI.Box(area, GUIContent.none);
            for(float y=area.y;y<area.yMax;y+=24)
                for(float x=area.x;x<area.xMax;x+=24)
                    EditorGUI.DrawRect(new Rect(x,y,Mathf.Min(24,area.xMax-x),Mathf.Min(24,area.yMax-y)),
                        ((int)((x-area.x)/24)+(int)((y-area.y)/24))%2==0?new Color(.18f,.18f,.18f):new Color(.24f,.24f,.24f));
            var sprite = runtime.SpriteAt(index); var frame = runtime.Sequence.Frames[index];
            if (sprite == null) return;
            var layout = new FrameAnimationPreviewLayout(area, previewBounds, zoom, pan);
            Rect image = layout.Transform(FrameAnimationPreviewLayout.FrameBounds(sprite.rect.size, frame));
            var uv = frame.SourceUv; var region = sprite.textureRect;
            uv = new Rect((region.x + uv.x * region.width) / sprite.texture.width, (region.y + uv.y * region.height) / sprite.texture.height,
                uv.width * region.width / sprite.texture.width, uv.height * region.height / sprite.texture.height);
            GUI.BeginGroup(area);
            image.position -= area.position;
            GUI.DrawTextureWithTexCoords(image, sprite.texture, uv, true);
            if (showOrigin)
            {
                var origin = layout.Origin - area.position;
                EditorGUI.DrawRect(new Rect(origin.x - 12, origin.y, 24, 1), Color.gray);
                EditorGUI.DrawRect(new Rect(origin.x, origin.y - 12, 1, 24), Color.gray);
            }
            GUI.EndGroup();
        }
        private void DrawCache()
        {
            var stats = ResourceApi.GetAnimationCacheStats();
            EditorGUILayout.Space(); EditorGUILayout.LabelField("Animation Cache (soft visual budget)", EditorStyles.boldLabel);
            long next = EditorGUILayout.LongField("Budget / MiB", budget / (1024 * 1024));
            if (next >= 0 && next != budget / (1024 * 1024))
            {
                budget = Math.Min(next, long.MaxValue / (1024 * 1024)) * 1024 * 1024;
                var settings = ScriptableObject.CreateInstance<FrameAnimationCacheSettings>();
                settings.BudgetBytes = budget; ResourceApi.ConfigureAnimationCache(settings); DestroyImmediate(settings);
            }
            EditorGUILayout.LabelField($"Used {stats.UsedBytes / 1048576f:F1} MiB; external {stats.ExternalBytes / 1048576f:F1} MiB; pending release {stats.PendingReleaseBytes / 1048576f:F1} MiB");
            EditorGUILayout.LabelField($"Active {stats.ActiveAnimations} / idle {stats.IdleAnimations}; hits {stats.Hits} / loads {stats.Loads} / evictions {stats.Evictions}");
            if (stats.OverBudget) EditorGUILayout.HelpBox("Soft budget exceeded. Active, visible and externally shared resources are retained.", MessageType.Info);
            if (GUILayout.Button("Release Idle Animation Cache")) ResourceApi.TrimUnusedAnimations(true);
        }
    }
}
#endif
