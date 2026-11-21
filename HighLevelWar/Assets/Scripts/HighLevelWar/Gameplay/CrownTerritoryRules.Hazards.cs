using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static partial class CrownTerritoryRules
    {
        /// <summary>One batch per ending seat, using actual player territory before any victim is removed.</summary>
        public static void ResolveEndTurnHazards(CrownBattleState state)
        {
            if(state.CurrentPlayer<0 || state.CurrentPlayer>=state.Armies.Length)return;
            if(state.Territory==null)Refresh(state);else FlushDirty(state);
            var endingFaction=state.Armies[state.CurrentPlayer].Info.Faction;
            var victims=SimplePool<List<(CrownUnitState Unit,CrownFactionCsvData Source)>>.Alloc();
            victims.Clear();
            try
            {
                foreach(var source in DataApi.GetEnumerator<CrownFactionCsvData>())
                {
                    if(source.TerritoryEndTurnLifeLoss<=0 || source.Id==endingFaction)continue;
                    foreach(var unit in state.Units)
                    {
                        if(unit.Hp<=0 || unit.Owner>=0 && state.Armies[unit.Owner].Info.Faction==source.Id)continue;
                        var footprint=CrownBoardRules.Footprint(unit);
                        for(int i=0;i<footprint.Width*footprint.Height;i++)
                        {
                            int owner=state.Territory.OwnerAt(footprint.CellAt(i));
                            if(owner<0 || state.Armies[owner].Info.Faction!=source.Id || !CrownTeamRules.IsEnemy(state,owner,unit.Owner))continue;
                            victims.Add((unit,source));break;
                        }
                    }
                }
                using(var resources=CrownResourceRules.Batch(state))
                    foreach(var victim in victims)
                        CrownCombatRules.ApplyLifeLoss(state,victim.Unit,victim.Source.TerritoryEndTurnLifeLoss,victim.Source.TerritoryDamageNameKey);
            }
            finally{victims.Clear();victims.CollectToPool();}
            // References in the batch have been released before dead pooled units are collected.
            CrownFormationRules.Refresh(state);
            CrownCombatRules.CollectDead(state);
        }
    }
}
