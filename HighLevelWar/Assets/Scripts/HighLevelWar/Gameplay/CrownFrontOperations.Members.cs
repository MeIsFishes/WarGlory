using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static partial class CrownFrontOperations
    {
        private static void TemplateAvailability(TaskContextCrownAi c,CrownAiSquadData template,CrownOperationRoute route,string source,string target,CrownOperationProposal prefix=null)
        {
            c.SetBlackBoardDoubleValue("Front.Fact.IsNeutral",Owner(c.State,target)==-1?1:0);
            c.SetBlackBoardDoubleValue("Front.Fact.TemplateNeutralOnly",template.NeutralOnly?1:0);
            c.SetBlackBoardDoubleValue("Front.Fact.TemplateScoreBias",template.ScoreBias);
            var requests=prefix==null?new List<(CrownSquadState squad,CrownOperationRoute route,string source)>():MemberRequests(prefix);
            var q=new CrownSquadState{TemplateId=template.Id,FormationSlots=BaseSlots(template)};
            requests.Add((q,route,source));FitMembers(c,requests,true);
            int turns=0;long ready=0;var s=c.State;var map=CrownBoardRules.Map(s);int site=map.Buildings.FindIndex(b=>b.Id==source);
            foreach(int id in q.Members)
            {
                var unit=c.Friendly.Find(u=>u.Id==id);var d=CrownBoardRules.UnitData(unit);
                int cost=CrownNavigationCache.For(s).BuildingField(site)[unit.Cell.Y*map.Width+unit.Cell.X];
                turns=Math.Max(turns,(int)(((long)cost+Math.Max(1,d.Move)-1)/Math.Max(1,d.Move)));
                if(CrownFrontTopology.Gap(CrownBoardRules.Footprint(unit),Building(s,source))<=Policy(s,s.CurrentPlayer).AssemblyRadius)ready+=d.Supply;
            }
            long minimum=ConfirmedPopulation(s,s.CurrentPlayer,q,route);
            c.SetBlackBoardDoubleValue("Front.Fact.TemplateExisting",q.Members.Count);c.SetBlackBoardDoubleValue("Front.Fact.TemplateReadyRatio",minimum>0?(double)ready/minimum:0);c.SetBlackBoardDoubleValue("Front.Fact.TemplateAssemblyTurns",turns);
        }
        private static long FreeRecruitPopulation(TaskContextCrownAi c)
        {
            var s=c.State;int player=s.CurrentPlayer;
            return Math.Max(0,CrownEconomyRules.SupplyCapacity(s,player)-Reserve(s,player,Policy(s,player))-
                CrownEconomyRules.SupplyUsed(s,player)-MissingPopulation(s,player));
        }
        private static List<(CrownSquadState squad,CrownOperationRoute route,string source)> MemberRequests(CrownOperationProposal proposal)
        {
            var result=new List<(CrownSquadState,CrownOperationRoute,string)>();
            foreach(var batch in proposal.Batches)foreach(var route in batch.Routes)
                result.Add((proposal.Squads.Find(q=>q.MobilizationId==route.SquadId),route,batch.Source));
            return result;
        }
        private static bool CanFundNew(TaskContextCrownAi c,CrownOperationProposal proposal,CrownAiSquadData template,
            List<CrownOperationRoute> routes,int count,string source)
        {
            var requests=proposal==null?new List<(CrownSquadState squad,CrownOperationRoute route,string source)>():MemberRequests(proposal);
            for(int i=0;i<count;i++)requests.Add((new CrownSquadState{TemplateId=template.Id,FormationSlots=BaseSlots(template)},routes[i],source));
            return FitMembers(c,requests,false);
        }
        private sealed class FormationMatching : PooledObject
        {
            public readonly List<(CrownFormationSlot slot,CrownOperationRoute route,string source)> Slots=new();
            public readonly List<List<CrownUnitState>> Choices=new();
            public readonly List<CrownUnitState> Assigned=new();
            public readonly Dictionary<int,int> Owners=new();
            public readonly HashSet<int> Visited=new();
            protected override void OnCollect()
            {Slots.Clear();Assigned.Clear();Owners.Clear();Visited.Clear();foreach(var list in Choices)list.Clear();}
        }
        /// <summary>Bipartite matching permits a multi-position unit to occupy exactly one slot.</summary>
        private static bool FitMembers(TaskContextCrownAi c,List<(CrownSquadState squad,CrownOperationRoute route,string source)> requests,bool apply,bool validateBudget=true)
        {
            var s=c.State;int player=s.CurrentPlayer;var roster=Roster(s,player);long free=FreeRecruitPopulation(c);
            var scratch=ObjectPool<FormationMatching>.Alloc();
            try
            {
            var slots=scratch.Slots;
            foreach(var request in requests)foreach(var slot in request.squad.FormationSlots)slots.Add((slot,request.route,request.source));
            var choices=scratch.Choices;var assigned=scratch.Assigned;var owners=scratch.Owners;
            while(choices.Count<slots.Count)choices.Add(new List<CrownUnitState>());
            for(int i=0;i<slots.Count;i++)assigned.Add(null);
            for(int i=0;i<slots.Count;i++)
            {
                var item=slots[i];int site=CrownBoardRules.Map(s).Buildings.FindIndex(b=>b.Id==item.source);
                foreach(var unit in c.Friendly)
                {
                    if(!FreeForAssembly(c,unit) || !roster.Fits(unit.UnitId,item.slot.Position))continue;
                    var d=CrownBoardRules.UnitData(unit);
                    if(!RouteSupports(s,d,item.route.Cells) || CrownNavigationCache.For(s).BuildingField(site)[unit.Cell.Y*CrownBoardRules.Map(s).Width+unit.Cell.X]==int.MaxValue)continue;
                    choices[i].Add(unit);
                }
                choices[i].Sort((a,b)=>{int n=a.Cell.Distance(Building(s,item.source).Anchor).CompareTo(b.Cell.Distance(Building(s,item.source).Anchor));return n!=0?n:a.Id.CompareTo(b.Id);});
            }
            bool Match(int index,HashSet<int> visited)
            {
                foreach(var unit in choices[index])
                {
                    if(!visited.Add(unit.Id))continue;
                    if(!owners.TryGetValue(unit.Id,out int prior) || Match(prior,visited))
                    {owners[unit.Id]=index;assigned[index]=unit;return true;}
                }
                return false;
            }
            for(int i=0;i<slots.Count;i++){scratch.Visited.Clear();Match(i,scratch.Visited);}
            long missing=0;
            for(int i=0;i<slots.Count;i++)if(assigned[i]==null)
            {var d=Cheapest(s,player,slots[i].slot.Position,slots[i].route);if(d==null)return false;missing+=d.Supply;}
            if(validateBudget && missing>free)return false;
            if(apply)
            {
                foreach(var request in requests)request.squad.Members.Clear();
                for(int i=0;i<slots.Count;i++)
                {
                    var slot=slots[i].slot;slot.MemberId=assigned[i]?.Id??0;slot.UnitId=assigned[i]?.UnitId;
                }
                foreach(var request in requests)
                {
                    var q=request.squad;foreach(var slot in q.FormationSlots)if(slot.MemberId>0)q.Members.Add(slot.MemberId);
                    SyncComposition(s,player,q);
                }
            }
            return true;
            }
            finally{scratch.CollectToPool();}
        }
    }
}
