using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>One model selection rule and its complete action routing contract.</summary>
    public sealed class CrownUnitModelCsvData : CsvDataBase<CrownUnitModelCsvData>
    {
        public string Id, UnitId, VisualId, PortraitKey, ConditionTask, MoveVisualId;
        public string IdleGroup, MoveGroup, HitGroup;
        public int Priority;
        public string MovementOverride;
        public TaskBlackboardInjection Blackboard;
        public readonly Dictionary<string, string> ActionGroups = new(StringComparer.Ordinal);
        public override string GetDataGroup() => "Crown";
        public override string[] GetTableNames() => new[] { "CrownUnitModelCsvData" };
        public override EDataLoad GetDataLoadType() => EDataLoad.Override;
        protected override void ReadLine()
        {
            Id=GetStringFromKey(nameof(Id)); UnitId=GetStringFromKey(nameof(UnitId));
            VisualId=GetStringFromKey(nameof(VisualId)); PortraitKey=GetStringFromKey(nameof(PortraitKey));
            ConditionTask=GetStringFromKey(nameof(ConditionTask)); Priority=ParseIntFromKey(nameof(Priority));
            Blackboard=ParseTaskBlackboardInjectionFromKey(nameof(Blackboard));
            MoveVisualId=GetStringFromKey(nameof(MoveVisualId));
            MovementOverride=GetStringFromKey(nameof(MovementOverride));
            if(!string.IsNullOrEmpty(MovementOverride) && !Enum.TryParse<CrownMovement>(MovementOverride,out _))
                throw new ArgumentException("Invalid model movement override: "+Id);
            IdleGroup=GetStringFromKey(nameof(IdleGroup)); MoveGroup=GetStringFromKey(nameof(MoveGroup));
            HitGroup=GetStringFromKey(nameof(HitGroup));
            foreach(var mapping in GetStringFromKey(nameof(ActionGroups)).Split(new[]{';'},StringSplitOptions.RemoveEmptyEntries))
            {
                var pair=mapping.Split('=');
                if(pair.Length!=2 || string.IsNullOrWhiteSpace(pair[0]) || string.IsNullOrWhiteSpace(pair[1]) || ActionGroups.ContainsKey(pair[0]))
                    throw new ArgumentException("Invalid model action mapping: "+Id);
                ActionGroups.Add(pair[0],pair[1]);
            }
            if(string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(UnitId) || string.IsNullOrWhiteSpace(VisualId) ||
                string.IsNullOrWhiteSpace(PortraitKey) || Priority<0 || string.IsNullOrWhiteSpace(IdleGroup) ||
                string.IsNullOrWhiteSpace(HitGroup) ||
                !string.IsNullOrEmpty(MoveVisualId) && string.IsNullOrWhiteSpace(MoveGroup) ||
                Priority==0 && !string.IsNullOrEmpty(ConditionTask))
                throw new ArgumentException("Invalid unit model rule: "+Id);
            DataApi.SetData(Id,this);
        }

        public string Group(string requested,bool allowMissing=false)
        {
            string result=requested switch
            {
                "Idle"=>IdleGroup, "Move"=>MoveGroup, "Hit"=>HitGroup,
                _=>ActionGroups.TryGetValue(requested,out var mapped)?mapped:null
            };
            if(string.IsNullOrEmpty(result) && !allowMissing)throw new InvalidOperationException("Model action is not configured: "+Id+" / "+requested);
            return result;
        }
    }
}
