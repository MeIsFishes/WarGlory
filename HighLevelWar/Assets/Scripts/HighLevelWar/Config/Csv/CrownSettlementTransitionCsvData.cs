using System;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public enum ECrownSettlementTransitionKind { Build, Demolish, Cancel }

    /// <summary>Authored complete-model transition and construction effect placement.</summary>
    public sealed class CrownSettlementTransitionCsvData : CsvDataBase<CrownSettlementTransitionCsvData>
    {
        public string Id, FromModelId, ToModelId, ActionVisualId,BodyAnimationId;
        public static string BodyKey(string id)=>"SettlementWhole-"+id.Replace(':','_').Replace('|','_').Replace('+','_');
        public CrownAnimationData BodyAnimation=>CrownAnimationRules.Presentation(BodyAnimationId);
        public CrownSettlementModelCsvData BodyBaseModel
        {
            get
            {
                if(Kind!=ECrownSettlementTransitionKind.Build)return DataApi.GetData<CrownSettlementModelCsvData>(Kind==ECrownSettlementTransitionKind.Demolish?ToModelId:FromModelId);
                var from=DataApi.GetData<CrownSettlementModelCsvData>(FromModelId);
                string route=DataApi.GetData<CrownSettlementVisualCsvData>(ActionVisualId).RouteId;
                var ids=SimplePool<System.Collections.Generic.List<string>>.Alloc();
                try
                {
                    foreach(string id in from.StageVisualIds)
                        if(DataApi.GetData<CrownSettlementVisualCsvData>(id).RouteId!=route)ids.Add(id);
                    return CrownSettlementModels.Require(from.TemplateId,ids);
                }
                finally{ids.CollectToPool();}
            }
        }
        public string[] AnimationIds = Array.Empty<string>();
        public ECrownSettlementTransitionKind Kind;
        public Vector2 EffectPoint, EffectSize;
        public override string GetDataGroup() => "Crown";
        public override string[] GetTableNames() => new[] { "CrownSettlementTransitionCsvData" };
        public override EDataLoad GetDataLoadType() => EDataLoad.Override;
        protected override string UniqueKeyColumn => nameof(Id);
        public static string Key(string from, string to, ECrownSettlementTransitionKind kind, string action)
            => from + "|" + kind + "|" + to + "|" + (action ?? "");

        protected override void ReadLine()
        {
            Id = GetStringFromKey(nameof(Id)); FromModelId = GetStringFromKey(nameof(FromModelId));
            ToModelId = GetStringFromKey(nameof(ToModelId)); ActionVisualId = GetStringFromKey(nameof(ActionVisualId));
            Kind = ParseEnumFromKey<ECrownSettlementTransitionKind>(nameof(Kind));
            AnimationIds = GetStringFromKey(nameof(AnimationIds)).Split(';');
            BodyAnimationId=GetStringFromKey(nameof(BodyAnimationId));
            EffectPoint = ParseVector2FromKey(nameof(EffectPoint)); EffectSize = ParseVector2FromKey(nameof(EffectSize));
            ValidateFields();
            DataApi.SetData(Id, this);
        }

        private void ValidateFields()
        {
            if (!Enum.IsDefined(typeof(ECrownSettlementTransitionKind), Kind) || Id != Key(FromModelId, ToModelId, Kind, ActionVisualId) ||
                !float.IsFinite(EffectPoint.x) || !float.IsFinite(EffectPoint.y) || EffectPoint.x < 0 || EffectPoint.x > 1 ||
                EffectPoint.y < 0 || EffectPoint.y > 1 || !float.IsFinite(EffectSize.x) || !float.IsFinite(EffectSize.y) ||
                EffectSize.x <= 0 || EffectSize.y <= 0 || string.IsNullOrWhiteSpace(BodyAnimationId) || AnimationIds == null || AnimationIds.Length == 0 || Array.Exists(AnimationIds, string.IsNullOrWhiteSpace))
                throw new ArgumentException("Invalid whole settlement transition: " + Id);
        }

        public float Duration
        {
            get
            {
                float duration = 0;
                foreach (string id in AnimationIds) duration = Math.Max(duration, CrownAnimationRules.Presentation(id).Duration);
                duration=Math.Max(duration,BodyAnimation.Duration);
                return duration;
            }
        }

        public void Validate()
        {
            ValidateFields();
            var from=DataApi.GetData<CrownSettlementModelCsvData>(FromModelId);
            var to=DataApi.GetData<CrownSettlementModelCsvData>(ToModelId);
            if(from==null || to==null || from.TemplateId!=to.TemplateId ||
                from.Problem()!=null || to.Problem()!=null || Id!=Key(FromModelId,ToModelId,Kind,ActionVisualId))
                throw new ArgumentException("Invalid complete settlement transition models: "+Id);
            if(Kind==ECrownSettlementTransitionKind.Cancel && from.Id!=to.Id ||
                Kind==ECrownSettlementTransitionKind.Demolish && to.StageVisualIds.Length!=0 ||
                Kind!=ECrownSettlementTransitionKind.Demolish && string.IsNullOrEmpty(ActionVisualId) ||
                Kind==ECrownSettlementTransitionKind.Demolish && from.StageVisualIds.Length==0 && string.IsNullOrEmpty(ActionVisualId))
                throw new ArgumentException("Invalid complete settlement transition kind: "+Id);
            if(!string.IsNullOrEmpty(ActionVisualId))
            {
                var action=DataApi.GetData<CrownSettlementVisualCsvData>(ActionVisualId);
                var template=DataApi.GetData<CrownSettlementTemplateCsvData>(from.TemplateId);
                if(action==null || Array.IndexOf(template.ConstructionVisualIds,ActionVisualId)<0)
                    throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TemplateRoute",ActionVisualId);
                string previous=null;long used=0;
                var ids=SimplePool<System.Collections.Generic.List<string>>.Alloc();
                try
                {
                    foreach(string id in from.StageVisualIds)
                    {
                        var stage=DataApi.GetData<CrownSettlementVisualCsvData>(id);used+=stage.Level;
                        if(stage.RouteId==action.RouteId)previous=id;else ids.Add(id);
                    }
                    if((previous??"")!=(action.UpgradeFromVisualId??"") || used>=template.BuildLimit)
                        throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TemplateRoute",ActionVisualId);
                    ids.Add(action.Id);
                    var expected=CrownSettlementModels.Require(from.TemplateId,ids);
                    if(expected.Problem()!=null || Kind==ECrownSettlementTransitionKind.Build && expected.Id!=ToModelId)
                        throw new ArgumentException("Invalid complete settlement transition edge: "+Id);
                }
                finally{ids.CollectToPool();}
            }
            var unique=SimplePool<System.Collections.Generic.HashSet<string>>.Alloc();
            try
            {
                foreach(string id in AnimationIds)
                {
                    if(!unique.Add(id))throw new ArgumentException("Repeated settlement animation: "+Id);
                    CrownAnimationRules.Presentation(id).Validate();
                }
            }
            finally{unique.CollectToPool();}
            var body=BodyAnimation;body.Validate();var track=body.SettlementBody;
            if(track==null||track.FromModelId!=FromModelId||track.ToModelId!=ToModelId||track.Kind!=Kind||track.BaseModelId!=BodyBaseModel.Id)
                throw new ArgumentException("Missing or mismatched complete settlement body track: "+Id);
            if(Kind==ECrownSettlementTransitionKind.Build)
            {
                // The transition belongs to a template; its painted construction may
                // differ from another template using the same logical building visual.
                if(track.UpgradeAnimationId!=AnimationIds[0])
                    throw new ArgumentException("Upgrade requires its independent construction animation: "+Id);
                var construction=CrownAnimationRules.Presentation(track.UpgradeAnimationId);
                if(construction.SettlementBody!=null || construction.Frames.Length<3)
                    throw new ArgumentException("Upgrade construction must have independent painted frames: "+Id);
            }
            else if(!string.IsNullOrEmpty(track.UpgradeAnimationId))
                throw new ArgumentException("Unexpected upgrade construction track: "+Id);
            foreach(var frame in body.Frames)
                if(frame.SpriteKey!=from.ModelSpriteKey || frame.Scale!=1 || frame.Offset!=Vector2.zero ||
                    frame.SourceUv!=new Rect(0,0,1,1))
                    throw new ArgumentException("Complete subject must retain its authored model canvas: "+Id);
        }

        public static CrownSettlementTransitionCsvData Require(CrownBuildingDefinition definition, CrownBattleEvent entry)
        {
            if (definition == null || !CrownSettlementPresentation.IsAnimated(entry) || entry.Settlement == null ||
                entry.Settlement.BuildingId != definition.Id)
                throw new InvalidOperationException("Missing whole settlement event.");
            var from = CrownSettlementModels.Snapshot(definition.SettlementTemplateId, entry.Settlement.Before);
            var to = CrownSettlementModels.Snapshot(definition.SettlementTemplateId, entry.Settlement.After);
            var kind = entry.Kind == "建筑完成" ? ECrownSettlementTransitionKind.Build :
                entry.Kind == "取消建造" ? ECrownSettlementTransitionKind.Cancel : ECrownSettlementTransitionKind.Demolish;
            string action = null;
            int sites = 0;
            foreach (var part in entry.Settlement.Before)
                if (part.ConstructionSite)
                {
                    if (++sites > 1) throw new InvalidOperationException("Multiple settlement construction sites.");
                    if (string.IsNullOrWhiteSpace(part.VisualId)) throw new InvalidOperationException("Missing fixed construction node.");
                    action = part.VisualId;
                }
            foreach (var part in entry.Settlement.After)
                if (part.ConstructionSite) throw new InvalidOperationException("Settlement transition retains a construction site.");
            if (kind == ECrownSettlementTransitionKind.Build && action == null)
                throw new InvalidOperationException("Completion event has no fixed construction node.");
            string key = Key(from.Id, to.Id, kind, action);
            return DataApi.GetData<CrownSettlementTransitionCsvData>(key)
                ?? throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_MissingAnimation", key));
        }

        public static CrownSettlementTransitionCsvData Planned(CrownSettlementModelCsvData from,string actionVisualId)
        {
            var action=DataApi.GetData<CrownSettlementVisualCsvData>(actionVisualId)
                ??throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TemplateRoute",actionVisualId);
            var ids=SimplePool<System.Collections.Generic.List<string>>.Alloc();
            try
            {
                foreach(string id in from.StageVisualIds)
                    if(DataApi.GetData<CrownSettlementVisualCsvData>(id).RouteId!=action.RouteId)ids.Add(id);
                ids.Add(action.Id);
                var to=CrownSettlementModels.Require(from.TemplateId,ids);
                string key=Key(from.Id,to.Id,ECrownSettlementTransitionKind.Build,action.Id);
                return DataApi.GetData<CrownSettlementTransitionCsvData>(key)
                    ??throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_MissingAnimation",key));
            }
            finally{ids.CollectToPool();}
        }
    }
}
