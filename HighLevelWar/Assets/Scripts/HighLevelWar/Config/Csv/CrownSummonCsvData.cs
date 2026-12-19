using System;
using BbxCommon;

namespace HighLevelWar
{
    public enum CrownSummonControlMode { Automatic,Controlled }
    public sealed class CrownSummonCsvData : CsvDataBase<CrownSummonCsvData>
    {
        public string Id,UnitId,BehaviorTask,AttackId;
        public string[] AlternateAttackIds=Array.Empty<string>(),AlternateUpgradeIds=Array.Empty<string>();
        public int ConstructionTurns,Lifetime;
        public bool CanActOnSpawn,InheritLevel;
        public string OwnerState,SeparationSource;
        public string[] SeparatedAttacks;
        public CrownTerrain[] AllowedTerrains=Array.Empty<CrownTerrain>();
        public CrownSummonControlMode ControlMode;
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
            InheritLevel=ParseIntFromKey(nameof(InheritLevel),0)!=0;
            OwnerState=GetStringFromKey(nameof(OwnerState),"");
            SeparationSource=GetStringFromKey(nameof(SeparationSource),"");
            SeparatedAttacks=GetStringFromKey(nameof(SeparatedAttacks),"").Split(';',StringSplitOptions.RemoveEmptyEntries);
            if(string.IsNullOrEmpty(SeparationSource)!=(SeparatedAttacks.Length==0))
                throw new ArgumentException("Invalid separation weapons: "+Id);
            CanActOnSpawn=ParseIntFromKey(nameof(CanActOnSpawn),0)!=0;
            ControlMode=ParseEnumFromKey<CrownSummonControlMode>(nameof(ControlMode),CrownSummonControlMode.Automatic);
            if(string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(UnitId) || !Enum.IsDefined(typeof(CrownSummonControlMode),ControlMode) ||
                CanActOnSpawn && ControlMode!=CrownSummonControlMode.Controlled ||
                ControlMode==CrownSummonControlMode.Automatic && (string.IsNullOrWhiteSpace(BehaviorTask) || string.IsNullOrWhiteSpace(AttackId) || ConstructionTurns<0) ||
                ControlMode==CrownSummonControlMode.Controlled && (ConstructionTurns!=0 || !string.IsNullOrEmpty(BehaviorTask) || !string.IsNullOrEmpty(AttackId) || AlternateAttackIds.Length!=0) || Lifetime<1 ||
                AlternateAttackIds.Length!=AlternateUpgradeIds.Length)throw new ArgumentException("Invalid summon definition: "+Id);
            var keys=new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            foreach(string upgrade in AlternateUpgradeIds)
                if(string.IsNullOrWhiteSpace(upgrade) || !keys.Add(upgrade))throw new ArgumentException("Duplicate alternate summon upgrade: "+Id);
            var terrains=GetStringFromKey(nameof(AllowedTerrains),"").Split(new[]{';'},StringSplitOptions.RemoveEmptyEntries);
            AllowedTerrains=Array.ConvertAll(terrains,terrain=>
                Enum.TryParse<CrownTerrain>(terrain,out var parsed) && Enum.IsDefined(typeof(CrownTerrain),parsed)
                    ?parsed:throw new ArgumentException("Invalid summon placement terrain: "+Id+" / "+terrain));
            DataApi.SetData(Id,this);
        }
    }
}
