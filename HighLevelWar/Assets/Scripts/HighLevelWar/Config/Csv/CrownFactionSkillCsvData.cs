using System;
using BbxCommon;

namespace HighLevelWar
{
    public sealed class CrownFactionSkillCsvData : CsvDataBase<CrownFactionSkillCsvData>
    {
        public string Id,NameKey,DescriptionKey,IconKey,CastCellTask,EffectTask,EndTask,CastSoundTask;
        public TaskBlackboardInjection CastCellBlackboard,EffectBlackboard,EndBlackboard;
        public int Duration,Cooldown;
        public override string GetDataGroup()=>"Crown";
        public override string[] GetTableNames()=>new[]{nameof(CrownFactionSkillCsvData)};
        public override EDataLoad GetDataLoadType()=>EDataLoad.Override;
        protected override string UniqueKeyColumn=>nameof(Id);
        protected override void ReadLine()
        {
            Id=GetStringFromKey(nameof(Id));
            NameKey=GetStringFromKey(nameof(NameKey));
            DescriptionKey=GetStringFromKey(nameof(DescriptionKey));
            IconKey=GetStringFromKey(nameof(IconKey));
            CastCellTask=GetStringFromKey(nameof(CastCellTask));
            CastCellBlackboard=ParseTaskBlackboardInjectionFromKey(nameof(CastCellBlackboard));
            CastSoundTask=GetStringFromKey(nameof(CastSoundTask),"");
            EffectTask=GetStringFromKey(nameof(EffectTask));
            EffectBlackboard=ParseTaskBlackboardInjectionFromKey(nameof(EffectBlackboard));
            EndTask=GetStringFromKey(nameof(EndTask),"");
            EndBlackboard=ParseTaskBlackboardInjectionFromKey(nameof(EndBlackboard));
            Duration=ParseIntFromKey(nameof(Duration),0);
            Cooldown=ParseIntFromKey(nameof(Cooldown),0);
            if(string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(NameKey) ||
                string.IsNullOrWhiteSpace(DescriptionKey) || string.IsNullOrWhiteSpace(IconKey) ||
                string.IsNullOrWhiteSpace(CastCellTask) || string.IsNullOrWhiteSpace(EffectTask) ||
                Duration<0 || Cooldown<Duration || (Duration>0)==string.IsNullOrWhiteSpace(EndTask))
                throw new ArgumentException("Invalid global skill: "+Id);
            DataApi.SetData(Id,this);
        }
    }
}
