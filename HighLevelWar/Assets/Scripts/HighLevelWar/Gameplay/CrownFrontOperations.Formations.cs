using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static partial class CrownFrontOperations
    {
        private static CrownAiRosterData Roster(CrownBattleState s,int player)=>CrownSetupRules.Role(s.Armies[player].Info.RoleId).UnitRoster;
        private static List<CrownFormationSlot> BaseSlots(CrownAiSquadData template)
        {
            var slots=new List<CrownFormationSlot>();
            foreach(var item in template.Base)for(int i=0;i<item.Value;i++)slots.Add(new CrownFormationSlot{Position=item.Key});
            return slots;
        }
        private static ICrownUnitStats Cheapest(CrownBattleState s,int player,string position,CrownOperationRoute route=null)
        {
            ICrownUnitStats best=null;int tier=CrownEconomyRules.HeadquartersTier(s,player);
            foreach(var item in Roster(s,player).Units)
            {
                if(Array.IndexOf(item.Positions,position)<0 || !CrownAiRecruitment.CanRecruit(s,player,item.UnitId))continue;
                var d=CrownAttributeRules.ForPlayer(s,player,item.UnitId);
                if(d.Tier>tier || route!=null && !RouteSupports(s,d,route.Cells))continue;
                if(best==null || d.Supply<best.Supply || d.Supply==best.Supply && d.Food+d.Gold<best.Food+best.Gold)best=d;
            }
            return best;
        }
        private static long TemplatePopulation(CrownBattleState s,int player,CrownAiSquadData template,bool maximum=false)
        {
            var range=EstimatePopulation(s,player,template);
            return maximum?range.Maximum:range.Available?range.Minimum:long.MaxValue/64;
        }
        private static long ConfirmedPopulation(CrownBattleState s,int player,CrownSquadState q,CrownOperationRoute route=null,bool missingOnly=false)
        {
            long pop=0;
            foreach(var slot in q.FormationSlots)
            {
                if(missingOnly && (slot.MemberId>0 || slot.ProducerId!=null))continue;
                var data=slot.UnitId==null?Cheapest(s,player,slot.Position,route):CrownAttributeRules.ForPlayer(s,player,slot.UnitId);
                if(data==null)return long.MaxValue/64;
                pop+=data.Supply;
            }
            return pop;
        }
        internal static void RefreshSlots(CrownBattleState s,int player,CrownSquadState q)
        {
            bool changed=false;
            foreach(var slot in q.FormationSlots)
            {
                if(slot.MemberId>0 && !s.Units.Exists(u=>u.Id==slot.MemberId && u.Owner==player && u.Hp>0))
                {q.Members.Remove(slot.MemberId);slot.MemberId=0;slot.UnitId=null;changed=true;}
                if(slot.ProducerId!=null && !s.Buildings.Exists(b=>b.Id==slot.ProducerId && b.Owner==player && b.Order==CrownOrderKind.Recruit && b.AiMobilizationId==q.MobilizationId && b.UnitId==slot.UnitId))
                {slot.ProducerId=null;slot.UnitId=null;changed=true;}
            }
            if(changed)SyncComposition(s,player,q);
        }
        private static void SyncComposition(CrownBattleState s,int player,CrownSquadState q)
        {
            var ids=new List<string>();var roles=new List<ECrownSquadMemberRole>();var counts=new List<int>();
            foreach(var slot in q.FormationSlots)
            {
                if(slot.UnitId==null)continue;
                var role=Roster(s,player).Positions[slot.Position];int i=ids.IndexOf(slot.UnitId);
                if(i<0){ids.Add(slot.UnitId);roles.Add(role);counts.Add(1);}else{counts[i]++;roles[i]|=role;}
            }
            q.CompositionUnits=ids.ToArray();q.CompositionRoles=roles.ToArray();q.Desired=counts.ToArray();
        }
        public static bool FormationFilled(CrownBattleState s,int player,CrownSquadState q)
            =>q.FormationSlots!=null && q.ExpansionClosed && q.FormationSlots.TrueForAll(slot=>slot.MemberId>0 && s.Units.Exists(u=>u.Id==slot.MemberId && u.Owner==player && u.Hp>0));
        private static long WarningLine(CrownBattleState s,int player)
        {
            long cap=CrownEconomyRules.SupplyCapacity(s,player);
            return Math.Min((long)Math.Floor(cap*Roster(s,player).PopulationWarningRatio),cap-DefenseReserve(s,player));
        }
        private static long CommittedPopulation(CrownBattleState s,int player)=>CrownEconomyRules.SupplyUsed(s,player)+MissingPopulation(s,player);
        private static void Expand(CrownBattleState s,int player,CrownSquadState q,CrownOperationRoute route)
        {
            if(q.ExpansionClosed)return;
            if(CommittedPopulation(s,player)>=WarningLine(s,player))
            {
                // Paid orders and base requirements remain obligations. An unpaid optional slot can be released.
                q.FormationSlots.RemoveAll(slot=>slot.Optional && slot.MemberId==0 && slot.ProducerId==null);
                q.ExpansionClosed=true;return;
            }
            if(q.FormationSlots.Exists(slot=>slot.MemberId==0))return;
            var options=new List<string>();
            foreach(var extra in CrownAiSquads.Template(q).Optional)
            {
                int count=q.FormationSlots.FindAll(slot=>slot.Optional && slot.Position==extra.Key).Count;
                var d=Cheapest(s,player,extra.Key,route);
                if(d==null || CommittedPopulation(s,player)+d.Supply>WarningLine(s,player))continue;
                for(int n=count;n<extra.Value;n++)options.Add(extra.Key);
            }
            if(options.Count==0 || Uniform(ref q.FormationRandom)>=Roster(s,player).ContinueProbability){q.ExpansionClosed=true;return;}
            string position=options[Math.Min(options.Count-1,(int)(Uniform(ref q.FormationRandom)*options.Count))];
            q.FormationSlots.Add(new CrownFormationSlot{Position=position,Optional=true});
        }
        internal static void PaidFormation(CrownBattleState s,CrownBuildingState producer,ICrownUnitStats unit)
        {
            var p=s.Armies[producer.Owner].Ai.AiPlan;var q=Squad(s,producer.Owner,producer.AiMobilizationId);
            if(q?.FormationSlots==null)return;
            int remaining=unit.ProductionCount;
            foreach(var slot in q.FormationSlots)
            {
                if(remaining==0)break;
                if(slot.MemberId>0 || slot.ProducerId!=null || slot.Position!=p.PendingFormationPosition || !Roster(s,producer.Owner).Fits(unit.Id,slot.Position))continue;
                slot.UnitId=unit.Id;slot.ProducerId=producer.Id;remaining--;
            }
            if(remaining!=0)throw new InvalidOperationException("Paid formation order has no confirmed positions");
            q.FormationRandom=p.PendingFormationRandom;p.PendingFormationPosition=null;
            SyncComposition(s,producer.Owner,q);
        }
    }
}
