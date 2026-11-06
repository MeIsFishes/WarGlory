using BbxCommon;

namespace HighLevelWar
{
    public sealed class CrownTerritoryListener : StageListenerBase
    {
        protected override void InitListener()
        {
            var battle=EcsApi.GetSingletonRawComponent<CrownBattleComponent>();var state=battle.State;
            AddVariableDirtyListener(state.TerritoryInitialized,_=>Rebuild(battle));
            AddVariableDirtyListener(state.SettlementChanges,change=>
            {
                if(state.TerritoryInitialized.Value==0)return;
                var definition=CrownBoardRules.Map(state).Buildings.Find(b=>b.Id==change.BuildingId);
                if(definition!=null)CrownTerritoryRules.MarkDirty(state,definition);
            });
            AddVariableDirtyListener(battle.PresentationCompleted,_=>Flush(battle));
            AddVariableDirtyListener(state.UnitChanges,change=>
            {
                if(state.TerritoryInitialized.Value!=0 && (change.Kind&CrownUnitChangeKind.Visibility)!=0)CrownTerritoryRules.RefreshObserved(state);
            });
        }
        private static void Rebuild(CrownBattleComponent battle)
        {
            var state=battle.State;if(state.TerritoryInitialized.Value==0)return;
            CrownTerritoryRules.Refresh(state);
            Publish(battle);
        }
        public static void Flush(CrownBattleComponent battle,CrownBuildingDefinition settlement=null)
        {
            if(battle.State.TerritoryInitialized.Value==0)return;
            if(CrownTerritoryRules.FlushDirty(battle.State,settlement))Publish(battle,false);
        }
        private static void Publish(CrownBattleComponent battle,bool rebuild=true)
        {
            var state=battle.State;
            var territory=state.Territory;
            if(rebuild)
            {
                foreach(var pair in battle.Players)pair.Value.GetRawComponent<CrownPlayerTerritoryComponent>().MutableCells.Clear();
                for(int i=0;i<territory.CellOwners.Count;i++)
                    if(battle.Players.TryGetValue(territory.CellOwners[i],out var entity))
                        entity.GetRawComponent<CrownPlayerTerritoryComponent>().MutableCells.Add(new CrownCell(i%territory.Width,i/territory.Width));
            }
            else foreach(var change in territory.RecalculatedCells)
            {
                int owner=territory.CellOwners[change.Index];if(owner==change.PreviousOwner)continue;
                var cell=new CrownCell(change.Index%territory.Width,change.Index/territory.Width);
                if(battle.Players.TryGetValue(change.PreviousOwner,out var previous))previous.GetRawComponent<CrownPlayerTerritoryComponent>().MutableCells.Remove(cell);
                if(battle.Players.TryGetValue(owner,out var current))current.GetRawComponent<CrownPlayerTerritoryComponent>().MutableCells.Add(cell);
            }
            // Publish after global and every per-player projection agree.
            territory.Changed.SetValue(territory.Revision);
            foreach(var pair in battle.Players)
            {
                var own=pair.Value.GetRawComponent<CrownPlayerTerritoryComponent>();own.Changed.SetValue(territory.Revision);
            }
        }
    }
}
