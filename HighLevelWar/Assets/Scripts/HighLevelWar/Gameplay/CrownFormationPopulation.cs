using System;
using System.Collections.Generic;

namespace HighLevelWar
{
    /// <summary>Immutable population bounds at the current era and permanent attribute projection.</summary>
    public sealed class CrownFormationPopulation
    {
        public readonly bool Available;
        public readonly long Minimum,BaseMaximum,Maximum;
        public readonly double Expected;
        internal CrownFormationPopulation(bool available,long minimum,long baseMaximum,long maximum,double expected)
        {Available=available;Minimum=minimum;BaseMaximum=baseMaximum;Maximum=maximum;Expected=expected;}
    }

    /// <summary>Derived campaign data, rebuilt after configuration reload, era or permanent attributes change.</summary>
    internal sealed class CrownFormationPopulationCache
    {
        internal CrownAiRoleData Role;
        internal CrownUnitStats Projection;
        internal int Tier;
        internal double Probability;
        internal readonly Dictionary<string,CrownFormationPopulation> Ranges=new();
    }

    public static partial class CrownFrontOperations
    {
        public static CrownFormationPopulation EstimatePopulation(CrownBattleState s,int player,CrownAiSquadData template)
        {
            var army=s.Armies[player];var role=CrownSetupRules.Role(army.Info.RoleId);
            var projection=CrownAttributeRules.ForPlayer(s,player,role.AllowedUnits[0]);
            int tier=CrownEconomyRules.HeadquartersTier(s,player);double probability=role.UnitRoster.ContinueProbability;
            army.Ai.AiCampaign??=new CrownAiCampaignState();
            var cache=army.Ai.AiCampaign.FormationPopulation??=new CrownFormationPopulationCache();
            if(!ReferenceEquals(cache.Role,role) || !ReferenceEquals(cache.Projection,projection) || cache.Tier!=tier || cache.Probability!=probability)
            {
                cache.Ranges.Clear();cache.Role=role;cache.Projection=projection;cache.Tier=tier;cache.Probability=probability;
                var positions=new Dictionary<string,(long minimum,long maximum)>();
                foreach(var unit in role.Roster)
                {
                    var data=CrownAttributeRules.ForPlayer(s,player,unit.UnitId);if(data.Tier>tier || !CrownAiRecruitment.CanRecruit(s,player,unit.UnitId))continue;
                    foreach(string position in unit.Positions)
                    {
                        if(positions.TryGetValue(position,out var range))positions[position]=(Math.Min(range.minimum,data.Supply),Math.Max(range.maximum,data.Supply));
                        else positions.Add(position,(data.Supply,data.Supply));
                    }
                }
                foreach(var row in role.Squads)
                {
                    bool available=row.Enabled && row.UnlockTier<=tier;long minimum=0,baseMaximum=0,maximum=0;double optionalPopulation=0;int optionalCount=0;
                    foreach(var slot in row.Base)
                    {
                        if(!positions.TryGetValue(slot.Key,out var range)){available=false;continue;}
                        minimum+=slot.Value*range.minimum;baseMaximum+=slot.Value*range.maximum;
                    }
                    maximum=baseMaximum;
                    foreach(var slot in row.Optional)
                    {
                        if(!positions.TryGetValue(slot.Key,out var range))continue;
                        maximum+=slot.Value*range.maximum;optionalCount+=slot.Value;
                        optionalPopulation+=slot.Value*(range.minimum+range.maximum)/2d;
                    }
                    double expectedExtra=0,chance=probability;
                    for(int i=0;i<optionalCount;i++){expectedExtra+=chance;chance*=probability;}
                    double expected=(minimum+baseMaximum)/2d+(optionalCount>0?optionalPopulation/optionalCount*expectedExtra:0);
                    cache.Ranges.Add(row.Id,new CrownFormationPopulation(available,minimum,baseMaximum,maximum,expected));
                }
            }
            if(template.RoleId!=role.Id || !cache.Ranges.TryGetValue(template.Id,out var result))throw new ArgumentException("Formation does not belong to the current role");
            return result;
        }
        private static bool FreeForAssembly(TaskContextCrownAi c,CrownUnitState unit)
            =>unit.Hp>0 && !c.AssemblyProtectedUnits.Contains(unit.Id) && CrownAiSquads.Find(c.State,unit)==null;
        private static void TemplatePopulationFacts(TaskContextCrownAi c,CrownAiSquadData template,long budget)
        {
            var range=EstimatePopulation(c.State,c.State.CurrentPlayer,template);double available=Math.Max(1,budget);
            c.SetBlackBoardDoubleValue("Front.Fact.TemplateMinimum",range.Minimum);c.SetBlackBoardDoubleValue("Front.Fact.TemplateBaseMaximum",range.BaseMaximum);c.SetBlackBoardDoubleValue("Front.Fact.TemplateMaximum",range.Maximum);c.SetBlackBoardDoubleValue("Front.Fact.TemplateExpected",range.Expected);
            c.SetBlackBoardDoubleValue("Front.Fact.TemplatePopulationBudget",budget);c.SetBlackBoardDoubleValue("Front.Fact.EmergencyPopulationReserve",DefenseReserve(c.State,c.State.CurrentPlayer));
            c.SetBlackBoardDoubleValue("Front.Fact.TemplateExpectedBurden",range.Expected/available);
            c.SetBlackBoardDoubleValue("Front.Fact.TemplateEra",Math.Max(0,template.UnlockTier-1));
            c.SetBlackBoardDoubleValue("Front.Fact.TemplateBaseRisk",Math.Max(0,range.BaseMaximum-budget)/available);
        }
    }
}
