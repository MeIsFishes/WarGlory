using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    internal static class CrownForestPropagation
    {
        internal static void Search(CrownMapDefinition map,CrownCell origin,int range,List<(CrownCell Cell,int Depth)> result)
        {
            if(!map.InBounds(origin) || map.BaseTerrain(origin)!=CrownTerrain.Forest)return;
            var visited=SimplePool<HashSet<CrownCell>>.Alloc();
            visited.Clear();
            try
            {
                visited.Add(origin);
                result.Add((origin,0));
                for(int i=0;i<result.Count;i++)
                {
                    var entry=result[i];if(entry.Depth>=range)continue;
                    for(int y=-1;y<=1;y++)
                    for(int x=-1;x<=1;x++)
                    {
                        var cell=new CrownCell(entry.Cell.X+x,entry.Cell.Y+y);
                        if(map.InBounds(cell) && map.BaseTerrain(cell)==CrownTerrain.Forest && visited.Add(cell))
                            result.Add((cell,entry.Depth+1));
                    }
                }
            }
            finally{visited.Clear();visited.CollectToPool();}
        }
    }

    [TaskComment("沿八邻接同类树林搜索最短深度；查询和实际结算共用遍历，单位只受最近一格伤害")]
    public sealed class TaskOnceCrownSkillForestPropagation : TaskOnceBase
    {
        public bool Resolve;
        private CrownHitType hitType=CrownHitType.Inherit;
        public enum EField { Resolve,HitType }
        protected override void RegisterFields()
        {
            RegisterField(EField.Resolve,Resolve,(f,c)=>Resolve=ReadBool(f,c));
            RegisterField(EField.HitType,hitType,(f,c)=>hitType=ReadEnum<CrownHitType>(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var context=(TaskContextCrownSkill)TaskContext;
            var map=CrownBoardRules.Map(context.State);
            int range=checked((int)context.GetBlackBoardLongValue("Spread"));
            if(range<0)throw new InvalidOperationException("Forest propagation range cannot be negative");
            if(!Resolve)
            {
                context.Cells.RemoveAll(cell=>map.BaseTerrain(cell)!=CrownTerrain.Forest);
                context.HintCells.Clear();
                if(!context.Cells.Contains(context.Cell))return EOnceState.Succeeded;
            }
            var reached=SimplePool<List<(CrownCell Cell,int Depth)>>.Alloc();
            reached.Clear();
            try
            {
                CrownForestPropagation.Search(map,context.Cell,range,reached);
                if(!Resolve)
                {
                    foreach(var entry in reached)
                        if(CrownBoardRules.CellVisible(context.State,context.Unit.Owner,entry.Cell))context.HintCells.Add(entry.Cell);
                    return EOnceState.Succeeded;
                }
                if(reached.Count==0)return EOnceState.Failed;
                double retention=context.GetBlackBoardDoubleValue("SpreadRetention");
                string attackId=CrownTaskInputs.Text(context,"AttackId");
                if(retention<=0 || retention>1 || !double.IsFinite(retention) || string.IsNullOrEmpty(attackId))
                    throw new InvalidOperationException("Invalid forest propagation damage configuration");
                Apply(context,reached,attackId,retention);
                context.Resolved=true;
                return EOnceState.Succeeded;
            }
            finally{reached.Clear();reached.CollectToPool();}
        }

        private void Apply(TaskContextCrownSkill context,List<(CrownCell Cell,int Depth)> reached,string attackId,double retention)
        {
            var cells=new CrownPropagationCell[reached.Count];
            for(int i=0;i<cells.Length;i++)
            {
                var entry=reached[i];
                int mask=0;
                for(int player=0;player<context.State.Armies.Length;player++)
                    if(CrownBoardRules.CellVisible(context.State,player,entry.Cell))mask|=1<<player;
                cells[i]=new CrownPropagationCell{Cell=entry.Cell,Depth=entry.Depth,VisibilityMask=mask};
            }
            CrownBattleLog.Add(context.State,new CrownBattleEvent{Kind="技能动画",Actor=context.Unit.Id,
                PropagationCells=cells,PropagationSkillId=context.Skill.Id,
                Target=context.Target?.Id??context.Unit.Id,Cell=context.Cell,SubjectId=context.Skill.AnimationGroup});
            var struck=SimplePool<HashSet<int>>.Alloc();
            struck.Clear();
            try
            {
                foreach(var entry in reached)
                {
                    var target=CrownBoardRules.UnitAt(context.State,entry.Cell);
                    if(target==null || target.Hp<=0 || !struck.Add(target.Id))continue;
                    CrownCombatRules.SkillImpact(context.State,context.Unit,target,attackId,Math.Pow(retention,entry.Depth),hitType);
                }
            }
            finally{struck.Clear();struck.CollectToPool();}
        }
        protected override void OnTaskCollect(){Resolve=false;hitType=CrownHitType.Inherit;}
    }
}
