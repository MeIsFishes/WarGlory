using System;
using BbxCommon;

namespace HighLevelWar
{
    public sealed class CrownSummonCsvData : CsvDataBase<CrownSummonCsvData>
    {
        public string Id,UnitId,BehaviorTask,AttackId;
        public string[] AlternateAttackIds=Array.Empty<string>(),AlternateUpgradeIds=Array.Empty<string>();
        public int ConstructionTurns,Lifetime;
        public override string GetDataGroup()=>"Crown";
        public override string[] GetTableNames()=>new[]{"CrownSummonCsvData"};
        public override EDataLoad GetDataLoadType()=>EDataLoad.Override;
        protected override void ReadLine()
        {
            Id=GetStringFromKey(nameof(Id));UnitId=GetStringFromKey(nameof(UnitId));BehaviorTask=GetStringFromKey(nameof(BehaviorTask));
            AttackId=GetStringFromKey(nameof(AttackId));
            AlternateAttackIds=GetStringFromKey(nameof(AlternateAttackIds)).Split(new[]{';'},StringSplitOptions.RemoveEmptyEntries);
            AlternateUpgradeIds=GetStringFromKey(nameof(AlternateUpgradeIds)).Split(new[]{';'},StringSplitOptions.RemoveEmptyEntries);
            ConstructionTurns=ParseIntFromKey(nameof(ConstructionTurns));Lifetime=ParseIntFromKey(nameof(Lifetime));
            if(string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(UnitId) || string.IsNullOrWhiteSpace(BehaviorTask) ||
                string.IsNullOrWhiteSpace(AttackId) || ConstructionTurns<1 || Lifetime<1 ||
                AlternateAttackIds.Length!=AlternateUpgradeIds.Length)throw new ArgumentException("Invalid summon definition: "+Id);
            var keys=new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            foreach(string upgrade in AlternateUpgradeIds)
                if(string.IsNullOrWhiteSpace(upgrade) || !keys.Add(upgrade))throw new ArgumentException("Duplicate alternate summon upgrade: "+Id);
            DataApi.SetData(Id,this);
        }
    }
}
