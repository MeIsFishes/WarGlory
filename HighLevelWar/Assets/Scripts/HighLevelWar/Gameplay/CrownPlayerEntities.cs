using BbxCommon;

namespace HighLevelWar
{
    public static class CrownPlayerEntities
    {
        public static void Initialize(CrownBattleComponent battle)
        {
            Release(battle);
            var state=battle.State;
            foreach(var unit in state.Units)BindUnit(battle,unit);
            for(int p=0;p<state.Armies.Length;p++)
            {
                var army=state.Armies[p];if(army.Info.Control==CrownPlayerControl.Closed)continue;
                var entity=EcsApi.CreateEntity("CrownPlayers");battle.Players.Add(p,entity);
                var info=entity.AddRawComponent<CrownPlayerInfoComponent>();info.Player=p;info.Data=army.Info;
                entity.AddRawComponent<CrownPlayerEconomyComponent>().Data=army.Economy;
                entity.AddRawComponent<CrownPlayerProgressionComponent>().Data=army.Progression;
                entity.AddRawComponent<CrownPlayerAiComponent>().Data=army.Ai;
                var units=entity.AddRawComponent<CrownPlayerUnitsComponent>();
                foreach(var unit in state.Units)if(unit.Owner==p && unit.Hp>0)units.Add(unit);
                entity.AddRawComponent<CrownPlayerTerritoryComponent>();
            }
        }
        private static void BindUnit(CrownBattleComponent battle,CrownUnitState unit)
        {
            var entity=EcsApi.CreateEntity("CrownUnits");
            battle.UnitEntities.Add(unit.Id,entity);
            entity.AddRawComponent<CrownUnitBuffComponent>().Bind(unit);
        }

        public static void Release(CrownBattleComponent battle)
        {
            foreach(var entity in battle.UnitEntities.Values)entity.Destroy();
            battle.UnitEntities.Clear();
            foreach(var entity in battle.Players.Values)entity.Destroy();
            battle.Players.Clear();
        }
        internal static void UpdateUnits(CrownBattleComponent battle,CrownUnitChange change)
        {
            if((change.Kind&(CrownUnitChangeKind.Spawned|CrownUnitChangeKind.Removed|CrownUnitChangeKind.Died))==0)return;
            // Keep the entity through death responses, until the unit leaves the board.
            if((change.Kind&CrownUnitChangeKind.Removed)!=0 && battle.UnitEntities.Remove(change.UnitId,out var removed))
                removed.Destroy();
            foreach(var entity in battle.Players.Values)entity.GetRawComponent<CrownPlayerUnitsComponent>().Remove(change.UnitId);
            if((change.Kind&CrownUnitChangeKind.Spawned)==0)return;
            var unit=battle.State.Units.Find(u=>u.Id==change.UnitId);
            if(unit!=null && !battle.UnitEntities.ContainsKey(unit.Id))BindUnit(battle,unit);
            if(unit!=null && unit.Hp>0 && battle.Players.TryGetValue(unit.Owner,out var owner))owner.GetRawComponent<CrownPlayerUnitsComponent>().Add(unit);
        }
    }
}
