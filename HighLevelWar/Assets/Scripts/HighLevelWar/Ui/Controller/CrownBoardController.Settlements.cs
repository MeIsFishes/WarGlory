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
            if(!CrownSettlementPresentation.IsAnimated(entry) || !SettlementEventVisible(entry,CrownObserver.Player(source.State)))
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
            ResetSettlementAudio(true);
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

        private bool SettlementEventVisible(CrownBattleEvent entry,int observer) => entry.KnowledgeCaptured
            ? (entry.ObserverMask & entry.CellMask & (1<<observer))!=0
            : CrownBoardRules.CellVisible(component.State,observer,entry.Cell);

        private void DrawSettlementParts()
        {
            var state=component?.State;
            if(state==null)return;
            var map=CrownBoardRules.Map(state);int observer=CrownObserver.Player(state);
            bool presenting=state.Phase==CrownPhase.Presenting;
            var shown=presenting && component.VisualSnapshot && component.VisualKnowledge!=null?component.VisualKnowledge.State:state;
            bool hasEvent=presenting && !component.TurnBannerPending && component.PresentationIndex<component.PresentationEvents.Count;
            var entry=hasEvent?component.PresentationEvents[component.PresentationIndex]:default;
            bool animate=hasEvent && CrownSettlementPresentation.IsAnimated(entry) && SettlementEventVisible(entry,observer);
            var catalog=DataApi.GetData<CrownMapCatalogData>();
            foreach(var village in villageDrawings)
            {
                int index=village.BuildingIndex;var definition=map.Buildings[index];
                var model=catalog.Template(village.TemplateId);
                var layout=CrownSettlementLayoutCsvData.Find(map.Id,definition.TemplateId);
                if(layout==null||!definition.Headquarters&&!string.IsNullOrEmpty(definition.SettlementTemplateId)&&CrownSettlementConstructionRules.Template(definition)?.BuildLimit>0)continue;
                var intel=observer>=0&&observer<shown.Intel.Length?shown.Intel[observer]:null;
                int owner=intel!=null&&index<intel.BuildingOwners.Count?intel.BuildingOwners[index]:-2;
                var faction=owner>=0?shown.Armies[owner].Info.Faction:CrownFaction.Empire;
                int tier=definition.Headquarters&&intel!=null&&index<intel.HeadquartersTiers.Count?Mathf.Max(1,intel.HeadquartersTiers[index]):1;
                bool upgrading=definition.Headquarters&&hasEvent&&entry.Kind=="主城升级"&&entry.Cell.Equals(definition.Anchor)&&SettlementEventVisible(entry,observer);
                if(upgrading)tier=entry.HpAfter;
                if(definition.Headquarters)model=catalog.HeadquartersTemplate(faction,tier);
                var appearance=layout.Document.Find(faction,definition.Headquarters?"tier-"+tier:"empty",owner>=0,definition.TemplateId);
                if(appearance==null)continue;
                village.Controller.WholeAppearance(layout,model,appearance,MapPoint(definition.Anchor,map));
                var clip=upgrading?CrownWholeSettlementRules.HeadquartersClip(state,entry):null;
                if(clip!=null&&component.PresentationTime<clip.Duration)village.Controller.WholeFrame(clip,component.PresentationTime);
                else village.Controller.WholeModel(ResourceApi.LoadSprite(appearance.ModelSpriteKey));
            }
            foreach(var drawing in settlementDrawings)
            {
                var definition=map.Buildings[drawing.BuildingIndex];
                var empty=CrownSettlementModels.Require(definition.SettlementTemplateId,Array.Empty<string>());
                var layout=CrownSettlementLayoutCsvData.Find(map.Id,definition.TemplateId);
                var observed=observer>=0&&observer<shown.Intel.Length?shown.Intel[observer]:null;
                int owner=observed!=null&&drawing.BuildingIndex<observed.BuildingOwners.Count?observed.BuildingOwners[drawing.BuildingIndex]:-2;
                var faction=owner>=0?shown.Armies[owner].Info.Faction:CrownFaction.Empire;
                var spatialTemplate=catalog.Template(definition.TemplateId);
                var anchor=MapPoint(definition.Anchor,map);
                CrownWholeSettlementAppearance AppearanceFor(CrownSettlementModelCsvData whole)
                    =>layout?.Document.Find(faction,CrownWholeSettlementRules.State(whole.StageVisualIds),owner>=0,definition.TemplateId);
                void DrawModel(CrownSettlementModelCsvData whole)
                {
                    var appearance=AppearanceFor(whole);
                    if(layout!=null)drawing.Village.WholeAppearance(layout,spatialTemplate,appearance,anchor);
                    drawing.Village.WholeModel(ResourceApi.LoadSprite(appearance?.ModelSpriteKey??whole.ModelSpriteKey));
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
                if(observed==null)
                {
                    DrawModel(empty);
                    continue;
                }
                var intel=observed;
                var knowledge=drawing.BuildingIndex<intel.Settlements.Count && drawing.BuildingIndex<intel.BuildingOwners.Count &&
                    intel.BuildingOwners[drawing.BuildingIndex]!=-2?intel.Settlements[drawing.BuildingIndex]:null;
                var model=knowledge==null?empty:CrownSettlementModels.Known(definition,knowledge.Completed);
                if(presenting && knowledge!=null)
                {
                    // Turn-start rules have already committed construction. Keep its old model
                    // on screen until the completion at the end of this track takes over.
                    var events=component.PresentationEvents;
                    for(int i=events.Count-1;i>=component.PresentationIndex;i--)
                    {
                        var pending=events[i];
                        if(pending.Kind!=CrownSettlementPresentation.CompletedKind)break;
                        if(pending.Settlement?.BuildingId!=definition.Id || pending.Player!=owner ||
                            !SettlementEventVisible(pending,observer))continue;
                        if(model.Id==CrownSettlementModels.Snapshot(definition.SettlementTemplateId,pending.Settlement.After).Id)
                            model=CrownSettlementModels.Snapshot(definition.SettlementTemplateId,pending.Settlement.Before);
                        break;
                    }
                }
                DrawModel(model);
                // A queued choice keeps the existing compound visible. Construction
                // artwork starts only when the presentation event actually plays.
            }
        }

    }
}
