using System;

namespace HighLevelWar
{
    /// <summary>Common combat estimate from effective rules attributes; economic attributes remain in the budget model.</summary>
    public static class CrownCombatPowerRules
    {
        public static double Evaluate(ICrownUnitStats stats,int hp=-1,int shield=-1,int armor=-1)
        {
            if(stats==null)return 0;
            double attack=0,healing=0;
            var primary=stats.AttackIds.Length>0?new CrownAttackProfile(stats,stats.AttackIds[0]):CrownSkillRules.InnateOffense(stats);
            if(primary is CrownAttackProfile p)
            {
                var d=p.Definition;
                var payload=CrownAttackData.Create(p);
                try
                {
                double amount=((double)payload.Minimum+payload.Maximum)/2;
                if(payload.Healing)healing=amount*payload.Strikes*(1+.5*p.MaxRange);
                else
                {
                    double maxBonus=0;foreach(var tag in p.BonusKinds)maxBonus=Math.Max(maxBonus,p.BonusForTag(tag));
                    double value=(amount+.15*maxBonus)*payload.Strikes;
                    value*=1+.5*Math.Max(0,p.MaxRange-1);
                    value/=1+.1*Math.Max(0,p.MinRange-1);
                    if(d.Reload)value/=1+.5*p.ReloadTurns;
                    if(d.Indirect)value*=1.08;
                    value*=1+0.3*payload.IgnoreArmorPercent/100;
                    attack=value;
                }
                }finally{payload.CollectToPool();}
            }
            double health=(double)Math.Max(0,hp<0?stats.Hp:hp)+Math.Max(0,shield<0?stats.Shield:shield);
            if(health<=0)return 0;
            double durability=health*(1+.09*Math.Max(0,armor<0?stats.Armor:armor))+2d*stats.Regeneration;
            double mobility=1+.35*stats.Move;
            if((stats.Tags&ECrownUnitTag.Flying)!=0)mobility*=1.3;
            return Math.Sqrt(durability)*(1+attack+healing*.85)*mobility;
        }
    }
}
