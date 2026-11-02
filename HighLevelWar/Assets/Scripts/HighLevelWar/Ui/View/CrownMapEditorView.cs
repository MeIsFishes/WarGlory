using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownMapEditorView : UiViewBase
    {
        public CrownMapPreviewMaterials Materials;
        public GameObject TerrainPanel, CatalogPanel, MapProperties, SettlementProperties;
        public Button TerrainTab, SettlementTab, UnitTab, CatalogFilter, MoveSettlement, DeleteSettlement, ApplySettlement, SpawnPrevious, SpawnNext, EditBuildings;
        public Toggle SpawnToggle;
        public ScrollRect CatalogScroll;
        public UiList CatalogRows, PlacementMarks, SpawnLabels;
        public Image PlacementModel, SettlementModel;
        public TMP_InputField SettlementName, SettlementFood, SettlementGold;
        public Button SettlementVariant,PlacementVariant;
        public TextMeshProUGUI SettlementDetails, SpawnDetails, ToolHeading, PropertyHeading;
        public RectTransform MapViewport, CanvasMap, Selection;
        public Image MapImage;
        public UiEventListener MapEvents;
        public GameObject ToolsPanel, PropertiesPanel, FilePanel, UnsavedPanel, CropPanel;
        public Button Back, NewMap, OpenMap, Save, SaveAs, Undo, Redo, Resize;
        public Button ToggleTools, ToggleProperties, Select, Erase, ZoomIn, ZoomOut, Fit;
        public UiEventListener EditBuildingsHover;
        public UiEventListener SpawnToggleHover;
        public UiEventListener UnitOwnerHover, SelectedUnitOwnerHover;
        public GameObject UnitPanel, UnitProperties;
        public ScrollRect UnitScroll;
        public UiList UnitRows;
        public Button[] UnitFactionButtons;
        public Image[] UnitFactionFrames;
        public Button UnitOwnerPrevious, UnitOwnerNext, UnitSelect, UnitCancel;
        public Button SelectedUnitOwnerPrevious, SelectedUnitOwnerNext, ApplyUnit, MoveUnit, DeleteUnit;
        public TMP_InputField UnitSearch, UnitHp, UnitShield;
        public TextMeshProUGUI UnitOwner, UnitCount, UnitEmpty, UnitName, UnitCoordinates, SelectedUnitOwner, UnitStatsHelp, UnitReplacement;
        public Image UnitGhost, UnitPortrait;
        public GameObject ToolsBody;
        public TextMeshProUGUI EditorMapName, MapSize;
        public RectTransform ToolsChevron;
        public Image[] TerrainSelectionFrames;
        public Image[] TabSelectionFrames;
        public ScrollRect TerrainScroll;
        public Button CatalogSpawnFilter;
        public RectTransform ToolHeaderDivider;
        public Button FileClose, LeaveSave, LeaveDiscard, LeaveCancel;
        public Button CropApply, CropCancel;
        public Button[] TerrainButtons;
        public TMP_InputField MapName, Description, Width, Height;
        public TextMeshProUGUI Status, Coordinates, Zoom, CurrentTerrain, Validation, FileTitle;
        public ScrollRect FileScroll, CropScroll, ValidationScroll;
        public UiList Files, GridLines, CropMarks;
        public TextMeshProUGUI CropMessage, CropDetails, LeaveMessage;
        public override Type GetControllerType() => typeof(CrownMapEditorController);
    }
}
