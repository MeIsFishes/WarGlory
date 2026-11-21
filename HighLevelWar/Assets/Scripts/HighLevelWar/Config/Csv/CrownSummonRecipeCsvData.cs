using System;
using BbxCommon;

namespace HighLevelWar
{
    public sealed class CrownSummonRecipeCsvData : CsvDataBase<CrownSummonRecipeCsvData>
    {
        public string Id,SkillId;
        public string[] Components;
        public override string GetDataGroup()=>"Crown";
        public override string[] GetTableNames()=>new[]{"CrownSummonRecipeCsvData"};
        public override EDataLoad GetDataLoadType()=>EDataLoad.Override;
        protected override void ReadLine()
        {
            Id=GetStringFromKey(nameof(Id));SkillId=GetStringFromKey(nameof(SkillId));
            Components=GetStringFromKey(nameof(Components)).Split(new[]{';'},StringSplitOptions.RemoveEmptyEntries);
            if(string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(SkillId) || Components.Length<1 || Components.Length>3)
                throw new ArgumentException("Invalid summon recipe: "+Id);
            var seen=new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            foreach(var component in Components)if(string.IsNullOrWhiteSpace(component) || !seen.Add(component))
                throw new ArgumentException("Invalid summon recipe component: "+Id);
            DataApi.SetData(Id,this);
        }
    }
}
