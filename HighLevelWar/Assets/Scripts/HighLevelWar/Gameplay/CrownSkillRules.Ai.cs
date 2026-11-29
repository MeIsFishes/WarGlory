using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static partial class CrownSkillRules
    {
        private static CrownAction? PlanBombardment(CrownBattleState state,CrownUnitState unit,CrownSkillCsvData skill)
        {
            if(AvailableCells(state,unit,skill,out var range)!=null)return null;
            var enemies=SimplePool<List<CrownUnitFootprint>>.Alloc();
            var densities=SimplePool<Dictionary<CrownCell,double>>.Alloc();
            enemies.Clear();densities.Clear();
            try
            {
                int reach=range.MaximumRange+CrownBoardRules.MovementRemaining(unit);
                int radius=(int)skill.CastCellBlackboard.GetLong("AreaRadius");
                foreach(var other in state.Units)
                {
                    var footprint=CrownBoardRules.Footprint(other);
                    if(other.Hp>0 && CrownTeamRules.IsEnemy(state,unit.Owner,other.Owner) &&
                        footprint.DistanceTo(unit.Cell)<=reach+2*radius && CrownBoardRules.UnitVisible(state,unit.Owner,other))
                        enemies.Add(footprint);
                }
                if(enemies.Count==0)return null;
                var map=CrownBoardRules.Map(state);
                var reachable=CrownBoardRules.ReachableCosts(state,unit,visibilityPlayer:unit.Owner,movementBudget:unit.Moved?0:(int?)null);
                var best=(density:0d,safety:0,range:0,travel:0);
                var origin=unit.Cell;var aim=unit.Cell;
                foreach(var position in reachable)
                {
                    var cell=position.Key;
                    if(CrownBoardRules.Occupant(state,unit,cell,false,true,unit.Owner)!=null)continue;
                    int safety=int.MaxValue;
                    foreach(var enemy in enemies)safety=Math.Min(safety,enemy.DistanceTo(cell));
                    for(int y=Math.Max(0,cell.Y-range.MaximumRange);y<=Math.Min(map.Height-1,cell.Y+range.MaximumRange);y++)
                    for(int x=Math.Max(0,cell.X-range.MaximumRange);x<=Math.Min(map.Width-1,cell.X+range.MaximumRange);x++)
                    {
                        var center=new CrownCell(x,y);int distance=cell.Distance(center);
                        if(distance<range.MinimumRange || distance>range.MaximumRange)continue;
                        if(!densities.TryGetValue(center,out double density))
                        {
                            var area=QueryCells(state,unit,skill,center,range:range);
                            try
                            {
                                int net=0;
                                foreach(var landing in area.HintCells)
                                {
                                    if(!CrownBoardRules.CellVisible(state,unit.Owner,landing)){net=0;break;}
                                    var occupant=CrownBoardRules.UnitAt(state,landing);
                                    if(occupant==null || occupant==unit || !CrownBoardRules.UnitVisible(state,unit.Owner,occupant))continue;
                                    net+=CrownTeamRules.IsEnemy(state,unit.Owner,occupant.Owner)?1:-1;
                                }
                                density=net/(double)Math.Max(1,area.HintCells.Count);
                            }
                            finally{area.CollectToPool();}
                            densities.Add(center,density);
                        }
                        if(density<=0)continue;
                        var score=(density,safety,distance,-position.Value);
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
            }
        }

        private static CrownAction? PlanChainSpell(CrownBattleState state,CrownUnitState unit,Dictionary<string,double> weights)
        {
            CrownAction? best=null;double bestScore=0;
            foreach(var entry in weights)
            {
                var skill=DataApi.GetData<CrownSkillCsvData>(entry.Key);
                if(AvailableCells(state,unit,skill,out var range)!=null)continue;
                try
                {
                    var weapon=new CrownAttackProfile(CrownBoardRules.UnitData(unit),skill.AttackId);
                    foreach(var target in state.Units)
                    {
                        if(target.Hp<=0 || !CrownBoardRules.UnitVisible(state,unit.Owner,target))continue;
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
                }
                finally{range.CollectToPool();}
            }
            return best;
        }
    }
}
