using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static partial class CrownFrontOperations
    {
        private static double Uniform(ref uint random)
        {random=unchecked(random*1664525u+1013904223u);return random/4294967296d;}
        internal static CrownAction? Recruit(TaskContextCrownAi c)
        {
            var s=c.State;int player=s.CurrentPlayer;var army=s.Armies[player];var roster=Roster(s,player);
            foreach(var batch in army.Ai.AiCampaign.Operations)
            {
                if(batch.Phase!=ECrownOperationPhase.Assembling)continue;
                foreach(var route in batch.Routes)
                {
                    var q=Squad(s,player,route.SquadId);if(q==null || FormationFilled(s,player,q))continue;
                    var slot=q.FormationSlots.Find(x=>x.MemberId==0 && x.ProducerId==null);
                    // Paid slots stay reserved while later squads use otherwise idle production.
                    if(slot==null)continue;
                    CrownAiFiveLayers.RecruitResources(s,player,out long food,out long gold);
                    var candidates=new List<(CrownAiRosterEntry entry,CrownBuildingState producer)>();
                    var scores=new List<double>();var ids=new List<string>();
                    foreach(var entry in roster.Units)
                    {
                        if(Array.IndexOf(entry.Positions,slot.Position)<0)continue;
                        var d=CrownAttributeRules.ForPlayer(s,player,entry.UnitId);
                        var open=q.FormationSlots.FindAll(x=>x.MemberId==0 && x.ProducerId==null && x.Position==slot.Position);
                        if(d.Tier>CrownEconomyRules.HeadquartersTier(s,player) || open.Count<d.ProductionCount || !RouteSupports(s,d,route.Cells))continue;
                        long cost=(long)d.Supply*d.ProductionCount;
                        var minimum=Cheapest(s,player,slot.Position,route);long replace=(long)minimum.Supply*d.ProductionCount;
                        long projected=CommittedPopulation(s,player)+cost-replace;
                        if(projected>CrownEconomyRules.SupplyCapacity(s,player)-DefenseReserve(s,player) || slot.Optional && projected>WarningLine(s,player))continue;
                        if(food<d.Food || gold<d.Gold)continue;
                        CrownBuildingState producer=null;int distance=int.MaxValue;
                        foreach(var b in s.Buildings)
                        {
                            if(b.Owner!=player || !batch.ProductionBuildings.Contains(b.Id) || CrownEconomyRules.RecruitProblems(s,b,d).Count>0)continue;
                            var definition=Building(s,b.Id);
                            if(!CrownBoardRules.CellVisible(s,player,definition.Anchor) || definition.Members.Exists(cell=>!CrownBoardRules.CellVisible(s,player,cell)))continue;
                            int gap=GDistance(s,player,b.Id,batch.Source);
                            if(gap<distance || gap==distance && string.CompareOrdinal(b.Id,producer?.Id)<0){producer=b;distance=gap;}
                        }
                        if(producer==null)continue;
                        ids.Add(q.MobilizationId+"/"+slot.Position+"/"+d.Id);candidates.Add((entry,producer));
                        scores.Add(CrownAiRecruitment.ScoreCandidate(c,entry,d,gold,"formation-recruit",ids[ids.Count-1]));
                    }
                    uint random=q.FormationRandom;
                    int pick=CrownAiScoring.Choose(c,scores,ids,"formation-recruit",roster.Temperature,ref random,minimum:double.MinValue,retention:1);
                    if(pick<0)continue;
                    var selected=candidates[pick];var plan=army.Ai.AiPlan;
                    plan.PendingUnit=selected.entry.UnitId;plan.PendingObjective=batch.Target;plan.PendingKind=ECrownStrategicTask.Capture;
                    plan.PendingSquadId=q.MobilizationId;plan.PendingFormationPosition=slot.Position;plan.PendingFormationRandom=random;
                    return new CrownAction{Kind=CrownActionKind.Recruit,Player=player,Revision=s.Revision,Building=selected.producer.Id,RecruitId=selected.entry.UnitId};
                }
            }
            return null;
        }
        internal static bool AttachProduced(CrownBattleState s,CrownBuildingState producer,CrownUnitState unit)
        {
            if(producer.AiMobilizationId<=0)return false;
            var q=Squad(s,unit.Owner,producer.AiMobilizationId);var batch=s.Armies[unit.Owner].Ai.AiCampaign?.Operations.Find(b=>b.Id==q?.OperationId);
            if(q?.FormationSlots==null || batch?.Phase!=ECrownOperationPhase.Assembling)return false;
            var slot=q.FormationSlots.Find(x=>x.ProducerId==producer.Id && x.UnitId==unit.UnitId && x.MemberId==0);
            if(slot==null)throw new InvalidOperationException("Produced unit has no paid formation slot");
            slot.ProducerId=null;slot.MemberId=unit.Id;q.Members.Add(unit.Id);unit.SquadRole=Roster(s,unit.Owner).Positions[slot.Position];
            SyncComposition(s,unit.Owner,q);SetDuty(s,unit,batch,batch.Routes[q.OperationRoute],q);return true;
        }
    }
    [TaskComment("Produce an uncommitted front operation proposal using configured score graphs and independent planning random.")]
    public sealed class TaskOnceCrownOperationCandidates : TaskOnceBase
    {
        public string PolicyId;
        public enum EField { PolicyId }
        protected override void RegisterFields()=>RegisterField(EField.PolicyId,PolicyId,(f,c)=>PolicyId=ReadString(f,c));
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownAi)TaskContext;
            if(PolicyId!=CrownFrontOperations.Policy(c.State,c.State.CurrentPlayer).Id)throw new InvalidOperationException("Front policy binding mismatch");
            c.OperationProposal=CrownFrontOperations.Propose(c);return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect()=>PolicyId=null;
    }
    [TaskComment("Revalidate and atomically commit a military proposal; never executes a game action.")]
    public sealed class TaskOnceCrownCommitOperation : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields(){}
        protected override EOnceState OnExecute()=>CrownFrontOperations.Commit((TaskContextCrownAi)TaskContext)?EOnceState.Succeeded:EOnceState.Failed;
    }
}
