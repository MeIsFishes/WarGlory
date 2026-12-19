using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static partial class CrownSkillRules
    {
        private static CrownAction? PlanBombardment(CrownBattleState state,CrownUnitState unit,CrownSkillCsvData skill,bool coordinated=false)
        {
            if(AvailableCells(state,unit,skill,out var range)!=null)return null;
            bool guarded=skill.AiPolicy==ECrownSkillAiPolicy.GuardedVolley;
            bool evaluateVolley=coordinated || guarded;
            var enemies=SimplePool<List<CrownUnitFootprint>>.Alloc();
            var densities=SimplePool<Dictionary<CrownCell,double>>.Alloc();
            var values=evaluateVolley?SimplePool<Dictionary<int,double>>.Alloc():null;
            var coverage=evaluateVolley?SimplePool<Dictionary<CrownUnitState,int>>.Alloc():null;
            Dictionary<CrownCell,double> pressure=null;
            values?.Clear();coverage?.Clear();
            enemies.Clear();densities.Clear();
            try
            {
                int reach=range.MaximumRange+CrownBoardRules.MovementRemaining(unit);
                int radius=(int)skill.CastCellBlackboard.GetLong("AreaRadius");
                var initial=evaluateVolley?CrownBoardRules.Footprint(unit):new CrownUnitFootprint(unit.Cell);
                foreach(var other in state.Units)
                {
                    var footprint=CrownBoardRules.Footprint(other);
                    if(other.Hp>0 && CrownTeamRules.IsEnemy(state,unit.Owner,other.Owner) &&
                        footprint.DistanceTo(initial)<=reach+2*radius)
                        enemies.Add(footprint);
                }
                if(enemies.Count==0)return null;
                int shots=evaluateVolley?ScatterTargets(CrownBoardRules.UnitData(unit),skill,skill.TargetBlackboard)??0:0;
                var map=CrownBoardRules.Map(state);
                using var reachable=CrownBoardRules.ReachableCells(state,unit,movementBudget:unit.Moved?0:(int?)null);
                if(guarded && reachable.Count>1)
                {
                    pressure=SimplePool<Dictionary<CrownCell,double>>.Alloc();
                    pressure.Clear();
                    EstimateExposure(state,unit,reachable,pressure);
                }
                var best=(density:0d,safety:0,range:0,travel:0);
                var origin=unit.Cell;var aim=unit.Cell;
                foreach(var position in reachable)
                {
                    var cell=position.Key;
                    if(CrownBoardRules.Occupant(state,unit,cell)!=null)continue;
                    var body=new CrownUnitFootprint(cell,initial.Width,initial.Height);
                    int safety=int.MaxValue;
                    foreach(var enemy in enemies)safety=Math.Min(safety,enemy.DistanceTo(body));
                    // A lone scatter shot rarely pays for exposing the crew. Prefer firing
                    // from behind nearby allies, while still taking a shot if surrounded.
                    double safetyFactor=1;
                    if(guarded)
                    {
                        safetyFactor=safety<=1?.45:safety==2?.7:safety==3?.85:1;
                        // Several enemies may need the same approach tile. Bound the risk
                        // discount so a dense volley still beats a much weaker safe shot.
                        if(pressure!=null && pressure.TryGetValue(cell,out double incoming))
                            safetyFactor*=1-.4*incoming/(incoming+unit.Hp+unit.Shield+unit.TemporaryShield);
                        foreach(var ally in state.Units)
                        {
                            if(ally.Owner!=unit.Owner || ally.Hp<=0 || ally==unit || CrownBoardRules.UnitData(ally).MaxRange!=1)continue;
                            if(body.DistanceTo(CrownBoardRules.Footprint(ally))<=2){safetyFactor*=1.08;break;}
                        }
                    }
                    for(int y=Math.Max(0,body.Top-range.MaximumRange);y<=Math.Min(map.Height-1,body.Bottom+range.MaximumRange);y++)
                    for(int x=Math.Max(0,cell.X-range.MaximumRange);x<=Math.Min(map.Width-1,body.Right+range.MaximumRange);x++)
                    {
                        var center=new CrownCell(x,y);int distance=body.DistanceTo(center);
                        if(distance<range.MinimumRange || distance>range.MaximumRange)continue;
                        // A radius-two square can clip the firing unit even at minimum range three.
                        if(shots>0 && x>=cell.X-radius && x<=body.Right+radius && y>=body.Top-radius && y<=body.Bottom+radius)continue;
                        if(!densities.TryGetValue(center,out double density))
                        {
                            var area=QueryCells(state,unit,skill,center,range:range);
                            try
                            {
                                coverage?.Clear();
                                int net=0;
                                foreach(var landing in area.HintCells)
                                {
                                    var occupant=CrownBoardRules.UnitAt(state,landing);
                                    if(occupant==null || occupant==unit)continue;
                                    if(shots>0)
                                    {
                                        coverage.TryGetValue(occupant,out int count);
                                        coverage[occupant]=count+1;
                                        continue;
                                    }
                                    net+=CrownTeamRules.IsEnemy(state,unit.Owner,occupant.Owner)?1:-1;
                                }
                                density=net/(double)Math.Max(1,area.HintCells.Count);
                                if(shots>0)density=VolleyValue(state,unit,skill,shots,area.HintCells.Count,coverage,values);
                            }
                            finally{area.CollectToPool();}
                            densities.Add(center,density);
                        }
                        if(density<=0)continue;
                        var score=(density*safetyFactor,safety,distance,-position.Value);
                        if(score.CompareTo(best)<=0)continue;
                        best=score;origin=cell;aim=center;
                    }
                }
                if(best.density<=0)return null;
                if(!origin.Equals(unit.Cell))
                {
                    var path=CrownBoardRules.Path(state,unit,origin);
                    if(path==null || CrownBoardRules.ValidatePath(state,unit,path,origin)!=null)return null;
                    return new CrownAction{Kind=CrownActionKind.Wait,Player=unit.Owner,Revision=state.Revision,Unit=unit.Id,Destination=origin,Path=path};
                }
                if(Error(state,unit,skill,null,aim)!=null)return null;
                return new CrownAction{Kind=CrownActionKind.Skill,SkillId=skill.Id,Player=unit.Owner,Revision=state.Revision,Unit=unit.Id,Destination=aim,Target=-1};
            }
            finally
            {
                range.CollectToPool();enemies.Clear();enemies.CollectToPool();densities.Clear();densities.CollectToPool();
                if(values!=null){values.Clear();values.CollectToPool();}
                if(coverage!=null){coverage.Clear();coverage.CollectToPool();}
                if(pressure!=null){pressure.Clear();pressure.CollectToPool();}
            }
        }

        // Reuse each enemy's next-turn attack area across
        // all firing positions, independently of the cached value of each aim point.
        private static void EstimateExposure(CrownBattleState state,CrownUnitState unit,
            CrownReachableSearch reachable,Dictionary<CrownCell,double> pressure)
        {
            var threatened=SimplePool<HashSet<CrownCell>>.Alloc();
            try
            {
                var crew=CrownBoardRules.UnitData(unit);
                int move=CrownBoardRules.MovementRemaining(unit);
                foreach(var enemy in state.Units)
                {
                    if(enemy.Hp<=0 || enemy.Owner<0 || !CrownTeamRules.IsEnemy(state,unit.Owner,enemy.Owner) ||
                        CrownBuffRules.IsFrozen(enemy) || CrownBuffRules.IsStunned(enemy))continue;
                    var stats=CrownBoardRules.UnitData(enemy);
                    int distance=CrownBoardRules.Footprint(enemy).DistanceTo(CrownBoardRules.Footprint(unit));
                    if(!stats.Scatter && stats.AttackIds.Length==1 &&
                        distance>move+CrownTechnologyEffects.MovementNextOwnTurn(state,enemy)+stats.MaxRange)continue;
                    CrownThreatRules.FillUnit(state,unit.Owner,enemy,true,true,threatened);
                    if(threatened.Count==0)continue;
                    int damage=Math.Max(1,CrownCombatRules.BaseDamage(stats,crew));
                    foreach(var cell in reachable.Keys)
                    {
                        if(!new CrownUnitFootprint(cell,crew).Intersects(threatened))continue;
                        pressure.TryGetValue(cell,out double current);
                        pressure[cell]=current+damage;
                    }
                }
            }
            finally{threatened.Clear();threatened.CollectToPool();}
        }

        // Scatter samples distinct cells. A large unit can cover several but takes at most one hit per volley.
        private static double VolleyValue(CrownBattleState state,CrownUnitState unit,CrownSkillCsvData skill,
            int shots,int cells,Dictionary<CrownUnitState,int> coverage,Dictionary<int,double> values)
        {
            double total=0;
            foreach(var pair in coverage)
            {
                var victim=pair.Key;
                if(!values.TryGetValue(victim.Id,out double value))
                {
                    var attack=new CrownAttackProfile(CrownBoardRules.UnitData(unit),skill.AttackId);
                    var payload=CrownAttackData.CreateForTarget(state,unit,victim,attack);
                    try
                    {
                        int shield=victim.Shield+CrownTemporaryShieldRules.Available(victim,attack.EffectiveTags);
                        double kill=CrownCombatRules.KillProbability(payload.Minimum,payload.Maximum,1,victim.Hp,shield,
                            payload.Bonus,payload.Armor,0,payload.Reduction,payload.RollInfo.Mode);
                        value=Math.Min(victim.Hp+shield,payload.ExpectedDamage)+18*kill;
                        if(!CrownTeamRules.IsEnemy(state,unit.Owner,victim.Owner))value*=-1.25;
                        else if(skill.AiPolicy==ECrownSkillAiPolicy.ThreatVolley)
                        {
                            // Break ties between clusters by the attack prevented on a lethal hit.
                            var stats=CrownBoardRules.UnitData(victim);
                            if(CrownBuffRules.IsFrozen(victim) || CrownBuffRules.IsStunned(victim))value*=.65;
                            else value+=kill*Math.Min(14,.45*stats.Attack*stats.Strikes);
                        }
                        values.Add(victim.Id,value);
                    }
                    finally{payload.Release();}
                }
                double miss=1;
                for(int i=0;i<shots && i<cells && miss>0;i++)
                    miss*=(cells-i-pair.Value)/(double)(cells-i);
                total+=(1-miss)*value;
            }
            return total;
        }

        private static CrownAction? PlanChainSpell(CrownBattleState state,CrownUnitState unit,Dictionary<string,double> weights,
            TaskContextCrownAi planner=null)
        {
            CrownAction? best=null;double bestScore=0;
            bool comparedAttack=false;
            using var reachable=ObjectPool<CrownReachableSearch>.Alloc();
            foreach(var entry in weights)
            {
                var skill=DataApi.GetData<CrownSkillCsvData>(entry.Key);
                bool field=planner!=null && skill.AiPolicy==ECrownSkillAiPolicy.MobileChain;
                if(AvailableCells(state,unit,skill,out var range)!=null)continue;
                try
                {
                    var weapon=new CrownAttackProfile(CrownBoardRules.UnitData(unit),skill.AttackId);
                    if(field && !comparedAttack)
                    {
                        bestScore=Math.Max(6,FieldDirectAttackValue(state,unit,reachable));
                        comparedAttack=true;
                    }
                    foreach(var target in state.Units)
                    {
                        if(target.Hp<=0)continue;
                        if(TargetProblem(range,target,target.Cell)!=null)continue;
                        var preview=PreviewTargets(state,unit,skill,target,target.Cell);
                        try
                        {
                            if(preview.Problem!=null)continue;
                            double value=0;
                            foreach(var step in preview.ChainSteps)
                            {
                                var recipient=CrownBoardRules.UnitAt(state,step.Footprint.Anchor);
                                if(preview.ChainSpec.Healing)
                                    value+=CrownHealingRules.Expected(unit,recipient,skill.AttackId);
                                else if(field)value+=FieldHitValue(state,unit,recipient,weapon);
                                else
                                {
                                    var payload=CrownAttackData.CreateForTarget(state,unit,recipient,weapon);
                                    try{value+=Math.Min(recipient.Hp+recipient.Shield+CrownTemporaryShieldRules.Available(recipient,weapon.EffectiveTags),payload.ExpectedDamage);}
                                    finally{payload.CollectToPool();}
                                }
                            }
                            double score=value*entry.Value;
                            if(score<=bestScore)continue;
                            bestScore=score;
                            best=new CrownAction{Kind=CrownActionKind.Skill,SkillId=skill.Id,Player=unit.Owner,Revision=state.Revision,Unit=unit.Id,Destination=target.Cell,Target=target.Id};
                        }
                        finally{preview.CollectToPool();}
                    }
                    if(field && !unit.Moved)
                    {
                        var move=ChainApproach(planner,unit,skill,range,weapon,entry.Value,ref bestScore,reachable);
                        if(move.HasValue)best=move;
                    }
                }
                finally{range.CollectToPool();}
            }
            return best;
        }
    }
}
