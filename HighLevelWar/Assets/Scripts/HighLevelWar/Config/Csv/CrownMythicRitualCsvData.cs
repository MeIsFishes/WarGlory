using System;
using BbxCommon;
namespace HighLevelWar
{
    public sealed class CrownMythicRitualCsvData : CsvDataBase<CrownMythicRitualCsvData>
    {
        public string Id,UnitId;
        public int Turns;
        public UnityEngine.Vector2 RoarMouthUv;
        public override string GetDataGroup()=>"Crown";
        public override string[] GetTableNames()=>new[]{"CrownMythicRitualCsvData"};
        public override EDataLoad GetDataLoadType()=>EDataLoad.Override;
        protected override void ReadLine()
        {
            RoarMouthUv=ParseVector2FromKey(nameof(RoarMouthUv));
            Id=GetStringFromKey(nameof(Id));UnitId=GetStringFromKey(nameof(UnitId));Turns=ParseIntFromKey(nameof(Turns));
            if(string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(UnitId) || Turns<1)throw new ArgumentException("Invalid mythic ritual: "+Id);
            DataApi.SetData(Id,this);
        }
    }
}
