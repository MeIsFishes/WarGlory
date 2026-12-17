using System;
using System.Collections.Generic;
using System.Globalization;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Serialized declaration, not the result of matching a battlefield target.</summary>
    [Serializable] public struct CrownAttackRollModifier
    {
        public string[] AttackIds;
        public ECrownUnitTag TargetAnyTags,TargetAllTags,TargetExcludedTags;
        public int Advantage,Disadvantage;
        public int TargetHpBelowPercent,TargetMinBaseArmor;
        public bool TargetFromBehind;
        public ECrownAttackTag IncomingAlternativeTags;
        public void Validate()
        {
            if(TargetMinBaseArmor<0)throw new ArgumentException("Negative target base armor threshold");
            if(TargetHpBelowPercent<0 || TargetHpBelowPercent>100)
                throw new ArgumentException("Roll target HP percentage must be 0 through 100");
            if(Advantage<0 || Disadvantage<0 || Advantage==0 && Disadvantage==0)
                throw new ArgumentException("Roll rule requires nonnegative nonzero layers");
            ECrownUnitTag known=0;
            foreach(ECrownUnitTag tag in Enum.GetValues(typeof(ECrownUnitTag)))known|=tag;
            if(((TargetAnyTags|TargetAllTags|TargetExcludedTags)&~known)!=0 || (TargetAllTags&TargetExcludedTags)!=0)
                throw new ArgumentException("Invalid roll target tags");
            CrownTaskInputs.ValidateAttackTags(IncomingAlternativeTags);
            if(AttackIds==null)return;
            var seen=new HashSet<string>(StringComparer.Ordinal);
            foreach(var id in AttackIds)
                if(string.IsNullOrWhiteSpace(id) || !seen.Add(id))throw new ArgumentException("Invalid or duplicate roll attack ID");
        }
        public CrownAttackRollModifier Copy()
        {
            var copy=this;copy.AttackIds=AttackIds==null?Array.Empty<string>():(string[])AttackIds.Clone();return copy;
        }
        internal bool MatchesAttack(string id)=>AttackIds==null || AttackIds.Length==0 || Array.IndexOf(AttackIds,id)>=0;
        internal bool MatchesTarget(ECrownUnitTag tags)=>(tags&TargetAllTags)==TargetAllTags &&
            (TargetAnyTags==0 || (tags&TargetAnyTags)!=0) && (tags&TargetExcludedTags)==0;
        internal bool SameAs(CrownAttackRollModifier other)
        {
            if(TargetAnyTags!=other.TargetAnyTags || TargetAllTags!=other.TargetAllTags || TargetExcludedTags!=other.TargetExcludedTags ||
                Advantage!=other.Advantage || Disadvantage!=other.Disadvantage || TargetHpBelowPercent!=other.TargetHpBelowPercent ||
                TargetMinBaseArmor!=other.TargetMinBaseArmor || TargetFromBehind!=other.TargetFromBehind || IncomingAlternativeTags!=other.IncomingAlternativeTags)return false;
            int count=AttackIds?.Length??0;if(count!=(other.AttackIds?.Length??0))return false;
            if(AttackIds!=null)foreach(var id in AttackIds)if(Array.IndexOf(other.AttackIds,id)<0)return false;
            return true;
        }
    }

    /// <summary>Projection owns a private copy of the declaration's mutable selector.</summary>
    internal readonly struct CrownAttackRollEntry
    {
        internal readonly string SourceId;
        private readonly CrownAttackRollModifier rule;
        private readonly ECrownAttackTag all,any,excluded;
        internal CrownAttackRollEntry(string sourceId,CrownAttackRollModifier rule,ECrownAttackTag all=0,ECrownAttackTag any=0,ECrownAttackTag excluded=0)
        {SourceId=sourceId;this.rule=rule.Copy();this.all=all;this.any=any;this.excluded=excluded;}
        internal bool MatchesAttack(CrownAttackProfile attack)=>rule.MatchesAttack(attack.Definition.Id) &&
            CrownTaskInputs.MatchesAttack(attack.Tags,all,any,excluded);
        internal bool MatchesTarget(ECrownUnitTag tags)=>rule.MatchesTarget(tags);
        internal bool MatchesIncoming(ECrownAttackTag attackTags,ECrownUnitTag attackerTags)
            =>CrownTaskInputs.MatchesAttack(attackTags,all,any,excluded) &&
                (rule.MatchesTarget(attackerTags) || (attackTags&rule.IncomingAlternativeTags)!=0);
        internal int Advantage=>rule.Advantage;
        internal int Disadvantage=>rule.Disadvantage;
        internal int TargetHpBelowPercent=>rule.TargetHpBelowPercent;
        internal CrownAttackRollModifier TargetRule()
        {var result=rule;result.AttackIds=null;return result;}
        internal CrownAttackRollEntry WithoutSource()=>new CrownAttackRollEntry(null,rule,all,any,excluded);
    }

    /// <summary>Immutable visible defensive facts, without source or definition IDs.</summary>
    public sealed class CrownIncomingRollRules
    {
        private readonly CrownAttackRollEntry[] entries;
        internal CrownIncomingRollRules(CrownAttackRollEntry[] entries){this.entries=entries;}
        public CrownAttackRollInfo Resolve(ECrownAttackTag attackTags,ECrownUnitTag attackerTags,int targetHp=-1,int targetMaxHp=0)
        {
            long advantage=0,disadvantage=0;
            foreach(var entry in entries)if(entry.MatchesIncoming(attackTags,attackerTags) && CrownAttackRollRules.MatchesTargetHealth(entry.TargetHpBelowPercent,targetHp,targetMaxHp))
            {advantage+=entry.Advantage;disadvantage+=entry.Disadvantage;}
            return new CrownAttackRollInfo(advantage,disadvantage);
        }
    }

    public readonly struct CrownAttackRollInfo
    {
        public readonly long Advantage,Disadvantage;
        public CrownAttackRollInfo(long advantage,long disadvantage){Advantage=advantage;Disadvantage=disadvantage;}
        public CrownAttackRollMode Mode=>Advantage>Disadvantage?CrownAttackRollMode.Advantage:
            Advantage<Disadvantage?CrownAttackRollMode.Disadvantage:CrownAttackRollMode.Normal;
    }

    /// <summary>Observed per-weapon facts; no definition keys or live state escape to the planner.</summary>
    public readonly struct CrownAttackRollTargetRules
    {
        private readonly IReadOnlyList<CrownAttackFactor> factors;
        private readonly int start,end;
        internal CrownAttackRollTargetRules(IReadOnlyList<CrownAttackFactor> factors,int start=0)
        {this.factors=factors;this.start=start;end=factors.Count;}
        internal CrownAttackRollTargetRules CopyTo(List<CrownAttackFactor> destination)
        {
            int first=destination.Count;
            for(int i=start;i<end;i++)destination.Add(factors[i]);
            return new CrownAttackRollTargetRules(destination,first);
        }
        public CrownAttackRollInfo Resolve(ECrownUnitTag targetTags,uint terrainMask=0,int targetHp=-1,int targetMaxHp=0,bool targetFromBehind=false,int targetBaseArmor=0)
        {
            long advantage=0,disadvantage=0;
            for(int i=start;i<end;i++)
            {
                var factor=factors[i];
                if(!factor.Matches(targetTags,terrainMask,targetHp,targetMaxHp,targetFromBehind,targetBaseArmor))continue;
                if(factor.Kind==ECrownAttackFactorKind.Advantage)advantage+=factor.Amount;
                if(factor.Kind==ECrownAttackFactorKind.Disadvantage)disadvantage+=factor.Amount;
            }
            return new CrownAttackRollInfo(advantage,disadvantage);
        }
    }
    public static class CrownAttackRollRules
    {
        // Compare occupied-body centres so the clicked cell of a wide unit cannot change the result.
        public static bool FromBehind(CrownUnitState actor,CrownUnitState target)
            =>actor!=null && target!=null && FromBehind(CrownBoardRules.Footprint(actor),target);
        internal static bool FromBehind(CrownUnitFootprint origin,CrownUnitState target)
        {
            float deltaX=origin.Center.x-CrownBoardRules.Footprint(target).Center.x;
            return target.FacingLeft?deltaX>0:deltaX<0;
        }
        internal static bool MatchesTargetHealth(int belowPercent,int currentHp,int maximumHp)
            =>belowPercent==0 || currentHp>0 && maximumHp>0 && (long)currentHp*100<(long)maximumHp*belowPercent;
        public static CrownAttackRollInfo Resolve(CrownAttackProfile attack,ECrownUnitTag targetTags)
        {
            var data=CrownAttackData.Create(attack);
            try{return data.RollAgainst(targetTags);}finally{data.CollectToPool();}
        }
        public static CrownAttackRollInfo Resolve(CrownAttackProfile attack,ICrownUnitStats target,uint terrainMask=0,int targetHp=-1)
        {
            var data=CrownAttackData.Create(attack,target,targetTerrainMask:terrainMask,targetHp:targetHp);
            try{return data.RollInfo;}finally{data.CollectToPool();}
        }
        public static CrownAttackRollInfo Combine(CrownAttackRollInfo outgoing,CrownAttackRollInfo incoming)
            =>new CrownAttackRollInfo(outgoing.Advantage+incoming.Advantage,outgoing.Disadvantage+incoming.Disadvantage);
        public static CrownAttackRollInfo Incoming(ECrownAttackTag attackTags,ECrownUnitTag attackerTags,ICrownUnitStats target,int targetHp=-1)
        {
            long advantage=0,disadvantage=0;
            if((attackTags&ECrownAttackTag.Healing)==0 && target is CrownUnitStats defender && defender.HasDodge)disadvantage++;
            if(target is CrownUnitStats stats)foreach(var entry in stats.IncomingRollEntries)
                if(entry.MatchesIncoming(attackTags,attackerTags) && MatchesTargetHealth(entry.TargetHpBelowPercent,targetHp,target.Hp)){advantage+=entry.Advantage;disadvantage+=entry.Disadvantage;}
            return new CrownAttackRollInfo(advantage,disadvantage);
        }
        public static CrownIncomingRollRules IncomingSnapshot(ICrownUnitStats target)
        {
            if(!(target is CrownUnitStats stats) || stats.IncomingRollEntries.Count==0 && !stats.HasDodge)return null;
            // Entry declarations own private copies. Source IDs are presentation metadata;
            // omit them from the planner's visible contract.
            var entries=new CrownAttackRollEntry[stats.IncomingRollEntries.Count+(stats.HasDodge?1:0)];
            for(int i=0;i<stats.IncomingRollEntries.Count;i++)entries[i]=stats.IncomingRollEntries[i].WithoutSource();
            if(stats.HasDodge)entries[entries.Length-1]=new CrownAttackRollEntry(null,new CrownAttackRollModifier{Disadvantage=1},excluded:ECrownAttackTag.Healing);
            return new CrownIncomingRollRules(entries);
        }
        public static CrownAttackRollTargetRules Snapshot(CrownAttackProfile attack)
        {
            var data=CrownAttackData.Create(attack);
            try{return new CrownAttackRollTargetRules(data.RollSnapshot());}finally{data.CollectToPool();}
        }
        internal static CrownAttackRollModifier[] Parse(string value)
        {
            if(string.IsNullOrEmpty(value))return Array.Empty<CrownAttackRollModifier>();
            var rows=value.Split('/');var rules=new CrownAttackRollModifier[rows.Length];
            for(int i=0;i<rows.Length;i++)
            {
                var parts=rows[i].Split(':');if(parts.Length<6 || parts.Length>10)throw new ArgumentException("Invalid roll rule field count");
                if(parts.Length>=8 && parts[7]!="0" && parts[7]!="1")throw new ArgumentException("Roll rear condition must be 0 or 1");
                var rule=new CrownAttackRollModifier{AttackIds=parts[0].Length==0?Array.Empty<string>():parts[0].Split('|'),
                    TargetAnyTags=CrownTaskInputs.Tags(parts[1]),TargetAllTags=CrownTaskInputs.Tags(parts[2]),TargetExcludedTags=CrownTaskInputs.Tags(parts[3]),
                    Advantage=int.Parse(parts[4],NumberStyles.None,CultureInfo.InvariantCulture),
                    Disadvantage=int.Parse(parts[5],NumberStyles.None,CultureInfo.InvariantCulture),
                    TargetHpBelowPercent=parts.Length>=7?int.Parse(parts[6],NumberStyles.None,CultureInfo.InvariantCulture):0,
                    TargetFromBehind=parts.Length>=8 && parts[7]=="1",
                    IncomingAlternativeTags=parts.Length>=9?CrownTaskInputs.AttackTags(parts[8]):ECrownAttackTag.None,
                    TargetMinBaseArmor=parts.Length>=10?int.Parse(parts[9],NumberStyles.None,CultureInfo.InvariantCulture):0};
                rule.Validate();
                foreach(var id in rule.AttackIds)if(DataApi.GetData<CrownAttackCsvData>(id)==null)throw new ArgumentException("Unknown roll attack: "+id);
                rules[i]=rule;
            }
            return rules;
        }
    }
}
