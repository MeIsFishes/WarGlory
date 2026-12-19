using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;
using Cysharp.Threading.Tasks;

namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private sealed class SettlementDrawing
        {
            public int BuildingIndex;
            public CrownVillageController Village;
            public CrownSettlementPartController Controller;
            public readonly ConstructionEventCursor MalletEvents=new();
            public bool CollapseStarted;
        }
        private readonly List<SettlementDrawing> settlementDrawings=new();
        private readonly HashSet<CrownAnimationData> settlementClips=new();
        private readonly HashSet<CrownSettlementModelCsvData> settlementModels=new();
        private readonly HashSet<CrownSettlementTransitionCsvData> settlementTransitions=new();
        private readonly ScopedAudioOutput settlementAudio=new();
        private FrameAnimationResourceScope settlementResources;
        private int settlementSoundRevision=-1,settlementSoundEvent=-1;

        private void ResetSettlementAudio(bool stop)
        {
            settlementAudio.Prune(stop);
            settlementSoundRevision=settlementSoundEvent=-1;
            foreach(var drawing in settlementDrawings)
            {
                drawing.MalletEvents.Reset();
                drawing.CollapseStarted=false;
            }
        }

        private void PauseSettlementAudio()
        {
            settlementAudio.Prune(true);
            foreach(var drawing in settlementDrawings)drawing.CollapseStarted=false;
        }

        private void UpdateSettlementAudio()
        {
            var state=component?.State;
            if(state==null || state.Phase!=CrownPhase.Presenting || component.PresentationIndex>=component.PresentationEvents.Count)
            {ResetSettlementAudio(state==null || component.PresentationWasSkipped);return;}
            if(component.PresentationBlocked){PauseSettlementAudio();return;}
            AdvanceSettlementAudio(component,component.PresentationEvents[component.PresentationIndex],component.PresentationTime,settlementAudio);
        }

        private void AdvanceSettlementAudio(CrownBattleComponent source,CrownBattleEvent entry,float seconds,IFrameAnimationAudioOutput output)
        {
            if(source?.State==null || source!=component || source.PresentationBlocked && output!=null)return;
            if(!CrownSettlementPresentation.IsAnimated(entry) || !CrownBattleLog.CanRead(entry,CrownObserver.Player(source.State)))
            {ResetSettlementAudio(false);return;}
            if(settlementSoundRevision!=source.State.Revision || settlementSoundEvent!=source.PresentationIndex)
            {
                ResetSettlementAudio(false);
                settlementSoundRevision=source.State.Revision;settlementSoundEvent=source.PresentationIndex;
            }
            settlementAudio.Prune(false);
            var map=CrownBoardRules.Map(source.State);
            foreach(var drawing in settlementDrawings)
            {
                var definition=map.Buildings[drawing.BuildingIndex];
                if(definition.Id!=entry.Settlement.BuildingId)continue;
                var transition=CrownSettlementTransitionCsvData.Require(definition,entry);
                if(transition.Kind==ECrownSettlementTransitionKind.Build)
                {
                    float time=Mathf.Min(seconds,CrownSettlementPresentation.ModelSwapSeconds-.00001f);
                    RunConstructionEvents(CrownAnimationRules.Presentation("Upgrade-Mallet"),time,true,drawing.MalletEvents,entry,output);
                }
                else if(!drawing.CollapseStarted)
                {
                    drawing.CollapseStarted=true;
                    if(output is IFrameAnimationAudioOptionsOutput cue)
                    {
                        var options=AudioPlayOptions.Default;
                        options.Volume=.8f;
                        options.StartSeconds=seconds;
                        cue.PlayAnimationAudio(CrownSettlementPresentation.CollapseSound,options);
                    }
                }
                return;
            }
        }

        private void ReleaseSettlementParts()
        {
            settlementWaves.Clear();ResetSettlementAudio(true);
            m_View.SettlementParts.ClearItems();settlementDrawings.Clear();
            settlementResources?.Dispose();settlementResources=null;
            settlementClips.Clear();settlementModels.Clear();settlementTransitions.Clear();
        }

        private void BuildSettlementParts(CrownMapDefinition map)
        {
            ReleaseSettlementParts();
            foreach(var village in villageDrawings)
            {
                var definition=map.Buildings[village.BuildingIndex];
                if(definition.Headquarters)continue;
                var template=CrownSettlementConstructionRules.Template(definition);
                if(template==null || template.BuildLimit<=0)continue;
                var controller=m_View.SettlementParts.AddItem<CrownSettlementPartController>();
                controller.Bind(m_View.OverlayLayer,MapPoint(definition.Anchor,map));
                var drawing=new SettlementDrawing{BuildingIndex=village.BuildingIndex,Village=village.Controller,Controller=controller};
                CrownSettlementResources.AddTemplate(template,settlementClips,settlementModels,settlementTransitions);
                settlementDrawings.Add(drawing);
            }
            if(component.State.Phase==CrownPhase.Presenting && component.PresentationTime>0 &&
                component.PresentationIndex<component.PresentationEvents.Count)
                AdvanceSettlementAudio(component,component.PresentationEvents[component.PresentationIndex],component.PresentationTime,null);
        }

        public async UniTask PrepareSettlementResourcesForStageLoad()
        {
            foreach(var drawing in unitDrawings.Values)await drawing.PrepareIdleAnimationAsync();

            settlementResources?.Dispose();settlementResources=await CrownSettlementResources.PrepareAsync(settlementClips);
            if(settlementDrawings.Count>0)
                await ResourceApi.LoadAudio(CrownSettlementPresentation.CollapseSound);
            DrawSettlementParts();
            int draws=CrownSettlementRenderPreparation.Render((RectTransform)m_View.transform,settlementClips);
            draws+=CrownSettlementRenderPreparation.RenderWhole((RectTransform)m_View.transform,
                DataApi.GetData<CrownMapCatalogData>(),settlementModels);
            Debug.Log("[CrownFlow] settlement-resources-ready clips="+settlementClips.Count+
                " models="+settlementModels.Count+" transitions="+settlementTransitions.Count+" draws="+draws);
        }

        private readonly List<(CrownVillageController View,CrownFactionTerrainLayout.TerrainWave Wave,
            float Arrival,Sprite Target)> settlementWaves=new();

        private void TickSettlementWaves()
        {
            for(int i=settlementWaves.Count-1;i>=0;i--)
            {
                var item=settlementWaves[i];
                float t=(item.Wave.Time-item.Arrival)/CrownFactionTerrainLayout.TerrainWave.CellSeconds;
                if(t<=0 && item.Wave.Active)continue;
                if(t<1 && item.Wave.Active){item.View.BlendTerrainModel(item.Target,t);continue;}
                item.View.WholeModel(item.Target);
                settlementWaves.RemoveAt(i);
            }
        }

        private void DrawTerrainModel(CrownVillageController view,CrownBuildingDefinition site,int owner,
            CrownSettlementLayoutCsvData layout,CrownWholeSettlementAppearance appearance,string fallback=null)
        {
            var target=ResourceApi.LoadSprite(appearance?.ModelSpriteKey??fallback);
            var wave=component.Terrain.Factions.Wave(owner);
            if(appearance!=null && wave?.Active==true)
            {
                float arrival=wave.Arrival(site.Centroid);
                if(wave.Time<arrival+CrownFactionTerrainLayout.TerrainWave.CellSeconds)
                {
                    var from=layout.Document.Find(appearance.Faction,appearance.State,true,site.TemplateId,wave.From);
                    if(from!=null && from.ModelSpriteKey!=appearance.ModelSpriteKey)
                    {
                        view.WholeModel(ResourceApi.LoadSprite(from.ModelSpriteKey));
                        settlementWaves.Add((view,wave,arrival,target));
                        return;
                    }
                }
            }
            view.WholeModel(target);
        }

        private void DrawSettlementParts()
        {
            settlementWaves.Clear();
            var state=component?.State;
            if(state==null)return;
            var map=CrownBoardRules.Map(state);int observer=CrownObserver.Player(state);
            bool presenting=state.Phase==CrownPhase.Presenting;
            var shown=presenting && component.VisualSnapshot && component.VisualFrame!=null?component.VisualFrame.State:state;
            bool hasEvent=presenting && !component.TurnBannerPending && component.PresentationIndex<component.PresentationEvents.Count;
            var entry=hasEvent?component.PresentationEvents[component.PresentationIndex]:default;
            bool animate=hasEvent && CrownSettlementPresentation.IsAnimated(entry) && CrownBattleLog.CanRead(entry,observer);
            var catalog=DataApi.GetData<CrownMapCatalogData>();
            var roads=component.Terrain.BuildingRoads;
            foreach(var village in villageDrawings)
            {
                int index=village.BuildingIndex;var definition=map.Buildings[index];
                var model=catalog.Template(village.TemplateId);
                var layout=CrownSettlementLayoutCsvData.Find(map.Id,definition.TemplateId);
                if(layout==null||!definition.Headquarters&&!string.IsNullOrEmpty(definition.SettlementTemplateId)&&CrownSettlementConstructionRules.Template(definition)?.BuildLimit>0)continue;
                var building=shown.Buildings[index];
                int owner=building.Owner;
                var faction=owner>=0?shown.Armies[owner].Info.Faction:CrownFaction.Empire;
                int tier=definition.Headquarters?Mathf.Max(1,building.Tier):1;
                bool upgrading=definition.Headquarters&&hasEvent&&entry.Kind==CrownEventKind.CapitalUpgrade&&entry.Cell.Equals(definition.Anchor)&&CrownBattleLog.CanRead(entry,observer);
                if(upgrading)tier=entry.HpAfter;
                if(definition.Headquarters)model=catalog.HeadquartersTemplate(faction,tier);
                var appearance=layout.Document.Find(faction,definition.Headquarters?"tier-"+tier:"empty",owner>=0,definition.TemplateId,
                    owner>=0?CrownFactionAbilityRules.TerrainState(shown.Armies[owner]):null);
                if(appearance==null)continue;
                village.Controller.WholeAppearance(layout,model,appearance,MapPoint(definition.Anchor,map));
                var clip=upgrading?CrownWholeSettlementRules.HeadquartersClip(state,entry):null;
                if(clip!=null&&component.PresentationTime<clip.Duration)village.Controller.WholeFrame(clip,component.PresentationTime);
                else DrawTerrainModel(village.Controller,definition,owner,layout,appearance);
            }
            foreach(var drawing in settlementDrawings)
            {
                var definition=map.Buildings[drawing.BuildingIndex];
                var layout=CrownSettlementLayoutCsvData.Find(map.Id,definition.TemplateId);
                var building=shown.Buildings[drawing.BuildingIndex];
                int owner=building.Owner;
                var faction=owner>=0?shown.Armies[owner].Info.Faction:CrownFaction.Empire;
                var spatialTemplate=catalog.Template(definition.TemplateId);
                var anchor=MapPoint(definition.Anchor,map);
                CrownWholeSettlementAppearance AppearanceFor(CrownSettlementModelCsvData whole)
                    =>layout?.Document.Find(faction,CrownWholeSettlementRules.State(whole.StageVisualIds),owner>=0,definition.TemplateId,
                        owner>=0?CrownFactionAbilityRules.TerrainState(shown.Armies[owner]):null);
                void DrawModel(CrownSettlementModelCsvData whole)
                {
                    var appearance=AppearanceFor(whole);
                    // Use the displayed frame, including the pre-swap half of construction and demolition.
                    if(layout?.Document.HasModelRoads==true)
                        roads.SetModel(drawing.BuildingIndex,spatialTemplate,owner>=0?appearance:null);
                    if(layout!=null)drawing.Village.WholeAppearance(layout,spatialTemplate,appearance,anchor);
                    DrawTerrainModel(drawing.Village,definition,owner,layout,appearance,whole.ModelSpriteKey);
                }
                if(animate && entry.Settlement.BuildingId==definition.Id)
                {
                    var transition=CrownSettlementTransitionCsvData.Require(definition,entry);
                    var from=DataApi.GetData<CrownSettlementModelCsvData>(transition.FromModelId);
                    var to=DataApi.GetData<CrownSettlementModelCsvData>(transition.ToModelId);
                    float time=component.PresentationTime;
                    bool pending=time<CrownSettlementPresentation.ModelSwapSeconds;
                    DrawModel(pending?from:to);
                    var appearance=AppearanceFor(transition.Kind==ECrownSettlementTransitionKind.Build?to:from);
                    drawing.Controller.TransitionEffects(time,anchor,spatialTemplate,layout?.Document,appearance,transition,Sprite);
                    continue;
                }
                drawing.Controller.Conceal();
                var model=CrownSettlementModels.Known(definition,building.CompletedConstruction);
                if(presenting)
                {
                    // Turn-start rules have already committed construction. Keep its old model
                    // on screen until the completion at the end of this track takes over.
                    var events=component.PresentationEvents;
                    for(int i=events.Count-1;i>=component.PresentationIndex;i--)
                    {
                        var pending=events[i];
                        if(pending.Kind!=CrownSettlementPresentation.CompletedKind)break;
                        if(pending.Settlement?.BuildingId!=definition.Id || pending.Player!=owner ||
                            !CrownBattleLog.CanRead(pending,observer))continue;
                        if(model.Id==CrownSettlementModels.Snapshot(definition.SettlementTemplateId,pending.Settlement.After).Id)
                            model=CrownSettlementModels.Snapshot(definition.SettlementTemplateId,pending.Settlement.Before);
                        break;
                    }
                }
                DrawModel(model);
                // A queued choice keeps the existing compound visible. Construction
                // artwork starts only when the presentation event actually plays.
            }
            int revision=roads.Revision;
            roads.Apply();
            if(revision!=roads.Revision)
            {
                component.Terrain.PrepareSurface(terrainSurface);
                component.Terrain.BindRocks(rockSurface,terrainSurface);
            }
            TickSettlementWaves();
        }

    }
}
