using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public sealed class CrownFactionCsvData : CsvDataBase<CrownFactionCsvData>
    {
        public CrownFaction Id;
        public string EmblemKey,HeaderFlagKey,StartingUnitId,HeadquartersId,UnitBackdropKey;
        public string DisplayNameKey,DescriptionKey;
        public string[] GlobalSkillIds,TechnologyBuildingKeys,RitualIds;
        public bool RecheckSkillsAfterMove;
        public int DifficultyStars;
        public string TerrainJsonKey;
        public CrownFaction? SettlementAppearanceFaction;
        public bool UsesTribute;
        public int TributeFoodPercent,TributeGoldPercent,OutsideTributePercent=150;
        public int TerritoryEndTurnLifeLoss;
        public string TerritoryDamageNameKey;
        private CrownFactionTerrainDocument terrainDocument;
        public CrownFactionTerrainDocument TerrainDocument
        {
            get
            {
                if(terrainDocument!=null)return terrainDocument;
                var text=ResourceApi.LoadTextAsset(TerrainJsonKey);
                if(text==null)throw new ArgumentException("Missing faction terrain JSON: "+TerrainJsonKey);
                var document=JsonUtility.FromJson<CrownFactionTerrainDocument>(text.text);
                if(document==null)throw new ArgumentException("Invalid faction terrain JSON: "+TerrainJsonKey);
                document.Validate(Id);return terrainDocument=document;
            }
        }
        public string DisplayName { get => LocApi.GetLocText(DisplayNameKey); set => DisplayNameKey=value; }
        public string[] UnitIds;
        public override string GetDataGroup()=>"Crown";
        public override string[] GetTableNames()=>new[]{"CrownFactionCsvData"};
        public override EDataLoad GetDataLoadType()=>EDataLoad.Override;
        protected override string UniqueKeyColumn=>nameof(Id);
        public static CrownFactionCsvData Get(CrownFaction faction)
            =>DataApi.GetData<CrownFactionCsvData>((int)faction)??throw new InvalidOperationException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0471")+faction);
        public List<CrownUnitCsvData> Roster()
        {
            var roster=new List<CrownUnitCsvData>(UnitIds.Length);
            foreach(var id in UnitIds)
            {
                var unit=DataApi.GetData<CrownUnitCsvData>(id)??throw new InvalidOperationException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0472")+Id+"/"+id);
                if((unit.Tags & ECrownUnitTag.Hero)==0)roster.Add(unit);
            }
            return roster;
        }
        protected override void ReadLine()
        {
            Id=ParseEnumFromKey<CrownFaction>(nameof(Id));DisplayName=GetStringFromKey(nameof(DisplayName));
            string[] Keys(string column)
            {
                var keys=GetStringFromKey(column,"").Split(';',StringSplitOptions.RemoveEmptyEntries);
                if(new HashSet<string>(keys).Count!=keys.Length)throw new ArgumentException("Duplicate "+column+": "+Id);
                return keys;
            }
            GlobalSkillIds=Keys(nameof(GlobalSkillIds));
            RitualIds=Keys(nameof(RitualIds));
            TechnologyBuildingKeys=Keys(nameof(TechnologyBuildingKeys));
            RecheckSkillsAfterMove=ParseIntFromKey(nameof(RecheckSkillsAfterMove),0)!=0;
            DescriptionKey=GetStringFromKey(nameof(DescriptionKey),string.Empty);
            string stars=GetStringFromKey(nameof(DifficultyStars),null);
            if(stars!=null && (!int.TryParse(stars,out DifficultyStars) || DifficultyStars<1 || DifficultyStars>5))
                throw new ArgumentException("Faction DifficultyStars must be 1 to 5: "+Id);
            EmblemKey=GetStringFromKey(nameof(EmblemKey));HeaderFlagKey=GetStringFromKey(nameof(HeaderFlagKey));
            UnitBackdropKey=GetStringFromKey(nameof(UnitBackdropKey));
            if(string.IsNullOrWhiteSpace(UnitBackdropKey))throw new ArgumentException("Faction unit backdrop required: "+Id);
            UnitIds=GetStringFromKey(nameof(UnitIds)).Split(';');HeadquartersId=GetStringFromKey(nameof(HeadquartersId)).Trim();
            StartingUnitId=GetStringFromKey(nameof(StartingUnitId));
            TerrainJsonKey=GetStringFromKey(nameof(TerrainJsonKey));
            string appearanceFaction=GetStringFromKey(nameof(SettlementAppearanceFaction),string.Empty);
            if(!string.IsNullOrWhiteSpace(appearanceFaction))
            {
                if(!Enum.TryParse(appearanceFaction,out CrownFaction appearance) ||
                    !Enum.IsDefined(typeof(CrownFaction),appearance) || appearance==Id)
                    throw new ArgumentException("Invalid settlement appearance faction: "+Id);
                SettlementAppearanceFaction=appearance;
            }
            UsesTribute=ParseIntFromKey(nameof(UsesTribute),0)!=0;
            TributeFoodPercent=ParseIntFromKey(nameof(TributeFoodPercent),0);
            TributeGoldPercent=ParseIntFromKey(nameof(TributeGoldPercent),0);
            OutsideTributePercent=ParseIntFromKey(nameof(OutsideTributePercent),150);
            TerritoryEndTurnLifeLoss=ParseIntFromKey(nameof(TerritoryEndTurnLifeLoss),0);
            TerritoryDamageNameKey=GetStringFromKey(nameof(TerritoryDamageNameKey),string.Empty);
            if(TerritoryEndTurnLifeLoss<0 || TerritoryEndTurnLifeLoss>0 && string.IsNullOrWhiteSpace(TerritoryDamageNameKey))
                throw new ArgumentException("Invalid territory life loss: "+Id);
            if(TributeFoodPercent<0 || TributeGoldPercent<0 || OutsideTributePercent<100)throw new ArgumentException("Invalid tribute economy: "+Id);
            if(string.IsNullOrWhiteSpace(TerrainJsonKey))throw new ArgumentException("Faction terrain JSON required: "+Id);
            if(string.IsNullOrWhiteSpace(StartingUnitId) || Array.IndexOf(UnitIds,StartingUnitId)<0)
                throw new ArgumentException("Faction starting unit must belong to its roster: "+Id);
            if(!Enum.IsDefined(typeof(CrownFaction),Id) || string.IsNullOrWhiteSpace(DisplayName) || string.IsNullOrWhiteSpace(EmblemKey) || string.IsNullOrWhiteSpace(HeaderFlagKey) || string.IsNullOrWhiteSpace(HeadquartersId) || Array.Exists(UnitIds,string.IsNullOrWhiteSpace) || new HashSet<string>(UnitIds).Count!=UnitIds.Length)
                throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0473")+Id);
            DataApi.SetData((int)Id,this);
        }
    }
}
