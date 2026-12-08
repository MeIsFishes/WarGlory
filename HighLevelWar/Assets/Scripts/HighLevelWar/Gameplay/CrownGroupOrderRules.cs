using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public sealed class CrownUnitOrderPlan : PooledObject
    {
        public int Unit,Target=-1;
        public string Building;
        public CrownActionKind Kind;
        public CrownCell Origin,Destination;
        public readonly List<CrownCell> Path=new();
        protected override void OnCollect(){Unit=0;Target=-1;Building=null;Kind=default;Origin=Destination=default;Path.Clear();}
    }
    public static class CrownGroupOrderRules
    {
        public static void Clear(List<CrownUnitOrderPlan> plans){foreach(var plan in plans)plan.CollectToPool();plans.Clear();}
        public static List<CrownCell> MarchPath(CrownBattleState s,CrownUnitState unit,CrownCell goal,ISet<CrownCell> reserved=null,Vector2? goalCenter=null)
        {
            if(!CrownBoardRules.Map(s).InBounds(goal))return null;
            if(goalCenter.HasValue && CrownBoardRules.Footprint(unit).IsMultiCell)
            {
                // Reachable already accounts for the entire footprint, terrain, budget and reservations.
                var cells=CrownBoardRules.Reachable(s,unit,out var parents,reserved:reserved);
                var best=unit.Cell;float distance=float.PositiveInfinity;int cost=int.MaxValue;
                foreach(var candidate in cells)
                {
                    var footprint=CrownBoardRules.Footprint(unit,candidate.Key);
                    if(footprint.Intersects(reserved) || CrownBoardRules.Occupant(s,unit,candidate.Key,false,true)!=null)continue;
                    float next=(footprint.Center-goalCenter.Value).sqrMagnitude;
                    if(next>distance || next==distance && (candidate.Value>cost || candidate.Value==cost &&
                        (candidate.Key.Y>best.Y || candidate.Key.Y==best.Y && candidate.Key.X>=best.X)))continue;
                    best=candidate.Key;distance=next;cost=candidate.Value;
                }
                if(float.IsPositiveInfinity(distance))return null;
                var path=new List<CrownCell>();
                for(var cell=best;!cell.Equals(unit.Cell);cell=parents[cell])path.Add(cell);
                path.Reverse();return path;
            }
            return CrownBoardRules.Path(s,unit,goal,reserved:reserved,nearestReachable:true);
        }

        public static void Build(CrownBattleComponent battle,IReadOnlyList<int> units,CrownCell goal,List<CrownUnitOrderPlan> plans,string attackId=null,Vector2? goalCenter=null)
        {
            Clear(plans);var state=battle.State;var target=CrownBoardRules.UnitAt(state,goal);
            if(target!=null && !CrownBoardRules.UnitVisible(state,state.CurrentPlayer,target))target=null;
            var building=CrownBoardRules.BuildingAt(state,goal);
            var reserved=SimplePool<HashSet<CrownCell>>.Alloc();reserved.Clear();
            try
            {
                foreach(var flight in battle.Movements)Reserve(flight.Action.Unit,flight.Action.Destination);
                foreach(var queued in battle.Commands)if(queued.QueuedIntent)Reserve(queued.Unit,queued.Destination);
                foreach(int id in units)
                {
                    var unit=state.Units.Find(x=>x.Id==id);
                    if(unit==null || unit.Owner!=state.CurrentPlayer || unit.Acted || unit.Hp<=0 || battle.UnitQueued(id))continue;
                    var kind=CrownActionKind.Wait;CrownCell destination=goal;List<CrownCell> path;
                    bool enemy=target!=null && CrownTeamRules.IsEnemy(state,unit.Owner,target.Owner);
                    bool healing=target!=null && !enemy && CrownBoardRules.UnitData(unit).Healer;
                    var fortification=enemy?CrownSettlementDefenseRules.ProtectingSite(state,unit.Owner,target,goal):building;
                    if(!healing && CrownSettlementDefenseRules.IsTarget(state,unit,fortification))
                    {
                        if(CrownSettlementDefenseRules.AttackPosition(state,unit,fortification,out destination,attackId,reserved))
                        {path=CrownBoardRules.Path(state,unit,destination,reserved:reserved);kind=CrownActionKind.AttackSettlementDefense;}
                        else path=MarchPath(state,unit,goal,reserved,goalCenter);
                    }
                    else if(enemy || healing)
                    {
                        if(CrownBoardRules.AttackPosition(state,unit,target,out destination,attackId,healing,reserved))
                        {path=CrownBoardRules.Path(state,unit,destination,null,reserved);kind=healing?CrownActionKind.Heal:CrownActionKind.Attack;}
                        else path=MarchPath(state,unit,goal,reserved,goalCenter);
                    }
                    else path=MarchPath(state,unit,goal,reserved,goalCenter);
                    if(path==null || kind==CrownActionKind.Wait && path.Count==0)continue;
                    if(path.Count>0)destination=path[path.Count-1];else destination=unit.Cell;
                    var plan=ObjectPool<CrownUnitOrderPlan>.Alloc();plan.Unit=id;plan.Kind=kind;plan.Target=target?.Id??-1;plan.Origin=unit.Cell;plan.Destination=destination;plan.Path.AddRange(path);plans.Add(plan);
                    if(kind==CrownActionKind.AttackSettlementDefense)plan.Building=fortification.Id;
                    Reserve(unit.Id,destination);
                }
            }
            finally{reserved.Clear();reserved.CollectToPool();}
            void Reserve(int id,CrownCell anchor)
            {
                var actor=state.Units.Find(x=>x.Id==id);if(actor==null)return;
                var footprint=CrownBoardRules.Footprint(actor,anchor);
                for(int i=0;i<footprint.Width*footprint.Height;i++)reserved.Add(footprint.CellAt(i));
            }
        }
    }
}
