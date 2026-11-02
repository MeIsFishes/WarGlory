using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>A complete settlement model for a canonical set of fixed template stages.</summary>
    public sealed class CrownSettlementModelCsvData : CsvDataBase<CrownSettlementModelCsvData>
    {
        public string Id, TemplateId, ModelSpriteKey;
        public string[] StageVisualIds = Array.Empty<string>();
        public override string GetDataGroup() => "Crown";
        public override string[] GetTableNames() => new[] { "CrownSettlementModelCsvData" };
        public override EDataLoad GetDataLoadType() => EDataLoad.Override;
        protected override string UniqueKeyColumn => nameof(Id);

        protected override void ReadLine()
        {
            Id = GetStringFromKey(nameof(Id));
            TemplateId = GetStringFromKey(nameof(TemplateId));
            ModelSpriteKey = GetStringFromKey(nameof(ModelSpriteKey));
            string stages = GetStringFromKey(nameof(StageVisualIds));
            StageVisualIds = string.IsNullOrEmpty(stages) ? Array.Empty<string>() : stages.Split(';');
            if (Id != Key(TemplateId, StageVisualIds) || string.IsNullOrWhiteSpace(ModelSpriteKey))
                throw new ArgumentException("Invalid whole settlement model: " + Id);
            DataApi.SetData(Id, this);
        }

        /// <summary>Building order and map-instance stage identifiers are not part of visual identity.</summary>
        public static string Key(string templateId, IEnumerable<string> stageVisualIds)
        {
            if (string.IsNullOrWhiteSpace(templateId) || templateId.Trim() != templateId || templateId.IndexOf(':') >= 0)
                throw new ArgumentException("Invalid whole settlement template identity.");
            if (stageVisualIds == null) throw new ArgumentNullException(nameof(stageVisualIds));
            var stages = SimplePool<List<string>>.Alloc();
            var unique = SimplePool<HashSet<string>>.Alloc();
            try
            {
                foreach (string stage in stageVisualIds)
                {
                    if (string.IsNullOrWhiteSpace(stage) || stage.Trim() != stage || stage.IndexOf('+') >= 0 ||
                        stage == "empty" || !unique.Add(stage))
                        throw new ArgumentException("Invalid whole settlement stage identity: " + stage);
                    stages.Add(stage);
                }
                stages.Sort(StringComparer.Ordinal);
                return templateId + ":" + (stages.Count == 0 ? "empty" : string.Join("+", stages));
            }
            finally { stages.CollectToPool(); unique.CollectToPool(); }
        }

        public static CrownSettlementModelCsvData Get(string templateId, IEnumerable<string> stageVisualIds)
            => DataApi.GetData<CrownSettlementModelCsvData>(Key(templateId, stageVisualIds));

        public string Problem()
        {
            var template = DataApi.GetData<CrownSettlementTemplateCsvData>(TemplateId);
            if (template == null) return BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_MissingModel", Id);
            var routes = new HashSet<string>(StringComparer.Ordinal);
            var mutexGroups = new HashSet<string>(StringComparer.Ordinal);
            long builds = 0;
            foreach (string stageId in StageVisualIds)
            {
                var stage = DataApi.GetData<CrownSettlementVisualCsvData>(stageId);
                if (stage == null || Array.IndexOf(template.ConstructionVisualIds, stageId) < 0 ||
                    stage.TopologyProblem() != null || !routes.Add(stage.RouteId) ||
                    (!string.IsNullOrEmpty(stage.MutexGroup) && !mutexGroups.Add(stage.MutexGroup)))
                    return BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_InvalidVisual", stageId);
                builds += stage.Level;
            }
            if (builds > template.BuildLimit || routes.Count > template.ConstructionRouteLimit)
                return BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_InvalidVisual", Id);
            if (string.IsNullOrEmpty(ResourceApi.GetFile(ModelSpriteKey).Path) || ResourceApi.LoadSprite(ModelSpriteKey) == null)
                return BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_MissingSprite", ModelSpriteKey);
            return null;
        }
    }
}
