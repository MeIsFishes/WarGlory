using System;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Selectable-role metadata and a single JSON entry resource.</summary>
    public sealed class CrownAiRoleCsvData : CsvDataBase<CrownAiRoleCsvData>
    {
        public string Id,JsonKey,CheatTask;
        public TaskBlackboardInjection CheatBlackboard;
        public string DisplayName,PortraitKey,RosterText,Summary,Biography;
        public bool Enabled;
        public int DisplayOrder,DifficultyStars;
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
            DisplayName=role.DisplayNameKey=GetStringFromKey(nameof(DisplayName));
            string stars=GetStringFromKey(nameof(DifficultyStars),null);
            if(stars==null) // Older role tables stored a localized easy/normal hint.
                DifficultyStars=GetStringFromKey("DifficultyKey","")=="CROWN_TEXT_0769"?1:3;
            else if(!int.TryParse(stars,out DifficultyStars) || DifficultyStars<1 || DifficultyStars>5)
                throw new ArgumentException("AI DifficultyStars must be 1 to 5: "+Id);
            role.DifficultyStars=DifficultyStars;
            PortraitKey=role.PortraitKey=GetStringFromKey(nameof(PortraitKey));RosterText=role.RosterTextKey=GetStringFromKey(nameof(RosterText));
            Summary=role.SummaryKey=GetStringFromKey(nameof(Summary));Biography=role.BiographyKey=GetStringFromKey(nameof(Biography));
            int enabled=ParseIntFromKey("Enabled");if(enabled<0 || enabled>1)throw new ArgumentException("Invalid AI enabled flag: "+Id);
            Enabled=role.Enabled=enabled==1;DisplayOrder=role.DisplayOrder=ParseIntFromKey(nameof(DisplayOrder));
            CrownAiJson.Publish(role);DataApi.SetData(Id,this);
        }
    }
}
