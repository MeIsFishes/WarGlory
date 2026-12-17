using System;
using BbxCommon;
using System.Collections.Generic;
namespace HighLevelWar
{
    /// <summary>Only known enemies and known obstacles influence this range illustration. No attack or RNG is executed.</summary>
    public static class CrownThreatRules
    {
        public static void Fill(CrownBattleState state,int observer,bool afterMove,HashSet<CrownCell> result)
        {
            result.Clear();
            foreach(var unit in state.Units)
                AppendUnit(state,observer,unit,afterMove,false,result);
        }
        /// <summary>Known reach for one unit. Next-own-turn mode excludes expired movement buffs,
        /// reloading units and passive guards, and includes possible scatter landing cells.
        /// It ignores unit occupancy conservatively: units may vacate their cells before then.</summary>
        public static void FillUnit(CrownBattleState state,int observer,CrownUnitState unit,bool afterMove,bool nextOwnTurn,HashSet<CrownCell> result)
        {
            result.Clear();AppendUnit(state,observer,unit,afterMove,nextOwnTurn,result);
        }
        private static void AppendUnit(CrownBattleState state,int observer,CrownUnitState unit,bool afterMove,bool nextOwnTurn,HashSet<CrownCell> result)
        {
            if(unit==null || unit.Hp<=0 || !CrownTeamRules.IsEnemy(state,unit.Owner,observer))return;
            var map=CrownBoardRules.Map(state);
            var data=CrownBoardRules.UnitData(unit);if(data.Strikes<=0)return;
            if(nextOwnTurn && unit.Owner<0)return;
            foreach(var id in data.AttackIds)
            {
            var attack=new CrownAttackProfile(data,id);if(attack.Definition.IsHealing || attack.Definition.SkillOnly)continue;
            if(nextOwnTurn && attack.Definition.Reload && state.Armies[unit.Owner].Info.OwnTurn+1<unit.NextAttackTurn)continue;
            if(!nextOwnTurn && attack.Definition.Reload && CrownBuffRules.CannotAttack(state,unit))continue;
            var ranges=result;
            if(nextOwnTurn && attack.Definition.Scatter)
            {ranges=SimplePool<HashSet<CrownCell>>.Alloc();ranges.Clear();}
            try
            {
                if(afterMove && unit.Owner>=0)
                {
                    using var origins=CrownBoardRules.ReachableCells(state,unit,nextOwnTurn?(int?)CrownTechnologyEffects.MovementNextOwnTurn(state,unit):null,nextOwnTurn);
                    foreach(var origin in origins.Keys)
                    {
                        if(!nextOwnTurn && CrownBoardRules.Occupant(state,unit,origin)!=null)continue;
                        AddRange(map,CrownBoardRules.Footprint(unit,origin),attack.MinRange,attack.MaxRange,ranges);
                    }
                }
                else AddRange(map,CrownBoardRules.Footprint(unit),attack.MinRange,attack.MaxRange,ranges);
                if(nextOwnTurn && attack.Definition.Scatter)
                    foreach(var center in ranges)foreach(var cell in CrownCombatRules.ScatterArea(state,center))result.Add(cell);
            }
            finally{if(ranges!=result){ranges.Clear();ranges.CollectToPool();}}
            }
        }
        private static void AddRange(CrownMapDefinition map,CrownUnitFootprint footprint,int min,int max,HashSet<CrownCell> result)
        {
            for(int y=(int)Math.Max(0,(long)footprint.Top-max);y<=Math.Min(map.Height-1,(long)footprint.Bottom+max);y++)
            for(int x=(int)Math.Max(0,(long)footprint.Anchor.X-max);x<=Math.Min(map.Width-1,(long)footprint.Right+max);x++)
            {var cell=new CrownCell(x,y);int distance=footprint.DistanceTo(cell);if(distance>=min && distance<=max)result.Add(cell);}
        }
    }
}
