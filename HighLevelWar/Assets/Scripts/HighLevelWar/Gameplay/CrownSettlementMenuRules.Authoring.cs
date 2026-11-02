using System;
using BbxCommon;
namespace HighLevelWar
{
    public static partial class CrownSettlementMenuRules
    {
        public static CrownBuildingDefinition EditingTarget(CrownMapEditorComponent session)
        {
            if(session?.EditingMenu==null || session.ConstructionEditingRevision!=session.MapRevision)
                throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_EditingExpired");
            return session.Draft?.Buildings.Find(b=>b.Id==session.EditingSettlementId)
                ??throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TargetMissing");
        }
        public static CrownSettlementRouteDefinition Route(CrownSettlementMenuDefinition menu,string id)
            =>menu?.Routes?.Find(r=>r!=null && r.Id==id)??throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_StageMissing");
        public static CrownSettlementStageDefinition Stage(CrownSettlementRouteDefinition route,string id)
            =>route?.Stages?.Find(s=>s!=null && s.Id==id)??throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_StageMissing");

        // Menu edits are atomic within the buffer. Only Apply creates a map Undo entry.
        public static void Edit(CrownMapEditorComponent session,Action<CrownSettlementMenuDefinition> operation)
        {
            EditingTarget(session);
            if(operation==null)throw new ArgumentNullException(nameof(operation));
            var changed=Clone(session.EditingMenu);operation(changed);
            session.EditingMenu=changed;session.ConstructionBufferRevision++;
            session.ConstructionPreviewStages.Clear();CloseEffects(session);
            ResolveSelection(session);CrownMapEditingRules.Notify(session,false);
        }
        public static void Select(CrownMapEditorComponent session,string routeId,string stageId)
        {
            EditingTarget(session);Stage(Route(session.EditingMenu,routeId),stageId);
            if(session.EditingEffects!=null && (session.EffectsRouteId!=routeId || session.EffectsStageId!=stageId))CloseEffects(session);
            session.SelectedConstructionRouteId=routeId;session.SelectedConstructionStageId=stageId;
            CrownMapEditingRules.Notify(session,false);
        }
        private static void ResolveSelection(CrownMapEditorComponent session)
        {
            var route=session.EditingMenu.Routes?.Find(r=>r?.Id==session.SelectedConstructionRouteId);
            if(route==null && session.EditingMenu.Routes!=null)route=session.EditingMenu.Routes.Find(r=>r!=null);
            var stage=route?.Stages?.Find(s=>s?.Id==session.SelectedConstructionStageId)??route?.Stages?.Find(s=>s!=null);
            session.SelectedConstructionRouteId=route?.Id;session.SelectedConstructionStageId=stage?.Id;
        }
        private static CrownSettlementVisualCsvData NextVisual(CrownBuildingDefinition target,string previous,CrownSettlementMenuDefinition menu=null)
        {
            var template=CrownSettlementConstructionRules.Template(target);
            if(template?.ConstructionVisualIds!=null)foreach(string id in template.ConstructionVisualIds)
            {
                var visual=DataApi.GetData<CrownSettlementVisualCsvData>(id);
                if(visual==null || (visual.UpgradeFromVisualId??"")!=(previous??"") || visual.TopologyProblem()!=null)continue;
                bool used=false;
                if(menu?.Routes!=null)foreach(var route in menu.Routes)
                    if(route?.Stages!=null)foreach(var stage in route.Stages)
                    {var node=stage==null?null:DataApi.GetData<CrownSettlementVisualCsvData>(stage.VisualId);if(node?.RouteId==visual.RouteId)used=true;}
                if(!used)return visual;
            }
            return null;
        }
        public static string AddRoute(CrownMapEditorComponent session,string visualId=null)
        {
            var target=EditingTarget(session);
            var visual=visualId==null?NextVisual(target,null,session.EditingMenu):TemplateNode(session,visualId);
            if(visual==null || !string.IsNullOrEmpty(visual.UpgradeFromVisualId))throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TemplateRoute",visualId??"+");
            foreach(var route in session.EditingMenu.Routes)foreach(var stage in route.Stages)
                if(DataApi.GetData<CrownSettlementVisualCsvData>(stage.VisualId)?.RouteId==visual.RouteId)
                    throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TemplateRoute",visual.Id);
            string id="route-"+visual.RouteId,stageId=visual.Id;
            Edit(session,menu=>
            {
                menu.Routes.Add(new CrownSettlementRouteDefinition{Id=id,MutexGroup=visual.MutexGroup,Stages=new(){new CrownSettlementStageDefinition{
                    Id=stageId,Name=LocApi.GetLocText(visual.DisplayName),Description=LocApi.GetLocText("CROWN_CONSTRUCTION_NewDescription"),VisualId=visual.Id,Level=visual.Level}}});
                if(menu.Routes.Count==1)menu.MaxRoutes=1;
            });
            Select(session,id,stageId);return id;
        }
        private static CrownSettlementVisualCsvData TemplateNode(CrownMapEditorComponent session,string visualId)
        {
            var template=CrownSettlementConstructionRules.Template(EditingTarget(session));
            if(template?.ConstructionVisualIds==null || Array.IndexOf(template.ConstructionVisualIds,visualId)<0)
                throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TemplateRoute",visualId);
            var node=DataApi.GetData<CrownSettlementVisualCsvData>(visualId);
            if(node==null || node.TopologyProblem()!=null)throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TemplateRoute",visualId);
            return node;
        }
        // Enable only authored template nodes. Disabling a prerequisite also removes its descendants.
        public static void SetNodeEnabled(CrownMapEditorComponent session,string visualId,bool enabled)
        {
            var node=TemplateNode(session,visualId);
            CrownSettlementRouteDefinition currentRoute=null;CrownSettlementStageDefinition currentStage=null;
            foreach(var route in session.EditingMenu.Routes)foreach(var stage in route.Stages)
                if(stage.VisualId==visualId){currentRoute=route;currentStage=stage;}
            if((currentStage!=null)==enabled)return;
            if(!enabled){RemoveStage(session,currentRoute.Id,currentStage.Id);return;}
            if(string.IsNullOrEmpty(node.UpgradeFromVisualId)){AddRoute(session,visualId);return;}
            foreach(var route in session.EditingMenu.Routes)
            {
                var last=route.Stages.Count==0?null:route.Stages[route.Stages.Count-1];
                if(last?.VisualId!=node.UpgradeFromVisualId)continue;
                // AddStage resolves the unique fixed successor; never accept an arbitrary UI link.
                if(NextVisual(EditingTarget(session),last.VisualId)?.Id!=visualId)
                    throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TemplateRoute",visualId);
                AddStage(session,route.Id);
                return;
            }
            throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_StageChain",visualId);
        }
        public static string CopyRoute(CrownMapEditorComponent session,string routeId)
        {
            EditingTarget(session);throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TemplateRoute",routeId);
        }
        public static void RemoveRoute(CrownMapEditorComponent session,string routeId)
            =>Edit(session,menu=>{var route=Route(menu,routeId);menu.Routes.Remove(route);menu.MaxRoutes=Math.Min(menu.MaxRoutes,menu.Routes.Count);});

        public static string AddStage(CrownMapEditorComponent session,string routeId,string copyStageId=null)
        {
            var target=EditingTarget(session);var route=Route(session.EditingMenu,routeId);
            if(copyStageId!=null)throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TemplateRoute",copyStageId);
            var last=route.Stages.Count==0?null:route.Stages[route.Stages.Count-1];
            if(last==null)throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_StageChain",routeId);
            var visual=NextVisual(target,last.VisualId)??throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TemplateRoute",last.Id);
            if(visual.Level>CrownSettlementConstructionRules.Template(target).BuildLimit)throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TemplateRoute",visual.Id);
            var stage=new CrownSettlementStageDefinition{Id=visual.Id,VisualId=visual.Id,Level=visual.Level,
                Name=LocApi.GetLocText(visual.DisplayName),Description=LocApi.GetLocText("CROWN_CONSTRUCTION_NewDescription")};
            Edit(session,menu=>{var changed=Route(menu,routeId);changed.Stages.Add(stage);Relink(changed);});
            Select(session,routeId,stage.Id);return stage.Id;
        }
        public static void RemoveStage(CrownMapEditorComponent session,string routeId,string stageId)
            =>Edit(session,menu=>
            {
                var route=Route(menu,routeId);int index=route.Stages.IndexOf(Stage(route,stageId));
                route.Stages.RemoveRange(index,route.Stages.Count-index);
                if(route.Stages.Count==0){menu.Routes.Remove(route);menu.MaxRoutes=Math.Min(menu.MaxRoutes,menu.Routes.Count);}
                else Relink(route);
            });
        private static void Relink(CrownSettlementRouteDefinition route)
        {
            for(int i=0;i<route.Stages.Count;i++)
            {
                var stage=route.Stages[i]??throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_StageChain",route.Id);
                stage.Level=i+1;stage.PreviousStageId=i==0?null:route.Stages[i-1].Id;
                stage.NextStageId=i+1==route.Stages.Count?null:route.Stages[i+1].Id;
            }
        }

        public static CrownSettlementRoutePreview Preview(CrownMapEditorComponent session)
        {
            var target=EditingTarget(session);
            var preview=new CrownBuildingDefinition{Id=target.Id,Headquarters=target.Headquarters,SettlementTemplateId=target.SettlementTemplateId,SettlementMenu=session.EditingMenu};
            return CrownSettlementConstructionRules.PreviewRoute(preview,session.ConstructionPreviewStages);
        }
        public static CrownSettlementRoutePreview TryPreviewStage(CrownMapEditorComponent session,string stageId)
        {
            var target=EditingTarget(session);
            var steps=SimplePool<System.Collections.Generic.List<string>>.Alloc();CrownSettlementRoutePreview result;
            try
            {
                steps.AddRange(session.ConstructionPreviewStages);steps.Add(stageId);
                result=CrownSettlementConstructionRules.PreviewRoute(new CrownBuildingDefinition{Id=target.Id,Headquarters=target.Headquarters,
                    SettlementTemplateId=target.SettlementTemplateId,SettlementMenu=session.EditingMenu},steps);
            }
            finally{steps.CollectToPool();}
            if(result.Problem==null)session.ConstructionPreviewStages.Add(stageId);
            CrownMapEditingRules.Notify(session,false);return result;
        }
        public static void ResetPreview(CrownMapEditorComponent session)
        {EditingTarget(session);session.ConstructionPreviewStages.Clear();CrownMapEditingRules.Notify(session,false);}
    }
}
