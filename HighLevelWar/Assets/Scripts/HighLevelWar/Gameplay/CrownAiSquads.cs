using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Persistent, observed squad intentions. Commands still go through the ordinary planner.</summary>
    public static partial class CrownAiSquads
    {
        internal static CrownAiSquadData Template(CrownSquadState squad)=>DataApi.GetData<CrownAiSquadData>(squad.TemplateId);
        internal static void Prune(CrownBattleState s)
        {
            for(int p=0;p<s.Armies.Length;p++)
            {
                var a=s.Armies[p];if(a.Ai.Squads==null)continue;
                if(a.Info.Defeated){a.Ai.Squads.Clear();continue;}
                foreach(var q in a.Ai.Squads)
                {
                    for(int i=q.Members.Count-1;i>=0;i--)
                    {
                        var member=s.UnitById(q.Members[i]);
                        if(member==null || member.Owner!=p || member.Hp<=0)q.Members.RemoveAt(i);
                    }
                    if(q.FormationSlots!=null)CrownFrontOperations.RefreshSlots(s,p,q);
                }
            }
            foreach(var u in s.Units)
                if(u.SquadRole!=ECrownSquadMemberRole.None && (u.Owner<0 || u.Hp<=0 || Find(s,u)==null))
                    u.SquadRole=ECrownSquadMemberRole.None;
        }
        public static void Validate(CrownBattleState s,int player)
        {
            var a=s.Armies[player];var used=new HashSet<int>();var plans=new HashSet<int>();
            foreach(var q in a.Ai.Squads)
            {
                var row=q==null?null:Template(q);
                if(row==null || row.RoleId!=a.Info.RoleId || q.MobilizationId<=0 || !plans.Add(q.MobilizationId) || q.Copy<0 ||
                    !Enum.IsDefined(typeof(ECrownSquadPhase),q.Phase) || !Enum.IsDefined(typeof(ECrownSquadOrder),q.Order) || q.Members==null || q.Desired==null ||
                    q.CompositionUnits==null || q.CompositionRoles==null || q.Desired.Length!=q.CompositionUnits.Length || q.Desired.Length!=q.CompositionRoles.Length ||
                    q.BudgetFood<0 || q.BudgetGold<0 || q.CreatedTurn<0 || q.AssemblyDeadline<0 || q.Replenishing ||
                    q.Phase==ECrownSquadPhase.Active && !q.ReplenishmentClosed ||
                    !CrownBoardRules.Map(s).InBounds(q.Rally) || !CrownBoardRules.Map(s).InBounds(q.Destination) ||
                    ResourceApi.LoadTextAsset(q.BehaviorTask)==null || ResourceApi.LoadTextAsset(q.CommandTask)==null)
                    throw new ArgumentException("Invalid mobilization squad");
                if(CrownAiMobilization.Assembling(q) && !s.Buildings.Exists(b=>b.Id==q.ProductionBuilding))throw new ArgumentException("Unknown assembly source");
                if(q.FormationSlots==null)throw new ArgumentException("Battle snapshot predates position formations; start a new battle");
                var roster=CrownSetupRules.Role(a.Info.RoleId).UnitRoster;var counts=new Dictionary<string,int>();var extras=new Dictionary<string,int>();
                var bound=new HashSet<int>();
                foreach(var slot in q.FormationSlots)
                {
                    if(slot==null || slot.Position==null || !roster.Positions.ContainsKey(slot.Position))throw new ArgumentException("Unknown formation position");
                    var target=slot.Optional?extras:counts;target.TryGetValue(slot.Position,out int n);target[slot.Position]=n+1;
                    var limits=slot.Optional?row.Optional:row.Base;
                    if(!limits.TryGetValue(slot.Position,out int limit) || n>=limit)throw new ArgumentException("Formation position limit exceeded");
                    if(slot.MemberId>0)
                    {
                        var unit=s.Units.Find(u=>u.Id==slot.MemberId && u.Owner==player && u.Hp>0);
                        if(unit==null || !bound.Add(unit.Id) || !used.Add(unit.Id) || !q.Members.Contains(unit.Id) || unit.UnitId!=slot.UnitId || !roster.Fits(unit.UnitId,slot.Position) || unit.SquadRole!=roster.Positions[slot.Position] || slot.ProducerId!=null)
                            throw new ArgumentException("Invalid position member");
                    }
                    else if(slot.UnitId!=null && (slot.ProducerId==null || !roster.Fits(slot.UnitId,slot.Position)))throw new ArgumentException("Invalid paid position order");
                }
                foreach(var required in row.Base)if(!counts.TryGetValue(required.Key,out int n) || n!=required.Value)throw new ArgumentException("Missing base formation positions");
                if(bound.Count!=q.Members.Count)throw new ArgumentException("Unbound formation member");
                a.Ai.AiNextMobilizationId=Math.Max(a.Ai.AiNextMobilizationId,q.MobilizationId+1);
            }
            foreach(var u in s.Units)if(u.Owner==player && !used.Contains(u.Id))u.SquadRole=ECrownSquadMemberRole.None;
        }
        internal static CrownSquadState Find(CrownBattleState s,CrownUnitState u)
        {
            var squads=s.Armies[u.Owner].Ai.Squads;
            if(squads!=null)foreach(var squad in squads)if(squad.Members.Contains(u.Id))return squad;
            return null;
        }
        internal static bool AvoidsCombat(CrownBattleState s,CrownUnitState u)
        {var q=Find(s,u);return q!=null && Template(q).AvoidCombat;}
        public static string ContentProblem(CrownAiRoleData role)
        {
            int templates=0;
            foreach(var row in DataApi.GetEnumerator<CrownAiSquadData>())
            {
                if(row.RoleId!=role.Id)continue;templates++;
                if(row.UnlockTier>role.MaxBaseTier)return "Squad unlock exceeds role tier: "+row.Id;
                if(ResourceApi.LoadTextAsset(row.BehaviorTask)==null || ResourceApi.LoadTextAsset(row.CommandTask)==null || ResourceApi.LoadTextAsset(row.DecisionTask)==null)return "Missing squad behavior graph: "+row.Id;
                foreach(var position in row.Base)
                {
                    bool found=false;
                    foreach(var u in role.Roster)if(Array.IndexOf(u.Positions,position.Key)>=0)
                    {var d=DataApi.GetData<CrownUnitCsvData>(u.UnitId);if(d!=null && d.SupportsFaction(role.Faction) && d.Tier<=row.UnlockTier)found=true;}
                    if(!found)return "Unfillable base position at unlock tier: "+row.Id+" / "+position.Key;
                }
            }
            return templates>0?null:"Missing squad templates: "+role.Id;
        }
        private static int Count(TaskContextCrownAi c,CrownSquadState q,string id)
        {int count=0;foreach(int member in q.Members)if(c.Friendly.Exists(u=>u.Id==member && u.Hp>0 && u.UnitId==id))count++;return count;}
        private static bool Eligible(CrownBattleState s,string id)=>!string.IsNullOrEmpty(id) && DataApi.GetData<CrownUnitCsvData>(id) is CrownUnitCsvData d && d.Tier<=CrownEconomyRules.HeadquartersTier(s,s.CurrentPlayer);
        internal static void Update(TaskContextCrownAi c,string selectionTask=null,bool assignOrders=true)
        {
            CrownAiMobilization.Maintain(c);
            if(assignOrders)AssignOrders(c);
        }
        internal static void AssignOrders(TaskContextCrownAi c)
        {
            c.ScreenSquads=0;
            foreach(var q in c.State.Armies[c.State.CurrentPlayer].Ai.Squads)
            {
                var previous=c.StrategySquad;c.StrategySquad=q;
                try
                {
                    string key=q.BehaviorTask;
                    if(TaskApi.RunImmediate(key,c)!=ETaskRunState.Succeeded)throw new InvalidOperationException("Squad military tree failed: "+key);
                }
                finally{c.StrategySquad=previous;c.SquadFront=null;c.SquadFrontScores.Clear();c.SquadTargetId=0;}
            }
        }
        internal static CrownUnitState Front(TaskContextCrownAi c,ECrownSquadMemberRole roles=ECrownSquadMemberRole.Tank|ECrownSquadMemberRole.Assault,bool excludeSelf=false)
        {
            ValidateRoleMask(roles);
            var q=Find(c.State,c.StrategyUnit);if(q==null)return null;
            CrownUnitState front=null;int distance=int.MaxValue;
            foreach(int id in q.Members)
            {
                var member=c.Friendly.Find(x=>x.Id==id && x.Hp>0);if(member==null)continue;
                if((member.SquadRole&roles)==0 || excludeSelf && member==c.StrategyUnit)continue;
                int next=member.Cell.Distance(q.Destination);
                if(next<distance){front=member;distance=next;}
            }
            return front;
        }
        internal static void ValidateRoleMask(ECrownSquadMemberRole roles)
        {
            if(((int)roles&~31)!=0)throw new ArgumentOutOfRangeException(nameof(roles));
        }
        internal static bool PrepareMember(TaskContextCrownAi c,ECrownStrategyBranch branch,ECrownBattleStance stance,ECrownSquadMemberRole anchorRoles)
        {
            var u=c.StrategyUnit;var q=Find(c.State,u);if(q==null)return false;
            var row=Template(q);var d=CrownBoardRules.UnitData(u);
            switch(branch)
            {
                case ECrownStrategyBranch.SquadMedical:
                {
                    var patient=c.Friendly.Find(x=>x.Id==q.TargetUnit && x.Hp>0);
                    var target=patient?.Cell??q.Destination;
                    using var cells=CrownBoardRules.ReachableCells(c.State,u,CrownBoardRules.Map(c.State).Width*CrownBoardRules.Map(c.State).Height*10);
                    var infantryG=CrownAiPlanner.InfantryGField(c.State,u.Cell);
                    CrownCell post=u.Cell;double best=double.PositiveInfinity;
                    foreach(var pair in cells)
                    {
                        if(!CrownAiDefenseLine.Available(c,u,pair.Key))continue;
                        int distance=patient==null?pair.Key.Distance(target):CrownHealingRules.Distance(u,pair.Key,patient);
                        if(distance>row.CohesionRadius)continue;
                        int travel=CrownAiPlanner.InfantryTravelG(c.State,infantryG,u.Cell,pair.Key);if(travel==int.MaxValue)continue;
                        double score=CrownAiStrategy.Danger(c,u,pair.Key)*1000+distance*100+travel;
                        if(score<best || score==best && (pair.Key.Y<post.Y || pair.Key.Y==post.Y && pair.Key.X<post.X)){best=score;post=pair.Key;}
                    }
                    // With no safe reachable post, hold; ordinary healing can still act in place.
                    CrownAiStrategy.PrepareIntent(c,ECrownStrategicTask.Reinforce,stance,post,null,0,row.Priority);break;
                }
                case ECrownStrategyBranch.SquadTemporaryObjective:
                    var temp=CrownBoardRules.Map(c.State).Buildings.Find(b=>b.Id==q.AssemblyObjective);
                    if(!CrownAiMobilization.Assembling(q) || temp==null || CrownBoardRules.Building(c.State,temp.Id).Owner!=-1)return false;
                    CrownAiStrategy.PrepareIntent(c,ECrownStrategicTask.Capture,stance,temp.Anchor,temp.Id,0,row.Priority);break;
                case ECrownStrategyBranch.SquadRally:
                    CrownAiStrategy.PrepareIntent(c,ECrownStrategicTask.Reinforce,stance,q.Rally,null,row.RallyRadius,row.Priority);break;
                case ECrownStrategyBranch.SquadWithdraw:
                    CrownAiStrategy.PrepareIntent(c,ECrownStrategicTask.Retreat,stance,q.Destination,null,1,90);break;
                case ECrownStrategyBranch.SquadScreen:
                    CrownAiStrategy.PrepareIntent(c,ECrownStrategicTask.Guard,stance,q.Destination,null,1,85);break;
                case ECrownStrategyBranch.SquadGuard:
                    CrownAiStrategy.PrepareIntent(c,ECrownStrategicTask.Guard,stance,q.Destination,q.TargetBuilding,row.CohesionRadius,row.Priority);break;
                case ECrownStrategyBranch.SquadFollow:
                    var front=Front(c,anchorRoles,true);if(front==null)return false;
                    var behind=new CrownCell(front.Cell.X-Math.Sign(q.Destination.X-front.Cell.X),front.Cell.Y-Math.Sign(q.Destination.Y-front.Cell.Y));
                    if(!CrownBoardRules.Map(c.State).InBounds(behind) || CrownBoardRules.FootprintCost(c.State,d,behind)<0)behind=front.Cell;
                    CrownAiStrategy.PrepareIntent(c,ECrownStrategicTask.Reinforce,stance,behind,null,1,row.Priority);break;
                case ECrownStrategyBranch.SquadAdvance:
                    var definition=CrownBoardRules.Map(c.State).Buildings.Find(b=>b.Id==q.TargetBuilding);
                    bool friendly=definition!=null && CrownTeamRules.SameTeam(c.State,CrownBoardRules.Building(c.State,definition.Id).Owner,u.Owner);
                    CrownAiStrategy.PrepareIntent(c,friendly?ECrownStrategicTask.Guard:q.TargetBuilding!=null?ECrownStrategicTask.Capture:ECrownStrategicTask.Attack,
                        stance,q.Destination,q.TargetBuilding,friendly?row.CohesionRadius:q.TargetBuilding!=null?0:Math.Max(1,d.MaxRange),row.Priority);break;
                default:return false;
            }
            return c.StrategyIntent.Ready;
        }
        internal static bool NeedsDefense(CrownBattleState s,CrownUnitState u)
        {
            var q=Find(s,u);if(q==null)return false;
            if(q.Order==ECrownSquadOrder.Medical)return false;
            if(q.Phase!=ECrownSquadPhase.Active || Template(q).Mission==ECrownSquadMission.Defend)return true;
            // Formation policy is expressed by squad phase/order and member trees.
            return false;
        }
        internal static int Shortage(TaskContextCrownAi c,string id,bool minimum)
        {
            int count=0;foreach(var q in c.State.Armies[c.State.CurrentPlayer].Ai.Squads)
            {
                if(!CrownAiMobilization.Assembling(q))continue;int slot=Array.IndexOf(q.CompositionUnits,id);
                if(slot>=0)count+=CrownAiMobilization.Missing(c.State,q,slot);
            }
            return count;
        }

    }
    public enum ECrownStrategyCondition
    {
        HomeThreat,HasSquad,SquadAssembling,SquadActive,SquadRegrouping,SquadNeedsDefense,
        YieldedThisTurn,ReplenishmentClosed,HealthBelowFraction,CaptureInProgress,CaptureTargetHostile,
        ReplanReady,EnemyInMoveAttackReach,HomeExists,HomeGuard,YieldTask,SupportUnit,HasTask,
        LocalGuardTask,ObsoleteEmergencyTask,ObjectiveExists,EmergencyResponder,OtherHeadquartersContested,EmergencyWithinReach,
        SquadDefends,SquadHasFront,SquadMemberShouldFollow,SquadRetreatOrder,SquadScreenOrder,SquadMedicalOrder,
        TaskKind,TaskPriorityAtLeast,TaskOwnerValid,HasBuildingTarget,BuildingExists,BuildingFriendly,BuildingOwned,
        HasPartner=38,PartnerAlive,ReciprocalPartner,PartnerArrived,TaskArrived,AssignedThisTurn,CanCapture,WaitingExpired,TaskReachable,TaskStalled,EnemyWithinDistance,FlankRouteValid,MemberRole
    }
    [TaskComment("读取当前单位的小队阶段或基地威胁；不派发任务")]
    public sealed class TaskConditionCrownStrategy : TaskConditionBase
    {
        public ECrownStrategyCondition Condition;
        public int Threshold;
        public ECrownStrategicTask Kind;
        public int MovementMultiplier;
        public bool AllowHomeGuard;
        public bool Invert;
        public ECrownSquadMemberRole MemberRoles=ECrownSquadMemberRole.Tank|ECrownSquadMemberRole.Assault;
        public enum EField { Condition,Threshold,Invert,Kind,MovementMultiplier,AllowHomeGuard,MemberRoles }
        protected override void RegisterFields()
        {
            RegisterField(EField.Condition,Condition,(f,c)=>Condition=ReadEnum<ECrownStrategyCondition>(f,c));
            RegisterField(EField.Threshold,Threshold,(f,c)=>Threshold=ReadInt(f,c));
            RegisterField(EField.Invert,Invert,(f,c)=>Invert=ReadBool(f,c));
            RegisterField(EField.Kind,Kind,(f,c)=>Kind=ReadEnum<ECrownStrategicTask>(f,c));
            RegisterField(EField.MovementMultiplier,MovementMultiplier,(f,c)=>MovementMultiplier=ReadInt(f,c));
            RegisterField(EField.AllowHomeGuard,AllowHomeGuard,(f,c)=>AllowHomeGuard=ReadBool(f,c));
            RegisterField(EField.MemberRoles,MemberRoles,(f,c)=>MemberRoles=ReadEnum<ECrownSquadMemberRole>(f,c));
        }
        protected override EConditionState OnConditionUpdate(float deltaTime)
        {
            var c=(TaskContextCrownAi)TaskContext;var q=CrownAiSquads.Find(c.State,c.StrategyUnit);
            bool ok=Condition==ECrownStrategyCondition.HomeThreat?c.StrategyEmergency!=null:
                Condition==ECrownStrategyCondition.SquadNeedsDefense?CrownAiSquads.NeedsDefense(c.State,c.StrategyUnit):
                q!=null && (Condition==ECrownStrategyCondition.HasSquad || Condition==ECrownStrategyCondition.SquadActive && q.Phase==ECrownSquadPhase.Active ||
                Condition==ECrownStrategyCondition.SquadAssembling && q.Phase==ECrownSquadPhase.Assembling || Condition==ECrownStrategyCondition.SquadRegrouping && q.Phase==ECrownSquadPhase.Regrouping);
            if((int)Condition>(int)ECrownStrategyCondition.SquadNeedsDefense)ok=CrownAiStrategy.StrategyCondition(c,Condition,Threshold,Kind,MovementMultiplier,AllowHomeGuard,MemberRoles);
            return ok!=Invert?EConditionState.Succeeded:EConditionState.Failed;
        }
        protected override void OnConditionCollect(){Condition=default;Threshold=MovementMultiplier=0;Invert=AllowHomeGuard=false;Kind=default;MemberRoles=ECrownSquadMemberRole.Tank|ECrownSquadMemberRole.Assault;}
    }
}
