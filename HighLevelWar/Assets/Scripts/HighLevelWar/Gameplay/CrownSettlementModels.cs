using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static class CrownSettlementModels
    {
        public static string BaseSpriteKey(CrownSettlementTemplateCsvData template,CrownBuildingTemplate model)
            => template!=null && template.BuildLimit>0
                ? Require(template.Id,Array.Empty<string>()).ModelSpriteKey : CrownHeadquartersCsvData.ModelSprite(model);

        public static CrownSettlementModelCsvData Selection(string templateId,CrownSettlementMenuDefinition menu,
            IEnumerable<string> stageIds)
        {
            var ids=SimplePool<List<string>>.Alloc();
            try
            {
                foreach(string id in stageIds)
                {
                    CrownSettlementStageDefinition stage=null;
                    foreach(var route in menu.Routes)
                    {stage=route.Stages.Find(value=>value.Id==id);if(stage!=null)break;}
                    if(stage==null)throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_ConstructionState",id);
                    ids.Add(stage.VisualId);
                }
                return Require(templateId,ids);
            }
            finally{ids.CollectToPool();}
        }

        public static void ValidateMenu(CrownBuildingDefinition definition,CrownSettlementTemplateCsvData template)
        {
            var state=new CrownBuildingState();
            CrownSettlementMenuRules.VisitReachable(definition.SettlementMenu,template,selected=>
            {
                state.CompletedConstruction.Clear();state.UsedBuilds=0;
                foreach(var stage in selected)
                {
                    CrownSettlementConstructionRules.Stage(definition,stage.Id,out var route);
                    state.CompletedConstruction.Add(new CrownSettlementBuiltStage{StageId=stage.Id,RouteId=route.Id,
                        SlotIndex=state.CompletedConstruction.Count});
                    state.UsedBuilds+=stage.Level;
                }
                var from=Known(definition,state.CompletedConstruction);
                string problem=from.Problem();if(problem!=null)throw new ArgumentException(problem);
                if(selected.Count>0)RequireTransition(from.Id,Require(template.Id,Array.Empty<string>()).Id,
                    ECrownSettlementTransitionKind.Demolish,null);
                foreach(var route in definition.SettlementMenu.Routes)
                    foreach(var candidate in route.Stages)
                    {
                        if(CrownSettlementConstructionRules.Eligibility(definition,state,candidate,route)!=null)continue;
                        var planned=CrownSettlementTransitionCsvData.Planned(from,candidate.VisualId);planned.Validate();
                        RequireTransition(from.Id,from.Id,ECrownSettlementTransitionKind.Cancel,candidate.VisualId);
                        RequireTransition(from.Id,Require(template.Id,Array.Empty<string>()).Id,
                            ECrownSettlementTransitionKind.Demolish,candidate.VisualId);
                    }
            });
        }

        // Project every fixed template node through the same reachable-state rules used by publication.
        public static void ValidateTemplate(CrownSettlementTemplateCsvData template)
        {
            var definition=SimplePool<CrownBuildingDefinition>.Alloc();
            var menu=SimplePool<CrownSettlementMenuDefinition>.Alloc();
            var nodes=SimplePool<List<CrownSettlementVisualCsvData>>.Alloc();
            try
            {
                foreach(string id in template.ConstructionVisualIds)
                    nodes.Add(DataApi.GetData<CrownSettlementVisualCsvData>(id)
                        ??throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TemplateRoute",id));
                nodes.Sort((a,b)=>a.RouteId==b.RouteId?a.Level.CompareTo(b.Level):string.CompareOrdinal(a.RouteId,b.RouteId));
                CrownSettlementRouteDefinition route=null;
                foreach(var node in nodes)
                {
                    if(route==null || route.Id!="template-route-"+node.RouteId)
                    {
                        route=SimplePool<CrownSettlementRouteDefinition>.Alloc();
                        route.Id="template-route-"+node.RouteId;route.MutexGroup=node.MutexGroup;menu.Routes.Add(route);
                    }
                    var stage=SimplePool<CrownSettlementStageDefinition>.Alloc();
                    stage.Id=stage.VisualId=node.Id;stage.Level=node.Level;stage.Name=stage.Description=node.DisplayName;
                    stage.PreviousStageId=route.Stages.Count==0?null:route.Stages[route.Stages.Count-1].Id;
                    stage.NextStageId=null;
                    if(route.Stages.Count>0)route.Stages[route.Stages.Count-1].NextStageId=stage.Id;
                    route.Stages.Add(stage);
                }
                menu.MaxRoutes=Math.Min(template.ConstructionRouteLimit,menu.Routes.Count);
                definition.Id=definition.SettlementTemplateId=template.Id;definition.SettlementMenu=menu;
                CrownSettlementMenuRules.ValidateStructure(menu,template);
                ValidateMenu(definition,template);
            }
            finally
            {
                foreach(var route in menu.Routes)
                {
                    foreach(var stage in route.Stages)
                    {
                        stage.Id=stage.Name=stage.Description=stage.PreviousStageId=stage.NextStageId=stage.VisualId=null;
                        stage.Level=1;stage.Food=stage.Gold=0;stage.Effects.Clear();SimplePool<CrownSettlementStageDefinition>.Collect(stage);
                    }
                    route.Id=route.MutexGroup=null;route.Stages.Clear();SimplePool<CrownSettlementRouteDefinition>.Collect(route);
                }
                menu.Routes.Clear();menu.MaxRoutes=0;definition.Id=definition.SettlementTemplateId=null;definition.SettlementMenu=null;
                SimplePool<CrownSettlementMenuDefinition>.Collect(menu);SimplePool<CrownBuildingDefinition>.Collect(definition);nodes.CollectToPool();
            }
        }

        private static void RequireTransition(string from,string to,ECrownSettlementTransitionKind kind,string action)
        {
            string key=CrownSettlementTransitionCsvData.Key(from,to,kind,action);
            var row=DataApi.GetData<CrownSettlementTransitionCsvData>(key)
                ??throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_MissingAnimation",key));
            row.Validate();
        }
        public static CrownSettlementModelCsvData Require(string templateId, IEnumerable<string> visuals)
        {
            string key = CrownSettlementModelCsvData.Key(templateId, visuals);
            return DataApi.GetData<CrownSettlementModelCsvData>(key)
                ?? throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_MissingModel", key));
        }

        public static CrownSettlementModelCsvData Known(CrownBuildingDefinition definition,
            IReadOnlyList<CrownSettlementBuiltStage> completed)
        {
            var ids = SimplePool<List<string>>.Alloc();
            try
            {
                foreach (var built in completed)
                {
                    var stage = CrownSettlementConstructionRules.Stage(definition, built.StageId, out _)
                        ?? throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_ConstructionState", definition.Id);
                    ids.Add(stage.VisualId);
                }
                return Require(definition.SettlementTemplateId, ids);
            }
            finally { ids.CollectToPool(); }
        }

        public static CrownSettlementModelCsvData Snapshot(string templateId, CrownSettlementPartSnapshot[] parts)
        {
            if (parts == null) throw new InvalidOperationException("Missing settlement snapshot.");
            var ids = SimplePool<List<string>>.Alloc();
            try
            {
                foreach (var part in parts)
                {
                    if (part == null) throw new InvalidOperationException("Invalid settlement snapshot.");
                    if (!part.ConstructionSite) ids.Add(part.VisualId);
                }
                return Require(templateId, ids);
            }
            finally { ids.CollectToPool(); }
        }
    }
}
