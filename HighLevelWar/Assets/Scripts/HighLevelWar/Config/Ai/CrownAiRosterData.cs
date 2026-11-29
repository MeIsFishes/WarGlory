using System;
using System.Collections.Generic;

namespace HighLevelWar
{
    public sealed class CrownAiRosterData
    {
        public string RoleId;
        public CrownAiRosterEntry[] Units;
        public Dictionary<string,ECrownSquadMemberRole> Positions;
        public double ContinueProbability=.7,PopulationWarningRatio=.9,Temperature=18;
        public CrownAiRosterEntry Unit(string id)=>Array.Find(Units,u=>u.UnitId==id);
        public bool Fits(string id,string position)=>Unit(id) is CrownAiRosterEntry u && Array.IndexOf(u.Positions,position)>=0;
        public void Validate(string role)
        {
            if(RoleId!=role || Units==null || Units.Length==0 || Positions==null || Positions.Count==0 ||
                !double.IsFinite(ContinueProbability) || ContinueProbability<0 || ContinueProbability>1 ||
                !double.IsFinite(PopulationWarningRatio) || PopulationWarningRatio<=0 || PopulationWarningRatio>1 ||
                !double.IsFinite(Temperature) || Temperature<=0)throw new ArgumentException("Invalid AI roster: "+role);
            foreach(var p in Positions)if(string.IsNullOrWhiteSpace(p.Key) || p.Value==ECrownSquadMemberRole.None || !Enum.IsDefined(typeof(ECrownSquadMemberRole),p.Value))
                throw new ArgumentException("Invalid AI position: "+p.Key);
            foreach(var u in Units)
            {
                if(u==null || u.Positions==null || u.Positions.Length==0 || u.MaxRecruitTier<1 || u.MaxRecruitTier>3 || !double.IsFinite(u.RecruitBaseMultiplier) || u.RecruitBaseMultiplier<0 || !double.IsFinite(u.RecruitBias) || !double.IsFinite(u.GoldBonus) || u.GoldBonus<0 ||
                    !double.IsFinite(u.AffordableRecruitBonus) || u.AffordableRecruitBonus<0 ||
                    !double.IsFinite(u.TierTwoRecruitPenalty) || u.TierTwoRecruitPenalty<0 ||
                    !double.IsFinite(u.AffordableFoodBonus) || u.AffordableFoodBonus<0 ||
                    !double.IsFinite(u.EnemyInfantryBonus) || u.EnemyInfantryBonus<0 || !double.IsFinite(u.EnemyInfantryThreshold) || u.EnemyInfantryThreshold<0 || u.EnemyInfantryThreshold>1)
                    throw new ArgumentException("Invalid AI roster positions or score: "+role);
                var unique=new HashSet<string>();foreach(string p in u.Positions)if(p==null || !Positions.ContainsKey(p) || !unique.Add(p))throw new ArgumentException("Unknown or duplicate unit position: "+u.UnitId+"/"+p);
            }
        }
    }
}
