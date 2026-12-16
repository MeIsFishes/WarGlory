using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public static partial class CrownSettlementMenuRules
    {
        public static CrownSettlementMenuDefinition Clone(CrownSettlementMenuDefinition menu)
            => menu == null ? new() : JsonUtility.FromJson<CrownSettlementMenuDefinition>(JsonUtility.ToJson(menu));

        internal static void ValidateId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id.IndexOf(':') >= 0 || id.Trim() != id)
                throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_InvalidId", id);
        }

        /// <summary>Pure menu topology/capacity validation, independent of asset availability.</summary>
        public static void ValidateStructure(CrownSettlementMenuDefinition menu, CrownSettlementTemplateCsvData template)
        {
            if (menu == null) return; // Legacy maps without this field have an empty menu.
            if (!Enum.IsDefined(typeof(ECrownUnitBonusKind),menu.BonusKind) ||
                menu.BonusKind != ECrownUnitBonusKind.None && (menu.MaxRoutes != 1 || menu.Routes?.Count != 1))
                throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_RouteLimit");
            if (menu.Routes == null) throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_MenuMissing");
            if (menu.Routes.Count == 0)
            {
                if (menu.MaxRoutes != 0) throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_RouteLimit");
                return;
            }
            if (template == null || template.BuildLimit <= 0 ||
                template.ConstructionVisualIds == null || menu.MaxRoutes < 1 || menu.MaxRoutes > menu.Routes.Count ||
                menu.MaxRoutes > template.ConstructionRouteLimit)
                throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_RouteLimit");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var route in menu.Routes)
            {
                if (route?.Stages == null || route.Stages.Count == 0 || route.Stages.Count > template.BuildLimit)
                    throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_StageChain", route?.Id);
                ValidateId(route.Id);
                if (!ids.Add(route.Id)) throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_DuplicateId", route.Id);
                for (int i = 0; i < route.Stages.Count; i++)
                {
                    var stage = route.Stages[i];
                    if (stage == null) throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_StageChain", route.Id);
                    ValidateId(stage.Id);
                    if (!ids.Add(stage.Id)) throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_DuplicateId", stage.Id);
                    if (stage.Level != i + 1 || string.IsNullOrWhiteSpace(stage.Name) ||
                        string.IsNullOrWhiteSpace(stage.Description) || stage.Food < 0 || stage.Gold < 0 ||
                        stage.Effects == null || string.IsNullOrWhiteSpace(stage.VisualId))
                        throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_StageValue", stage.Id);
                    string previous = i == 0 ? null : route.Stages[i - 1]?.Id;
                    string next = i == route.Stages.Count - 1 ? null : route.Stages[i + 1]?.Id;
                    if ((stage.PreviousStageId ?? "") != (previous ?? "") || (stage.NextStageId ?? "") != (next ?? ""))
                        throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_StageChain", stage.Id);
                    if (Array.IndexOf(template.ConstructionVisualIds, stage.VisualId) < 0)
                        throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_VisualNotAllowed", stage.Id, stage.VisualId);
                }
            }
            ValidateTemplateRoutes(menu, template);
        }

        /// <summary>Only configured template nodes and prefix selections are authorable. Numeric draft errors remain repairable.</summary>
        public static void ValidateTemplateRoutes(CrownSettlementMenuDefinition menu, CrownSettlementTemplateCsvData template)
        {
            if (menu?.Routes == null) throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_MenuMissing");
            if (menu.Routes.Count == 0) return;
            if (template == null || template.BuildLimit <= 0) throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_RouteLimit");
            var routes = new HashSet<string>(StringComparer.Ordinal);
            foreach (var route in menu.Routes)
            {
                if (route?.Stages == null || route.Stages.Count == 0) throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_StageChain", route?.Id);
                string fixedRoute = null, previousVisual = null;
                for (int i = 0; i < route.Stages.Count; i++)
                {
                    var stage = route.Stages[i];
                    var node = stage == null || string.IsNullOrEmpty(stage.VisualId) ? null : DataApi.GetData<CrownSettlementVisualCsvData>(stage.VisualId);
                    if (node == null || Array.IndexOf(template.ConstructionVisualIds, node.Id) < 0 || node.TopologyProblem() != null ||
                        node.Level != i + 1 || node.Level > template.BuildLimit || stage.Level != node.Level ||
                        (node.UpgradeFromVisualId ?? "") != (previousVisual ?? "") ||
                        (route.MutexGroup ?? "") != (node.MutexGroup ?? ""))
                        throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TemplateRoute", stage?.Id);
                    if (i == 0) { fixedRoute = node.RouteId; if (!routes.Add(fixedRoute)) throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TemplateRoute", node.RouteId); }
                    else if (node.RouteId != fixedRoute) throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TemplateRoute", stage.Id);
                    string previous = i == 0 ? "" : route.Stages[i - 1]?.Id ?? "";
                    string next = i + 1 == route.Stages.Count ? "" : route.Stages[i + 1]?.Id ?? "";
                    if ((stage.PreviousStageId ?? "") != previous || (stage.NextStageId ?? "") != next)
                        throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TemplateRoute", stage.Id);
                    previousVisual = node.Id;
                }
            }
        }

        public static void ValidateMenu(CrownBuildingDefinition building, CrownMapCatalogData catalog)
        {
            if (building == null) throw new ArgumentNullException(nameof(building));
            var menu = building.SettlementMenu;
            var template = string.IsNullOrEmpty(building.SettlementTemplateId) ? null :
                DataApi.GetData<CrownSettlementTemplateCsvData>(building.SettlementTemplateId);
            ValidateStructure(menu, template);
            if (menu == null || menu.Routes.Count == 0) return;
            CrownSettlementEffectRules.ValidateExecution();
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            ValidateId(building.Id);
            if (building.Headquarters) throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_HeadquartersMenu");
            CrownSettlementTemplateCsvData.ValidateInstance(catalog, building);
            foreach (var route in menu.Routes)
            {
                string previousVisual = null;
                foreach (var stage in route.Stages)
                {
                    var visual = DataApi.GetData<CrownSettlementVisualCsvData>(stage.VisualId);
                    if (visual == null || (visual.UpgradeFromVisualId ?? "") != (previousVisual ?? ""))
                        throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_VisualUpgrade", stage.Id);
                    CrownSettlementEffectRules.ValidateStage(stage, bonusKind: menu.BonusKind);
                    previousVisual = stage.VisualId;
                }
            }
            CrownSettlementModels.ValidateMenu(building,template);
        }

        public static void Open(CrownMapEditorComponent session, string buildingId)
        {
            var building = session.Draft?.Buildings.Find(b => b.Id == buildingId)
                ?? throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TargetMissing");
            Close(session);
            session.EditingSettlementId = buildingId;
            session.EditingMenu = Clone(building.SettlementMenu);
            session.ConstructionEditingRevision = session.MapRevision;
            CrownMapEditingRules.Notify(session, false);
        }

        /// <summary>Visits each legal final selection, including empty. The list is borrowed for the callback only.</summary>
        public static void VisitReachable(CrownSettlementMenuDefinition menu, CrownSettlementTemplateCsvData template,
            Action<IReadOnlyList<CrownSettlementStageDefinition>> visitor)
        {
            if (visitor == null) throw new ArgumentNullException(nameof(visitor));
            ValidateStructure(menu, template);
            var selected = SimplePool<List<CrownSettlementStageDefinition>>.Alloc();
            var mutex = SimplePool<HashSet<string>>.Alloc();
            var view = selected.AsReadOnly();
            try { Visit(0, 0); }
            finally { selected.CollectToPool(); mutex.CollectToPool(); }

            void Visit(int start, int used)
            {
                visitor(view);
                if (menu == null || selected.Count >= menu.MaxRoutes) return;
                for (int i = start; i < menu.Routes.Count; i++)
                {
                    var route = menu.Routes[i];
                    bool exclusive = !string.IsNullOrEmpty(route.MutexGroup);
                    if (exclusive && mutex.Contains(route.MutexGroup)) continue;
                    if (exclusive) mutex.Add(route.MutexGroup);
                    try
                    {
                        foreach (var stage in route.Stages)
                        {
                            // Stage Level is the cumulative number of completed builds along its route.
                            if (stage.Level > template.BuildLimit - used) break;
                            selected.Add(stage);
                            try { Visit(i + 1, used + stage.Level); }
                            finally { selected.RemoveAt(selected.Count - 1); }
                        }
                    }
                    finally { if (exclusive) mutex.Remove(route.MutexGroup); }
                }
            }
        }

        public static void Close(CrownMapEditorComponent session)
        {
            CloseEffects(session);
            session.ConstructionPreviewStages.Clear();
            session.ConstructionBufferRevision=0;
            session.EditingSettlementId = session.SelectedConstructionRouteId = session.SelectedConstructionStageId = null;
            session.EditingMenu = null;
            session.ConstructionEditingRevision = 0;
        }

        /// <summary>Drafts retain semantic errors so they can be reopened and repaired before publication.</summary>
        public static void Apply(CrownMapEditorComponent session)
        {
            if(session.EditingEffects!=null)throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_EffectsStillOpen");
            if (session.EditingMenu == null || session.ConstructionEditingRevision != session.MapRevision)
                throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_EditingExpired");
            string target = session.EditingSettlementId;
            var snapshot = Clone(session.EditingMenu);
            CrownMapEditingRules.Change(session, map =>
            {
                var building = map.Buildings.Find(b => b.Id == target)
                    ?? throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TargetMissing");
                building.SettlementMenu = snapshot;
            });
            Close(session);
            CrownMapEditingRules.Notify(session, false);
        }

    }
}
