using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>One headquarters family per CSV row; parallel arrays are ordered by level.</summary>
    public sealed class CrownHeadquartersCsvData : CsvDataBase<CrownHeadquartersCsvData>
    {
        public string Id, AttackId;
        public CrownFaction Faction;
        public int[] DefenseByTier;
        public string[] LevelIds,DisplayNames,TemplateIds,ModelKeys,UpgradeAnimationKeys;
        private Level[] levels=Array.Empty<Level>();
        public int LevelCount=>levels.Length;

        public sealed class Level
        {
            public readonly string Id,DisplayNameKey,TemplateId,ModelKey,UpgradeAnimationKey;
            public readonly CrownFaction Faction;
            public readonly int Tier,MaxDefense;
            public string DisplayName=>LocApi.GetLocText(DisplayNameKey);
            public CrownAnimationData UpgradeAnimation
            {
                get
                {
                    if(string.IsNullOrEmpty(UpgradeAnimationKey))return null;
                    var animation=DataApi.GetData<CrownAnimationData>(UpgradeAnimationKey);
                    if(animation==null || animation.ResourceKey!=UpgradeAnimationKey || animation.Kind!=CrownAnimationKind.Presentation)
                        throw new InvalidOperationException("Missing headquarters presentation animation key: "+UpgradeAnimationKey);
                    return animation;
                }
            }
            public float UpgradeDuration=>UpgradeAnimation?.Duration??0;
            internal Level(CrownHeadquartersCsvData row,int index)
            {
                Id=row.LevelIds[index];Faction=row.Faction;Tier=index+1;
                DisplayNameKey=row.DisplayNames[index];TemplateId=row.TemplateIds[index];
                ModelKey=row.ModelKeys[index];UpgradeAnimationKey=row.UpgradeAnimationKeys[index];
                MaxDefense=row.DefenseByTier[index];
            }
        }

        public override string GetDataGroup()=>"Crown";
        public override string[] GetTableNames()=>new[]{"CrownHeadquartersCsvData"};
        public override EDataLoad GetDataLoadType()=>EDataLoad.Override;
        protected override string UniqueKeyColumn=>nameof(Id);
        public static CrownHeadquartersCsvData Get(CrownFaction faction)
        {
            string id=CrownFactionCsvData.Get(faction).HeadquartersId;
            var row=DataApi.GetData<CrownHeadquartersCsvData>(id);
            if(row==null || row.Faction!=faction)
                throw new InvalidOperationException(LocApi.GetLocText("CROWN_TEXT_0474")+faction+"/"+id);
            return row;
        }
        public static Level Get(CrownFaction faction,int tier)=>Get(faction).GetLevel(tier);
        public Level GetLevel(int tier)
        {
            if(tier<1 || tier>levels.Length)throw new ArgumentOutOfRangeException(nameof(tier));
            return levels[tier-1];
        }
        public static string ModelSprite(CrownBuildingTemplate template)
            =>template.Headquarters?Get(template.Faction,template.Tier).ModelKey:template.SpriteKey;
        protected override void ReadLine()
        {
            Id=GetStringFromKey(nameof(Id)).Trim();Faction=ParseEnumFromKey<CrownFaction>(nameof(Faction));
            AttackId=GetStringFromKey(nameof(AttackId), "").Trim();
            LevelIds=ReadKeys(nameof(LevelIds));DisplayNames=ReadKeys(nameof(DisplayNames));
            TemplateIds=ReadKeys(nameof(TemplateIds));ModelKeys=ReadKeys(nameof(ModelKeys));
            UpgradeAnimationKeys=ReadKeys(nameof(UpgradeAnimationKeys));
            int count=LevelIds.Length;
            DefenseByTier=string.IsNullOrWhiteSpace(GetStringFromKey(nameof(DefenseByTier),""))
                ?new int[count]:ParseIntArrayFromKey(nameof(DefenseByTier));
            if(string.IsNullOrWhiteSpace(Id) || !Enum.IsDefined(typeof(CrownFaction),Faction) || count!=3 ||
                DefenseByTier.Length!=count || Array.Exists(DefenseByTier,value=>value<0) ||
                DisplayNames.Length!=count || TemplateIds.Length!=count || ModelKeys.Length!=count || UpgradeAnimationKeys.Length!=count ||
                Array.Exists(LevelIds,string.IsNullOrWhiteSpace) || new HashSet<string>(LevelIds).Count!=count ||
                Array.Exists(DisplayNames,string.IsNullOrWhiteSpace) || Array.Exists(TemplateIds,string.IsNullOrWhiteSpace) ||
                Array.Exists(ModelKeys,key=>string.IsNullOrWhiteSpace(key) || key.IndexOfAny(new[]{'/','\\','.'})>=0))
                throw new ArgumentException(LocApi.GetLocText("CROWN_TEXT_0475")+Id);
            for(int i=0;i<count;i++)
                if(i==count-1 ? !string.IsNullOrEmpty(UpgradeAnimationKeys[i]) :
                    string.IsNullOrWhiteSpace(UpgradeAnimationKeys[i]) || UpgradeAnimationKeys[i].IndexOfAny(new[]{'/','\\','.'})>=0)
                    throw new ArgumentException(LocApi.GetLocText("CROWN_TEXT_0476")+Id+"/"+(i+1));
            levels=new Level[count];for(int i=0;i<count;i++)levels[i]=new Level(this,i);
            DataApi.SetData(Id,this);
        }
        private string[] ReadKeys(string column)=>Array.ConvertAll(GetStringFromKey(column).Split(';'),key=>key.Trim());
    }
}
