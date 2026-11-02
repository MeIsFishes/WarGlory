using System;
using System.Collections.Generic;
using BbxCommon;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HighLevelWar
{
    public sealed partial class CrownMapEditorController : CrownUiControllerBase<CrownMapEditorView>
    {
        private static readonly string[] CatalogFilterKeys={"CROWN_EDITOR_CatalogFilter0","CROWN_EDITOR_CatalogFilter1","CROWN_EDITOR_CatalogFilter2","CROWN_EDITOR_CatalogFilter3","CROWN_EDITOR_CatalogFilter4","CROWN_EDITOR_CatalogFilter5"};
        private CrownMapEditorComponent m_Session;
        private CrownMapCatalogData m_Catalog;
        private CrownMapPreview m_Renderer;
        private CrownCustomMapStorage m_Storage;
        private ListenableItemListener m_Changed;
        private readonly List<RaycastResult> m_Hits = new();
        private readonly List<Action> m_OpenActions = new();
        private readonly List<string> m_FileNames = new();
        private readonly List<string> m_FileDetails = new();
        private PointerEventData m_Pointer;
        private Action m_AfterLeave;
        private int m_RenderedRevision = -1;
        private float m_NextRender, m_Zoom = 1;
        private bool m_Stroke, m_Panning, m_Ready;
        private string m_EditorLanguage;
        private Vector2 m_LastMouse;
        private Vector2 m_LastViewportSize;
        private readonly CrownMapStrokeResult m_StrokeResult = new();
        private int m_CropWidth, m_CropHeight;
        private readonly List<CrownCell> m_CropCells = new();
        private CrownCell m_LastPaint = new(-1, -1);

        protected override void InitListeners()
            => m_Changed = ModelWrapper.CreateVariableDirtyListener<int>(EControllerLifeCycle.Show, _ => Refresh());

        protected override void OnCrownInit()
        {
            m_Storage = new CrownCustomMapStorage();
            InitializeSettlements();
            InitializeUnits();
            m_View.MapEvents.AddCallback(EUiEvent.PointerDown, MapPointerDown);
            m_View.MapEvents.AddCallback(EUiEvent.Drag, MapDrag);
            m_View.MapEvents.AddCallback(EUiEvent.PointerUp, MapPointerUp);
            m_View.Back.onClick.AddListener(() => Leave(() => HighLevelWarGameEngine.Instance.EnterInitialStageGroup()));
            m_View.NewMap.onClick.AddListener(() => Leave(New));
            m_View.OpenMap.onClick.AddListener(() => Leave(OpenFiles));
            m_View.Save.onClick.AddListener(() => Save());
            m_View.SaveAs.onClick.AddListener(SaveAs);
            m_View.Undo.onClick.AddListener(() => CrownMapEditingRules.Undo(m_Session));
            m_View.Redo.onClick.AddListener(() => CrownMapEditingRules.Redo(m_Session));
            m_View.Resize.onClick.AddListener(Resize);
            m_View.ToggleTools.onClick.AddListener(() =>
            {
                bool expand = !m_View.ToolsBody.activeSelf;
                LayoutToolsPanel(m_View.CatalogPanel.activeSelf, expand);
            });
            m_View.ToggleProperties.onClick.AddListener(OpenMapSettings);
            m_View.Select.onClick.AddListener(() => SelectTool(ECrownMapEditorTool.Select));
            m_View.Erase.onClick.AddListener(() => SelectTool(ECrownMapEditorTool.Erase));
            for (int i = 0; i < m_View.TerrainButtons.Length; i++)
            {
                int terrain = i;
                m_View.TerrainButtons[i].onClick.AddListener(() =>
                { m_Session.Terrain = (CrownTerrain)terrain; SelectTool(ECrownMapEditorTool.Terrain); });
            }
            m_View.MapName.onEndEdit.AddListener(value => Edit(map => map.Name = value.Trim()));
            m_View.Description.onEndEdit.AddListener(value => Edit(map => map.Description = value.Trim()));
            m_View.ZoomIn.onClick.AddListener(() => SetZoom(CrownMapZoom.Step(m_Zoom, true)));
            m_View.ZoomOut.onClick.AddListener(() => SetZoom(CrownMapZoom.Step(m_Zoom, false)));
            m_View.Fit.onClick.AddListener(Fit);
            m_View.FileClose.onClick.AddListener(() => m_View.FilePanel.SetActive(false));
            m_View.LeaveCancel.onClick.AddListener(() => { m_AfterLeave = null; m_View.UnsavedPanel.SetActive(false); });
            m_View.LeaveDiscard.onClick.AddListener(ContinueLeave);
            m_View.LeaveSave.onClick.AddListener(() => { if (Save()) ContinueLeave(); });
            m_View.CropCancel.onClick.AddListener(CancelCrop);
            m_View.CropApply.onClick.AddListener(() =>
            {
                try { ApplyResize(m_CropWidth, m_CropHeight); CancelCrop(); }
                catch (Exception error) { m_View.CropMessage.text = error.Message; }
            });
        }

        public void PrepareForStageLoad()
            => PrepareForStageLoad(EcsApi.GetSingletonRawComponent<CrownMapEditorComponent>());

        public void PrepareForStageLoad(CrownMapEditorComponent session)
        {
            m_Session = session;
            if (m_Session?.Draft == null) throw new InvalidOperationException("Map editor session missing");
            m_Catalog = DataApi.GetData<CrownMapCatalogData>();
            m_Changed.RebindTarget(m_Session.Changed);
            m_Renderer ??= new CrownMapPreview(m_View.Materials);
            m_Ready = true;
            m_View.FilePanel.SetActive(false); m_View.UnsavedPanel.SetActive(false); m_View.CropPanel.SetActive(false);
            LoadSettlementCatalog();
            LoadUnitCatalog(); m_EditorLanguage = LocApi.GetCurrentLanguage();
            Refresh(); Render(); FillViewport();
            Debug.Log("[CrownEditor] ready map=" + m_Session.Draft.Id);
        }

        public void ReleaseRendering()
        {
            UiApi.GetUiController<CrownAttributeTooltipController>()?.Hide();
            ReleaseUnitEditing();
            ReleaseSettlementRendering();
            m_Ready = false;
            m_View.MapImage.sprite = null;
            m_Renderer?.Dispose(); m_Renderer = null;
            m_RenderedRevision = -1;
            m_Session = null; m_Catalog = null;
            m_StrokeResult.Clear();
            m_CropCells.Clear();
            m_Stroke = m_Panning = false;
            m_AfterLeave = null;
            m_OpenActions.Clear(); m_FileNames.Clear(); m_FileDetails.Clear(); m_Hits.Clear(); m_Pointer = null;
        }
        public async Cysharp.Threading.Tasks.UniTask PrepareSettlementResourcesForStageLoad()
        {
            var clips=SimplePool<HashSet<CrownAnimationData>>.Alloc();
            var models=SimplePool<HashSet<CrownSettlementModelCsvData>>.Alloc();
            var transitions=SimplePool<HashSet<CrownSettlementTransitionCsvData>>.Alloc();
            try
            {
                foreach(var template in DataApi.GetEnumerator<CrownSettlementTemplateCsvData>())
                    if(template.Placeable && template.Problem(m_Catalog)==null)CrownSettlementResources.AddTemplate(template,clips,models,transitions);
                using var prepared=await CrownSettlementResources.PrepareAsync(clips);
                int draws=CrownSettlementRenderPreparation.Render((RectTransform)m_View.transform,clips);
                draws+=CrownSettlementRenderPreparation.RenderWhole((RectTransform)m_View.transform,m_Catalog,models,transitions);
                Debug.Log("[CrownEditor] settlement-resources-ready clips="+clips.Count+" draws="+draws);
            }
            finally{clips.CollectToPool();models.CollectToPool();transitions.CollectToPool();}
        }
        protected override void OnCrownShow()
        {
            if(!m_Ready)return;
            if(m_EditorLanguage!=LocApi.GetCurrentLanguage())
            {m_EditorLanguage=LocApi.GetCurrentLanguage();LoadUnitCatalog();}
            Refresh();
            if(m_RenderedRevision!=m_Session.MapRevision)Render();
        }
        protected override void OnUiClose() => ReleaseRendering();
        protected override void OnUiHide() => UiApi.GetUiController<CrownAttributeTooltipController>()?.Hide();
        protected override void OnCrownDestroy() => ReleaseRendering();

        private void Refresh()
        {
            if (!m_Ready) return;
            var map = m_Session.Draft;
            m_View.EditorMapName.text = LocApi.GetLocText(map.Name);
            m_View.MapSize.text = map.Width + " × " + map.Height;
            SetInput(m_View.MapName, map.Name); SetInput(m_View.Description, map.Description ?? "");
            SetInput(m_View.Width, map.Width.ToString()); SetInput(m_View.Height, map.Height.ToString());
            m_View.Undo.interactable = m_Session.Undo.Count > 0 || m_Session.TransactionBefore != null;
            m_View.Redo.interactable = m_Session.Redo.Count > 0;
            m_View.Status.text = m_Session.Notice ?? BbxCommon.LocApi.GetLocText(CrownMapEditingRules.IsDirty(m_Session) ? "CROWN_EDITOR_Unsaved" : "CROWN_EDITOR_Saved");
            m_View.CurrentTerrain.text = m_Session.Tool == ECrownMapEditorTool.Select ? BbxCommon.LocApi.GetLocText("CROWN_EDITOR_SelectHint") :
                BbxCommon.LocApi.GetLocText("CROWN_EDITOR_Brush", TerrainName(m_Session.Tool == ECrownMapEditorTool.Erase ? CrownTerrain.Plain : m_Session.Terrain));
            for (int i = 0; i < m_View.TerrainButtons.Length; i++)
            {
                bool selected = m_Session.Tool == ECrownMapEditorTool.Terrain && (int)m_Session.Terrain == i;
                m_View.TerrainButtons[i].targetGraphic.color = selected ? new Color(.16f, .14f, .07f) : new Color(.025f, .075f, .125f);
                m_View.TerrainSelectionFrames[i].gameObject.SetActive(selected);
            }
            m_View.Select.targetGraphic.color = m_Session.Tool == ECrownMapEditorTool.Select ? new Color(.16f, .14f, .07f) : new Color(.025f, .075f, .125f);
            m_View.Erase.targetGraphic.color = m_Session.Tool == ECrownMapEditorTool.Erase ? new Color(.16f, .14f, .07f) : new Color(.025f, .075f, .125f);
            UpdateSelection();
            RefreshSettlements();
            RefreshUnits();
            m_View.Status.text += " · " + m_View.CurrentTerrain.text;
        }
        private void OpenMapSettings()
        {
            if (!m_Ready) return;
            EndStroke(); CancelPlacement(false);
            m_Session.HasSelectedUnit = false;
            m_Session.SelectedBuildingId = null;
            m_View.PropertiesPanel.SetActive(true);
            Refresh();
        }
        private void LayoutToolsPanel(bool catalog, bool expanded)
        {
            const float sx = 1920f / 855f, sy = 1080f / 483f;
            bool units = m_View.UnitPanel.activeSelf, wide = catalog || units;
            float width = units ? 210 : catalog ? 168 : 127;
            var panel = (RectTransform)m_View.ToolsPanel.transform;
            panel.anchoredPosition = new Vector2((wide ? 10 : 14) * sx, -(wide ? 46 : 50) * sy);
            panel.sizeDelta = new Vector2(width * sx, (expanded ? wide ? 383 : 295 : wide ? 30 : 27) * sy);
            ((RectTransform)m_View.ToolsBody.transform).sizeDelta = new Vector2(width * sx, (wide ? 356 : 268) * sy);
            m_View.ToolsBody.SetActive(expanded);
            m_View.ToolsChevron.localRotation = Quaternion.Euler(0, 0, expanded ? 0 : 180);
            m_View.ToolHeading.rectTransform.sizeDelta = new Vector2((width - 38) * sx, 25 * sy);
            ((RectTransform)m_View.ToggleTools.transform).anchoredPosition = new Vector2((units ? 187 : catalog ? 145 : 103) * sx, -3 * sy);
            m_View.ToolHeaderDivider.anchoredPosition = new Vector2((wide ? 9 : 8) * sx, -(wide ? 28 : 25) * sy);
            m_View.ToolHeaderDivider.sizeDelta = new Vector2((width - (wide ? 18 : 16)) * sx, .55f * sy);
            var tabs = new[] { m_View.TerrainTab, m_View.SettlementTab, m_View.UnitTab };
            for (int i = 0; i < tabs.Length; i++)
            {
                var rect = (RectTransform)tabs[i].transform;
                rect.anchoredPosition = new Vector2((units ? 9 + i * 66 : catalog ? 9 + i * 51 : 5 + i * 40) * sx, -6 * sy);
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, (units ? 59 : 35) * sx);
                tabs[i].gameObject.SetActive(true);
            }
        }
        private static void SetInput(TMP_InputField field, string value)
        { if (!field.isFocused) field.SetTextWithoutNotify(value); }
        private static string TerrainName(CrownTerrain terrain) => BbxCommon.LocApi.GetLocText(terrain == CrownTerrain.Mountain ? "CROWN_EDITOR_Rock" : CrownMapEditingRules.TerrainLocKey(terrain));

        private void Render()
        {
            if (!m_Ready) return;
            m_View.MapImage.sprite = m_Renderer.Render(m_Session.Draft, m_Catalog,
                DataApi.GetData<CrownPresentationData>(), pixelsPerCell: 64, maximumEdge: 2048);
            m_RenderedRevision = m_Session.MapRevision;
            m_NextRender = Time.unscaledTime + .1f;
            LayoutMap();
        }
        private void Fit()
        {
            Canvas.ForceUpdateCanvases();
            var map = m_Session.Draft; var area = m_View.MapViewport.rect;
            m_View.CanvasMap.anchoredPosition = Vector2.zero;
            SetZoom(Mathf.Min(area.width / map.Width, area.height / map.Height) / CrownMapZoom.CellPixels);
        }
        private void FillViewport()
        {
            Canvas.ForceUpdateCanvases();
            var map = m_Session.Draft; var area = m_View.MapViewport.rect;
            float x = area.width / map.Width, y = area.height / map.Height;
            m_View.CanvasMap.anchoredPosition = Vector2.zero;
            SetZoom(Mathf.Max(x, y) / CrownMapZoom.CellPixels);
        }
        private void SetZoom(float value)
        { m_Zoom = CrownMapZoom.Clamp(value); LayoutMap(); }
        private void ScrollMap(float delta)
        {
            var canvas = GetComponentInParent<Canvas>();
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(m_View.MapViewport, Input.mousePosition,
                canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out var point)) return;
            float before = m_Zoom; var origin = m_View.CanvasMap.anchoredPosition;
            SetZoom(CrownMapZoom.Scroll(before, delta, CrownPreferences.Current.ZoomSpeed));
            m_View.CanvasMap.anchoredPosition = CrownMapZoom.AnchorPosition(origin, point, before, m_Zoom);
        }
        private void LayoutMap()
        {
            if (!m_Ready) return;
            var map = m_Session.Draft; var area = m_View.MapViewport.rect;
            m_LastViewportSize = area.size;
            float scale = CrownMapZoom.CellPixels * m_Zoom;
            m_View.CanvasMap.sizeDelta = new Vector2(map.Width * scale, map.Height * scale);
            m_View.Zoom.text = Mathf.RoundToInt(m_Zoom * 100) + "%";
            LayoutGrid();
            if (m_View.CropPanel.activeSelf) LayoutCrop();
            UpdateSelection();
            LayoutSpawnLabels();
        }
        private void LayoutGrid()
        {
            var map = m_Session.Draft; var size = m_View.CanvasMap.sizeDelta;
            int count = map.Width + map.Height + 2;
            m_View.GridLines.ModifyCount<CrownMapEditorMarkController>(count);
            int index = 0; var tint = new Color(.93f, .89f, .62f, .15f);
            for (int x = 0; x <= map.Width; x++)
                Mark(m_View.GridLines, index++, new Vector2((float)x / map.Width * size.x - size.x / 2, 0), new Vector2(1, size.y), tint);
            for (int y = 0; y <= map.Height; y++)
                Mark(m_View.GridLines, index++, new Vector2(0, (float)y / map.Height * size.y - size.y / 2), new Vector2(size.x, 1), tint);
        }
        private static void Mark(UiList list, int index, Vector2 position, Vector2 size, Color tint, bool outlined = false)
            => list.GetItem<CrownMapEditorMarkController>(index).Bind(position, size, tint, outlined);
        private void LayoutCrop()
        {
            var map = m_Session.Draft; var size = m_View.CanvasMap.sizeDelta;
            float cellWidth = size.x / map.Width, cellHeight = size.y / map.Height;
            float right = Mathf.Max(0, map.Width - m_CropWidth) * cellWidth;
            float top = Mathf.Max(0, map.Height - m_CropHeight) * cellHeight;
            m_View.CropMarks.ModifyCount<CrownMapEditorMarkController>(m_CropCells.Count + 2);
            var tint = new Color(.76f, .10f, .06f, .42f);
            Mark(m_View.CropMarks, 0, new Vector2((size.x - right) / 2, 0), new Vector2(right, size.y), tint);
            Mark(m_View.CropMarks, 1, new Vector2(-right / 2, (size.y - top) / 2), new Vector2(size.x - right, top), tint);
            for (int i = 0; i < m_CropCells.Count; i++)
            {
                var cell = m_CropCells[i];
                Mark(m_View.CropMarks, i + 2, new Vector2((cell.X + .5f) * cellWidth - size.x / 2, size.y / 2 - (cell.Y + .5f) * cellHeight),
                    new Vector2(cellWidth, cellHeight), new Color(1, .77f, .12f, 1), true);
            }
        }
        private void UpdateSelection()
        {
            bool visible = m_Session.HasSelectedCell && m_Session.Draft.InBounds(m_Session.SelectedCell);
            m_View.Selection.gameObject.SetActive(visible);
            if (!visible) { m_View.Coordinates.text = BbxCommon.LocApi.GetLocText("CROWN_EDITOR_Origin"); return; }
            var map = m_Session.Draft; var c = m_Session.SelectedCell;
            var size = m_View.CanvasMap.sizeDelta;
            m_View.Selection.sizeDelta = new Vector2(size.x / map.Width, size.y / map.Height);
            m_View.Selection.anchoredPosition = new Vector2((c.X + .5f) / map.Width * size.x - size.x * .5f,
                size.y * .5f - (c.Y + .5f) / map.Height * size.y);
            var display = CrownMapEditingRules.DisplayCell(map, c);
            m_View.Coordinates.text = BbxCommon.LocApi.GetLocText("CROWN_EDITOR_Coordinates", display.X, display.Y, TerrainName(map.BaseTerrain(c)));
        }
        protected override void OnCrownUpdate(float deltaTime)
        {
            if (!m_Ready || !HighLevelWarGameEngine.Instance.StageGroupReady) return;
            if (m_EditorLanguage != LocApi.GetCurrentLanguage())
            { m_EditorLanguage = LocApi.GetCurrentLanguage(); RefreshLocalizedLabels(); LoadUnitCatalog(); Refresh(); }
            if (m_LastViewportSize != m_View.MapViewport.rect.size) LayoutMap();
            if (m_RenderedRevision != m_Session.MapRevision && Time.unscaledTime >= m_NextRender) Render();
            if (m_View.FilePanel.activeSelf || m_View.UnsavedPanel.activeSelf || m_View.CropPanel.activeSelf) return;
            if (UiApi.GetUiController<CrownConfirmationController>()?.IsShown() == true ||
                UiApi.GetUiController<CrownSettlementMenuController>()?.IsShown() == true) return;
            var focused = EventSystem.current?.currentSelectedGameObject;
            bool typing = focused != null && focused.GetComponentInParent<TMP_InputField>() != null;
            if (!typing && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)))
            {
                if (Input.GetKeyDown(KeyCode.Z)) { EndStroke(); CrownMapEditingRules.Undo(m_Session); }
                if (Input.GetKeyDown(KeyCode.Y)) { EndStroke(); CrownMapEditingRules.Redo(m_Session); }
                if (Input.GetKeyDown(KeyCode.S)) Save();
            }
            if (!typing && Input.GetKeyDown(KeyCode.Delete)) DeleteSelectedUnit();
            if(!typing && !m_Panning && !m_Stroke && !Input.GetMouseButton(0) && !Input.GetMouseButton(1) && !Input.GetMouseButton(2))
            {
                var direction=CrownMapNavigation.ScreenEdgeDirection();
                if(direction!=Vector2.zero){var pan=direction*CrownPreferences.Current.PanSpeed*deltaTime;m_View.CanvasMap.anchoredPosition+=pan;CrownCursor.ReportEdgePan(pan);}
            }
            UpdateSettlementPointer(typing);
            bool hit = TryCell(Input.mousePosition, out var cell);
            if (hit && Input.mouseScrollDelta.y != 0) ScrollMap(Input.mouseScrollDelta.y);
        }
        private bool CanEditMap => m_Ready && HighLevelWarGameEngine.Instance.StageGroupReady &&
            !m_View.FilePanel.activeSelf && !m_View.UnsavedPanel.activeSelf && !m_View.CropPanel.activeSelf &&
            UiApi.GetUiController<CrownConfirmationController>()?.IsShown() != true &&
            UiApi.GetUiController<CrownSettlementMenuController>()?.IsShown() != true;
        private void MapPointerDown(PointerEventData data)
        {
            if (!CanEditMap) return;
            if (data.button == PointerEventData.InputButton.Middle || data.button == PointerEventData.InputButton.Right)
            { EndStroke(); m_Panning = true; m_LastMouse = data.position; return; }
            if (data.button != PointerEventData.InputButton.Left) return;
            if (!TryCell(data.position, out var cell)) return;
            if (HandleUnitClick(cell) || HandleSettlementClick(cell)) return;
            m_Session.SelectedCell = cell; m_Session.HasSelectedCell = true;
            if (m_Session.Tool == ECrownMapEditorTool.Terrain || m_Session.Tool == ECrownMapEditorTool.Erase)
            {
                m_Stroke = true; m_StrokeResult.Clear();
                m_LastPaint = new CrownCell(-1, -1);
                PaintTo(cell);
            }
            Refresh();
        }
        private void MapDrag(PointerEventData data)
        {
            if (!CanEditMap) return;
            if (m_Panning && (data.button == PointerEventData.InputButton.Middle || data.button == PointerEventData.InputButton.Right))
            {
                var canvas = GetComponentInParent<Canvas>();
                var pan=(data.position-m_LastMouse)/(canvas==null?1:canvas.scaleFactor);
                m_View.CanvasMap.anchoredPosition += pan;
                m_LastMouse = data.position; return;
            }
            if (!m_Stroke || data.button != PointerEventData.InputButton.Left) return;
            if (!TryCell(data.position, out var cell)) { m_LastPaint = new CrownCell(-1, -1); return; }
            if (!cell.Equals(m_LastPaint))
            {
                PaintTo(cell);
                m_Session.SelectedCell = cell; Refresh();
            }
        }
        private void MapPointerUp(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Middle || data.button == PointerEventData.InputButton.Right) m_Panning = false;
            if (data.button == PointerEventData.InputButton.Left && m_Stroke) EndStroke();
        }
        private void PaintTo(CrownCell cell)
        {
            var start = m_LastPaint.X < 0 ? cell : m_LastPaint;
            int steps = Math.Max(Math.Abs(cell.X - start.X), Math.Abs(cell.Y - start.Y));
            for (int i = 0; i <= steps; i++)
            {
                float t = steps == 0 ? 1 : (float)i / steps;
                var point = new CrownCell(Mathf.RoundToInt(Mathf.Lerp(start.X, cell.X, t)), Mathf.RoundToInt(Mathf.Lerp(start.Y, cell.Y, t)));
                // Intermediate cells must also pass UI hit testing when a fast stroke crosses a panel.
                if (i > 0 && i < steps && !TryCell(CellScreenPosition(point), out _)) continue;
                m_StrokeResult.Paint(m_Session, m_Catalog, point,
                    m_Session.Tool == ECrownMapEditorTool.Erase ? CrownTerrain.Plain : m_Session.Terrain);
            }
            m_Session.Notice = m_StrokeResult.Summary; m_LastPaint = cell;
        }
        private Vector2 CellScreenPosition(CrownCell cell)
        {
            var rect = m_View.CanvasMap.rect; var map = m_Session.Draft;
            var local = new Vector3(rect.xMin + (cell.X + .5f) / map.Width * rect.width,
                rect.yMax - (cell.Y + .5f) / map.Height * rect.height, 0);
            var canvas = GetComponentInParent<Canvas>();
            return RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,
                m_View.CanvasMap.TransformPoint(local));
        }
        private bool TryCell(Vector2 screen, out CrownCell cell)
        {
            cell = default;
            var events = EventSystem.current; if (events == null) return false;
            m_Pointer ??= new PointerEventData(events); m_Pointer.position = screen;
            m_Hits.Clear(); events.RaycastAll(m_Pointer, m_Hits);
            if (m_Hits.Count == 0 || m_Hits[0].gameObject != m_View.MapImage.gameObject) return false;
            var canvas = GetComponentInParent<Canvas>();
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(m_View.CanvasMap, screen,
                canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out var point)) return false;
            var rect = m_View.CanvasMap.rect; var map = m_Session.Draft;
            cell = new CrownCell(Mathf.FloorToInt((point.x - rect.xMin) / rect.width * map.Width),
                Mathf.FloorToInt((rect.yMax - point.y) / rect.height * map.Height));
            return map.InBounds(cell);
        }
        private void EndStroke()
        {
            if (!m_Ready) return;
            bool stroke = m_Stroke;
            m_Stroke = false;
            bool changed = CrownMapEditingRules.Commit(m_Session);
            if (stroke)
            {
                m_Session.Notice = m_StrokeResult.Summary;
                var details = SimplePool<System.Text.StringBuilder>.Alloc();
                try
                {
                    foreach (var problem in m_StrokeResult.Problems) details.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_StrokeReason", problem.Value, problem.Key));
                    foreach (var rejected in m_StrokeResult.Rejections)
                    {
                        var display = CrownMapEditingRules.DisplayCell(m_Session.Draft, rejected.Key);
                        var target = m_Session.Draft.Buildings.Find(b => b.Contains(rejected.Key));
                        details.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_StrokeCell", display.X, display.Y,
                            target == null ? BbxCommon.LocApi.GetLocText("CROWN_EDITOR_None") : LocApi.GetLocText(target.Name), rejected.Value));
                    }
                    SetValidation(details.ToString());
                }
                finally { details.CollectToPool(); }
                Refresh();
            }
            if (changed) Debug.Log("[CrownEditor] stroke committed revision=" + m_Session.MapRevision);
            if (m_RenderedRevision != m_Session.MapRevision) Render();
        }
        private void SelectTool(ECrownMapEditorTool tool)
        {
            EndStroke(); CancelPlacement(false); m_Session.Tool = tool;
            if (tool == ECrownMapEditorTool.Terrain || tool == ECrownMapEditorTool.Erase)
            { m_Session.SelectedBuildingId = null; m_Session.HasSelectedUnit = false; }
            m_Session.Notice = null; Refresh();
        }
        private void Edit(Action<CrownMapDefinition> change)
        { if (!m_Ready) return; EndStroke(); CrownMapEditingRules.Change(m_Session, change); }
        private void Notice(string message)
        { m_Session.Notice = message; Refresh(); }
        private void SetValidation(string text)
        {
            m_View.Validation.gameObject.SetActive(true);
            m_View.Validation.text = text;
            Canvas.ForceUpdateCanvases();
            float height = Mathf.Max(m_View.ValidationScroll.viewport.rect.height,
                m_View.Validation.GetPreferredValues(text, m_View.Validation.rectTransform.rect.width, 0).y + 12);
            m_View.Validation.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            m_View.ValidationScroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            m_View.ValidationScroll.verticalNormalizedPosition = 1;
        }
        private bool Save()
        {
            EndStroke();
            try { m_Storage.SaveDraft(m_Session.Draft); CrownMapEditingRules.MarkSaved(m_Session); Notice(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_Saved")); Debug.Log("[CrownEditor] draft saved " + m_Session.Draft.Id); return true; }
            catch (Exception error)
            {
                Notice(error.Message);
                if (m_View.UnsavedPanel.activeSelf) m_View.LeaveMessage.text = BbxCommon.LocApi.GetLocText("CROWN_EDITOR_SaveFailed", error.Message);
                return false;
            }
        }
        private void SaveAs()
        {
            EndStroke();
            var copy = CrownMapEditingRules.Clone(m_Session.Draft); copy.Id = CrownMapEditingRules.NewId();
            try
            {
                m_Storage.SaveDraft(copy); CrownMapEditingRules.Open(m_Session, copy, false);
                Notice(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_Saved"));
            }
            catch (Exception error) { Notice(error.Message); }
        }
        private void Resize()
        {
            EndStroke();
            if (!int.TryParse(m_View.Width.text, out int width) || !int.TryParse(m_View.Height.text, out int height))
            { Notice(BbxCommon.LocApi.GetLocText("CROWN_EDITOR_InvalidSize")); return; }
            try
            {
                var removed = CrownMapEditingRules.CropPreview(m_Session.Draft, width, height);
                if (width < m_Session.Draft.Width || height < m_Session.Draft.Height)
                {
                    m_CropWidth = width; m_CropHeight = height; m_CropCells.Clear();
                    foreach (var b in removed)
                    {
                        m_CropCells.Add(b.Anchor);
                        foreach (var member in b.Members) if (!m_CropCells.Contains(member)) m_CropCells.Add(member);
                    }
                    m_View.CropMessage.text = BbxCommon.LocApi.GetLocText("CROWN_EDITOR_CropConfirmDetails", width, height, removed.Count);
                    m_View.CropDetails.text = CrownMapEditingRules.CropDescription(m_Session.Draft, width, height);
                    m_View.CropPanel.SetActive(true);
                    Canvas.ForceUpdateCanvases();
                    float detailHeight = Mathf.Max(m_View.CropScroll.viewport.rect.height,
                        m_View.CropDetails.GetPreferredValues(m_View.CropDetails.text, m_View.CropDetails.rectTransform.rect.width, 0).y + 20);
                    m_View.CropDetails.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, detailHeight);
                    m_View.CropScroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, detailHeight);
                    m_View.CropScroll.verticalNormalizedPosition = 1; LayoutCrop();
                }
                else ApplyResize(width, height);
            }
            catch (Exception error) { Notice(error.Message); }
        }
        private void ApplyResize(int width, int height)
        { CancelPlacement(false); m_Session.HasSelectedUnit = false; CrownMapEditingRules.Resize(m_Session, width, height); Render(); Fit(); Debug.Log("[CrownEditor] resized " + width + "x" + height); }
        private void CancelCrop()
        { m_View.CropPanel.SetActive(false); m_View.CropMarks.ModifyCount<CrownMapEditorMarkController>(0); m_CropCells.Clear(); }
        private void Leave(Action continuation)
        {
            EndStroke();
            if (!CrownMapEditingRules.IsDirty(m_Session)) { continuation(); return; }
            m_AfterLeave = continuation; m_View.LeaveMessage.text = BbxCommon.LocApi.GetLocText("CROWN_EDITOR_LeaveQuestion"); m_View.UnsavedPanel.SetActive(true);
        }
        private void ContinueLeave()
        { var continuation = m_AfterLeave; m_AfterLeave = null; m_View.UnsavedPanel.SetActive(false); continuation?.Invoke(); }
        private void New()
        {
            var map = CrownMapEditingRules.CreateMap(); map.Name = BbxCommon.LocApi.GetLocText("CROWN_EDITOR_Untitled");
            CrownMapEditingRules.Open(m_Session, map, false); m_Session.SavedSnapshot = null;
            Render(); FillViewport(); Refresh();
        }
        private void OpenFiles()
        {
            m_OpenActions.Clear(); m_FileNames.Clear(); m_FileDetails.Clear();
            foreach (var map in m_Catalog.Maps)
            {
                var captured = map;
                AddFile(LocApi.GetLocText(map.Name), BbxCommon.LocApi.GetLocText("CROWN_EDITOR_BuiltIn"), () =>
                {
                    try { Open(captured, true); }
                    catch (Exception error) { m_View.FileTitle.text = error.Message; }
                });
            }
            try
            {
                foreach (bool published in new[] { false, true })
                foreach (var file in m_Storage.List(published))
                {
                    var captured = file;
                    AddFile(file.Name, BbxCommon.LocApi.GetLocText(file.Problem != null ? "CROWN_EDITOR_Unreadable" : published ? "CROWN_EDITOR_PublishedTab" : "CROWN_EDITOR_DraftTab"), () =>
                    {
                        if (captured.Problem != null) { m_View.FileTitle.text = captured.Problem; return; }
                        try { Open(m_Storage.Load(captured.Id, captured.Published), false); }
                        catch (Exception error) { m_View.FileTitle.text = error.Message; }
                    });
                }
                m_View.FileTitle.text = BbxCommon.LocApi.GetLocText("CROWN_EDITOR_FileTitle");
            }
            catch (Exception error) { m_View.FileTitle.text = error.Message; }
            m_View.Files.ModifyCount<CrownSetupMapRowController>(m_FileNames.Count);
            m_View.FileScroll.content.sizeDelta = new Vector2(0, Mathf.Max(1, m_FileNames.Count * 50));
            for (int i = 0; i < m_FileNames.Count; i++)
                m_View.Files.GetItem<CrownSetupMapRowController>(i).BindLabel(i.ToString(), m_FileNames[i], m_FileDetails[i], i, false, SelectFile);
            m_View.FileScroll.verticalNormalizedPosition = 1;
            m_View.FilePanel.SetActive(true);
        }
        private void AddFile(string title, string detail, Action open)
        { m_FileNames.Add(title); m_FileDetails.Add(detail); m_OpenActions.Add(open); }
        private void SelectFile(string id)
        { if (int.TryParse(id, out int index) && index >= 0 && index < m_OpenActions.Count) m_OpenActions[index](); }
        private void Open(CrownMapDefinition map, bool copy)
        {
            // Build and render a candidate without touching the current authoring history or renderer.
            var candidate = new CrownMapEditorComponent();
            CrownMapEditingRules.Open(candidate, map, copy);
            if (copy)
            {
                candidate.Draft.Name = LocApi.GetLocText(map.Name) + " " + BbxCommon.LocApi.GetLocText("CROWN_EDITOR_Copy");
                if (string.IsNullOrEmpty(map.Description) && !string.IsNullOrEmpty(map.DescriptionKey))
                    candidate.Draft.Description = LocApi.GetLocText(map.DescriptionKey);
            }
            var renderer = new CrownMapPreview(m_View.Materials);
            try
            {
                var sprite = renderer.Render(candidate.Draft, m_Catalog, DataApi.GetData<CrownPresentationData>(),
                    pixelsPerCell: 64, maximumEdge: 2048);
                CrownMapEditingRules.Open(m_Session, candidate.Draft, false);
                m_Session.SavedSnapshot = candidate.SavedSnapshot;
                var old = m_Renderer; m_Renderer = renderer; renderer = null;
                m_View.MapImage.sprite = sprite; old?.Dispose();
                m_RenderedRevision = m_Session.MapRevision; m_NextRender = Time.unscaledTime + .1f;
                m_View.FilePanel.SetActive(false); FillViewport(); Refresh();
            }
            finally { renderer?.Dispose(); }
        }
    }
}
