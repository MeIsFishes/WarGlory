using System;
using BbxCommon;

namespace HighLevelWar
{
    internal static class CrownAiExpansion
    {
        internal static int Distance(CrownBuildingDefinition a,CrownBuildingDefinition b)
        {
            int result=a.Anchor.Distance(b.Anchor);
            foreach(var cell in a.Members){result=Math.Min(result,cell.Distance(b.Anchor));foreach(var other in b.Members)result=Math.Min(result,cell.Distance(other));}
            foreach(var cell in b.Members)result=Math.Min(result,a.Anchor.Distance(cell));
            return result;
        }
        internal static bool NearbyNeutral(CrownBattleState s,string target,int range)
        {
            if(range<=0)return false;var map=CrownBoardRules.Map(s);
            int index=map.Buildings.FindIndex(b=>b.Id==target);
            if(index<0 || map.Buildings[index].Headquarters || s.Intel[s.CurrentPlayer].BuildingOwners[index]!=-1)return false;
            foreach(var source in map.Buildings)
                if(CrownBoardRules.Building(s,source.Id).Owner==s.CurrentPlayer && Distance(source,map.Buildings[index])<=range)return true;
            return false;
        }
        internal static bool Eligible(CrownBattleState s,CrownSquadState q)
            =>NearbyNeutral(s,q.AssemblyObjective??q.FrontId,s.Armies[s.CurrentPlayer].Ai.AiCampaign.NeutralExpansionRange);
        internal static void Budget(TaskContextCrownAi c,int range,int foodCap,int goldCap)
        {
            var s=c.State;var a=s.Armies[s.CurrentPlayer];var p=a.Ai.AiCampaign;p.NeutralExpansionRange=range;
            bool needed=false;foreach(var b in CrownBoardRules.Map(s).Buildings)if(NearbyNeutral(s,b.Id,range)){needed=true;break;}
            long generalFood=Math.Max(0,p.RecruitFood-p.SpentFood),generalGold=Math.Max(0,p.RecruitGold-p.SpentGold);
            // Separate purpose-limited ceiling; stock is never authorized twice.
            p.NeutralFood=Math.Max(p.NeutralSpentFood,needed?Math.Min(Math.Max(0,foodCap),Math.Max(0,(long)a.Economy.Food+p.NeutralSpentFood-generalFood)):0);
            p.NeutralGold=Math.Max(p.NeutralSpentGold,needed?Math.Min(Math.Max(0,goldCap),Math.Max(0,(long)a.Economy.Gold+p.NeutralSpentGold-generalGold)):0);
        }
        internal static void FreeBudget(TaskContextCrownAi c,out long food,out long gold)
        {
            var a=c.State.Armies[c.State.CurrentPlayer];var p=a.Ai.AiCampaign;
            food=Math.Max(0,p.NeutralFood-p.NeutralSpentFood);gold=Math.Max(0,p.NeutralGold-p.NeutralSpentGold);
            foreach(var q in a.Ai.Squads)if(CrownAiMobilization.Assembling(q)){food=Math.Max(0,food-q.NeutralBudgetFood);gold=Math.Max(0,gold-q.NeutralBudgetGold);}
        }
    }
}
