using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public sealed class CrownFactionCsvData : CsvDataBase<CrownFactionCsvData>
    {
        public CrownFaction Id;
        public string EmblemKey,HeaderFlagKey,StartingUnitId,HeadquartersId;
        public string DisplayNameKey;
        public string TerrainJsonKey;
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
            EmblemKey=GetStringFromKey(nameof(EmblemKey));HeaderFlagKey=GetStringFromKey(nameof(HeaderFlagKey));
            UnitIds=GetStringFromKey(nameof(UnitIds)).Split(';');HeadquartersId=GetStringFromKey(nameof(HeadquartersId)).Trim();
            StartingUnitId=GetStringFromKey(nameof(StartingUnitId));
            TerrainJsonKey=GetStringFromKey(nameof(TerrainJsonKey));
            if(string.IsNullOrWhiteSpace(TerrainJsonKey))throw new ArgumentException("Faction terrain JSON required: "+Id);
            if(string.IsNullOrWhiteSpace(StartingUnitId) || Array.IndexOf(UnitIds,StartingUnitId)<0)
                throw new ArgumentException("Faction starting unit must belong to its roster: "+Id);
            if(!Enum.IsDefined(typeof(CrownFaction),Id) || string.IsNullOrWhiteSpace(DisplayName) || string.IsNullOrWhiteSpace(EmblemKey) || string.IsNullOrWhiteSpace(HeaderFlagKey) || string.IsNullOrWhiteSpace(HeadquartersId) || Array.Exists(UnitIds,string.IsNullOrWhiteSpace) || new HashSet<string>(UnitIds).Count!=UnitIds.Length)
                throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0473")+Id);
            DataApi.SetData((int)Id,this);
        }
    }
}
