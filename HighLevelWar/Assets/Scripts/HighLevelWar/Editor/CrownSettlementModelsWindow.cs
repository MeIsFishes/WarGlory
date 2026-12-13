using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    /// <summary>Read-only faction/settlement browser of the authored layout and construction routes.</summary>
    public sealed class CrownSettlementModelsWindow : EditorWindow
    {
        internal sealed class ModelEntry
        {
            public CrownSettlementLayoutCsvData Layout;
            public CrownBuildingTemplate Model;
            public CrownWholeSettlementAppearance Appearance;
            public string Group, GroupName, FactionName, Name, DirectionName;
            public bool HasDirections, Unoccupied;
            public Sprite Sprite;
            public BuildEntry[] Builds;
            public string[] BuildNames;
            public Texture2D Thumbnail;
            public string ThumbnailError;
        }

        internal sealed class BuildEntry
        {
            public string Name;
            public CrownAnimationData Clip;
            public CrownSettlementTransitionCsvData Transition;
            public Sprite Source, Target;
            public CrownWholeSettlementAppearance SourceAppearance, Appearance;
            public float Duration => Transition == null ? Clip.Duration : CrownSettlementPresentation.TransitionSeconds;
        }

        private sealed class Page
        {
            public string Group;
            public ModelEntry Model;
            public ModelEntry[] Directions = Array.Empty<ModelEntry>();
            public GUIContent[] DirectionLabels = Array.Empty<GUIContent>();
            public Vector2 Scroll;
        }

        private readonly List<ModelEntry> entries = new();
        private readonly Stack<Page> history = new();
        private readonly Queue<ModelEntry> thumbnails = new();
        private static readonly string[] Modes = { "按阵营查看", "按据点查看" };
        private readonly Dictionary<CrownFaction, string> factionNames = new();
        private Page page = new();
        private CrownSettlementModelPreview preview;
        private FrameAnimationResourceScope resources;
        private ModelEntry[] visible = Array.Empty<ModelEntry>();
        private string[] groups = Array.Empty<string>(), groupNames = Array.Empty<string>();
        private string search = "", error;
        private int mode, buildIndex;
        private bool playing, loop = true, loading;
        private float seconds, speed = 1;
        private double previous;
        private Vector2 listScroll;
        private GUIStyle groupButtonStyle, directionButtonStyle;
        private const float CardWidth = 232, CardHeight = 280;

        [MenuItem("Crown/据点模型预览")]
        public static void Open()
        {
            bool open = HasOpenInstances<CrownSettlementModelsWindow>();
            var window = GetWindow<CrownSettlementModelsWindow>("据点模型预览");
            if (!open) window.position = new Rect(window.position.position, new Vector2(1280, 800));
            window.Show();
        }

        private void OnEnable()
        {
            groupButtonStyle = directionButtonStyle = null;
            minSize = new Vector2(800, 520);
            previous = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += PlayModeChanged;
            AssemblyReloadEvents.beforeAssemblyReload += Release;
            Reload();
        }

        private void OnDisable()
        {
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= PlayModeChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= Release;
            Release();
        }

        private void PlayModeChanged(PlayModeStateChange state)
        {
            Release();
            if (state == PlayModeStateChange.EnteredEditMode) Reload();
            Repaint();
        }

        private void ReleasePlayback()
        {
            playing = loading = false;
            seconds = 0;
            // Clear the view's retained frame before returning animation leases.
            preview?.Dispose(); preview = null;
            resources?.Dispose(); resources = null;
        }

        private void Release()
        {
            ReleasePlayback();
            foreach (var entry in entries)
                if (entry.Thumbnail != null) DestroyImmediate(entry.Thumbnail);
            thumbnails.Clear(); entries.Clear(); visible = Array.Empty<ModelEntry>();
        }

        private void Reload()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Release(); history.Clear(); page = new Page(); error = null;
            string language = LocApi.GetCurrentLanguage(); var loader = LocApi.LoadCsvByNameFunction;
            try
            {
                ResourceApi.Initialize();
                using var data = new CrownVerificationDataScope();
                if (LocApi.GetLanguageList().Count == 0)
                    new LocLanguageCsvData().ReadFromString("LocLanguageList", File.ReadAllText("Assets/Resources/Crown/Localization/LocLanguageList.csv"));
                LocApi.LoadCsvByNameFunction = ResourceApi.LoadLocKeyTable;
                var templates = DataApi.GetEnumerator<CrownSettlementTemplateCsvData>().ToArray();
                var catalog = DataApi.GetData<CrownMapCatalogData>();
                var layouts = DataApi.GetEnumerator<CrownSettlementLayoutCsvData>().OrderBy(l => l.MapId == "*" ? 0 : 1).ToArray();
                var nameKeys = layouts.Select(l => catalog.Template(l.TemplateId)).Where(m => m != null)
                    .Select(m => m.Name).Concat(templates.Select(t => t.DisplayName)).Distinct().ToArray();
                LocApi.SetCurrentLanguage("en_US");
                var english = nameKeys.ToDictionary(k => k, LocApi.GetLocText);
                LocApi.SetCurrentLanguage("zh_CN");
                string Bilingual(string key, string fallbackKey = null)
                {
                    string chinese = LocApi.GetLocText(key), translated = english[key];
                    if (translated == key && fallbackKey != null) translated = english[fallbackKey];
                    if (translated == key)
                    {
                        string equivalent = nameKeys.FirstOrDefault(k => LocApi.GetLocText(k) == chinese && english[k] != k);
                        if (equivalent != null) translated = english[equivalent];
                    }
                    return chinese == translated ? chinese : chinese + "\n" + translated;
                }
                factionNames.Clear();
                foreach (var faction in DataApi.GetEnumerator<CrownFactionCsvData>()) factionNames.Add(faction.Id, faction.DisplayName);
                var transitions = DataApi.GetEnumerator<CrownSettlementTransitionCsvData>()
                    .Where(t => t.Kind == ECrownSettlementTransitionKind.Build).OrderBy(t => t.Id, StringComparer.Ordinal).ToArray();
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (var layout in layouts)
                {
                    // Identical map overrides have one card; genuinely different map layouts remain visible.
                    if (!seen.Add(layout.TemplateId + "|" + layout.JsonKey)) continue;
                    var model = catalog.Template(layout.TemplateId);
                    if (model == null) continue;
                    var owner = templates.FirstOrDefault(t => t.AllowsModel(model.Id));
                    var family = templates.FirstOrDefault(t => t.VariantModelIds.Length > 0 && t.AllowsModel(model.Id));
                    string name = Bilingual(model.Name, owner?.DisplayName);
                    foreach (var appearance in layout.Document.Models.Concat(layout.Document.UnoccupiedModels
                                 .Where(a => !model.Headquarters && (a.TemplateId == model.Id || a.TemplateId == "*"))))
                    {
                        bool unoccupied = Array.IndexOf(layout.Document.UnoccupiedModels, appearance) >= 0;
                        if (model.Headquarters && (appearance.Faction != model.Faction || appearance.State != "tier-" + model.Tier)) continue;
                        var entry = new ModelEntry
                        {
                            Layout = layout, Model = model, Appearance = appearance,
                            Group = model.Headquarters ? "headquarters" : family == null ? model.Id + "|" + layout.JsonKey : family.Id + "|" + layout.MapId,
                            GroupName = model.Headquarters ? "大本营（全部等级）\nHeadquarters" :
                                (family == null ? name : Bilingual(family.DisplayName)) + (layout.MapId == "*" ? "" : " · " + layout.MapId),
                            FactionName = unoccupied ? "中立 / Unoccupied" : factionNames[appearance.Faction],
                            Name = name + "\n" + (unoccupied ? "未占领 / Neutral" : StateName(appearance.State)) +
                                (string.IsNullOrEmpty(appearance.TerrainState) ? "" : " · " + appearance.TerrainState),
                            DirectionName = name, HasDirections = family != null, Unoccupied = unoccupied,
                            Sprite = ResourceApi.LoadSprite(appearance.ModelSpriteKey)
                        };
                        entry.Builds = unoccupied ? Array.Empty<BuildEntry>() : Builds(entry, transitions);
                        entry.BuildNames = new[] { "完成模型" }.Concat(entry.Builds.Select(b => b.Name)).ToArray();
                        entries.Add(entry);
                    }
                }
            }
            catch (Exception exception) { error = exception.Message; }
            finally { LocApi.SetCurrentLanguage(language); LocApi.LoadCsvByNameFunction = loader; }
            SetGroups(); Repaint();
        }

        private static string StateName(string state)
        {
            if (state == "empty") return "基础模型";
            if (state.StartsWith("tier-", StringComparison.Ordinal)) return "等级 " + state.Substring(5);
            return string.Join(" + ", state.Split('+').Select(id => LocApi.GetLocText(DataApi.GetData<CrownSettlementVisualCsvData>(id)?.DisplayName ?? id)));
        }

        private static BuildEntry[] Builds(ModelEntry entry, CrownSettlementTransitionCsvData[] transitions)
        {
            var result = new List<BuildEntry>();
            var templates = DataApi.GetEnumerator<CrownSettlementTemplateCsvData>().Where(t => t.AllowsModel(entry.Model.Id)).ToArray();
            Sprite Artwork(CrownSettlementModelCsvData model) => ResourceApi.LoadSprite(
                entry.Layout.Document.Find(entry.Appearance.Faction, CrownWholeSettlementRules.State(model.StageVisualIds), terrainState: entry.Appearance.TerrainState)?.ModelSpriteKey ?? model.ModelSpriteKey);
            if (entry.Model.Headquarters)
            {
                foreach (var appearance in entry.Layout.Document.Models.Where(a => a.Faction == entry.Appearance.Faction && a.TerrainState == entry.Appearance.TerrainState))
                {
                    string id = appearance.ConstructionAnimationId;
                    if (!string.IsNullOrEmpty(id))
                    {
                        var sprite = ResourceApi.LoadSprite(appearance.ModelSpriteKey);
                        result.Add(new BuildEntry { Name = StateName(appearance.State) + " · 升级",
                            Clip = CrownAnimationRules.Presentation(id), Target = sprite, Appearance = appearance });
                    }
                }
            }
            else foreach (var transition in transitions)
            {
                var to = DataApi.GetData<CrownSettlementModelCsvData>(transition.ToModelId);
                if (!templates.Any(t => t.Id == to.TemplateId)) continue;
                string targetState = CrownWholeSettlementRules.State(to.StageVisualIds);
                if (!entry.Layout.Placeholder && !entry.Layout.Document.Models.Any(a => a.Faction == entry.Appearance.Faction && a.State == targetState)) continue;
                var from = DataApi.GetData<CrownSettlementModelCsvData>(transition.FromModelId);
                string sourceState = CrownWholeSettlementRules.State(from.StageVisualIds);
                string action = transition.Kind == ECrownSettlementTransitionKind.Build ? "建造" :
                    transition.Kind == ECrownSettlementTransitionKind.Cancel ? "取消建造" : "拆除";
                result.Add(new BuildEntry { Name = action + " · " + StateName(sourceState) + " → " + StateName(targetState),
                    Transition = transition, Source = Artwork(from), Target = Artwork(to),
                    SourceAppearance = entry.Layout.Document.Find(entry.Appearance.Faction, sourceState, terrainState: entry.Appearance.TerrainState),
                    Appearance = entry.Layout.Document.Find(entry.Appearance.Faction, targetState, terrainState: entry.Appearance.TerrainState) });
            }
            return result.ToArray();
        }

        private void SetGroups()
        {
            if (mode == 0)
            {
                groups = factionNames.Keys.OrderBy(f => (int)f).Select(f => f.ToString()).ToArray();
                groupNames = factionNames.OrderBy(p => (int)p.Key).Select(p => p.Value).ToArray();
                if (entries.Any(e => e.Unoccupied))
                {
                    groups = groups.Concat(new[] { "unoccupied" }).ToArray();
                    groupNames = groupNames.Concat(new[] { "中立 / Unoccupied" }).ToArray();
                }
            }
            else
            {
                var grouped = entries.GroupBy(e => e.Group).OrderBy(g => g.Key == "headquarters" ? 0 : 1)
                    .ThenBy(g => g.First().GroupName, StringComparer.Ordinal).ToArray();
                groups = grouped.Select(g => g.Key).ToArray(); groupNames = grouped.Select(g => g.First().GroupName).ToArray();
            }
            Filter();
        }

        private void Filter()
        {
            visible = entries.Where(e => (page.Group == null || (mode == 0 ? e.Unoccupied ? "unoccupied" : e.Appearance.Faction.ToString() : e.Group) == page.Group) &&
                (string.IsNullOrWhiteSpace(search) || (e.Name + e.GroupName + e.Model.Id + e.FactionName + e.Layout.MapId + e.Appearance.ModelSpriteKey)
                    .IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0))
                .OrderBy(e => mode == 0 && e.Model.Headquarters ? 0 : 1)
                .ThenBy(e => mode == 0 && e.Model.Headquarters ? (int)e.Appearance.Faction : 0)
                .ThenBy(e => mode == 0 && e.Model.Headquarters ? e.Model.Tier : 0)
                .GroupBy(e => (e.HasDirections ? e.Group : e.Model.Id + "|" + e.Layout.JsonKey) +
                    "|" + e.Unoccupied + "|" + e.Appearance.Faction + "|" + e.Appearance.State)
                .Select(g => g.First()).ToArray();
        }

        private void Navigate(string group, ModelEntry model = null)
        {
            history.Push(page); page = new Page { Group = group, Model = model };
            if (model != null && model.HasDirections)
            {
                page.Directions = entries.Where(e => e.Group == model.Group && e.Appearance.Faction == model.Appearance.Faction &&
                    e.Unoccupied == model.Unoccupied && e.Appearance.State == model.Appearance.State && e.Appearance.TerrainState == model.Appearance.TerrainState).ToArray();
                page.DirectionLabels = page.Directions.Select(e => new GUIContent(e.DirectionName, e.Model.Id)).ToArray();
            }
            ReleasePlayback(); buildIndex = 0; error = null; Filter(); Repaint();
        }

        private void SelectDirection(int index)
        {
            ReleasePlayback(); buildIndex = 0; error = null;
            page.Model = page.Directions[index]; Repaint();
        }

        private void Back()
        {
            if (history.Count == 0) return;
            ReleasePlayback(); page = history.Pop(); error = null; Filter(); Repaint();
        }

        private bool Prepare(BuildEntry build)
        {
            resources ??= new FrameAnimationResourceScope();
            var clip = build.Transition?.Kind == ECrownSettlementTransitionKind.Build
                ? CrownAnimationRules.Presentation("Upgrade-Mallet") : build.Clip;
            bool ready = resources.Request(clip);
            loading = !ready;
            return ready;
        }

        private void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            if (!EditorApplication.isPlayingOrWillChangePlaymode && page.Model != null && buildIndex > 0)
            {
                try
                {
                    var build = page.Model.Builds[buildIndex - 1];
                    bool wasLoading = loading;
                    if (Prepare(build) && playing && !wasLoading)
                    {
                        seconds += (float)(now - previous) * speed;
                        if (seconds >= build.Duration)
                        {
                            if (loop && build.Duration > 0) seconds = Mathf.Repeat(seconds, build.Duration);
                            else { seconds = build.Duration; playing = false; }
                        }
                    }
                    if (playing || wasLoading) Repaint();
                }
                catch (Exception exception) { error = exception.Message; playing = loading = false; }
            }
            previous = now;
        }

        private void OnGUI()
        {
            groupButtonStyle ??= new GUIStyle("Button") { wordWrap = true };
            directionButtonStyle ??= new GUIStyle("Button") { wordWrap = true, fixedHeight = 52 };
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                int nextMode = GUILayout.Toolbar(mode, Modes, EditorStyles.toolbarButton, GUILayout.Width(210));
                if (nextMode != mode) { mode = nextMode; ReleasePlayback(); history.Clear(); page = new Page(); error = null; SetGroups(); }
                using (new EditorGUI.DisabledScope(history.Count == 0))
                    if (GUILayout.Button("← 返回上一页", EditorStyles.toolbarButton, GUILayout.Width(110))) Back();
                string next = GUILayout.TextField(search, EditorStyles.toolbarSearchField, GUILayout.MinWidth(100));
                if (next != search) { search = next; Filter(); }
                using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                    if (GUILayout.Button("刷新", EditorStyles.toolbarButton, GUILayout.Width(50))) Reload();
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorGUILayout.HelpBox("请在 Edit Mode 使用据点模型预览。", MessageType.Info); return; }
            if (error != null) EditorGUILayout.HelpBox(error, MessageType.Error);
            using (new EditorGUILayout.HorizontalScope())
            {
                using (var scroll = new EditorGUILayout.ScrollViewScope(listScroll, GUILayout.Width(220)))
                {
                    listScroll = scroll.scrollPosition;
                    EditorGUILayout.LabelField(mode == 0 ? "阵营" : "据点", EditorStyles.boldLabel);
                    for (int i = 0; i < groups.Length; i++)
                        if (GUILayout.Toggle(page.Group == groups[i], groupNames[i], groupButtonStyle, GUILayout.Height(54)) && page.Group != groups[i]) Navigate(groups[i]);
                }
                using (new EditorGUILayout.VerticalScope())
                {
                    if (page.Model == null) DrawOverview(); else DrawDetail();
                }
            }
        }

        private void DrawOverview()
        {
            EditorGUILayout.LabelField(page.Group == null ? "选择左侧分类，或点选下方模型查看详情" : groupNames[Array.IndexOf(groups, page.Group)], EditorStyles.wordWrappedLabel, GUILayout.MinHeight(36));
            using var scroll = new EditorGUILayout.ScrollViewScope(page.Scroll);
            page.Scroll = scroll.scrollPosition;
            if (visible.Length == 0) { EditorGUILayout.HelpBox("没有匹配的据点模型。", MessageType.Info); return; }
            int columns = Mathf.Max(1, Mathf.FloorToInt((position.width - 250) / (CardWidth + 8)));
            int rowCount = Mathf.CeilToInt(visible.Length / (float)columns);
            Rect grid = GUILayoutUtility.GetRect(0, rowCount * (CardHeight + 4), GUILayout.ExpandWidth(true));
            int firstRow = Mathf.Clamp(Mathf.FloorToInt(page.Scroll.y / (CardHeight + 4)), 0, rowCount - 1);
            int lastRow = Mathf.Min(rowCount, firstRow + Mathf.CeilToInt(position.height / (CardHeight + 4)) + 1);
            for (int rowIndex = firstRow; rowIndex < lastRow; rowIndex++)
            {
                int start = rowIndex * columns;
                for (int i = start; i < Math.Min(start + columns, visible.Length); i++)
                {
                    var entry = visible[i];
                    Rect card = new Rect(grid.x + (i - start) * (CardWidth + 8), grid.y + rowIndex * (CardHeight + 4), CardWidth, CardHeight);
                    GUI.Box(card, GUIContent.none, EditorStyles.helpBox);
                    Rect image = new Rect(card.x + 6, card.y + 4, CardWidth - 12, 160);
                    if (Event.current.type == EventType.Repaint)
                    {
                        try
                        {
                            if (entry.Thumbnail == null && entry.ThumbnailError == null)
                            {
                                preview ??= new CrownSettlementModelPreview();
                                var texture = preview.Render(entry, null, 0);
                                entry.Thumbnail = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
                                var prior = RenderTexture.active;
                                try { RenderTexture.active = texture; entry.Thumbnail.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0); entry.Thumbnail.Apply(); }
                                finally { RenderTexture.active = prior; }
                                thumbnails.Enqueue(entry);
                                while (thumbnails.Count > 48)
                                {
                                    var old = thumbnails.Dequeue();
                                    if (old.Thumbnail != null) DestroyImmediate(old.Thumbnail);
                                    old.Thumbnail = null;
                                }
                            }
                            if (entry.Thumbnail != null) GUI.DrawTexture(image, entry.Thumbnail, ScaleMode.ScaleToFit, true);
                        }
                        catch (Exception exception) { entry.ThumbnailError = exception.Message; }
                    }
                    GUI.Label(new Rect(card.x + 6, card.y + 166, CardWidth - 12, 68), new GUIContent(entry.Name, entry.ThumbnailError ?? entry.Appearance.ModelSpriteKey), EditorStyles.wordWrappedLabel);
                    GUI.Label(new Rect(card.x + 6, card.y + 238, CardWidth - 12, 18), entry.ThumbnailError == null ? entry.FactionName : "资源异常（悬停查看）", EditorStyles.miniLabel);
                    if (GUI.Button(new Rect(card.x + 6, card.y + 256, CardWidth - 12, 20), "查看模型与建造动画")) { Navigate(page.Group, entry); GUIUtility.ExitGUI(); }
                }
            }
        }

        private void DrawDetail()
        {
            if (page.Directions.Length > 1)
            {
                int selected = Array.IndexOf(page.Directions, page.Model);
                using (new EditorGUILayout.HorizontalScope())
                    for (int i = 0; i < page.Directions.Length; i++)
                        if (GUILayout.Toggle(i == selected, page.DirectionLabels[i], directionButtonStyle, GUILayout.MinWidth(0)) && i != selected)
                            SelectDirection(i);
            }
            var entry = page.Model;
            EditorGUILayout.LabelField(entry.FactionName + " / " + entry.Name, EditorStyles.wordWrappedLabel, GUILayout.Height(62));
            using (new EditorGUILayout.HorizontalScope())
            {
                int next = EditorGUILayout.Popup("建造 / 升级路线", buildIndex, entry.BuildNames);
                if (next != buildIndex) { ReleasePlayback(); buildIndex = next; error = null; playing = next > 0; }
                if (GUILayout.Button("上一动画", GUILayout.Width(75))) { ReleasePlayback(); buildIndex = Mathf.Max(0, buildIndex - 1); playing = buildIndex > 0; }
                if (GUILayout.Button("下一动画", GUILayout.Width(75))) { ReleasePlayback(); buildIndex = Mathf.Min(entry.Builds.Length, buildIndex + 1); playing = buildIndex > 0; }
            }
            BuildEntry build = buildIndex == 0 ? null : entry.Builds[buildIndex - 1];
            if (build == null && entry.Builds.Length == 0) EditorGUILayout.HelpBox("当前模型没有配置建造或升级动画。可返回总览查看其他建设状态。", MessageType.Info);
            if (build != null)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button(playing ? "暂停" : "播放", GUILayout.Width(60))) { playing = !playing; if (playing && seconds >= build.Duration) seconds = 0; }
                    if (GUILayout.Button("重播", GUILayout.Width(60))) { seconds = 0; playing = true; }
                    loop = GUILayout.Toggle(loop, "循环", GUILayout.Width(55));
                    speed = EditorGUILayout.Slider("速度", speed, .1f, 3, GUILayout.MaxWidth(300));
                }
                float next = EditorGUILayout.Slider("进度（秒）", seconds, 0, build.Duration);
                if (!Mathf.Approximately(seconds, next)) { seconds = next; playing = false; }
            }
            Rect area = GUILayoutUtility.GetRect(100, 100, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            EditorGUI.DrawRect(area, new Color(.16f, .18f, .2f));
            if (Event.current.type == EventType.Repaint)
            {
                try
                {
                    if (build == null || Prepare(build))
                    {
                        preview ??= new CrownSettlementModelPreview();
                        GUI.DrawTexture(area, preview.Render(entry, build, seconds), ScaleMode.ScaleToFit, true);
                    }
                    else EditorGUI.HelpBox(area, "正在准备建造动画…", MessageType.Info);
                }
                catch (Exception exception) { error = exception.Message; playing = false; }
            }
            EditorGUILayout.LabelField(entry.Model.Id + " · " + entry.Layout.JsonKey, EditorStyles.miniLabel);
            EditorGUILayout.LabelField(build?.Transition?.Id ?? build?.Clip?.Id ?? entry.Appearance.ModelSpriteKey, EditorStyles.miniLabel);
            if (build?.Clip != null && GUILayout.Button("选中动画配置")) Selection.activeObject = build.Clip;
        }
    }
}
