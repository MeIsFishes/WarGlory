using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public sealed class CrownAiSquadOrderData
    {
        public ECrownSquadOrder Order;
        public string ScoreTask;
        public CrownAiBlackboard Parameters;
        public TaskBlackboardInjection Blackboard;
    }
    public sealed class CrownAiCoordination
    {
        public int BeforeMove,NearRange,NearPriority;
        public string[] PriorityModels;
        public bool Flank,FollowHunt,Ambush;

        internal int Priority(string visual,int distance,bool moved)
        {
            int result=moved?0:BeforeMove;
            if(distance<=NearRange && (PriorityModels==null || Array.IndexOf(PriorityModels,visual)>=0))
                result+=NearPriority;
            return result;
        }
    }
    public sealed class CrownAiUnitTacticsData
    {
        internal bool CoordinateAttacks;
        internal CrownAiCoordination Coordination;
        public string StandoffSkill;
        public Dictionary<string,string> VariantAttacks;
        public Dictionary<string,double> ChainSkillWeights;
        public string UnitId,PrimaryAttackId,TargetTask,PositionTask,BehaviorTask,MarchScoreTask,AfterMarchAttackTask;
        public CrownAiBlackboard Parameters;
        public TaskBlackboardInjection Blackboard;
    }
    public sealed class CrownAiUnitBehaviorData
    {
        public string UnitId,BehaviorTask,MarchScoreTask,AfterMarchAttackTask;
    }
    public sealed class CrownAiTacticsDocument
    {
        public string SharedKey;
        public CrownAiSquadOrderData[] Orders;
        public CrownAiUnitTacticsData[] Units;
        public CrownAiUnitBehaviorData[] Behaviors;
        private readonly Dictionary<int,CrownAiSquadOrderData> orders=new();
        private readonly Dictionary<string,CrownAiUnitTacticsData> units=new();
        private readonly Dictionary<string,CrownAiUnitBehaviorData> behaviors=new();
        public CrownAiSquadOrderData Order(ECrownSquadOrder order)=>orders[(int)order];
        public CrownAiUnitTacticsData Unit(string id)=>units.TryGetValue(id,out var result)?result:null;
        public CrownAiUnitBehaviorData Behavior(string id)=>behaviors.TryGetValue(id,out var result)?result:null;
        public void Initialize()
        {
            if(!string.IsNullOrEmpty(SharedKey))
            {
                if(!SharedKey.StartsWith("CrownAi_shared_",StringComparison.Ordinal))throw new ArgumentException("AI tactics may only inherit an explicit shared document");
                var common=CrownAiJson.Load<CrownAiTacticsDocument>(SharedKey);
                if(!string.IsNullOrEmpty(common.SharedKey))throw new ArgumentException("Nested AI tactics inheritance is not supported");
                common.Initialize();foreach(var item in common.orders)orders.Add(item.Key,item.Value);foreach(var item in common.units)units.Add(item.Key,item.Value);
                foreach(var item in common.behaviors)behaviors.Add(item.Key,item.Value);
            }
            if(Orders==null || Units==null || Behaviors==null)throw new ArgumentException("AI tactics require Orders, Units and Behaviors arrays");
            var uniqueBehaviors=new HashSet<string>();
            foreach(var row in Behaviors)
            {
                if(row==null || string.IsNullOrWhiteSpace(row.UnitId) || !uniqueBehaviors.Add(row.UnitId))throw new ArgumentException("Invalid or repeated AI unit behavior");
                if(!string.IsNullOrEmpty(row.BehaviorTask) || !string.IsNullOrEmpty(row.MarchScoreTask) || !string.IsNullOrEmpty(row.AfterMarchAttackTask))
                    foreach(string task in new[]{row.BehaviorTask,row.MarchScoreTask,row.AfterMarchAttackTask})CrownAiJson.RequireTask(task);
                behaviors[row.UnitId]=row;
            }
            var uniqueOrders=new HashSet<int>();var uniqueUnits=new HashSet<string>();
            foreach(var row in Orders)
            {
                if(row==null || !Enum.IsDefined(typeof(ECrownSquadOrder),row.Order) || !uniqueOrders.Add((int)row.Order) || row.Parameters==null)throw new ArgumentException("Invalid or repeated AI squad order");
                CrownAiJson.RequireTask(row.ScoreTask);row.Blackboard=row.Parameters.Build();
                if(row.Blackboard.GetDouble("Tactics.Config.Temperature")<=0)throw new ArgumentException("Missing or invalid AI order temperature");
                orders[(int)row.Order]=row;
            }
            foreach(var row in Units)
            {
                if(row==null || string.IsNullOrWhiteSpace(row.UnitId) || !uniqueUnits.Add(row.UnitId) || row.Parameters==null)throw new ArgumentException("Invalid or repeated AI unit tactics");
                foreach(string task in new[]{row.TargetTask,row.PositionTask})CrownAiJson.RequireTask(task);
                row.Blackboard=row.Parameters.Build();
                if(row.Blackboard.GetDouble("Tactics.Unit.TargetTemperature")<=0 || row.Blackboard.GetDouble("Tactics.Unit.PositionTemperature")<=0)
                    throw new ArgumentException("Missing or invalid AI unit temperatures: "+row.UnitId);
                double directionWeight=row.Blackboard.GetDouble("Tactics.Unit.TargetGoalProgressWeight");
                if(!double.IsFinite(directionWeight)||directionWeight<0)throw new ArgumentException("Invalid AI target direction weight: "+row.UnitId);
                units[row.UnitId]=row;
                if(row.VariantAttacks==null)continue;
                var source=Behavior(row.UnitId)??throw new ArgumentException("Missing tactics template behavior: "+row.UnitId);
                foreach(var pair in row.VariantAttacks)
                {
                    // Variants share scoring parameters but always attack with their own registered weapon.
                    if(string.IsNullOrWhiteSpace(pair.Key) || string.IsNullOrWhiteSpace(pair.Value) || !uniqueUnits.Add(pair.Key))
                        throw new ArgumentException("Invalid or repeated AI tactics variant: "+pair.Key);
                    units.Add(pair.Key,new CrownAiUnitTacticsData{UnitId=pair.Key,PrimaryAttackId=pair.Value,
                        TargetTask=row.TargetTask,PositionTask=row.PositionTask,Parameters=row.Parameters,Blackboard=row.Blackboard});
                    behaviors.Add(pair.Key,new CrownAiUnitBehaviorData{UnitId=pair.Key,BehaviorTask=source.BehaviorTask,
                        MarchScoreTask=source.MarchScoreTask,AfterMarchAttackTask=source.AfterMarchAttackTask});
                }
            }
            foreach(var row in units.Values)
            {
                var behavior=Behavior(row.UnitId)??throw new ArgumentException("Missing AI unit behavior: "+row.UnitId);
                row.BehaviorTask=behavior.BehaviorTask;row.MarchScoreTask=behavior.MarchScoreTask;row.AfterMarchAttackTask=behavior.AfterMarchAttackTask;
                foreach(string task in new[]{row.BehaviorTask,row.MarchScoreTask,row.AfterMarchAttackTask})CrownAiJson.RequireTask(task);
            }
            foreach(ECrownSquadOrder order in Enum.GetValues(typeof(ECrownSquadOrder)))if(!orders.ContainsKey((int)order))throw new ArgumentException("Missing AI squad order: "+order);
        }
    }
}
