using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Persistent formation lifecycle and ordinary production proposals. No template preference lives here.</summary>
    internal static class CrownAiMobilization
    {
        internal static bool Assembling(CrownSquadState q)=>q.MobilizationId>0 && q.Phase==ECrownSquadPhase.Assembling;
        // A rallying squad reserves production only while members and committed orders leave a gap.
        internal static bool NeedsProduction(CrownBattleState s,CrownSquadState q)
        {
            if(!Assembling(q))return false;
            for(int slot=0;slot<q.Desired.Length;slot++)if(Missing(s,q,slot)>0)return true;
            return false;
        }
        internal static bool Busy(CrownBattleState s,CrownBuildingState b)
            =>b==null || b.Order==CrownOrderKind.Recruit || CrownEconomyRules.RecruitmentLimitReached(s,b) ||
                s.Armies[s.CurrentPlayer].Ai.Squads.Exists(q=>q.ProductionBuilding==b.Id && NeedsProduction(s,q));
        internal static int Pending(CrownBattleState s,CrownSquadState q,string id)
        {
            int count=0;foreach(var b in s.Buildings)if(b.Owner==s.CurrentPlayer && b.AiMobilizationId==q.MobilizationId && b.Order==CrownOrderKind.Recruit && b.UnitId==id)count+=b.ProductionRemaining;
            return count;
        }
        internal static int Missing(CrownBattleState s,CrownSquadState q,int slot,bool pending=true)
        {
            string id=q.CompositionUnits[slot];int have=0;
            foreach(int member in q.Members)if(s.Units.Exists(u=>u.Id==member && u.Owner==s.CurrentPlayer && u.Hp>0 && u.UnitId==id))have++;
            if(pending)have+=Pending(s,q,id);
            return Math.Max(0,q.Desired[slot]-have);
        }
        internal static void Costs(CrownBattleState s,CrownSquadState q,out long food,out long gold,out long supply)
        {
            food=gold=supply=0;
            for(int i=0;i<q.Desired.Length;i++)
            {
                var d=CrownAttributeRules.ForPlayer(s,s.CurrentPlayer,q.CompositionUnits[i]);int need=Missing(s,q,i);
                long batches=(need+(long)d.ProductionCount-1)/d.ProductionCount;
                food+=batches*d.Food;gold+=batches*d.Gold;supply+=batches*d.ProductionCount*d.Supply;
            }
        }
        internal static void AllocateBudget(TaskContextCrownAi c)
        {
            var s=c.State;var a=s.Armies[s.CurrentPlayer];var p=a.Ai.AiCampaign;
            long food=Math.Max(0,p.RecruitFood-p.SpentFood),gold=Math.Max(0,p.RecruitGold-p.SpentGold);
            long neutralFood=Math.Max(0,p.NeutralFood-p.NeutralSpentFood),neutralGold=Math.Max(0,p.NeutralGold-p.NeutralSpentGold);
            foreach(var q in a.Ai.Squads)
            {
                q.NeutralBudgetFood=q.NeutralBudgetGold=0;
                q.BudgetFood=q.BudgetGold=0;if(!Assembling(q))continue;
                Costs(s,q,out long f,out long g,out _);
                if(CrownAiExpansion.Eligible(s,q))
                {q.NeutralBudgetFood=Math.Min(neutralFood,f);q.NeutralBudgetGold=Math.Min(neutralGold,g);neutralFood-=q.NeutralBudgetFood;neutralGold-=q.NeutralBudgetGold;}
                q.BudgetFood=Math.Min(food,f-q.NeutralBudgetFood);q.BudgetGold=Math.Min(gold,g-q.NeutralBudgetGold);
                food-=q.BudgetFood;gold-=q.BudgetGold;q.BudgetFood+=q.NeutralBudgetFood;q.BudgetGold+=q.NeutralBudgetGold;
            }
        }
        internal static void FreeBudget(TaskContextCrownAi c,out long food,out long gold)
        {
            var a=c.State.Armies[c.State.CurrentPlayer];food=Math.Max(0,a.Ai.AiCampaign.RecruitFood-a.Ai.AiCampaign.SpentFood);gold=Math.Max(0,a.Ai.AiCampaign.RecruitGold-a.Ai.AiCampaign.SpentGold);
            foreach(var q in a.Ai.Squads)if(Assembling(q)){food=Math.Max(0,food-(q.BudgetFood-q.NeutralBudgetFood));gold=Math.Max(0,gold-(q.BudgetGold-q.NeutralBudgetGold));}
        }
        internal static void AdoptFree(CrownBattleState s,CrownSquadState q)
        {
            if(!Assembling(q))return;
            for(int slot=0;slot<q.Desired.Length;slot++)
            {
                int missing=Missing(s,q,slot);
                while(missing>0)
                {
                    CrownUnitState best=null;int distance=int.MaxValue;
                    foreach(var u in s.Units)
                    {
                        if(u.Owner!=s.CurrentPlayer || u.Hp<=0 || u.UnitId!=q.CompositionUnits[slot] || CrownAiSquads.Find(s,u)!=null)continue;
                        int d=u.Cell.Distance(q.Rally);if(d<distance || d==distance && (best==null || u.Id<best.Id)){best=u;distance=d;}
                    }
                    if(best==null)break;q.Members.Add(best.Id);best.SquadRole=q.CompositionRoles[slot];missing--;
                }
            }
            LaunchWhenFull(s,q);
        }
        private static void LaunchWhenFull(CrownBattleState s,CrownSquadState q)
        {
            if(!Assembling(q) || CrownAiSquads.Template(q).AssemblyPolicy!=ECrownAssemblyPolicy.ImmediateWhenFull)return;
            for(int i=0;i<q.Desired.Length;i++)if(Missing(s,q,i,false)>0)return;
            Launch(q,s.Armies[s.CurrentPlayer].Info.OwnTurn);
        }
        internal static bool Arrived(CrownBattleState s,CrownSquadState q,CrownUnitState u)
            =>u.Cell.Distance(q.Rally)<=CrownAiSquads.Template(q).RallyRadius;
        internal static bool CanReachRally(CrownBattleState s,CrownSquadState q,CrownUnitState u)
        {
            var map=CrownBoardRules.Map(s);var cells=CrownBoardRules.Reachable(s,u,out _,u.Owner,map.Width*map.Height*10);
            foreach(var cell in cells.Keys)if(cell.Distance(q.Rally)<=CrownAiSquads.Template(q).RallyRadius)return true;
            return false;
        }
        internal static void Maintain(TaskContextCrownAi c)
        {
            var s=c.State;var a=s.Armies[s.CurrentPlayer];CrownAiSquads.Prune(s);
            if(a.Ai.Squads.Exists(q=>q.OperationId>0)){CrownFrontOperations.Maintain(c);return;}
            AllocateBudget(c);
            foreach(var q in a.Ai.Squads)
            {
                q.Replenishing=false;
                if(!Assembling(q))continue;
                var source=s.Buildings.Find(b=>b.Id==q.ProductionBuilding && b.Owner==s.CurrentPlayer);
                if(source==null){Launch(q,a.Info.OwnTurn);continue;}
                AdoptFree(s,q);if(!Assembling(q))continue;
                bool full=true,hasMissing=false,affordable=false,hasPending=false,allArrived=true,allStopped=true;
                for(int slot=0;slot<q.Desired.Length;slot++)
                {
                    full&=Missing(s,q,slot,false)==0;hasPending|=Pending(s,q,q.CompositionUnits[slot])>0;
                    if(Missing(s,q,slot)==0)continue;hasMissing=true;
                    var d=CrownAttributeRules.ForPlayer(s,s.CurrentPlayer,q.CompositionUnits[slot]);
                    if(d.Food<=q.BudgetFood && d.Gold<=q.BudgetGold)affordable=true;
                }
                foreach(int id in q.Members)
                {
                    var u=s.Units.Find(x=>x.Id==id);bool arrived=Arrived(s,q,u);allArrived&=arrived;
                    if(!arrived && CanReachRally(s,q,u))allStopped=false;
                }
                if(q.Members.Count>0 && (full && allArrived || hasMissing && !affordable && !hasPending && allStopped))Launch(q,a.Info.OwnTurn);
            }
            a.Ai.Squads.RemoveAll(q=>q.Members.Count==0 && (!Assembling(q) || a.Info.OwnTurn>q.CreatedTurn && q.BudgetFood==0 && q.BudgetGold==0 && !s.Buildings.Exists(b=>b.Owner==s.CurrentPlayer && b.AiMobilizationId==q.MobilizationId && b.Order==CrownOrderKind.Recruit)));
            AllocateBudget(c);
        }
        internal static void Launch(CrownSquadState q,int turn)
        {q.Phase=ECrownSquadPhase.Active;q.Replenishing=false;q.ReplenishmentClosed=true;q.LaunchedCount=q.Members.Count;q.LastChangedTurn=turn;q.BudgetFood=q.BudgetGold=q.NeutralBudgetFood=q.NeutralBudgetGold=0;q.AssemblyObjective=null;}
        internal static void AttachProduced(CrownBattleState s,CrownBuildingState b,CrownUnitState u)
        {
            if(b.AiMobilizationId<=0)return;
            var q=s.Armies[b.Owner].Ai.Squads.Find(x=>x.MobilizationId==b.AiMobilizationId && Assembling(x));if(q==null)return;
            int slot=Array.IndexOf(q.CompositionUnits,u.UnitId);if(slot<0)return;
            int have=0;foreach(int id in q.Members)if(s.Units.Exists(x=>x.Id==id && x.UnitId==u.UnitId && x.Hp>0))have++;
            if(have>=q.Desired[slot])return;q.Members.Add(u.Id);u.SquadRole=q.CompositionRoles[slot];
            LaunchWhenFull(s,q);
        }
        internal static void Paid(CrownBattleState s,CrownBuildingState b,ICrownUnitStats d)
        {
            var q=s.Armies[b.Owner].Ai.Squads.Find(x=>x.MobilizationId==b.AiMobilizationId && Assembling(x));
            long nf=q==null?0:Math.Min(d.Food,q.NeutralBudgetFood),ng=q==null?0:Math.Min(d.Gold,q.NeutralBudgetGold);
            var army=s.Armies[b.Owner];if(army.Ai.AiCampaign!=null){army.Ai.AiCampaign.NeutralSpentFood+=nf;army.Ai.AiCampaign.NeutralSpentGold+=ng;}
            CrownAiGrandStrategy.RecordRecruitment(army,d.Food-(int)nf,d.Gold-(int)ng);
            if(q!=null){q.NeutralBudgetFood-=nf;q.NeutralBudgetGold-=ng;q.BudgetFood=Math.Max(0,q.BudgetFood-d.Food);q.BudgetGold=Math.Max(0,q.BudgetGold-d.Gold);}
        }
        internal static int TravelTurns(CrownBattleState s,ICrownUnitStats d,CrownBuildingDefinition source,CrownCell rally)
        {
            var goals=SimplePool<List<CrownCell>>.Alloc();goals.Clear();goals.Add(rally);
            try
            {
                var field=CrownAiPlanner.Distances(s,goals);var map=CrownBoardRules.Map(s);int cost=field[source.Anchor.Y*map.Width+source.Anchor.X];
                foreach(var cell in source.Members)cost=Math.Min(cost,field[cell.Y*map.Width+cell.X]);
                return cost==int.MaxValue || d.Move<=0?int.MaxValue:(cost+d.Move-1)/d.Move;
            }
            finally{goals.Clear();goals.CollectToPool();}
        }
        // Forecast when the dedicated producer would finish the outstanding composition.
        // This is an assistance deadline, never a timer that forces a squad to launch.
        internal static int AssemblyTurns(CrownBattleState s,CrownSquadState q)
        {
            var b=s.Buildings.Find(x=>x.Id==q.ProductionBuilding && x.Owner==s.CurrentPlayer);
            if(b==null)return 0;
            var source=CrownBoardRules.Map(s).Buildings.Find(x=>x.Id==b.Id);
            int queue=b.Order==CrownOrderKind.Recruit?Math.Max(1,b.Remaining):CrownEconomyRules.RecruitmentLimitReached(s,b)?1:0,finish=0;
            for(int i=0;i<q.Desired.Length;i++)
            {
                int missing=Missing(s,q,i);if(missing==0)continue;
                var d=CrownAttributeRules.ForPlayer(s,s.CurrentPlayer,q.CompositionUnits[i]);
                int travel=TravelTurns(s,d,source,q.Rally);if(travel==int.MaxValue)continue;
                int batches=(missing+d.ProductionCount-1)/d.ProductionCount;
                queue+=batches*(CrownEconomyRules.RecruitTurns(d)+1);
                finish=Math.Max(finish,queue+travel);
            }
            foreach(var pending in s.Buildings)if(pending.Owner==s.CurrentPlayer && pending.AiMobilizationId==q.MobilizationId && pending.Order==CrownOrderKind.Recruit)
            {
                var d=CrownAttributeRules.ForPlayer(s,s.CurrentPlayer,pending.UnitId);
                int travel=TravelTurns(s,d,CrownBoardRules.Map(s).Buildings.Find(x=>x.Id==pending.Id),q.Rally);
                if(travel!=int.MaxValue)finish=Math.Max(finish,Math.Max(0,pending.Remaining)+1+travel);
            }
            return finish;
        }
        internal static CrownAction? Produce(TaskContextCrownAi c)
        {
            var s=c.State;var a=s.Armies[s.CurrentPlayer];CrownAction? best=null;CrownSquadState bestSquad=null;CrownBuildingState bestBuilding=null;
            foreach(var q in a.Ai.Squads)if(Assembling(q))q.AssemblyDeadline=a.Info.OwnTurn+AssemblyTurns(s,q);
            int bestArrival=int.MaxValue;bool bestPrimary=false;
            foreach(var b in s.Buildings)
            {
                if(b.Owner!=s.CurrentPlayer || b.Order==CrownOrderKind.Recruit || CrownEconomyRules.RecruitmentLimitReached(s,b))continue;
                var source=CrownBoardRules.Map(s).Buildings.Find(x=>x.Id==b.Id);
                if(c.Enemies.Exists(e=>e.Footprint.Intersects(source)))continue;
                var dedicated=a.Ai.Squads.Find(q=>q.ProductionBuilding==b.Id && NeedsProduction(s,q));
                int closest=int.MaxValue;
                if(dedicated==null)foreach(var q in a.Ai.Squads)if(NeedsProduction(s,q))closest=Math.Min(closest,source.Anchor.Distance(q.Rally));
                foreach(var q in a.Ai.Squads)
                {
                    if(!NeedsProduction(s,q) || dedicated!=null && dedicated!=q || dedicated==null && source.Anchor.Distance(q.Rally)>closest)continue;
                    bool primary=dedicated==q;
                    for(int slot=0;slot<q.Desired.Length;slot++)
                    {
                        if(Missing(s,q,slot)==0)continue;string id=q.CompositionUnits[slot];var d=CrownAttributeRules.ForPlayer(s,s.CurrentPlayer,id);
                        if(d.Food>q.BudgetFood || d.Gold>q.BudgetGold || !CrownAiGrandStrategy.WithinQuota(a,(int)Math.Max(0,d.Food-q.NeutralBudgetFood),(int)Math.Max(0,d.Gold-q.NeutralBudgetGold)) || CrownEconomyRules.RecruitProblems(s,b,d).Count>0)continue;
                        if(!CrownAiRecruitment.CommittedSupplyAllowed(c,d))continue;
                        int travel=TravelTurns(s,d,source,q.Rally);if(travel==int.MaxValue)continue;
                        int arrival=CrownEconomyRules.RecruitTurns(d)+1+travel;
                        if(!primary && a.Info.OwnTurn+arrival>q.AssemblyDeadline)continue;
                        if(!CrownAiPlanner.CompletionSupported(c,source,CrownEconomyRules.RecruitTurns(d)).supported)continue;
                        if(best.HasValue && (!primary && bestPrimary || primary==bestPrimary && arrival>=bestArrival))continue;
                        best=new CrownAction{Kind=CrownActionKind.Recruit,Player=s.CurrentPlayer,Revision=s.Revision,Building=b.Id,RecruitId=id};bestSquad=q;bestBuilding=b;bestArrival=arrival;bestPrimary=primary;
                    }
                }
            }
            if(best.HasValue)bestBuilding.AiMobilizationId=bestSquad.MobilizationId;
            return best;
        }
    }
}
