using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public sealed class CrownSettlementVisualCsvData : CsvDataBase<CrownSettlementVisualCsvData>
    {
        public string Id, DisplayName, ModelSpriteKey, ConstructionAnimationId, DemolitionAnimationId, UpgradeFromVisualId;
        public string RouteId, MutexGroup;
        public int Level;
        public Vector2 DrawSize;
        public override string GetDataGroup() => "Crown";
        public override string[] GetTableNames() => new[] { "CrownSettlementVisualCsvData" };
        public override EDataLoad GetDataLoadType() => EDataLoad.Override;
        protected override string UniqueKeyColumn => nameof(Id);
        protected override void ReadLine()
        {
            Id = GetStringFromKey(nameof(Id)); DisplayName = GetStringFromKey(nameof(DisplayName));
            ModelSpriteKey = GetStringFromKey(nameof(ModelSpriteKey)); ConstructionAnimationId = GetStringFromKey(nameof(ConstructionAnimationId));
            DemolitionAnimationId = GetStringFromKey(nameof(DemolitionAnimationId)); UpgradeFromVisualId = GetStringFromKey(nameof(UpgradeFromVisualId));
            RouteId = GetStringFromKey(nameof(RouteId)); MutexGroup = GetStringFromKey(nameof(MutexGroup));
            Level = ParseIntFromKey(nameof(Level));
            DrawSize = ParseVector2FromKey(nameof(DrawSize));
            if (string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(DisplayName) || string.IsNullOrWhiteSpace(RouteId) || Level < 1 ||
                !float.IsFinite(DrawSize.x) || !float.IsFinite(DrawSize.y) || DrawSize.x <= 0 || DrawSize.y <= 0)
                throw new ArgumentException("Invalid settlement visual: " + Id);
            DataApi.SetData(Id, this);
        }

        public string TopologyProblem()
        {
            if (string.IsNullOrWhiteSpace(RouteId) || Level < 1) return CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TemplateRoute", Id).Message;
            if (Level == 1)
                return string.IsNullOrEmpty(UpgradeFromVisualId) ? null : CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TemplateRoute", Id).Message;
            if (string.IsNullOrEmpty(UpgradeFromVisualId)) return CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TemplateRoute", Id).Message;
            var previous = DataApi.GetData<CrownSettlementVisualCsvData>(UpgradeFromVisualId);
            return previous != null && previous.RouteId == RouteId && previous.Level == Level - 1 &&
                (previous.MutexGroup ?? "") == (MutexGroup ?? "") ? null : CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TemplateRoute", Id).Message;
        }

        public string Problem()
        {
            string topology = TopologyProblem();
            if (topology != null) return topology;
            if (string.IsNullOrWhiteSpace(ModelSpriteKey) || string.IsNullOrEmpty(ResourceApi.GetFile(ModelSpriteKey).Path) || ResourceApi.LoadSprite(ModelSpriteKey) == null)
                return BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_MissingSprite", ModelSpriteKey);
            foreach (string id in new[] { ConstructionAnimationId, DemolitionAnimationId })
            {
                var animation = string.IsNullOrEmpty(id) ? null : DataApi.GetData<CrownAnimationData>(id);
                if (animation == null || animation.Kind != CrownAnimationKind.Presentation) return BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_MissingAnimation", id);
                try { animation.Validate(); } catch (ArgumentException error) { return error.Message; }
                foreach (var frame in animation.Frames)
                    if (string.IsNullOrEmpty(ResourceApi.GetFile(frame.SpriteKey).Path) || ResourceApi.LoadSprite(frame.SpriteKey) == null)
                        return BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_MissingAnimation", id);
            }
            var visited = new HashSet<string> { Id };
            string previous = UpgradeFromVisualId;
            while (!string.IsNullOrEmpty(previous))
            {
                var row = DataApi.GetData<CrownSettlementVisualCsvData>(previous);
                if (!visited.Add(previous) || row == null) return BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_InvalidVisual", previous);
                previous = row.UpgradeFromVisualId;
            }
            return null;
        }
    }
}
