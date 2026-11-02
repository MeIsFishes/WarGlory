using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Observed, reachable defensive posts. These are intentions, never movement commands.</summary>
    internal static class CrownAiDefenseLine
    {
        internal static void Prepare(TaskContextCrownAi c,TaskOnceCrownDefenseLine policy)
        {
            c.DefensePositions.Clear();
            var squads=SimplePool<List<CrownSquadState>>.Alloc();squads.Clear();
            var centers=SimplePool<List<CrownCell>>.Alloc();centers.Clear();
            var members=SimplePool<List<CrownUnitState>>.Alloc();members.Clear();
            try
            {
                foreach(var q in c.State.Armies[c.State.CurrentPlayer].Ai.Squads)
                    if(c.Friendly.Exists(u=>u.Hp>0 && q.Members.Contains(u.Id) && CrownAiSquads.NeedsDefense(c.State,u)))squads.Add(q);
                squads.Sort((a,b)=>
                {
                    int n=CrownAiSquads.Template(b).Priority.CompareTo(CrownAiSquads.Template(a).Priority);
                    if(n!=0)return n;n=string.CompareOrdinal(a.TemplateId,b.TemplateId);return n!=0?n:a.Copy.CompareTo(b.Copy);
                });
                foreach(var q in squads)
                {
                    members.Clear();
                    foreach(var u in c.Friendly)if(u.Hp>0 && q.Members.Contains(u.Id) && CrownAiSquads.NeedsDefense(c.State,u))members.Add(u);
                    members.Sort((a,b)=>
                    {
                        int n=((b.SquadRole&policy.FrontRoles)!=0).CompareTo((a.SquadRole&policy.FrontRoles)!=0);
                        return n!=0?n:a.Id.CompareTo(b.Id);
                    });
                    var leader=members[0];var home=c.StrategyHome?.Anchor??leader.Cell;
                    var toward=c.StrategyTarget?.Anchor??new CrownCell(home.X+1,home.Y);
                    int nearest=int.MaxValue;
                    if(policy.FaceNearestEnemy)foreach(var enemy in c.Enemies)
                    {
                        int distance=enemy.Footprint.DistanceTo(home);
                        if(distance<nearest){nearest=distance;toward=enemy.Footprint.Anchor;}
                    }
                    // Orient a stable front row and rear row along the dominant threat axis.
                    int dx=toward.X-home.X,dy=toward.Y-home.Y;
                    int fx=Math.Abs(dx)>=Math.Abs(dy)?Math.Sign(dx):0,fy=fx==0?Math.Sign(dy):0;
                    if(fx==0 && fy==0)fx=1;
                    var defended=home;
                    if(policy.UseForwardBuilding && CrownAiSquads.Template(q).Mission!=ECrownSquadMission.Defend)
                        foreach(var building in CrownBoardRules.Map(c.State).Buildings)
                        {
                            int index=CrownBoardRules.Map(c.State).Buildings.IndexOf(building);
                            if(c.State.Intel[c.State.CurrentPlayer].BuildingOwners[index]!=c.State.CurrentPlayer || !CrownBoardRules.CellVisible(c.State,c.State.CurrentPlayer,building.Anchor))continue;
                            if(building.Anchor.Distance(toward)<defended.Distance(toward))defended=building.Anchor;
                        }
                    bool assembling=CrownAiMobilization.Assembling(q);
                    if(assembling)defended=q.Rally;
                    var ideal=assembling?q.Rally:new CrownCell(defended.X+fx*policy.CenterOffset,defended.Y+fy*policy.CenterOffset);
                    var reachable=CrownBoardRules.Reachable(c.State,leader,out _,leader.Owner,CrownBoardRules.Map(c.State).Width*CrownBoardRules.Map(c.State).Height*10);
                    var leaderG=CrownAiPlanner.InfantryGField(c.State,leader.Cell);
                    CrownCell center=leader.Cell;long best=long.MaxValue;bool found=false;
                    // Prefer distinct squad sectors; only relax spacing when terrain leaves no alternative.
                    for(int pass=policy.PreferSeparateSectors?0:1;pass<2 && !found;pass++)
                        foreach(var pair in reachable)
                        {
                            var cell=pair.Key;if(cell.Distance(defended)>policy.MaxDistance || !Available(c,leader,cell))continue;
                            bool near=false;foreach(var other in centers)if(other.Distance(cell)<policy.SquadSeparation){near=true;break;}
                            if(pass==0 && near)continue;
                            int travel=CrownAiPlanner.InfantryTravelG(c.State,leaderG,leader.Cell,cell);if(travel==int.MaxValue)continue;
                            long score=cell.Distance(ideal)*(long)policy.DistanceWeight+travel*(long)policy.TravelWeight+(near?policy.OverlapPenalty:0)+(cell.Equals(q.Rally)?-policy.KeepCenterBonus:0);
                            score+=(long)CrownAiStrategy.Danger(c,leader,cell)*policy.DangerWeight;
                            if(score<best || score==best && Earlier(cell,center)){best=score;center=cell;found=true;}
                        }
                    if(assembling)center=q.Rally;
                    if(found){if(!assembling)q.Rally=center;centers.Add(center);}
                    foreach(var u in members)
                    {
                        bool support=(u.SquadRole&policy.RearRoles)!=0;
                        var slot=new CrownCell(center.X-(support?fx*policy.RearOffset:0),center.Y-(support?fy*policy.RearOffset:0));
                        var cells=u==leader?reachable:CrownBoardRules.Reachable(c.State,u,out _,u.Owner,CrownBoardRules.Map(c.State).Width*CrownBoardRules.Map(c.State).Height*10);
                        var memberG=u==leader?leaderG:CrownAiPlanner.InfantryGField(c.State,u.Cell);
                        CrownCell selected=u.Cell;best=long.MaxValue;bool hasPost=false;
                        foreach(var pair in cells)
                        {
                            var cell=pair.Key;if(cell.Distance(center)>CrownAiSquads.Template(q).CohesionRadius || !Available(c,u,cell))continue;
                            int depth=(cell.X-center.X)*fx+(cell.Y-center.Y)*fy;
                            // Rear troops never choose the forward side of their squad sector.
                            if(support && depth> -policy.RearOffset)continue;
                            int travel=CrownAiPlanner.InfantryTravelG(c.State,memberG,u.Cell,cell);if(travel==int.MaxValue)continue;
                            long score=cell.Distance(slot)*(long)policy.DistanceWeight+travel*(long)policy.TravelWeight+(u.Strategy.Kind==ECrownStrategicTask.Guard && cell.Equals(u.Strategy.Destination)?-policy.KeepPostBonus:0);
                            score+=(long)CrownAiStrategy.Danger(c,u,cell)*policy.DangerWeight-CrownBoardRules.TerrainArmor(c.State,u,cell)*(long)policy.TerrainWeight;
                            if(score<best || score==best && Earlier(cell,selected)){best=score;selected=cell;hasPost=true;}
                        }
                        // No safe rear slot: hold instead of crossing the front or occupying production.
                        c.DefensePositions[u.Id]=hasPost?selected:u.Cell;
                    }
                }
            }
            finally{members.Clear();members.CollectToPool();centers.Clear();centers.CollectToPool();squads.Clear();squads.CollectToPool();}
        }
        private static bool Earlier(CrownCell a,CrownCell b)=>a.Y<b.Y || a.Y==b.Y && a.X<b.X;
        internal static bool Available(TaskContextCrownAi c,CrownUnitState u,CrownCell cell)
        {
            var d=CrownBoardRules.UnitData(u);var footprint=CrownBoardRules.Footprint(u,cell);
            if(!CrownAiRecruitment.FullyVisible(c.State,footprint) || CrownBoardRules.FootprintCost(c.State,d,cell)<0)return false;
            foreach(var building in CrownBoardRules.Map(c.State).Buildings)
                if(footprint.Intersects(building))return false;
            foreach(var other in c.TeamSupport)
                if(other.Id!=u.Id && footprint.Overlaps(CrownBoardRules.Footprint(other)))return false;
            foreach(var enemy in c.Enemies)if(footprint.Overlaps(enemy.Footprint))return false;
            foreach(var post in c.DefensePositions)
            {
                if(post.Key==u.Id)continue;
                var other=c.Friendly.Find(x=>x.Id==post.Key);
                if(other!=null && footprint.Overlaps(CrownBoardRules.Footprint(other,post.Value)))return false;
            }
            foreach(var post in c.StrategyDestinations)
            {
                if(post.Key==u.Id)continue;
                var other=c.Friendly.Find(x=>x.Id==post.Key);
                if(other!=null && footprint.Overlaps(CrownBoardRules.Footprint(other,post.Value)))return false;
            }
            float danger=Math.Max(0,CrownAiStrategy.Danger(c,u,cell)-u.Shield);
            return danger<u.Hp && danger*100<=u.Hp*c.StrategyRole.CautiousRiskPercent;
        }
    }

    [TaskComment("Prepare defensive sectors and member posts using explicit geometry and scoring preferences.")]
    public sealed class TaskOnceCrownDefenseLine : TaskOnceBase
    {
        public int CenterOffset=3,MaxDistance=8,SquadSeparation=3,DistanceWeight=20,TravelWeight=1,DangerWeight=20;
        public int OverlapPenalty=200,KeepCenterBonus=24,KeepPostBonus=12,TerrainWeight=2,RearOffset=1;
        public bool PreferSeparateSectors=true,UseForwardBuilding=true,KeepFieldPosition=true,FaceNearestEnemy=true;
        public ECrownSquadMemberRole FrontRoles=ECrownSquadMemberRole.Tank|ECrownSquadMemberRole.Assault;
        public ECrownSquadMemberRole RearRoles=ECrownSquadMemberRole.Ranged|ECrownSquadMemberRole.Healer|ECrownSquadMemberRole.Support;
        public enum EField { CenterOffset,MaxDistance,SquadSeparation,DistanceWeight,TravelWeight,DangerWeight,OverlapPenalty,KeepCenterBonus,KeepPostBonus,TerrainWeight,RearOffset,PreferSeparateSectors,UseForwardBuilding,KeepFieldPosition,FaceNearestEnemy,FrontRoles,RearRoles }
        protected override void RegisterFields()
        {
            RegisterField(EField.CenterOffset,CenterOffset,(f,c)=>CenterOffset=ReadInt(f,c));
            RegisterField(EField.MaxDistance,MaxDistance,(f,c)=>MaxDistance=ReadInt(f,c));
            RegisterField(EField.SquadSeparation,SquadSeparation,(f,c)=>SquadSeparation=ReadInt(f,c));
            RegisterField(EField.DistanceWeight,DistanceWeight,(f,c)=>DistanceWeight=ReadInt(f,c));
            RegisterField(EField.TravelWeight,TravelWeight,(f,c)=>TravelWeight=ReadInt(f,c));
            RegisterField(EField.DangerWeight,DangerWeight,(f,c)=>DangerWeight=ReadInt(f,c));
            RegisterField(EField.OverlapPenalty,OverlapPenalty,(f,c)=>OverlapPenalty=ReadInt(f,c));
            RegisterField(EField.KeepCenterBonus,KeepCenterBonus,(f,c)=>KeepCenterBonus=ReadInt(f,c));
            RegisterField(EField.KeepPostBonus,KeepPostBonus,(f,c)=>KeepPostBonus=ReadInt(f,c));
            RegisterField(EField.TerrainWeight,TerrainWeight,(f,c)=>TerrainWeight=ReadInt(f,c));
            RegisterField(EField.RearOffset,RearOffset,(f,c)=>RearOffset=ReadInt(f,c));
            RegisterField(EField.PreferSeparateSectors,PreferSeparateSectors,(f,c)=>PreferSeparateSectors=ReadBool(f,c));
            RegisterField(EField.UseForwardBuilding,UseForwardBuilding,(f,c)=>UseForwardBuilding=ReadBool(f,c));
            RegisterField(EField.KeepFieldPosition,KeepFieldPosition,(f,c)=>KeepFieldPosition=ReadBool(f,c));
            RegisterField(EField.FaceNearestEnemy,FaceNearestEnemy,(f,c)=>FaceNearestEnemy=ReadBool(f,c));
            RegisterField(EField.FrontRoles,FrontRoles,(f,c)=>FrontRoles=ReadEnum<ECrownSquadMemberRole>(f,c));
            RegisterField(EField.RearRoles,RearRoles,(f,c)=>RearRoles=ReadEnum<ECrownSquadMemberRole>(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownAi)TaskContext;if(!c.MilitarySquadsReady || c.MilitaryDefenseReady)return EOnceState.Failed;
            CrownAiSquads.ValidateRoleMask(FrontRoles);CrownAiSquads.ValidateRoleMask(RearRoles);
            if((FrontRoles&RearRoles)!=0)throw new ArgumentException("Defense role masks must not overlap");
            if(CenterOffset<0 || MaxDistance<0 || SquadSeparation<0 || DistanceWeight<0 || TravelWeight<0 || DangerWeight<0 ||
                OverlapPenalty<0 || KeepCenterBonus<0 || KeepPostBonus<0 || TerrainWeight<0 || RearOffset<0)throw new ArgumentOutOfRangeException("Defense line parameters must be nonnegative");
            CrownAiDefenseLine.Prepare(c,this);c.MilitaryDefenseReady=true;return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect()
        {
            CenterOffset=3;MaxDistance=8;SquadSeparation=3;DistanceWeight=20;TravelWeight=1;DangerWeight=20;
            OverlapPenalty=200;KeepCenterBonus=24;KeepPostBonus=12;TerrainWeight=2;RearOffset=1;
            PreferSeparateSectors=UseForwardBuilding=KeepFieldPosition=FaceNearestEnemy=true;
            FrontRoles=ECrownSquadMemberRole.Tank|ECrownSquadMemberRole.Assault;RearRoles=ECrownSquadMemberRole.Ranged|ECrownSquadMemberRole.Healer|ECrownSquadMemberRole.Support;
        }
    }
}
