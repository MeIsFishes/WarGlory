using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    [Serializable]
    public sealed class CrownAiFront
    {
        public string TargetBuilding,SupportBuilding;
        public CrownCell Objective,SupportPoint,Strongpoint;
        public int Distance,Food,Gold,Defense,PassageWidth;
        public long EnemyPower,FriendlyPower;
        public bool Headquarters,Unknown,Contested;
        public double Score;
        public List<CrownCell> Path=new List<CrownCell>();
        public CrownAiFront() { }
    }

    public enum ECrownFrontMetric { Food,Gold,Headquarters,Distance,EnemyPower,FriendlyPower,Defense,NarrowPassage,Unknown,Contested }

    internal static class CrownAiFrontPlanning
    {
        internal static void Validate(CrownBattleState state,CrownArmyState army)
        {
            var fronts=army.Ai.AiCampaign?.Fronts;
            if(army.Ai.AiCampaign==null)return;
            var map=CrownBoardRules.Map(state);
            if(fronts==null || fronts.Count>map.Buildings.Count)throw new ArgumentException("Invalid AI fronts");
            var targets=SimplePool<HashSet<string>>.Alloc();targets.Clear();
            var cells=SimplePool<HashSet<CrownCell>>.Alloc();cells.Clear();
            try
            {
                foreach(var front in fronts)
                {
                    if(front==null)throw new ArgumentException("Null AI front");
                    var target=map.Buildings.Find(b=>b.Id==front.TargetBuilding);
                    var support=map.Buildings.Find(b=>b.Id==front.SupportBuilding);
                    if(target==null || support==null || !targets.Add(front.TargetBuilding) ||
                        !front.Objective.Equals(target.Anchor) || !front.SupportPoint.Equals(support.Anchor) ||
                        !map.InBounds(front.Strongpoint) || front.Distance<0 || front.Food<0 || front.Gold<0 ||
                        front.EnemyPower<0 || front.FriendlyPower<0 || front.Defense<0 || front.Defense>1 ||
                        front.PassageWidth<0 || front.PassageWidth>4 || double.IsNaN(front.Score) || double.IsInfinity(front.Score) ||
                        front.Path==null || front.Path.Count==0 || front.Path.Count>map.Width*map.Height)
                        throw new ArgumentException("Invalid AI front facts");
                    if(!front.Path[0].Equals(front.SupportPoint) || !front.Path.Contains(front.Strongpoint) ||
                        !target.Contains(front.Path[front.Path.Count-1]))
                        throw new ArgumentException("Invalid AI front endpoints");
                    cells.Clear();
                    for(int i=0;i<front.Path.Count;i++)
                        if(!map.InBounds(front.Path[i]) || !cells.Add(front.Path[i]) ||
                            i>0 && front.Path[i-1].Distance(front.Path[i])!=1)
                            throw new ArgumentException("Invalid AI front path");
                    // Ownership, observed forces and terrain can change before the next planning pass.
                    // Validate the current plan's structure, not whether its old objective is still desirable.
                }
            }
            finally{targets.Clear();targets.CollectToPool();cells.Clear();cells.CollectToPool();}
        }

        internal static void Clear(TaskContextCrownAi c)
        {
            foreach(var front in c.FrontCandidates)
            {front.Path.Clear();front.TargetBuilding=front.SupportBuilding=null;SimplePool<CrownAiFront>.Collect(front);}
            c.FrontCandidates.Clear();
        }

        internal static void Collect(TaskContextCrownAi c,int enemyPadding,int supportPadding,int advancePercent,bool includeFriendly=false)
        {
            Clear(c);var s=c.State;int player=s.CurrentPlayer;var map=CrownBoardRules.Map(s);var navigation=CrownNavigationCache.For(s);
            var goals=SimplePool<List<CrownCell>>.Alloc();goals.Clear();
            try
            {
                for(int index=0;index<map.Buildings.Count;index++)
                {
                    var target=map.Buildings[index];int owner=s.Intel[player].BuildingOwners[index];
                    if(!includeFriendly && CrownTeamRules.SameTeam(s,owner,player))continue;
                    goals.Clear();goals.Add(target.Anchor);goals.AddRange(target.Members);
                    var distances=CrownAiPlanner.Distances(s,goals);
                    CrownBuildingDefinition support=null;int best=int.MaxValue;
                    foreach(var building in map.Buildings)
                    {
                        if(CrownBoardRules.Building(s,building.Id).Owner!=player)continue;
                        int distance=distances[building.Anchor.Y*map.Width+building.Anchor.X];
                        if(distance<int.MaxValue && (distance<best || distance==best && string.CompareOrdinal(building.Id,support?.Id)<0)){best=distance;support=building;}
                    }
                    if(support==null || best==int.MaxValue)continue;
                    var front=SimplePool<CrownAiFront>.Alloc();front.Path.Clear();
                    front.TargetBuilding=target.Id;front.SupportBuilding=support.Id;
                    front.Objective=target.Anchor;front.SupportPoint=support.Anchor;front.Distance=best;
                    front.Food=target.Food;front.Gold=target.Gold;front.Headquarters=target.Headquarters;
                    front.Unknown=owner==-2;front.Score=0;front.EnemyPower=front.FriendlyPower=front.Defense=0;
                    front.PassageWidth=4;front.Contested=false;
                    var cell=support.Anchor;front.Path.Add(cell);
                    for(int step=0;step<map.Width*map.Height && distances[cell.Y*map.Width+cell.X]>0;step++)
                    {
                        CrownCell next=cell;int value=distances[cell.Y*map.Width+cell.X];
                        for(int direction=0;direction<4;direction++)
                        {
                            var neighbor=CrownBoardRules.Neighbor(cell,direction);
                            if(!map.InBounds(neighbor) || navigation.TerrainCost(CrownMovement.Foot,neighbor)<0)continue;
                            int distance=distances[neighbor.Y*map.Width+neighbor.X];
                            int cost=navigation.TerrainCost(CrownMovement.Foot,neighbor);
                            if(distance<int.MaxValue && distance+cost<=value)
                            {next=neighbor;value=distance+cost;break;}
                        }
                        if(next.Equals(cell))break;cell=next;front.Path.Add(cell);
                    }
                    if(distances[cell.Y*map.Width+cell.X]!=0)
                    {front.Path.Clear();SimplePool<CrownAiFront>.Collect(front);continue;}
                    int desired=(front.Path.Count-1)*Math.Clamp(advancePercent,0,100)/100;
                    front.Strongpoint=front.Path[desired];
                    // Terrain facts along the middle of the route; no role-specific preferences.
                    for(int i=1;i<front.Path.Count-1;i++)
                    {
                        var point=front.Path[i];int width=0;
                        for(int direction=0;direction<4;direction++)
                            if(navigation.TerrainCost(CrownMovement.Foot,CrownBoardRules.Neighbor(point,direction))>=0)width++;
                        if(width<front.PassageWidth && i<=desired)
                        {front.PassageWidth=width;front.Strongpoint=point;}
                    }
                    var terrain=map.BaseTerrain(front.Strongpoint);
                    front.Defense=terrain==CrownTerrain.Forest || terrain==CrownTerrain.Hill?1:0;
                    foreach(var enemy in c.Enemies)
                        if(enemy.Footprint.DistanceTo(target.Anchor)<=(long)enemy.Move+enemyPadding)front.EnemyPower+=(long)enemy.Hp+enemy.Shield;
                    foreach(var friend in c.Friendly)
                        if(friend.Hp>0 && friend.Cell.Distance(target.Anchor)<=(long)CrownBoardRules.UnitData(friend).Move+supportPadding)front.FriendlyPower+=(long)friend.Hp+friend.Shield;
                    front.Contested=front.EnemyPower>0 && front.FriendlyPower>0;
                    c.FrontCandidates.Add(front);
                }
            }
            finally{goals.Clear();goals.CollectToPool();}
        }

        internal static void Score(TaskContextCrownAi c,ECrownFrontMetric metric,double weight)
        {
            foreach(var front in c.FrontCandidates)
            {
                double value=metric switch
                {
                    ECrownFrontMetric.Food=>front.Food,ECrownFrontMetric.Gold=>front.Gold,
                    ECrownFrontMetric.Headquarters=>front.Headquarters?1:0,ECrownFrontMetric.Distance=>front.Distance,
                    ECrownFrontMetric.EnemyPower=>front.EnemyPower,ECrownFrontMetric.FriendlyPower=>front.FriendlyPower,
                    ECrownFrontMetric.Defense=>front.Defense,ECrownFrontMetric.NarrowPassage=>4-front.PassageWidth,
                    ECrownFrontMetric.Unknown=>front.Unknown?1:0,ECrownFrontMetric.Contested=>front.Contested?1:0,_=>0
                };
                front.Score+=value*weight;
            }
        }

        internal static void Select(TaskContextCrownAi c,int count,double overlapPenalty,int separation,bool keepAllCandidates=false)
        {
            var a=c.State.Armies[c.State.CurrentPlayer];a.Ai.AiCampaign??=new CrownAiCampaignState();
            var selected=a.Ai.AiCampaign.Fronts??=new List<CrownAiFront>();
            var used=SimplePool<HashSet<string>>.Alloc();used.Clear();int written=0;
            try
            {
                int limit=keepAllCandidates?c.FrontCandidates.Count:Math.Max(0,count);
                while(written<limit)
                {
                    CrownAiFront best=null;double score=double.NegativeInfinity;
                    foreach(var candidate in c.FrontCandidates)
                    {
                        if(used.Contains(candidate.TargetBuilding))continue;
                        double value=candidate.Score;
                        for(int i=0;i<written;i++)
                        {
                            var other=selected[i];int shared=0;
                            foreach(var point in candidate.Path)if(other.Path.Contains(point))shared++;
                            value-=overlapPenalty*shared/Math.Max(1,Math.Min(candidate.Path.Count,other.Path.Count));
                            if(candidate.Strongpoint.Distance(other.Strongpoint)<separation)value-=overlapPenalty;
                        }
                        if(best==null || value>score || value==score && string.CompareOrdinal(candidate.TargetBuilding,best.TargetBuilding)<0)
                        {best=candidate;score=value;}
                    }
                    if(best==null)break;
                    used.Add(best.TargetBuilding);if(written==selected.Count)selected.Add(new CrownAiFront());
                    var result=selected[written++];result.TargetBuilding=best.TargetBuilding;result.SupportBuilding=best.SupportBuilding;
                    result.Objective=best.Objective;result.SupportPoint=best.SupportPoint;result.Strongpoint=best.Strongpoint;
                    result.Distance=best.Distance;result.Food=best.Food;result.Gold=best.Gold;result.EnemyPower=best.EnemyPower;result.FriendlyPower=best.FriendlyPower;
                    result.Defense=best.Defense;result.PassageWidth=best.PassageWidth;result.Headquarters=best.Headquarters;result.Unknown=best.Unknown;result.Contested=best.Contested;
                    result.Score=score;result.Path.Clear();result.Path.AddRange(best.Path);
                }
                if(selected.Count>written)selected.RemoveRange(written,selected.Count-written);
                a.Ai.AiCampaign.ActiveFrontCount=Math.Min(Math.Max(0,count),written);
            }
            finally{used.Clear();used.CollectToPool();}
        }
    }

    [TaskComment("Collect reachable fronts and terrain, objective and observed force facts; does not choose a strategy.")]
    public sealed class TaskOnceCrownFrontCandidates : TaskOnceBase
    {
        public int EnemyPadding,SupportPadding,AdvancePercent;
        public bool IncludeFriendly;
        public enum EField { EnemyPadding,SupportPadding,AdvancePercent,IncludeFriendly }
        protected override void RegisterFields()
        {
            RegisterField(EField.EnemyPadding,EnemyPadding,(f,c)=>EnemyPadding=ReadInt(f,c));
            RegisterField(EField.SupportPadding,SupportPadding,(f,c)=>SupportPadding=ReadInt(f,c));
            RegisterField(EField.AdvancePercent,AdvancePercent,(f,c)=>AdvancePercent=ReadInt(f,c));
            RegisterField(EField.IncludeFriendly,IncludeFriendly,(f,c)=>IncludeFriendly=ReadBool(f,c));
        }
        protected override EOnceState OnExecute(){CrownAiFrontPlanning.Collect((TaskContextCrownAi)TaskContext,EnemyPadding,SupportPadding,AdvancePercent,IncludeFriendly);return EOnceState.Succeeded;}
        protected override void OnTaskCollect(){EnemyPadding=SupportPadding=AdvancePercent=0;IncludeFriendly=false;}
    }

    [TaskComment("Add a configured weight of one observed metric to every front candidate score.")]
    public sealed class TaskOnceCrownFrontScore : TaskOnceBase
    {
        public ECrownFrontMetric Metric;
        public double Weight;
        public enum EField { Metric,Weight }
        protected override void RegisterFields()
        {
            RegisterField(EField.Metric,Metric,(f,c)=>Metric=ReadEnum<ECrownFrontMetric>(f,c));
            RegisterField(EField.Weight,Weight,(f,c)=>Weight=ReadDouble(f,c));
        }
        protected override EOnceState OnExecute(){CrownAiFrontPlanning.Score((TaskContextCrownAi)TaskContext,Metric,Weight);return EOnceState.Succeeded;}
        protected override void OnTaskCollect(){Metric=default;Weight=0;}
    }

    [TaskComment("Select scored fronts with explicit overlap and strongpoint separation penalties.")]
    public sealed class TaskOnceCrownSelectFronts : TaskOnceBase
    {
        public int Count,Separation;
        public double OverlapPenalty;
        public bool KeepAllCandidates;
        public enum EField { Count,Separation,OverlapPenalty,KeepAllCandidates }
        protected override void RegisterFields()
        {
            RegisterField(EField.Count,Count,(f,c)=>Count=ReadInt(f,c));
            RegisterField(EField.Separation,Separation,(f,c)=>Separation=ReadInt(f,c));
            RegisterField(EField.OverlapPenalty,OverlapPenalty,(f,c)=>OverlapPenalty=ReadDouble(f,c));
            RegisterField(EField.KeepAllCandidates,KeepAllCandidates,(f,c)=>KeepAllCandidates=ReadBool(f,c));
        }
        protected override EOnceState OnExecute(){CrownAiFrontPlanning.Select((TaskContextCrownAi)TaskContext,Count,OverlapPenalty,Separation,KeepAllCandidates);return EOnceState.Succeeded;}
        protected override void OnTaskCollect(){Count=Separation=0;OverlapPenalty=0;KeepAllCandidates=false;}
    }
}
