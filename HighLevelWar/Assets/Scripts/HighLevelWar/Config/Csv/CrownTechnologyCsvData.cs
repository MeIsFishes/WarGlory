using System;
using System.Collections.Generic;
using BbxCommon;
namespace HighLevelWar
{
    public sealed class CrownTechnologyCsvData : CsvDataBase<CrownTechnologyCsvData>
    {
        public string Id,IconKey,StatusSource;
        public string[] Prerequisites=Array.Empty<string>(),Excludes=Array.Empty<string>();
        public CrownFaction[] Factions;
        public string[] BuildingKeys;
        public bool SupportsFaction(CrownFaction faction)=>Array.IndexOf(Factions,faction)>=0;
        public string BuildingKey(CrownFaction faction)=>BuildingKeys[Array.IndexOf(Factions,faction)];
        public string Building(CrownFaction faction)=>LocApi.GetLocText(BuildingKey(faction));
        public string TargetsKey;
        public string Targets { get => CrownTechnologyText.Get(TargetsKey,Responses?.Blackboard); set => TargetsKey=value; }
        public string DescriptionKey;
        public string Description { get => CrownTechnologyText.Get(DescriptionKey,Responses?.Blackboard); set => DescriptionKey=value; }
        public string DisplayNameKey;
        public string DisplayName { get => LocApi.GetLocText(DisplayNameKey); set => DisplayNameKey=value; }
        public int Tier,Food,Gold,Turns;
        public bool Placeholder;
        public CrownTaskResponseBinding Responses;
        public override string GetDataGroup()=>"Crown";
        public override string[] GetTableNames()=>new[]{"CrownTechnologyCsvData"};
        public override EDataLoad GetDataLoadType()=>EDataLoad.Override;
        protected override string UniqueKeyColumn=>nameof(Id);
        protected override void ReadLine()
        {
            Id=GetStringFromKey(nameof(Id));DisplayName=GetStringFromKey(nameof(DisplayName));
            Description=GetStringFromKey(nameof(Description));Targets=GetStringFromKey(nameof(Targets));
            Factions=ParseEnumArrayFromKey<CrownFaction>(nameof(Factions));
            BuildingKeys=GetStringArrayFromKey(nameof(BuildingKeys));
            Prerequisites=GetStringArrayFromKey(nameof(Prerequisites));Excludes=GetStringArrayFromKey(nameof(Excludes));

            StatusSource=GetStringFromKey(nameof(StatusSource),"");
            IconKey=GetStringFromKey(nameof(IconKey));Tier=ParseIntFromKey(nameof(Tier));
            Food=ParseIntFromKey(nameof(Food));Gold=ParseIntFromKey(nameof(Gold));Turns=ParseIntFromKey(nameof(Turns));Placeholder=ParseIntFromKey(nameof(Placeholder))==1;
            Responses=CrownTaskResponseBinding.Parse(GetStringFromKey("ResponseTargets"),GetStringFromKey("TaskKeys"),GetStringFromKey("TaskBlackboard"));
            Validate();DataApi.SetData(Id,this);
        }
        public bool Applies(ICrownUnitStats unit)
        {
            var c=TaskApi.CreateContext<TaskContextCrownModifier>();
            try{c.ApplyBlackBoardInjection(Responses.Blackboard);return unit!=null && CrownTaskInputs.Matches(c,unit);}
            finally{c.CollectToPool();}
        }
        public CrownAttributeSource Source()
        {
            var c=TaskApi.CreateContext<TaskContextCrownTechnology>();
            try{Describe(c);return c.Source;}
            finally{c.CollectToPool();}
        }
        internal void DescribeSources(Action<CrownAttributeSource> add)
        {
            var c=TaskApi.CreateContext<TaskContextCrownTechnology>();
            try
            {
                Describe(c);
                foreach(var source in c.DescribedSources)add(source);
            }
            finally{c.CollectToPool();}
        }
        private void Describe(TaskContextCrownTechnology context)
        {
            context.SourceId=Id;context.SourceName=DisplayName;context.Mode=ECrownTechnologyMode.Describe;
            Responses.Run(ECrownTaskResponse.Attributes,context);
        }
        public CrownTechnologyModifier? Modifier(string kind,ICrownUnitStats unit=null)
        {
            if(!Responses.Has(ECrownTaskResponse.UnitModifiers))return null;
            var c=TaskApi.CreateContext<TaskContextCrownModifier>();
            try{c.Unit=unit;c.Requested=kind;c.DisplayName=DisplayName;Responses.Run(ECrownTaskResponse.UnitModifiers,c);return c.Result;}
            finally{c.CollectToPool();}
        }
        public void Validate()
        {
            if(string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(DisplayName) || string.IsNullOrWhiteSpace(IconKey) ||
               Responses==null || Factions.Length==0 || Factions.Length!=BuildingKeys.Length ||
               Tier<1 || Tier>3 || Food<0 || Gold<0 || Turns!=1)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0478")+Id);
            for(int i=0;i<Factions.Length;i++)
                if(!Enum.IsDefined(typeof(CrownFaction),Factions[i]) || Array.IndexOf(Factions,Factions[i])!=i || string.IsNullOrWhiteSpace(BuildingKeys[i]))
                    throw new ArgumentException("Invalid technology faction or building: "+Id);
            foreach(var entry in Responses.Blackboard.Entries)
                if(double.IsNaN(entry.DoubleValue) || double.IsInfinity(entry.DoubleValue))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0479")+Id);
        }
    }
}
