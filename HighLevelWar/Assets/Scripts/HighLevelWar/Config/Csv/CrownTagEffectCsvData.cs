using System;
using BbxCommon;

namespace HighLevelWar
{
    public sealed class CrownTagEffectCsvData : CsvDataBase<CrownTagEffectCsvData>
    {
        public ECrownUnitTag Tag;
        public string TaskKey;
        public override string GetDataGroup()=>"Crown";
        public override string[] GetTableNames()=>new[]{"CrownTagEffectCsvData"};
        public override EDataLoad GetDataLoadType()=>EDataLoad.Override;
        protected override void ReadLine()
        {
            Tag=ParseEnumFromKey<ECrownUnitTag>(nameof(Tag));
            TaskKey=GetStringFromKey(nameof(TaskKey));
            if(Tag==ECrownUnitTag.None || !Enum.IsDefined(typeof(ECrownUnitTag),Tag) || string.IsNullOrWhiteSpace(TaskKey))
                throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0477")+Tag);
            DataApi.SetData((int)Tag,this);
        }
    }
}
