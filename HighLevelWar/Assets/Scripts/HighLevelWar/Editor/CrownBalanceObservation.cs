using System;
using System.Collections.Generic;
namespace HighLevelWar.Editor
{
    // Optional read-only measurements in the existing rules runner, never used by AI.
    [Serializable] public sealed class CrownBalanceSample
    {
        public int Round,Player,OwnTurn,HeadquartersTier,ProductionWait;
        public string Action,Unit,Building,Technology;
        public int FoodBefore,GoldBefore,FoodAfter,GoldAfter;
        public int AntiLargeGain,ScatterExpectedNumerator,ScatterWeightSquaredSum,ScatterCandidates,ScatterDraws,ScatterActual;
        public bool ReloadBlocked;
        public int NextAttackTurn;
        public List<CrownBalanceArmy> Armies=new();
    }
    [Serializable] public sealed class CrownBalanceArmy
    {
        public int Player,OwnTurn,Tier,IncomeFood,IncomeGold;
        public int Living,RepublicMilitia,ReloadBlocked;
    }
    public static class CrownBalanceObservation
    {
        public static CrownBalanceSample Before(CrownBattleState s,CrownAction action)
        {
            var army=s.Armies[action.Player];
            var sample=new CrownBalanceSample{Round=s.Round,Player=action.Player,OwnTurn=army.Info.OwnTurn,
                HeadquartersTier=CrownEconomyRules.HeadquartersTier(s,action.Player),Action=action.Kind.ToString(),Building=action.Building,Unit=action.RecruitId,
                Technology=action.TechnologyId,FoodBefore=army.Economy.Food,GoldBefore=army.Economy.Gold};
            var unit=s.Units.Find(u=>u.Id==action.Unit);
            if(unit!=null)
            {
                sample.Unit=unit.UnitId;sample.NextAttackTurn=unit.NextAttackTurn;
                sample.ReloadBlocked=CrownBoardRules.UnitData(unit).Reload && army.Info.OwnTurn<unit.NextAttackTurn;
                var target=s.Units.Find(u=>u.Id==action.Target);
                if(action.Kind==CrownActionKind.Attack && target!=null)
                {
                    var data=CrownBoardRules.UnitData(unit);
                    sample.AntiLargeGain=CrownCombatRules.Damage(s,unit,target)-CrownCombatRules.DamageFromStats(data.Attack,0,false,CrownCombatRules.Armor(s,target),0);
                }
                if(action.Kind==CrownActionKind.Scatter)
                {
                    int width=CrownBoardRules.Map(s).Width;
                    var cells=CrownCombatRules.ScatterArea(s,new CrownCell(action.Target%width,action.Target/width));
                    sample.ScatterCandidates=cells.Count;sample.ScatterDraws=Math.Min(BbxCommon.DataApi.GetData<CrownRulesData>().ScatterCells,cells.Count);
                    foreach(var cell in cells)
                    {
                        var victim=CrownBoardRules.UnitAt(s,cell);
                        if(victim!=null && victim.Hp>0 && victim.Owner!=unit.Owner)
                        {
                            int loss=Math.Min(victim.Hp+victim.Shield,CrownCombatRules.Damage(s,unit,victim));
                            sample.ScatterExpectedNumerator+=loss*sample.ScatterDraws;
                            sample.ScatterWeightSquaredSum+=loss*loss;
                        }
                    }
                }
            }
            if(action.Kind==CrownActionKind.Deploy)
            {
                var b=CrownBoardRules.Building(s,action.Building);
                sample.Unit=b.UnitId;sample.ProductionWait=army.Info.OwnTurn-b.SubmittedTurn;
            }
            return sample;
        }
        public static void After(CrownBattleState s,CrownAction action,CrownBalanceSample sample)
        {
            var actingArmy=s.Armies[action.Player];
            sample.FoodAfter=actingArmy.Economy.Food;sample.GoldAfter=actingArmy.Economy.Gold;
            if(action.Kind==CrownActionKind.Scatter)
                foreach(var e in s.Events)if(e.Kind=="散射")sample.ScatterActual+=e.HpLoss+e.ShieldLoss;
            if(action.Kind!=CrownActionKind.EndTurn)return;
            for(int p=0;p<2;p++)
            {
                var army=s.Armies[p];var row=new CrownBalanceArmy{Player=p,OwnTurn=army.Info.OwnTurn,Tier=CrownEconomyRules.HeadquartersTier(s,p),
                    IncomeFood=army.Economy.IncomeFood,IncomeGold=army.Economy.IncomeGold};
                foreach(var unit in s.Units)
                {
                    if(unit.Hp<=0 || unit.Owner!=p)continue;row.Living++;var data=CrownBoardRules.UnitData(unit);
                    if(army.Info.Faction==CrownFaction.Republic && data.Tier==1)row.RepublicMilitia++;
                    if(data.Reload && army.Info.OwnTurn<unit.NextAttackTurn)row.ReloadBlocked++;
                }
                sample.Armies.Add(row);
            }
        }
    }
}
