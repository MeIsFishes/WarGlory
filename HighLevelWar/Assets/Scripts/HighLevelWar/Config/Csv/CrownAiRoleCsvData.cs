using System;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Selectable-role metadata and a single JSON entry resource.</summary>
    public sealed class CrownAiRoleCsvData : CsvDataBase<CrownAiRoleCsvData>
    {
        public string Id,JsonKey,CheatTask;
        public TaskBlackboardInjection CheatBlackboard;
        public string DisplayName,DifficultyKey,PortraitKey,RosterText,Summary,Biography;
        public bool Enabled;
        public int DisplayOrder;
        public override string GetDataGroup()=>"Crown";
        public override string[] GetTableNames()=>new[]{"CrownAiRoleCsvData"};
        public override EDataLoad GetDataLoadType()=>EDataLoad.Override;
        protected override string UniqueKeyColumn=>nameof(Id);
        protected override void ReadLine()
        {
            Id=GetStringFromKey(nameof(Id));JsonKey=GetStringFromKey(nameof(JsonKey));
            if(string.IsNullOrWhiteSpace(Id))throw new ArgumentException("Missing AI role ID");
            var role=CrownAiJson.LoadRole(Id,JsonKey);
            CheatTask=role.CheatTask=GetStringFromKey(nameof(CheatTask));
            CheatBlackboard=role.CheatBlackboard=ParseTaskBlackboardInjectionFromKey(nameof(CheatBlackboard));
            if(!string.IsNullOrWhiteSpace(CheatTask) && ResourceApi.LoadTextAsset(CheatTask)==null)
                throw new ArgumentException("Missing AI startup cheat task: "+CheatTask);
            DisplayName=role.DisplayNameKey=GetStringFromKey(nameof(DisplayName));DifficultyKey=role.DifficultyKey=GetStringFromKey(nameof(DifficultyKey));
            PortraitKey=role.PortraitKey=GetStringFromKey(nameof(PortraitKey));RosterText=role.RosterTextKey=GetStringFromKey(nameof(RosterText));
            Summary=role.SummaryKey=GetStringFromKey(nameof(Summary));Biography=role.BiographyKey=GetStringFromKey(nameof(Biography));
            int enabled=ParseIntFromKey("Enabled");if(enabled<0 || enabled>1)throw new ArgumentException("Invalid AI enabled flag: "+Id);
            Enabled=role.Enabled=enabled==1;DisplayOrder=role.DisplayOrder=ParseIntFromKey(nameof(DisplayOrder));
            CrownAiJson.Publish(role);DataApi.SetData(Id,this);
        }
    }
}
