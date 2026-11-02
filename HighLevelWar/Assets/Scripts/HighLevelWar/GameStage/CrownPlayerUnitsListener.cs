using BbxCommon;

namespace HighLevelWar
{
    public sealed class CrownPlayerUnitsListener : StageListenerBase
    {
        protected override void InitListener()
        {
            var battle=EcsApi.GetSingletonRawComponent<CrownBattleComponent>();
            AddVariableDirtyListener(battle.State.UnitChanges,change=>CrownPlayerEntities.UpdateUnits(battle,change));
        }
    }
}
