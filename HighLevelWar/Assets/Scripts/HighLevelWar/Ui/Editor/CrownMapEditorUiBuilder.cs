using System;
using BbxCommon.Ui;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    public static partial class CrownMapEditorUiBuilder
    {
        private static readonly Color Gold = new(.84f, .65f, .28f);
        private static readonly Color Print = new(.16f, .13f, .10f);
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Edit Mode only");
            var original = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var temporary = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Additive);
            try { UnityEngine.SceneManagement.SceneManager.SetActiveScene(temporary); BuildContents(); }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(temporary, true);
            }
        }
        private static void BuildContents()
        {
            CrownUiEditor.EnsureFolders();
            var root = CrownUiEditor.Rect("CrownMapEditor", null, 0, 0, 1920, 1080);
            var v = root.gameObject.AddComponent<CrownMapEditorView>(); v.DefaultShow = true;
            var loading = AssetDatabase.LoadAssetAtPath<GameObject>(CrownUiEditor.Folder + "CrownLoading.prefab");
            if (loading == null) throw new InvalidOperationException("Missing loading render materials");
            v.Materials = loading.GetComponent<CrownLoadingView>().PreviewMaterials;
            CrownUiEditor.Image("Backdrop", root, 0, 0, 1920, 1080, new Color(.23f, .28f, .17f));
            v.MapViewport = CrownUiEditor.Rect("MapViewport", root, 0, -10, 1920, 960);
            Stretch(v.MapViewport, 0, 56, 0, RefY(30));
            v.MapViewport.gameObject.AddComponent<RectMask2D>();
            v.MapImage = CrownUiEditor.Image("Map", v.MapViewport, 0, 0, 1280, 960, Color.white);
            v.MapImage.raycastTarget = true; v.CanvasMap = v.MapImage.rectTransform;
            v.MapEvents = v.MapImage.gameObject.AddComponent<UiEventListener>();
            v.GridLines = Marks("GridLines", v.CanvasMap);
            v.PlacementModel=CrownUiEditor.Image("PlacementModel",v.CanvasMap,0,0,96,96,Color.white);
            v.PlacementModel.gameObject.SetActive(false);
            v.UnitGhost=CrownUiEditor.Image("UnitGhost",v.CanvasMap,0,0,96,96,Color.white);v.UnitGhost.preserveAspect=true;
            v.UnitGhost.gameObject.SetActive(false);
            v.PlacementMarks=Marks("PlacementMarks",v.CanvasMap);
            v.SpawnLabels=Marks("SpawnLabels",v.CanvasMap);
            v.CropMarks = Marks("CropMarks", v.CanvasMap);
            var selection = CrownUiEditor.Image("Selection", v.CanvasMap, 0, 0, 48, 48, new Color(1, .85f, .25f, .16f));
            v.Selection = selection.rectTransform;
            Border(v.Selection, Gold, 2); v.Selection.gameObject.SetActive(false);

            BuildReferenceToolbar(v, root);
            BuildReferenceTools(v, root);

            var properties = Panel("PropertiesPanel", root, -20, -104, 450, 800);
            AnchorCorner(properties, Vector2.one); v.PropertiesPanel = properties.gameObject;
            var parchment = CrownUiEditor.Image("Paper", properties, 0, -26, 426, 722, Color.white);
            parchment.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");
            parchment.type = Image.Type.Sliced; parchment.pixelsPerUnitMultiplier = 4;
            v.PropertyHeading = CrownUiEditor.Text("Heading", properties, "CROWN_EDITOR_Properties", 0, 360, 390, 52, 34); v.PropertyHeading.color = Gold;
            var mapProperties=CrownUiEditor.Rect("MapProperties",properties,0,0,350,680);v.MapProperties=mapProperties.gameObject;
            Caption(mapProperties, "Name","CROWN_EDITOR_Name", 252); v.MapName = Input("MapName", mapProperties, 0, 205, 280, 48);
            Caption(mapProperties, "Description","CROWN_EDITOR_Description", 144); v.Description = Input("Description", mapProperties, 0, 54, 280, 122, true);
            Caption(mapProperties, "Size","CROWN_EDITOR_Size", -40);
            v.Width = Input("Width", mapProperties, -78, -90, 118, 46);
            v.Height = Input("Height", mapProperties, 78, -90, 118, 46);
            v.Width.contentType = v.Height.contentType = TMP_InputField.ContentType.IntegerNumber;
            CrownUiEditor.Text("Multiply", mapProperties, "×", 0, -90, 22, 40, 24).color = Print;
            v.Resize = Button("Resize","CROWN_EDITOR_Resize", mapProperties, 0, -146, 280);
            var help = CrownUiEditor.Text("Help", mapProperties, "CROWN_EDITOR_Help", 0, -202, 300, 44, 18); help.color = Print;
            v.ValidationScroll = CrownChoiceUiEditor.Scroll("Validation", mapProperties, 0, -282, 310, 102, out var validationContent);
            v.Validation = CrownUiEditor.Text("Text", validationContent, "", 0, 0, 290, 102, 18); v.Validation.color = Print;
            v.Validation.richText = false; v.Validation.alignment = TextAlignmentOptions.TopLeft;
            v.Validation.rectTransform.anchorMin = new Vector2(0, 1); v.Validation.rectTransform.anchorMax = Vector2.one;
            v.Validation.rectTransform.pivot = new Vector2(.5f, 1); v.Validation.rectTransform.sizeDelta = new Vector2(-20, 102);
            Scrollbar(v.ValidationScroll);
            BuildSettlementProperties(v,properties);
            BuildUnitProperties(v,properties);

            var bottom = Panel("StatusBar", root, 0, 0, 1920, 56);
            bottom.anchorMin = Vector2.zero; bottom.anchorMax = new Vector2(1, 0); bottom.pivot = new Vector2(.5f, 0); bottom.sizeDelta = new Vector2(0, 56);
            var status = CrownUiEditor.Rect("StatusContent", bottom, 0, 28, 1872, 52); status.anchorMin = status.anchorMax = new Vector2(.5f, 0);
            v.Coordinates = CrownUiEditor.Text("Coordinates", status, "", -676, 0, 480, 40, 20);
            v.Status = CrownUiEditor.Text("Status", status, "", -30, 0, 780, 40, 20);
            v.ZoomOut = CrownUiEditor.Button("ZoomOut", status, "−", 520, 0, 60);
            v.Zoom = CrownUiEditor.Text("Zoom", status, "100%", 612, 0, 100, 40, 20);
            v.ZoomIn = CrownUiEditor.Button("ZoomIn", status, "+", 690, 0, 60);
            v.Fit = Button("Fit","CROWN_EDITOR_Fit", status, 829, 0, 180);

            var files = Modal("FilePanel", root, 720, 710, out var fileBox); v.FilePanel = files.gameObject;
            v.FileTitle = CrownUiEditor.Text("Heading", fileBox, "CROWN_EDITOR_FileTitle", 0, 292, 590, 56, 30);
            v.FileScroll = CrownChoiceUiEditor.Scroll("Files", fileBox, 0, 8, 560, 490, out var content);
            v.Files = content.gameObject.AddComponent<UiList>(); v.Files.ArragementType = UiList.EArrangement.Manual;
            v.FileClose = Button("Close","CROWN_EDITOR_Close", fileBox, 0, -294, 200); files.gameObject.SetActive(false);
            var unsaved = Modal("UnsavedPanel", root, 800, 340, out var leaveBox); v.UnsavedPanel = unsaved.gameObject;
            v.LeaveMessage = CrownUiEditor.Text("Question", leaveBox, "CROWN_EDITOR_LeaveQuestion", 0, 60, 700, 130, 28);
            v.LeaveSave = Button("LeaveSave","CROWN_EDITOR_LeaveSave", leaveBox, -236, -94, 220);
            v.LeaveDiscard = Button("LeaveDiscard","CROWN_EDITOR_LeaveDiscard", leaveBox, 0, -94, 220);
            v.LeaveCancel = Button("Cancel","CROWN_EDITOR_Cancel", leaveBox, 236, -94, 220); unsaved.gameObject.SetActive(false);
            var cropRoot = Modal("CropPanel", root, 1020, 560, out var crop);
            cropRoot.GetComponent<Image>().color = Color.clear;
            crop.anchorMin = crop.anchorMax = new Vector2(.5f, 0); crop.pivot = new Vector2(.5f, 0);
            crop.anchoredPosition = new Vector2(0, 90);
            v.CropPanel = cropRoot.gameObject;
            v.CropMessage = CrownUiEditor.Text("CropMessage", crop, "", 0, 196, 940, 120, 22);
            v.CropMessage.richText = false;
            v.CropScroll = CrownChoiceUiEditor.Scroll("CropDetails", crop, 0, -40, 930, 340, out var cropContent);
            v.CropDetails = CrownUiEditor.Text("Details", cropContent, "", 0, 0, 910, 340, 20);
            v.CropDetails.richText = false; v.CropDetails.alignment = TextAlignmentOptions.TopLeft;
            var cropTextRect = v.CropDetails.rectTransform;
            cropTextRect.anchorMin = new Vector2(0, 1); cropTextRect.anchorMax = Vector2.one;
            cropTextRect.pivot = new Vector2(.5f, 1); cropTextRect.sizeDelta = new Vector2(-20, 340);
            Scrollbar(v.CropScroll);
            v.CropApply = Button("CropApply","CROWN_EDITOR_CropApply", crop, 218, -250, 330);
            v.CropCancel = Button("Cancel","CROWN_EDITOR_Cancel", crop, -218, -250, 330);
            cropRoot.gameObject.SetActive(false);
            CrownUiEditor.Save(v, "CrownMapEditor");
        }

        private static void Scrollbar(ScrollRect scroll)
        {
            var track = CrownUiEditor.Image("ScrollTrack", scroll.transform, 0, 0, 8, 0, new Color(.55f, .52f, .42f, .3f));
            var rect = track.rectTransform; rect.anchorMin = new Vector2(1, 0); rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(1, .5f); rect.sizeDelta = new Vector2(8, -8); rect.anchoredPosition = new Vector2(0, 0);
            track.raycastTarget = true;
            var bar = track.gameObject.AddComponent<UnityEngine.UI.Scrollbar>();
            var handle = CrownUiEditor.Image("Handle", track.transform, 0, 0, 0, 0, new Color(.73f, .66f, .45f));
            handle.raycastTarget = true;
            bar.handleRect = handle.rectTransform; bar.targetGraphic = handle;
            bar.direction = UnityEngine.UI.Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = bar; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }

        private static UiList Marks(string name, RectTransform parent)
        {
            var rect = CrownUiEditor.Rect(name, parent, 0, 0, 0, 0); Stretch(rect, 0, 0, 0, 0);
            var list = rect.gameObject.AddComponent<UiList>(); list.ArragementType = UiList.EArrangement.Manual; return list;
        }

        private static Button Button(string key,string locKey, Transform parent, float x, float y, float width)
            => CrownUiEditor.Button(key, parent, locKey, x, y, width);
        private static void Stretch(RectTransform rect, float left, float bottom, float right, float top)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = new Vector2(left, bottom); rect.offsetMax = new Vector2(-right, -top); }
        private static void AnchorCorner(RectTransform rect, Vector2 corner)
        { rect.anchorMin = rect.anchorMax = rect.pivot = corner; }
        private static RectTransform Panel(string name, Transform parent, float x, float y, float w, float h)
        { var image = CrownUiEditor.Image(name, parent, x, y, w, h, Color.white, true); image.raycastTarget = true; return image.rectTransform; }
        private static void Caption(Transform parent, string key,string locKey, float y)
        { CrownUiEditor.Text(key + "Caption", parent, locKey, 0, y, 280, 34, 22).color = Print; }
        private static RectTransform Modal(string name, Transform parent, float w, float h, out RectTransform panel)
        {
            var shade = CrownUiEditor.Image(name, parent, 0, 0, 1920, 1080, new Color(0, 0, 0, .65f));
            shade.raycastTarget = true; Stretch(shade.rectTransform, 0, 0, 0, 0);
            panel = Panel("Panel", shade.transform, 0, 0, w, h); return shade.rectTransform;
        }
        private static TMP_InputField Input(string name, Transform parent, float x, float y, float w, float h, bool multiline = false)
        {
            var bg = CrownUiEditor.Image(name, parent, x, y, w, h, new Color(.97f, .92f, .80f)); bg.raycastTarget = true;
            Border(bg.rectTransform, new Color(.45f, .37f, .24f), 1);
            var field = bg.gameObject.AddComponent<TMP_InputField>(); field.targetGraphic = bg;
            var area = CrownUiEditor.Rect("TextArea", bg.transform, 0, 0, w - 20, h - 12); area.gameObject.AddComponent<RectMask2D>();
            Stretch(area, 10, 6, 10, 6);
            var text = CrownUiEditor.Text("Text", area, "", 0, 0, w - 20, h - 12, 22); Stretch(text.rectTransform, 0, 0, 0, 0);
            text.color = Print; text.enableAutoSizing = false; text.font = CrownUiEditor.Font();
            text.alignment = multiline ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.MidlineLeft;
            field.textViewport = area; field.textComponent = text;
            field.lineType = multiline ? TMP_InputField.LineType.MultiLineNewline : TMP_InputField.LineType.SingleLine;
            field.characterLimit = multiline ? 300 : 80; return field;
        }
        private static void Border(RectTransform rect, Color color, float thickness)
        {
            for (int i = 0; i < 4; i++)
            {
                var line = CrownUiEditor.Image("Border" + i, rect, 0, 0, 0, 0, color).rectTransform;
                bool horizontal = i < 2; float edge = i % 2;
                line.anchorMin = horizontal ? new Vector2(0, edge) : new Vector2(edge, 0);
                line.anchorMax = horizontal ? new Vector2(1, edge) : new Vector2(edge, 1);
                line.pivot = horizontal ? new Vector2(.5f, edge) : new Vector2(edge, .5f);
                line.sizeDelta = horizontal ? new Vector2(0, thickness) : new Vector2(thickness, 0);
                line.anchoredPosition = Vector2.zero;
            }
        }
    }
}

