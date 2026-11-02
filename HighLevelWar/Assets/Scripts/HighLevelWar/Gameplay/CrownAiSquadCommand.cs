using System;
using BbxCommon;

namespace HighLevelWar
{
    public enum ECrownSquadOrder { Advance,Guard,Screen,Retreat,Medical }
    public enum ECrownSquadPoint { Objective,Strongpoint,Support,Home,Current,Candidate,AssignedObjective,NearbyNeutralVillage }
    public enum ECrownSquadFrontOperation { Reset,Score,Select,UseAssignment }
    public enum ECrownSquadFrontMetric { StrategicValue,Distance,Headquarters,AssignedSquads,ExistingRoute,Threat,FriendlyOwned }
    public enum ECrownSquadSituation { Mission,Order,UnderThreat,HealthBelowPercent,HasFrontline,ScreenSlotsBelow,ArmyPosture,ReplenishmentClosed,HasMemberRole,AssignedObjectiveSecured,AssignedObjectiveOwned }
    public enum ECrownSquadTarget { RangedEnemy,WoundedRetreating,WoundedAlly,FrontlineAlly }

    internal static class CrownAiSquadCommand
    {
        internal static CrownCell Center(TaskContextCrownAi c)
        {
            var q=c.StrategySquad??(c.StrategyUnit==null?null:CrownAiSquads.Find(c.State,c.StrategyUnit));int x=0,y=0,n=0;
            foreach(var u in c.Friendly)if(u.Hp>0 && q.Members.Contains(u.Id)){x+=u.Cell.X;y+=u.Cell.Y;n++;}
            return n>0?new CrownCell(x/n,y/n):q.Rally;
        }
        internal static bool Situation(TaskContextCrownAi c,ECrownSquadSituation condition,ECrownSquadMission mission,
            ECrownSquadOrder order,ECrownArmyPosture posture,int threshold,int range,ECrownSquadMemberRole memberRoles=ECrownSquadMemberRole.None)
        {
            var q=c.StrategySquad??(c.StrategyUnit==null?null:CrownAiSquads.Find(c.State,c.StrategyUnit));if(q==null)return false;
            switch(condition)
            {
                case ECrownSquadSituation.Mission:return CrownAiSquads.Template(q).Mission==mission;
                case ECrownSquadSituation.AssignedObjectiveOwned:
                    int ownedIndex=CrownBoardRules.Map(c.State).Buildings.FindIndex(b=>b.Id==(q.FrontId??q.TargetBuilding));
                    return ownedIndex>=0 && CrownTeamRules.SameTeam(c.State,c.State.CurrentPlayer,c.State.Intel[c.State.CurrentPlayer].BuildingOwners[ownedIndex]);
                case ECrownSquadSituation.Order:return q.Order==order;
                case ECrownSquadSituation.ReplenishmentClosed:return q.ReplenishmentClosed;
                case ECrownSquadSituation.ScreenSlotsBelow:return c.ScreenSquads<threshold;
                case ECrownSquadSituation.ArmyPosture:return c.State.Armies[c.State.CurrentPlayer].Ai.AiCampaign?.Posture==posture;
                case ECrownSquadSituation.UnderThreat:
                    var center=Center(c);long hostile=0,own=0;
                    foreach(var enemy in c.Enemies)if(enemy.Footprint.DistanceTo(center)<=(long)enemy.Move+range)hostile+=(long)enemy.Hp+enemy.Shield;
                    foreach(var u in c.Friendly)if(u.Hp>0 && u.Cell.Distance(center)<=(long)CrownBoardRules.UnitData(u).Move+range)own+=(long)u.Hp+u.Shield;
                    return hostile>0 && hostile*100>own*threshold;
                case ECrownSquadSituation.HealthBelowPercent:
                    long hp=0,max=0;
                    foreach(var u in c.Friendly)if(u.Hp>0 && q.Members.Contains(u.Id)){hp+=u.Hp;max+=CrownBoardRules.UnitData(u).Hp;}
                    return max>0 && hp*100<max*threshold;
                case ECrownSquadSituation.HasFrontline:
                    return c.Friendly.Exists(u=>u.Hp>0 && q.Members.Contains(u.Id) && CrownAiRecruitment.IsFrontline(CrownBoardRules.UnitData(u)));
                case ECrownSquadSituation.HasMemberRole:
                    CrownAiSquads.ValidateRoleMask(memberRoles);
                    return c.Friendly.Exists(u=>u.Owner==c.State.CurrentPlayer && u.Hp>0 && q.Members.Contains(u.Id) && (u.SquadRole&memberRoles)!=0);
                case ECrownSquadSituation.AssignedObjectiveSecured:
                    if(range<0)throw new ArgumentOutOfRangeException(nameof(range));
                    if(!c.SquadAssignments.TryGetValue(q,out var assignment))return false;
                    var map=CrownBoardRules.Map(c.State);int index=map.Buildings.FindIndex(b=>b.Id==assignment.TargetBuilding);
                    if(index<0 || !CrownTeamRules.SameTeam(c.State,c.State.CurrentPlayer,c.State.Intel[c.State.CurrentPlayer].BuildingOwners[index]))return false;
                    var building=map.Buildings[index];
                    foreach(var enemy in c.Enemies)
                    {
                        if(enemy.Footprint.DistanceTo(building.Anchor)<=range)return false;
                        foreach(var cell in building.Members)if(enemy.Footprint.DistanceTo(cell)<=range)return false;
                    }
                    return true;
                default:return false;
            }
        }
        internal static void Front(TaskContextCrownAi c,ECrownSquadFrontOperation operation,ECrownSquadFrontMetric metric,double weight)
        {
            var q=c.StrategySquad;var fronts=c.State.Armies[c.State.CurrentPlayer].Ai.AiCampaign?.Fronts;
            if(operation==ECrownSquadFrontOperation.Reset)
            {c.SquadFrontScores.Clear();c.SquadFront=null;c.SquadTargetId=0;c.SquadTargetPoint=default;if(fronts!=null)foreach(var f in fronts)c.SquadFrontScores.Add(0);return;}
            if(fronts==null || fronts.Count==0)return;
            if(c.SquadFrontScores.Count!=fronts.Count)throw new InvalidOperationException("Squad front scores require Reset");
            if(operation==ECrownSquadFrontOperation.Select)
            {
                int best=0;for(int i=1;i<fronts.Count;i++)if(c.SquadFrontScores[i]>c.SquadFrontScores[best])best=i;
                c.SquadFront=fronts[best];return;
            }
            var center=Center(c);
            for(int i=0;i<fronts.Count;i++)
            {
                var f=fronts[i];double value=0;
                switch(metric)
                {
                    case ECrownSquadFrontMetric.StrategicValue:value=f.Score;break;
                    case ECrownSquadFrontMetric.Distance:value=center.Distance(f.Strongpoint);break;
                    case ECrownSquadFrontMetric.Headquarters:value=f.Headquarters?1:0;break;
                    case ECrownSquadFrontMetric.ExistingRoute:value=q.FrontId==f.TargetBuilding?1:0;break;
                    case ECrownSquadFrontMetric.Threat:value=f.EnemyPower;break;
                    case ECrownSquadFrontMetric.FriendlyOwned:
                        int index=CrownBoardRules.Map(c.State).Buildings.FindIndex(b=>b.Id==f.TargetBuilding);
                        value=index>=0 && CrownTeamRules.SameTeam(c.State,c.State.CurrentPlayer,c.State.Intel[c.State.CurrentPlayer].BuildingOwners[index])?1:0;break;
                    case ECrownSquadFrontMetric.AssignedSquads:
                        foreach(var other in c.State.Armies[c.State.CurrentPlayer].Ai.Squads)
                            if(other!=q && other.Members.Count>0 && other.FrontId==f.TargetBuilding)value++;
                        break;
                }
                c.SquadFrontScores[i]+=value*weight;
            }
        }
        internal static bool Target(TaskContextCrownAi c,ECrownSquadTarget kind)
        {
            c.SquadTargetId=0;c.SquadTargetPoint=Center(c);double best=double.NegativeInfinity;
            var center=Center(c);var q=c.StrategySquad;
            if(kind==ECrownSquadTarget.RangedEnemy)
            {
                foreach(var enemy in c.Enemies)
                {
                    if(enemy.MaxRange<=1 && !enemy.Indirect)continue;
                    double score=-enemy.Footprint.DistanceTo(center);
                    if(score>best){best=score;c.SquadTargetId=enemy.Id;c.SquadTargetPoint=enemy.Footprint.Anchor;}
                }
            }
            else foreach(var u in c.Friendly)
            {
                if(u.Hp<=0 || q.Members.Contains(u.Id))continue;
                var d=CrownBoardRules.UnitData(u);var team=CrownAiSquads.Find(c.State,u);
                if(kind==ECrownSquadTarget.FrontlineAlly && (!CrownAiRecruitment.IsFrontline(d) || team?.Order==ECrownSquadOrder.Retreat))continue;
                if(kind!=ECrownSquadTarget.FrontlineAlly && u.Hp>=d.Hp)continue;
                if(kind==ECrownSquadTarget.WoundedRetreating && team?.Order!=ECrownSquadOrder.Retreat && u.Strategy.Kind!=ECrownStrategicTask.Retreat)continue;
                double score=(kind==ECrownSquadTarget.FrontlineAlly?0:(double)(d.Hp-u.Hp)*100/Math.Max(1,d.Hp))-u.Cell.Distance(center);
                if(score>best){best=score;c.SquadTargetId=u.Id;c.SquadTargetPoint=u.Cell;}
            }
            return c.SquadTargetId>0;
        }
        internal static bool Order(TaskContextCrownAi c,ECrownSquadOrder order,ECrownSquadPoint point,int range=0)
        {
            var q=c.StrategySquad;var front=c.SquadFront;
            if(point==ECrownSquadPoint.NearbyNeutralVillage)
            {
                if(!CrownAiMobilization.Assembling(q) || q.Members.Count==0)return true;
                var map=CrownBoardRules.Map(c.State);int old=map.Buildings.FindIndex(b=>b.Id==q.AssemblyObjective);
                if(old>=0 && c.State.Intel[c.State.CurrentPlayer].BuildingOwners[old]==-1)return true;
                if(q.AssemblyObjective!=null){q.AssemblyObjective=null;return true;}
                var center=Center(c);int best=range+1;
                foreach(var f in c.State.Armies[c.State.CurrentPlayer].Ai.AiCampaign.Fronts)
                {
                    int index=map.Buildings.FindIndex(b=>b.Id==f.TargetBuilding);var b=map.Buildings[index];
                    if(b.Headquarters || c.State.Intel[c.State.CurrentPlayer].BuildingOwners[index]!=-1)continue;
                    int distance=center.Distance(b.Anchor);foreach(var cell in b.Members)distance=Math.Min(distance,center.Distance(cell));
                    if(distance<best){best=distance;q.AssemblyObjective=b.Id;}
                }
                return true;
            }
            if(point==ECrownSquadPoint.AssignedObjective)
            {
                string id=q.FrontId??q.TargetBuilding;
                var target=CrownBoardRules.Map(c.State).Buildings.Find(b=>b.Id==id);
                if(target==null)return false;
                q.Order=order;q.FrontId=q.TargetBuilding=id;q.TargetUnit=0;q.Destination=target.Anchor;
                if(order==ECrownSquadOrder.Screen)c.ScreenSquads++;
                return true;
            }
            q.Order=order;q.FrontId=front?.TargetBuilding;q.TargetUnit=0;q.TargetBuilding=null;
            switch(point)
            {
                case ECrownSquadPoint.Objective:q.Destination=front?.Objective??c.StrategyTarget?.Anchor??q.Rally;q.TargetBuilding=front?.TargetBuilding??c.StrategyTarget?.Id;break;
                case ECrownSquadPoint.Strongpoint:q.Destination=front?.Strongpoint??q.Rally;break;
                case ECrownSquadPoint.Support:q.Destination=front?.SupportPoint??c.StrategyHome?.Anchor??q.Rally;break;
                case ECrownSquadPoint.Home:q.Destination=q.Rally;q.TargetBuilding=c.StrategyHome?.Id;break;
                case ECrownSquadPoint.Current:q.Destination=Center(c);break;
                case ECrownSquadPoint.Candidate:q.Destination=c.SquadTargetPoint;q.TargetUnit=c.SquadTargetId;break;
            }
            if(order==ECrownSquadOrder.Screen)c.ScreenSquads++;
            return true;
        }
    }

    [TaskComment("Reset, score or select a front for the current squad; weights and metric order come from the graph.")]
    public sealed class TaskOnceCrownSquadFront : TaskOnceBase
    {
        public ECrownSquadFrontOperation Operation;
        public ECrownSquadFrontMetric Metric;
        public double Weight;
        public enum EField { Operation,Metric,Weight }
        protected override void RegisterFields()
        {
            RegisterField(EField.Operation,Operation,(f,c)=>Operation=ReadEnum<ECrownSquadFrontOperation>(f,c));
            RegisterField(EField.Metric,Metric,(f,c)=>Metric=ReadEnum<ECrownSquadFrontMetric>(f,c));
            RegisterField(EField.Weight,Weight,(f,c)=>Weight=ReadDouble(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownAi)TaskContext;if(c.StrategySquad==null)return EOnceState.Failed;
            if(Operation==ECrownSquadFrontOperation.UseAssignment)
            {
                c.SquadTargetId=0;c.SquadTargetPoint=default;
                if(!c.SquadAssignments.TryGetValue(c.StrategySquad,out var front)){c.SquadFront=null;return EOnceState.Failed;}
                c.SquadFront=front;return EOnceState.Succeeded;
            }
            CrownAiSquadCommand.Front(c,Operation,Metric,Weight);return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){Operation=default;Metric=default;Weight=0;}
    }

    [TaskComment("Read current squad mission, pressure, health and screening capacity without issuing orders.")]
    public sealed class TaskConditionCrownSquadSituation : TaskConditionBase
    {
        public ECrownSquadSituation Condition;
        public ECrownSquadMission Mission;
        public ECrownSquadOrder Order;
        public ECrownArmyPosture Posture;
        public int Threshold,Range;
        public bool Invert;
        public ECrownSquadMemberRole MemberRoles;
        public enum EField { Condition,Mission,Order,Posture,Threshold,Range,Invert,MemberRoles }
        protected override void RegisterFields()
        {
            RegisterField(EField.Condition,Condition,(f,c)=>Condition=ReadEnum<ECrownSquadSituation>(f,c));
            RegisterField(EField.Mission,Mission,(f,c)=>Mission=ReadEnum<ECrownSquadMission>(f,c));
            RegisterField(EField.Order,Order,(f,c)=>Order=ReadEnum<ECrownSquadOrder>(f,c));
            RegisterField(EField.Posture,Posture,(f,c)=>Posture=ReadEnum<ECrownArmyPosture>(f,c));
            RegisterField(EField.Threshold,Threshold,(f,c)=>Threshold=ReadInt(f,c));
            RegisterField(EField.Range,Range,(f,c)=>Range=ReadInt(f,c));
            RegisterField(EField.Invert,Invert,(f,c)=>Invert=ReadBool(f,c));
            RegisterField(EField.MemberRoles,MemberRoles,(f,c)=>MemberRoles=ReadEnum<ECrownSquadMemberRole>(f,c));
        }
        protected override EConditionState OnConditionUpdate(float deltaTime)=>CrownAiSquadCommand.Situation((TaskContextCrownAi)TaskContext,Condition,Mission,Order,Posture,Threshold,Range,MemberRoles)!=Invert?EConditionState.Succeeded:EConditionState.Failed;
        protected override void OnConditionCollect(){Condition=default;Mission=default;Order=default;Posture=default;Threshold=Range=0;Invert=false;MemberRoles=default;}
    }

    [TaskComment("Search an observed squad target; does not apply the squad order.")]
    public sealed class TaskOnceCrownSquadTarget : TaskOnceBase
    {
        public ECrownSquadTarget Target;
        public enum EField { Target }
        protected override void RegisterFields()=>RegisterField(EField.Target,Target,(f,c)=>Target=ReadEnum<ECrownSquadTarget>(f,c));
        protected override EOnceState OnExecute()=>CrownAiSquadCommand.Target((TaskContextCrownAi)TaskContext,Target)?EOnceState.Succeeded:EOnceState.Failed;
        protected override void OnTaskCollect()=>Target=default;
    }

    [TaskComment("Apply an explicit order and destination source to the current squad.")]
    public sealed class TaskOnceCrownSquadOrder : TaskOnceBase
    {
        public ECrownSquadOrder Order;
        public ECrownSquadPoint Point;
        public int Range;
        public enum EField { Order,Point,Range }
        protected override void RegisterFields()
        {
            RegisterField(EField.Order,Order,(f,c)=>Order=ReadEnum<ECrownSquadOrder>(f,c));
            RegisterField(EField.Range,Range,(f,c)=>Range=ReadInt(f,c));
            RegisterField(EField.Point,Point,(f,c)=>Point=ReadEnum<ECrownSquadPoint>(f,c));
        }
        protected override EOnceState OnExecute(){var c=(TaskContextCrownAi)TaskContext;if(c.StrategySquad==null)return EOnceState.Failed;return CrownAiSquadCommand.Order(c,Order,Point,Range)?EOnceState.Succeeded:EOnceState.Failed;}
        protected override void OnTaskCollect(){Order=default;Point=default;Range=0;}
    }
}
