using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    public static partial class CrownMapEditorUiBuilder
    {
        public static void ImportReferenceArt()
        {
            const string folder = "Assets/Resources/Crown/Art/UI/";
            AssetDatabase.Refresh();
            var panel = (TextureImporter)AssetImporter.GetAtPath(folder + "Crown_Editor_ToolsPanel.png");
            panel.textureType = TextureImporterType.Sprite; panel.spriteImportMode = SpriteImportMode.Single;
            panel.alphaIsTransparency = true; panel.mipmapEnabled = false;
            panel.textureCompression = TextureImporterCompression.Uncompressed; panel.maxTextureSize = 2048;
            panel.npotScale = TextureImporterNPOTScale.None; panel.spritePixelsPerUnit = 100;
            panel.spriteBorder = new Vector4(72, 72, 72, 72); panel.SaveAndReimport();
            ImportReferenceAtlas(folder + "Crown_Editor_ToolIcons.png", new[] { "Back", "Undo", "Redo", "Select", "Erase" }, 3, 2);
            ImportReferenceAtlas(folder + "Crown_Editor_TerrainPalette.png", new[] { "Plain", "Water", "Road", "Forest", "Mountain", "Bridge" }, 2, 3);
        }
        private static void ImportReferenceAtlas(string path, string[] names, int columns, int rows)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new InvalidOperationException("Missing reference atlas " + path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048; importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var cells = new SpriteMetaData[names.Length];
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = new SpriteMetaData { name = names[i], rect = new Rect((i % columns) * texture.width / (float)columns, (rows - 1 - i / columns) * texture.height / (float)rows, texture.width / (float)columns, texture.height / (float)rows), alignment = (int)SpriteAlignment.Center, pivot = new Vector2(.5f, .5f) };
            }
            importer.spritesheet = cells;
            EditorUtility.SetDirty(importer);
            AssetDatabase.WriteImportSettingsIfDirty(path);
            importer.SaveAndReimport();
        }
        // Coordinates measured from the supplied 855 x 483 artwork.
        private static float RefX(float value) => value * 1920f / 855f;
        private static float RefY(float value) => value * 1080f / 483f;
        private static readonly Color EditorNavy = new(.025f, .075f, .125f);
        private static RectTransform RefRect(string name, Transform parent, float x, float y, float width, float height)
        {
            var rect = CrownUiEditor.Rect(name, parent, 0, 0, RefX(width), RefY(height));
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(RefX(x), -RefY(y));
            return rect;
        }
        private static Image RefImage(string name, Transform parent, float x, float y, float width, float height, Color color)
        {
            var image = RefRect(name, parent, x, y, width, height).gameObject.AddComponent<Image>();
            image.color = color; image.raycastTarget = false; return image;
        }
        private static TextMeshProUGUI RefText(string name, Transform parent, string text, float x, float y, float width, float height, float size, Color color)
        {
            var label = RefRect(name, parent, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = CrownUiEditor.SerifFont(); label.text = text; label.color = color;
            label.fontSize = RefY(size); label.fontSizeMax = label.fontSize; label.fontSizeMin = RefY(Mathf.Min(size, 7));
            label.enableAutoSizing = true; label.enableWordWrapping = false; label.raycastTarget = false;
            label.alignment = TextAlignmentOptions.Center; return label;
        }
        private static Button RefButton(string name, Transform parent, string text, float x, float y, float width, float height, float size = 9)
        {
            var image = RefImage(name, parent, x, y, width, height, EditorNavy); image.raycastTarget = true;
            Border(image.rectTransform, name.EndsWith("Tab", StringComparison.Ordinal) ? new Color(.24f, .35f, .4f) : Gold, RefX(.5f));
            var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var colors = button.colors; colors.highlightedColor = new Color(1.5f, 1.5f, 1.5f); colors.pressedColor = new Color(.7f, .7f, .7f);
            colors.disabledColor = new Color(.45f, .45f, .45f, .7f); button.colors = colors;
            RefText("Caption", image.transform, text, 2, 1, width - 4, height - 2, size, CrownUiEditor.Paper);
            return button;
        }
        private static RectTransform RefDivider(string name, Transform parent, float x, float y, float width)
        {
            var line = RefImage(name, parent, x, y, width, .55f, Gold).rectTransform;
            var shadow = CrownUiEditor.Image("Shadow", line, 0, 0, 0, RefY(.5f), new Color(0, 0, 0, .65f)).rectTransform;
            shadow.anchorMin = Vector2.zero; shadow.anchorMax = new Vector2(1, 0);
            shadow.pivot = new Vector2(.5f, 1); shadow.sizeDelta = new Vector2(0, RefY(.5f));
            return line;
        }
        private static void BuildReferenceToolbar(CrownMapEditorView v, RectTransform root)
        {
            var top = RefImage("Toolbar", root, 0, 0, 855, 30, EditorNavy).rectTransform;
            top.GetComponent<Image>().raycastTarget = true;
            Border(top, Gold, RefX(.5f)); RefDivider("BottomDivider", top, 2, 28.5f, 851);
            v.Back = RefButton("Back", top, "", 15, 6, 24, 20);
            AddEditorIcon(v.Back.transform, "Back", 1, -1, 22, 22);
            RefText("Title", top, "CROWN_EDITOR_Title", 54, 3, 78, 24, 13, Gold);
            RefImage("TitleDivider", top, 141, 9, .5f, 14, new Color(.55f, .62f, .66f));
            v.EditorMapName = RefText("MapName", top, "", 152, 3, 112, 24, 13, CrownUiEditor.Paper);
            v.EditorMapName.alignment = TextAlignmentOptions.MidlineLeft;
            v.EditorMapName.overflowMode = TextOverflowModes.Ellipsis;
            var size = RefImage("MapSizeBox", top, 275, 7, 45, 19, EditorNavy); Border(size.rectTransform, new Color(.35f, .45f, .52f), RefX(.4f));
            v.MapSize = RefText("MapSize", size.transform, "", 2, 1, 41, 17, 10, CrownUiEditor.Paper);
            v.Undo = RefButton("Undo", top, "", 397, 7, 24, 19); AddEditorIcon(v.Undo.transform, "Undo", 2, -1, 20, 20);
            v.Redo = RefButton("Redo", top, "", 432, 7, 24, 19); AddEditorIcon(v.Redo.transform, "Redo", 2, -1, 20, 20);
            v.NewMap = RefButton("New", top, "CROWN_EDITOR_New", 514, 7, 44, 19);
            v.OpenMap = RefButton("Open", top, "CROWN_EDITOR_Open", 565, 7, 44, 19);
            v.SaveAs = RefButton("SaveAs", top, "CROWN_EDITOR_SaveAs", 616, 7, 64, 19);
            v.ToggleProperties = RefButton("MapSettings", top, "CROWN_EDITOR_MapSettings", 687, 7, 74, 19);
            v.Save = RefButton("Save", top, "CROWN_EDITOR_Save", 768, 7, 76, 19);
        }
        private static void BuildReferenceTools(CrownMapEditorView v, RectTransform root)
        {
            var tools = RefImage("ToolsPanel", root, 14, 50, 127, 295, Color.clear).rectTransform;
            tools.GetComponent<Image>().raycastTarget = true;
            var skin = RefImage("PanelSkin", tools, -2, -2, 131, 299, Color.white);
            skin.rectTransform.anchorMin = Vector2.zero; skin.rectTransform.anchorMax = Vector2.one;
            skin.rectTransform.pivot = new Vector2(.5f, .5f); skin.rectTransform.anchoredPosition = Vector2.zero;
            skin.rectTransform.sizeDelta = new Vector2(RefX(4), RefY(4));
            skin.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_Editor_ToolsPanel.png");
            if (skin.sprite == null) throw new InvalidOperationException("Missing editor tools panel artwork");
            skin.type = Image.Type.Sliced; skin.pixelsPerUnitMultiplier = 4;
            v.ToolsPanel = tools.gameObject;
            v.ToolHeading = RefText("Heading", tools, "CROWN_EDITOR_Tools", 12, 2, 85, 25, 14, Gold);
            v.ToolHeading.alignment = TextAlignmentOptions.MidlineLeft;
            v.ToggleTools = RefButton("CollapseTools", tools, "", 103, 3, 20, 21);
            v.ToggleTools.targetGraphic.color = Color.clear;
            foreach (var image in v.ToggleTools.GetComponentsInChildren<Image>()) image.color = Color.clear;
            v.ToolsChevron = CrownUiEditor.Rect("Chevron", v.ToggleTools.transform, 0, 0, RefX(10), RefY(8));
            var left = CrownUiEditor.Image("Left", v.ToolsChevron, -RefX(2), 0, RefX(5), RefY(1), Gold).rectTransform;
            left.localRotation = Quaternion.Euler(0, 0, 45);
            var right = CrownUiEditor.Image("Right", v.ToolsChevron, RefX(2), 0, RefX(5), RefY(1), Gold).rectTransform;
            right.localRotation = Quaternion.Euler(0, 0, -45);
            v.ToolHeaderDivider = RefDivider("HeadingDivider", tools, 8, 25, 111);
            var body = RefRect("ToolsBody", tools, 0, 27, 127, 268); v.ToolsBody = body.gameObject;
            v.TerrainTab = RefButton("TerrainTab", body, "CROWN_EDITOR_TerrainTab", 5, 6, 35, 18);
            v.SettlementTab = RefButton("SettlementTab", body, "CROWN_EDITOR_SettlementTab", 45, 6, 35, 18);
            v.UnitTab = RefButton("UnitTab", body, "CROWN_EDITOR_UnitTab", 85, 6, 36, 18);
            var tabs = new[] { v.TerrainTab, v.SettlementTab, v.UnitTab };
            v.TabSelectionFrames = new Image[3];
            for (int i = 0; i < tabs.Length; i++)
            {
                var caption = tabs[i].GetComponentInChildren<TextMeshProUGUI>().rectTransform;
                caption.anchorMin = Vector2.zero; caption.anchorMax = Vector2.one;
                caption.offsetMin = new Vector2(RefX(2), RefY(1));
                caption.offsetMax = new Vector2(-RefX(2), -RefY(1));
                var selected = RefImage("SelectedTab", tabs[i].transform, 0, 0, i == 2 ? 36 : 35, 18, Color.clear);
                selected.rectTransform.anchorMin=Vector2.zero;selected.rectTransform.anchorMax=Vector2.one;
                selected.rectTransform.offsetMin=selected.rectTransform.offsetMax=Vector2.zero;
                Border(selected.rectTransform, Gold, RefX(.6f));
                selected.gameObject.SetActive(i == 0); v.TabSelectionFrames[i] = selected;
            }
            var terrainPanel = RefRect("TerrainPanel", body, 0, 0, 127, 268); v.TerrainPanel = terrainPanel.gameObject;
            terrainPanel.SetAsFirstSibling();
            var viewport = RefRect("TerrainScroll", terrainPanel, 8, 31, 111, 171);
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>(); hit.color = Color.clear; hit.raycastTarget = true;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>(); v.TerrainScroll = scroll;
            var content = RefRect("TerrainContent", viewport, 0, 0, 111, 232);
            scroll.viewport = viewport; scroll.content = content; scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = RefY(20);
            int[] order = { 0, 6, 1, 2, 4, 7, 3, 5 };
            v.TerrainButtons = new Button[Enum.GetValues(typeof(CrownTerrain)).Length];
            v.TerrainSelectionFrames = new Image[v.TerrainButtons.Length];
            for (int position = 0; position < order.Length; position++)
            {
                int terrain = order[position];
                float x = position % 2 == 0 ? 0 : 58, y = position / 2 * 60;
                var frame = RefImage("Terrain" + terrain, content, x, y, 50, 50, EditorNavy); frame.raycastTarget = true;
                Border(frame.rectTransform, new Color(.24f, .35f, .4f), RefX(.45f));
                var button = frame.gameObject.AddComponent<Button>(); button.targetGraphic = frame;
                var art = RefImage("TerrainArt", frame.transform, 2, 2, 46, 35, Color.white);
                art.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/Terrain/Crown_Terrain_" + (CrownTerrain)terrain + ".png");
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath("Assets/Resources/Crown/Art/UI/Crown_Editor_TerrainPalette.png"))
                    if (asset is Sprite sprite && sprite.name == ((CrownTerrain)terrain).ToString()) art.sprite = sprite;
                if (art.sprite == null) throw new InvalidOperationException("Missing terrain palette art " + terrain);
                art.type = Image.Type.Simple; art.preserveAspect = false;
                RefText("TerrainCaption", frame.transform, terrain == 4 ? "CROWN_EDITOR_Rock" : CrownMapEditingRules.TerrainLocKey((CrownTerrain)terrain), 1, 38, 48, 11, 9, CrownUiEditor.Paper);
                var selected = RefImage("SelectedFrame", frame.transform, 0, 0, 50, 50, Color.clear);
                Border(selected.rectTransform, new Color(1, .82f, .32f), RefX(1));
                selected.gameObject.SetActive(false); v.TerrainSelectionFrames[terrain] = selected;
                v.TerrainButtons[terrain] = button;
            }
            RefDivider("ToolDivider", terrainPanel, 8, 213, 111);
            v.Select = RefButton("Select", terrainPanel, "", 16, 221, 37, 29);
            AddEditorIcon(v.Select.transform, "Select", 5, 1, 27, 27);
            RefText("SelectCaption", terrainPanel, "CROWN_EDITOR_Select", 14, 251, 41, 13, 9, Gold);
            v.Erase = RefButton("Erase", terrainPanel, "", 73, 221, 37, 29);
            AddEditorIcon(v.Erase.transform, "Erase", 5, 1, 27, 27);
            RefText("EraseCaption", terrainPanel, "CROWN_EDITOR_Erase", 71, 251, 41, 13, 9, CrownUiEditor.Paper);
            v.CurrentTerrain = RefText("CurrentTerrain", root, "", 16, 464, 360, 15, 9, CrownUiEditor.Paper);
            v.CurrentTerrain.gameObject.SetActive(false); // Existing feedback is also displayed in the bottom status bar.
            BuildCatalog(v, body);
            BuildUnits(v,body);
        }
        private static void AddEditorIcon(Transform parent, string name, float x, float y, float w, float h)
        {
            var image = RefImage("Icon", parent, x, y, w, h, Color.white);
            var sprites = AssetDatabase.LoadAllAssetsAtPath("Assets/Resources/Crown/Art/UI/Crown_Editor_ToolIcons.png");
            foreach (var asset in sprites) if (asset is Sprite sprite && sprite.name == name) image.sprite = sprite;
            if (image.sprite == null) throw new InvalidOperationException("Missing editor icon " + name);
            image.preserveAspect = true;
        }
    }
}
