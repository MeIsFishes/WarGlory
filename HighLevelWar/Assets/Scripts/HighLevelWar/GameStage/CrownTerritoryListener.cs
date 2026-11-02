using BbxCommon;

namespace HighLevelWar
{
    public sealed class CrownTerritoryListener : StageListenerBase
    {
        protected override void InitListener()
        {
            var battle=EcsApi.GetSingletonRawComponent<CrownBattleComponent>();var state=battle.State;
            AddVariableDirtyListener(state.TerritoryInitialized,_=>Rebuild(battle));
            AddVariableDirtyListener(state.SettlementChanges,_=>Rebuild(battle));
            AddVariableDirtyListener(state.UnitChanges,change=>
            {
                if(state.TerritoryInitialized.Value!=0 && (change.Kind&CrownUnitChangeKind.Visibility)!=0)CrownTerritoryRules.Refresh(state,false);
            });
        }
        private static void Rebuild(CrownBattleComponent battle)
        {
            var state=battle.State;if(state.TerritoryInitialized.Value==0)return;
            CrownTerritoryRules.Refresh(state);
            foreach(var pair in battle.Players)pair.Value.GetRawComponent<CrownPlayerTerritoryComponent>().MutableCells.Clear();
            var territory=state.Territory;
            for(int i=0;i<territory.CellOwners.Count;i++)
                if(battle.Players.TryGetValue(territory.CellOwners[i],out var entity))
                    entity.GetRawComponent<CrownPlayerTerritoryComponent>().MutableCells.Add(new CrownCell(i%territory.Width,i/territory.Width));
            // Publish after global and every per-player projection agree.
            territory.Changed.SetValue(territory.Revision);
            foreach(var pair in battle.Players)
            {
                var own=pair.Value.GetRawComponent<CrownPlayerTerritoryComponent>();own.Changed.SetValue(territory.Revision);
            }
        }
    }
}
