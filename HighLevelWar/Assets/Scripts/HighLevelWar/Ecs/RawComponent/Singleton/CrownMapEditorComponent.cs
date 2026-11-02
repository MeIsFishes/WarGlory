using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public enum ECrownMapEditorTool { Select, Terrain, Erase, Settlement, Unit }

    /// <summary>The editor Stage owns the only mutable authoring session.</summary>
    public sealed class CrownMapEditorComponent : EcsSingletonRawComponent
    {
        public CrownMapDefinition Draft;
        public ECrownMapEditorTool Tool;
        public CrownTerrain Terrain;
        public CrownCell SelectedCell;
        public string SelectedBuildingId, SelectedTemplateId, Notice, MovingBuildingId;
        public string SelectedModelId;
        public int CatalogFilter;
        public bool HasSelectedCell;
        public string SelectedUnitId, UnitSearch;
        public CrownCell SelectedUnitCell;
        public bool HasSelectedUnit, MovingUnit;
        public int UnitOwner=-1, UnitFactionFilter=-1;
        public readonly ListenableVariable<int> Changed = new(0);
        public readonly List<string> Undo = new(), Redo = new();
        public string TransactionBefore, SavedSnapshot;
        public int MapRevision;
        public string EditingSettlementId, SelectedConstructionRouteId, SelectedConstructionStageId;
        public CrownSettlementMenuDefinition EditingMenu;
        public int ConstructionEditingRevision;
        public int ConstructionBufferRevision, EffectsEditingRevision;
        public string EffectsRouteId, EffectsStageId, SelectedConstructionEffectId;
        public List<CrownSettlementEffectDefinition> EditingEffects;
        public readonly List<string> ConstructionPreviewStages=new();

        protected override void OnSingletonAllocate()
        {
            Tool = ECrownMapEditorTool.Select;
            Terrain = CrownTerrain.Plain;
            Changed.SetValue(0);
        }

        protected override void OnSingletonCollect()
        {
            Changed.MakeInvalid();
            Draft = null;
            Undo.Clear();
            Redo.Clear();
            TransactionBefore = SavedSnapshot = null;
            SelectedBuildingId = SelectedTemplateId = Notice = MovingBuildingId = null;
            SelectedModelId=null;
            CatalogFilter = 0;
            HasSelectedCell = false;
            SelectedUnitId=UnitSearch=null;HasSelectedUnit=MovingUnit=false;
            SelectedUnitCell=default;UnitOwner=UnitFactionFilter=-1;
            SelectedCell = default;
            MapRevision = 0;
            CrownSettlementMenuRules.Close(this);
        }
    }
}
