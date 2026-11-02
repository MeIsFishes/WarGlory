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
            public Vector2 GroundCell;
            public CrownVillageController Village;
            public CrownSettlementPartController Controller;
            public CrownSettlementPartController Site;
            public Vector2 SiteGroundCell;
            public readonly Dictionary<string,ConstructionEventCursor> BodyEvents=new();
            public readonly ConstructionEventCursor SmokeEvents=new(),MalletEvents=new();
        }
        private readonly List<SettlementDrawing> settlementDrawings=new();
        private readonly HashSet<CrownAnimationData> settlementClips=new();
        private readonly HashSet<CrownSettlementModelCsvData> settlementModels=new();
        private readonly HashSet<CrownSettlementTransitionCsvData> settlementTransitions=new();
        private readonly ConstructionAudioOutput settlementAudio=new();
        private FrameAnimationResourceScope settlementResources;
        private int settlementSoundRevision=-1,settlementSoundEvent=-1;

        private void ResetSettlementAudio(bool stop)
        {
            settlementAudio.Prune(stop);
            settlementSoundRevision=settlementSoundEvent=-1;
            foreach(var drawing in settlementDrawings)
            {
                foreach(var cursor in drawing.BodyEvents.Values)cursor.Reset();
                drawing.SmokeEvents.Reset();drawing.MalletEvents.Reset();
            }
        }

        private void UpdateSettlementAudio()
        {
            var state=component?.State;
            if(state==null || state.Phase!=CrownPhase.Presenting || component.PresentationIndex>=component.PresentationEvents.Count)
            {ResetSettlementAudio(state==null || component.PresentationWasSkipped);return;}
            if(component.PresentationBlocked){settlementAudio.Prune(true);return;}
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
                var faction=entry.Player>=0?source.State.Armies[entry.Player].Info.Faction:CrownFaction.Empire;
                var whole=CrownWholeSettlementRules.TransitionClip(CrownSettlementLayoutCsvData.Find(map.Id,definition.TemplateId),faction,transition);
                if(whole==null)return;
                if(whole.SettlementBody==null)
                {
                    if(!drawing.BodyEvents.TryGetValue(whole.ResourceKey,out var cursor))drawing.BodyEvents.Add(whole.ResourceKey,cursor=new ConstructionEventCursor());
                    RunConstructionEvents(whole,Mathf.Min(seconds,whole.Duration),false,cursor,entry,output);
                }
                else foreach(string id in transition.AnimationIds)
                {
                    var clip=CrownAnimationRules.Presentation(id);
                    RunConstructionEvents(clip,Mathf.Min(seconds,clip.Duration),false,drawing.BodyEvents[id],entry,output);
                }
                if(transition.Kind==ECrownSettlementTransitionKind.Build)
                {
                    float time=Mathf.Min(seconds,Mathf.Max(0,transition.Duration-.00001f));
                    RunConstructionEvents(CrownAnimationRules.Presentation("Upgrade-Smoke"),time,true,drawing.SmokeEvents,entry,output);
                    RunConstructionEvents(CrownAnimationRules.Presentation("Upgrade-Mallet"),time,true,drawing.MalletEvents,entry,output);
                }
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
                controller.Bind(m_View.UnitLayer,MapPoint(definition.Anchor,map));
                var site=m_View.SettlementParts.AddItem<CrownSettlementPartController>();
                site.Bind(m_View.UnitLayer,MapPoint(definition.Anchor,map));
                var drawing=new SettlementDrawing{BuildingIndex=village.BuildingIndex,Village=village.Controller,
                    GroundCell=new Vector2(definition.Anchor.X,definition.Anchor.Y),Controller=controller,Site=site,
                    SiteGroundCell=new Vector2(definition.Anchor.X,definition.Anchor.Y)};
                CrownSettlementResources.AddTemplate(template,settlementClips,settlementModels,settlementTransitions);
                foreach(var clip in settlementClips)drawing.BodyEvents[clip.Id]=new ConstructionEventCursor();
                settlementDrawings.Add(drawing);
            }
            if(component.State.Phase==CrownPhase.Presenting && component.PresentationTime>0 &&
                component.PresentationIndex<component.PresentationEvents.Count)
                AdvanceSettlementAudio(component,component.PresentationEvents[component.PresentationIndex],component.PresentationTime,null);
        }

        public async UniTask PrepareSettlementResourcesForStageLoad()
        {
            foreach(var drawing in unitDrawings.Values)await drawing.PrepareIdleAnimationAsync();
            CrownWholeSettlementRules.AddClips(settlementClips);
            settlementResources?.Dispose();settlementResources=await CrownSettlementResources.PrepareAsync(settlementClips);
            DrawSettlementParts();
            int draws=CrownSettlementRenderPreparation.Render((RectTransform)m_View.transform,settlementClips);
            draws+=CrownSettlementRenderPreparation.RenderWhole((RectTransform)m_View.transform,
                DataApi.GetData<CrownMapCatalogData>(),settlementModels,settlementTransitions);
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
                var definition=map.Buildings[drawing.BuildingIndex];drawing.Controller.Conceal();drawing.Site.Conceal();
                var activeTransition=animate && entry.Settlement.BuildingId==definition.Id?CrownSettlementTransitionCsvData.Require(definition,entry):null;
                var parent=activeTransition?.Kind==ECrownSettlementTransitionKind.Build?m_View.OverlayLayer:m_View.UnitLayer;
                if(drawing.Controller.DrawRoot.parent!=parent)
                {drawing.Controller.DrawRoot.SetParent(parent,false);staticDepthDirty=true;}
                var empty=CrownSettlementModels.Require(definition.SettlementTemplateId,Array.Empty<string>());
                var layout=CrownSettlementLayoutCsvData.Find(map.Id,definition.TemplateId);
                var observed=observer>=0&&observer<shown.Intel.Length?shown.Intel[observer]:null;
                int owner=observed!=null&&drawing.BuildingIndex<observed.BuildingOwners.Count?observed.BuildingOwners[drawing.BuildingIndex]:-2;
                var faction=owner>=0?shown.Armies[owner].Info.Faction:CrownFaction.Empire;
                Sprite Artwork(CrownSettlementModelCsvData whole)=>ResourceApi.LoadSprite(layout?.Document.Find(faction,CrownWholeSettlementRules.State(whole.StageVisualIds),owner>=0,definition.TemplateId)?.ModelSpriteKey??whole.ModelSpriteKey);
                void Appearance(CrownSettlementModelCsvData whole)
                {
                    if(layout!=null)drawing.Village.WholeAppearance(layout,catalog.Template(definition.TemplateId),layout.Document.Find(faction,CrownWholeSettlementRules.State(whole.StageVisualIds),owner>=0,definition.TemplateId),MapPoint(definition.Anchor,map));
                }
                if(observer<0 || observer>=shown.Intel.Length)
                {drawing.Village.WholeModel(Artwork(empty));Appearance(empty);continue;}
                if(animate && entry.Settlement.BuildingId==definition.Id)
                {
                    var transition=activeTransition;
                    var from=DataApi.GetData<CrownSettlementModelCsvData>(transition.FromModelId);
                    var to=DataApi.GetData<CrownSettlementModelCsvData>(transition.ToModelId);
                    float progress=transition.Duration<=0?1:Mathf.Clamp01(component.PresentationTime/transition.Duration);
                    var clip=CrownWholeSettlementRules.TransitionClip(layout,faction,transition);
                    Appearance(to);
                    if(clip==null||component.PresentationTime>=clip.Duration)drawing.Village.WholeModel(Artwork(to));
                    else if(clip.SettlementBody==null)
                        drawing.Village.WholeConstruction(Artwork(from),Artwork(to),clip,component.PresentationTime,
                            layout.Document.Find(faction,CrownWholeSettlementRules.State(to.StageVisualIds)).ConstructionRegion,
                            layout.Document.Find(faction,CrownWholeSettlementRules.State(to.StageVisualIds)).ConstructionFullFrame);
                    else
                    {
                        var foundation=DataApi.GetData<CrownSettlementModelCsvData>(clip.SettlementBody.BaseModelId);
                        drawing.Village.WholeTransition(Artwork(from),Artwork(to),clip,component.PresentationTime,Artwork(foundation),layout!=null);
                    }
                    PositionSettlementEffect(drawing,transition,map);
                    if(transition.Kind==ECrownSettlementTransitionKind.Cancel)
                    {
                        var site=CrownAnimationRules.Presentation(CrownSettlementPresentation.SiteDemolitionId);
                        drawing.Controller.Pose(site.Frames[site.FrameAt(component.PresentationTime)],transition.EffectSize*48,Sprite);
                    }
                    else if(progress<1)
                        drawing.Controller.Effects(component.PresentationTime,transition.EffectSize*48,Sprite,
                            transition.Kind==ECrownSettlementTransitionKind.Build,transition.Kind==ECrownSettlementTransitionKind.Build?1:1-progress);
                    if(transition.Kind==ECrownSettlementTransitionKind.Demolish && !string.IsNullOrEmpty(transition.ActionVisualId))
                    {
                        var sitePlacement=CrownSettlementTransitionCsvData.Planned(from,transition.ActionVisualId);
                        drawing.SiteGroundCell=PositionSettlementEffect(drawing.Village,drawing.Site,sitePlacement,map);
                        var site=CrownAnimationRules.Presentation(CrownSettlementPresentation.SiteDemolitionId);
                        drawing.Site.Pose(site.Frames[site.FrameAt(component.PresentationTime)],sitePlacement.EffectSize*48,Sprite);
                    }
                    continue;
                }
                var intel=shown.Intel[observer];
                var knowledge=drawing.BuildingIndex<intel.Settlements.Count && drawing.BuildingIndex<intel.BuildingOwners.Count &&
                    intel.BuildingOwners[drawing.BuildingIndex]!=-2?intel.Settlements[drawing.BuildingIndex]:null;
                var model=knowledge==null?empty:CrownSettlementModels.Known(definition,knowledge.Completed);
                drawing.Village.WholeModel(Artwork(model));Appearance(model);
                // A queued choice keeps the existing compound visible. Construction
                // artwork starts only when the presentation event actually plays.
            }
        }

        private void PositionSettlementEffect(SettlementDrawing drawing,CrownSettlementTransitionCsvData transition,CrownMapDefinition map)
            =>drawing.GroundCell=PositionSettlementEffect(drawing.Village,drawing.Controller,transition,map);

        private static Vector2 PositionSettlementEffect(CrownVillageController village,CrownSettlementPartController controller,
            CrownSettlementTransitionCsvData transition,CrownMapDefinition map)
        {
            var size=village.DrawRoot.sizeDelta;
            var point=village.DrawRoot.anchoredPosition+Vector2.Scale(transition.EffectPoint-new Vector2(.5f,.5f),size);
            controller.DrawRoot.anchoredPosition=point;
            return new Vector2(point.x/48+(map.Width-1)*.5f,(map.Height-1)*.5f-point.y/48);
        }

    }
}
