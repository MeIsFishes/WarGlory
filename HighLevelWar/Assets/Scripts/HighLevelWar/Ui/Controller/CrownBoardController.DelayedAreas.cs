using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;
namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private readonly Dictionary<(int id,bool burst),CrownAnimationCompanion> areaCompanions=new();
        private readonly HashSet<(int id,bool burst)> seenAreaCompanions=new();
        private readonly List<(CrownPropagationCell[] cells,CrownPresentationData.PropagatingCellStyle style,float start)> activeCellWaves=new();
        private readonly HashSet<CrownCell> revealingRituals=new();
        private readonly Dictionary<CrownCell,float> lastRitualEmission=new();
        private float surfaceClock;
        private const float SettlementFireLow=-13,SettlementFireBreached=-14;
        private readonly ScopedAudioOutput blastAudio=new();
        private void ClearAreaCompanions()
        {
            foreach(var companion in areaCompanions.Values)companion.CollectToPool();
            areaCompanions.Clear();seenAreaCompanions.Clear();activeCellWaves.Clear();lastRitualEmission.Clear();surfaceClock=0;
            blastAudio.Prune(true);
            if(!m_Destroying)HideUnusedAreaEffects(0);
        }
        private void StopAreaCompanion((int id,bool burst) key)
        {
            if(!areaCompanions.TryGetValue(key,out var old))return;
            areaCompanions.Remove(key);old.CollectToPool();
        }
        private CrownAnimationCompanion AreaCompanion(CrownDelayedAreaState area,CrownAnimationData animation,bool burst,bool injecting=false,
            IFrameAnimationAudioOptionsOutput audio=null)
        {
            if(animation==null || string.IsNullOrWhiteSpace(animation.CompanionTaskKey))return null;
            var key=(area.Id,burst);
            // Destruction precedes creation: an explosion must never share its original orb's scope.
            StopAreaCompanion((area.Id,!burst));
            seenAreaCompanions.Add(key);
            if(areaCompanions.TryGetValue(key,out var value) && !value.Matches(animation))
            {StopAreaCompanion(key);value=null;}
            if(value==null)
            {
                if(component.PresentationBlocked)return null;
                value=ObjectPool<CrownAnimationCompanion>.Alloc();
                try{value.Initialize(animation,audio);areaCompanions.Add(key,value);}
                catch{value.CollectToPool();throw;}
            }
            if(injecting && !component.PresentationBlocked)value.Interact(animation,((long)component.PresentationRevision<<32)|(uint)component.PresentationIndex);
            return value;
        }
        private CrownAnimationData AreaAnimation(CrownDelayedAreaState area)
        {
            return CrownDelayedAreaPresentation.Loop(area);
        }
        private void EndAreaCompanions()
        {
            var expired=SimplePool<List<(int id,bool burst)>>.Alloc();expired.Clear();
            try
            {
                foreach(var key in areaCompanions.Keys)if(!seenAreaCompanions.Contains(key))expired.Add(key);
                foreach(var key in expired)StopAreaCompanion(key);
            }
            finally{expired.Clear();expired.CollectToPool();}
        }
        private CrownAreaEffectController AreaItem(int index)
        {
            if(index>=m_View.AreaEffects.ItemWrapper.Count)m_View.AreaEffects.AddItem<CrownAreaEffectController>();
            var item=m_View.AreaEffects.GetItem<CrownAreaEffectController>(index);item.Show();return item;
        }
        private void RenderDelayedAreas()
        {
            if(component?.State==null || component.State.Phase==CrownPhase.Finished){ClearAreaCompanions();return;}
            seenAreaCompanions.Clear();
            var state=component.VisualSnapshot?component.VisualKnowledge.State:component.State;var map=CrownBoardRules.Map(state);
            int observer=CrownObserver.Player(component.State),count=0;
            CrownBattleEvent? current=!component.TurnBannerPending && component.State.Phase==CrownPhase.Presenting && component.PresentationIndex<component.PresentationEvents.Count?component.PresentationEvents[component.PresentationIndex]:null;
            var concurrent=current.HasValue?CrownDelayedAreaPresentation.ConcurrentInjection(component,current.Value):null;
            bool castingInjection=concurrent.HasValue && current.Value.Kind=="技能动画";
            if(castingInjection)current=concurrent;
            foreach(var area in state.DelayedAreas)
                if(CrownBoardRules.CellVisible(state,observer,area.Cell) && !(current.HasValue && current.Value.Area?.Id==area.Id))
                {
                    AreaCompanion(area,AreaAnimation(area),false);
                    AreaItem(count++).Orb(area,MapPoint(area.Cell,map),Time.unscaledTime);
                }
            if(current.HasValue && current.Value.Area!=null)
            {
                var e=current.Value;var area=e.Area;
                bool injecting=e.Kind=="区域注入" && (!concurrent.HasValue || castingInjection);
                float duration=injecting?CrownDelayedAreaPresentation.Injection(area).Duration:CrownPresentation.Duration(component,e);
                float progress=duration>0?Mathf.Clamp01(component.PresentationTime/duration):1;
                if(e.Kind=="区域爆炸")
                {
                    var style=component.Animations.AreaBurst(component,e);
                    float burstTime=component.PresentationTime-CrownDelayedAreaPresentation.CameraSeconds(component);
                    bool visible=e.KnowledgeCaptured?(e.CellMask&(1<<observer))!=0:CrownBoardRules.CellVisible(state,observer,area.Cell);
                    bool ready=component.Animations.PrepareCurrent(component,e);
                    if(visible && (burstTime<0 || !ready))
                    {
                        AreaCompanion(area,AreaAnimation(area),false);
                        AreaItem(count++).Orb(area,MapPoint(area.Cell,map),Time.unscaledTime);
                    }
                    else if(ready && visible && style.UsesChaosOrb && burstTime<style.Duration)
                    {
                        StopAreaCompanion((area.Id,false));
                        if(burstTime>=CrownDelayedAreaPresentation.ChaosRelease)
                        {
                            var companion=AreaCompanion(area,style.Overlay.Animation,true,audio:chaosBurstAudio);
                            if(burstTime>=CrownDelayedAreaPresentation.ChaosFirstLanding && !component.PresentationBlocked)
                                companion?.Impact("Crown_ChaosOrb_Land",new AudioPlayOptions
                                {
                                    Volume=.58f,Pitch=1,Priority=128,GroupKey="CrownEffects",
                                });
                        }
                        RenderChaosBurst(area,map,burstTime,ref count);
                    }
                    else if(ready && visible && !style.UsesChaosOrb && style.Overlay.Sample(burstTime,out _))
                    {
                        AreaCompanion(area,style.Overlay.Animation,true);
                        AreaItem(count++).Burst(style.Overlay,MapPoint(area.Cell,map),burstTime,area);
                    }
                }
                else if(CrownBoardRules.CellVisible(state,observer,area.Cell))
                {
                    bool ready=!injecting || component.Animations.PrepareCurrent(component,component.PresentationEvents[component.PresentationIndex]);
                    AreaCompanion(area,AreaAnimation(area),false,injecting && ready);
                    if(injecting && CrownDelayedAreaPresentation.IsChaosOrb(area))
                        AreaItem(count++).ChaosFusion(area,MapPoint(area.Cell,map),component.PresentationTime,duration);
                    else if(injecting)
                    {
                        // The stream reaches the receiver after its first three of twelve frames.
                        // Keep the captured previous stage until contact, then fade out before fading in.
                        float oldOpacity=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,.625f,progress));
                        float newOpacity=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.625f,1,progress));
                        var position=MapPoint(area.Cell,map);
                        AreaItem(count++).Orb(area,position,component.PresentationTime,opacity:oldOpacity,injections:Math.Max(0,area.Injections-1));
                        AreaItem(count++).Orb(area,position,component.PresentationTime,opacity:newOpacity);
                    }
                    else AreaItem(count++).Orb(area,MapPoint(area.Cell,map),Time.unscaledTime,progress);
                    if(injecting && ready)
                    {
                        var energy=CrownDelayedAreaPresentation.Injection(area);
                        if(energy.Sample(component.PresentationTime,out _))
                            AreaItem(count++).Inject(energy,MapPoint(area.Cell,map),component.PresentationTime);
                    }
                }
            }
            if(!component.PresentationBlocked)surfaceClock+=Mathf.Clamp(Time.unscaledDeltaTime,0,.1f);
            revealingRituals.Clear();
            RenderCombatSurfaces(state,map,observer,ref count);
            for(int i=0;i<state.Buildings.Count;i++)
            {
                var order=state.Buildings[i];
                if(order.Order!=CrownOrderKind.Ritual)continue;
                var home=map.Buildings[i];
                if(revealingRituals.Contains(home.Anchor) || !CrownBoardRules.CellVisible(state,observer,home.Anchor))continue;
                DrawRitualRing(map,home.Anchor,surfaceClock,1,ref count);
            }

            RenderSpellStatuses(ref count);
            RenderCellWaves(map,observer,ref count);
            RenderChannelLinks(state,map,observer,ref count);
            RenderSettlementDefenseFires(state,map,observer,ref count);
            HideUnusedAreaEffects(count);
            EndAreaCompanions();
        }

        private void HideUnusedAreaEffects(int count)
        {
            for(int i=count;i<m_View.AreaEffects.ItemWrapper.Count;i++)m_View.AreaEffects.GetItem<CrownAreaEffectController>(i).Hide();
        }

        internal static int DefenseFireStage(CrownSettlementKnowledge defense)
        {
            if(defense is not { MaxDefense: >0 })return 0;
            if(defense.Defense<=0)return 2;
            return defense.Defense*2L<defense.MaxDefense?1:0;
        }

        private void RenderSettlementDefenseFires(CrownBattleState state,CrownMapDefinition map,int observer,ref int count)
        {
            var knowledge=state.Intel[observer].Settlements;
            foreach(var drawing in villageDrawings)
            {
                int index=drawing.BuildingIndex;
                if(index>=knowledge.Count)continue;
                int stage=DefenseFireStage(knowledge[index]);
                if(stage==0)continue;
                var site=map.Buildings[index];
                if(!IsVisibleSettlement(state,observer,site) ||
                    !drawing.Controller.TryGetDefenseFireModel(out var sprite,out var uv,out float facing))continue;

                var material=CrownUnitController.ElementalSurface;
                if(material==null || !material.shader.isSupported)return;
                var rect=drawing.Controller.DrawingRect;
                if(rect.width<=0 || rect.height<=0)continue;
                float seed=site.Anchor.Y*map.Width+site.Anchor.X;
                var texture=sprite.texture;
                float mode=stage==2?SettlementFireBreached:SettlementFireLow;
                AreaItem(count++).Surface(material,rect.center,rect.size,0,
                    new Vector4(mode,surfaceClock,seed,facing),spellLayout:uv,
                    spellScale:new Vector2(texture.width,texture.height),
                    spellFrame:sprite,sortOrder:drawing.DrawOrder+1);
            }
        }

        private static bool IsVisibleSettlement(CrownBattleState state,int observer,CrownBuildingDefinition site)
        {
            if(CrownBoardRules.CellVisible(state,observer,site.Anchor))return true;
            foreach(var cell in site.Members)
                if(CrownBoardRules.CellVisible(state,observer,cell))return true;
            return false;
        }

        private Material ritualRing,roarRefraction,dewHealingSurface;
        private Material RitualMaterial(ref Material cached,string name)
        {
            if(cached==null)cached=Array.Find(ResourceApi.LoadNativeMaterials("Crown/Art/Effects/NorthernRitual"),m=>m.name==name)
                ??throw new InvalidOperationException("Missing northern ritual material: "+name);
            return cached;
        }
        private void DrawRitualRing(CrownMapDefinition map,CrownCell anchor,float seconds,float opacity,ref int count,float interruption=-1)
        {
            if(interruption<0)lastRitualEmission[anchor]=seconds;
            // Keep the seal at the same ground point with extra room above the roof.
            var center=MapPoint(anchor,map)+new Vector2(24,-24+19.2f);
            int order=CrownSpriteOrder.Cell(anchor.X,anchor.Y,map.Width);
            var material=RitualMaterial(ref ritualRing,"Crown_RitualRing");
            for(int face=0;face<2;face++)
                AreaItem(count++).Surface(material,center,new Vector2(96,134.4f),0,new Vector4(seconds,face,opacity,interruption),
                    sortOrder:face==0?CrownSpriteOrder.Ground:order+1);
        }
        private void RenderMythicEntrance(CrownMapDefinition map,int observer,CrownBattleEvent entry,ref int count)
        {
            if((entry.ObserverMask&(1<<observer))==0)return;
            var row=DataApi.GetData<CrownMythicRitualCsvData>(entry.SubjectId);
            if(row==null)return;
            var actor=component.VisualUnits.Find(u=>u.Id==entry.Actor);
            if(actor==null || !component.VisualVisible[observer].Contains(actor.Id))return;
            var clip=CrownAnimationRules.SummonEntrance(component,entry,actor);
            if(clip==null || clip.Frames.Length<2)return;
            float seconds=component.PresentationTime;
            var home=new CrownCell(entry.Cell.X,entry.Cell.Y-1);
            revealingRituals.Add(home);
            DrawRitualRing(map,home,surfaceClock,1-Mathf.SmoothStep(0,1,seconds/clip.Duration),ref count);
            if(clip.FrameAt(seconds)!=1)return;
            var pose=clip.Frames[1];
            var model=DataApi.GetData<CrownPresentationData>().Find(CrownBoardRules.UnitData(actor).VisualId);
            bool left=model.ResolveFacing(CrownPresentation.FacesLeft(component,actor.Id));
            var uv=row.RoarMouthUv-Vector2.one*.5f;
            if(left)uv.x=-uv.x;
            var mouth=UnitPoint(actor,map)+model.RegisteredCenter(pose.Offset,left)+uv*(model.MapSize*pose.Scale);
            float age=seconds-clip.PlaybackSequence.TimeAt(1);
            AreaItem(count++).Surface(RitualMaterial(ref roarRefraction,"Crown_RoarRefraction"),mouth,
                Vector2.one*204.8f,0,new Vector4(age,left?-1:1,0,0));
        }

        private void RenderCombatSurfaces(CrownBattleState state,CrownMapDefinition map,int observer,ref int count)
        {
            if(component.TurnBannerPending || component.State.Phase!=CrownPhase.Presenting)return;
            var selected=component.CurrentPresentation;
            try
            {
                if(component.Presentations.Count==0)
                {
                    RenderChainBlast(state,map,observer,ref count);
                    RenderEventSurfaces(state,map,observer,ref count);
                    return;
                }
                foreach(var track in component.Presentations)
                    if(track.Started && CrownActionScheduling.CanPresent(component,track))
                    {
                        component.CurrentPresentation=track;
                        RenderChainBlast(state,map,observer,ref count);
                        RenderEventSurfaces(state,map,observer,ref count);
                    }
            }
            finally{component.CurrentPresentation=selected;}
        }

        private void RenderEventSurfaces(CrownBattleState state,CrownMapDefinition map,int observer,ref int count)
        {
            int index=component.PresentationIndex;
            if(index>=component.PresentationEvents.Count)return;
            var hit=component.PresentationEvents[index];
            if(!string.IsNullOrEmpty(hit.DewHealingStyleId))
            {
                RenderDewHealing(hit,observer,ref count);
                return;
            }
            if(hit.Kind==CrownMythicRitualRules.InterruptedKind)
            {
                revealingRituals.Add(hit.Cell);
                if((hit.ObserverMask&(1<<observer))!=0)
                {
                    if(!lastRitualEmission.TryGetValue(hit.Cell,out float frozen))
                        lastRitualEmission[hit.Cell]=frozen=surfaceClock;
                    DrawRitualRing(map,hit.Cell,frozen,1,ref count,component.PresentationTime);
                }
                return;
            }
            if(hit.Kind=="召唤" && hit.Spawn!=null && !string.IsNullOrEmpty(hit.SubjectId))
                RenderMythicEntrance(map,observer,hit,ref count);
            if(hit.SpellEventCount>0 && hit.SpellEffect==ECrownSpellEffect.ForestFire)
            {
                var style=DataApi.GetData<CrownPresentationData>().PropagationStyle(hit.PropagationSkillId);
                DrawCellWave(hit.PropagationCells,style,component.PresentationTime,hit.ActionDuration,map,observer,ref count);
                return;
            }
            if(hit.SpellEventCount>0){RenderSpellSurfaces(hit,state,map,observer,ref count);return;}
            RenderFireblastCells(hit,component.PresentationTime-CrownPresentation.ImpactAt(component,hit),state,map,observer,ref count);
        }

        private void RenderDewHealing(CrownBattleEvent hit,int observer,ref int count)
        {
            if(!component.VisualVisible[observer].Contains(hit.Target))return;
            var drawing=UnitDrawing(hit.Target);
            if(drawing==null || !drawing.DewAnchors(out var head,out var foot))return;
            float elapsed=component.PresentationTime;
            float contact=CrownPresentation.ImpactAt(component,hit),age=elapsed-contact;
            if(age>=CrownPresentation.DewSurfaceSeconds)return;
            dewHealingSurface??=Array.Find(ResourceApi.LoadNativeMaterials("Crown/Art/Effects/Nectar"),m=>m.name=="Crown_NectarSurface")
                ??throw new InvalidOperationException("Missing Crown_NectarSurface material");
            float height=Mathf.Max(12,head.y-foot.y);
            // The approved preview puts the center just above the sole, with a flattened ground ellipse.
            var ground=foot+Vector2.up*(.012f*height);
            if(age<0)
            {
                float fall=Mathf.InverseLerp(.30f,contact,elapsed);
                var release=head+Vector2.up*(.24f*height);
                var center=Vector2.Lerp(release,ground+Vector2.up*(.042f*height),Mathf.Pow(fall,1.88f));
                AreaItem(count++).Surface(dewHealingSurface,center,new Vector2(.135f,.245f)*height,0,
                    new Vector4(0,Mathf.Clamp01(elapsed/.25f),fall,0));
                return;
            }
            var size=new Vector2(.90f,.297f)*height;
            AreaItem(count++).Surface(dewHealingSurface,ground,size,0,new Vector4(1,age,0,0),ground:true);
            if(age<1.12f)AreaItem(count++).Surface(dewHealingSurface,ground,size,0,new Vector4(2,age,0,0));
        }
        private void RenderFireblastCells(CrownBattleEvent hit,float elapsed,CrownBattleState state,CrownMapDefinition map,int observer,ref int count)
        {
            if(!CrownPresentation.IsCenteredFireblast(hit) ||
                (hit.KnowledgeCaptured && (hit.ObserverMask&(1<<observer))==0))return;
            if(elapsed<0 || elapsed>=CrownPresentation.FireblastEffectSeconds)return;
            var target=component.VisualUnits.Find(unit=>unit.Id==hit.Target);
            var material=CrownUnitController.ElementalSurface;
            if(target==null || material==null)return;
            var footprint=CrownBoardRules.Footprint(target,hit.Cell);
            for(int i=0;i<footprint.Width*footprint.Height;i++)
            {
                var cell=footprint.CellAt(i);
                if(!CrownBoardRules.CellVisible(state,observer,cell))continue;
                AreaItem(count++).Surface(material,MapPoint(cell,map),Vector2.one*48,0,
                    new Vector4(1+elapsed/CrownPresentation.FireblastEffectSeconds,footprint.Center.x-cell.X,
                        cell.Y-footprint.Center.y,CrownPreferences.Current.Flash),ground:true);
            }
        }

        private static bool SpellActorVisible(CrownBattleEvent beat,int observer)
            =>!beat.KnowledgeCaptured || (beat.ActorMask&(1<<observer))!=0;
        private static bool SpellTargetVisible(CrownBattleEvent beat,int observer)
            =>!beat.KnowledgeCaptured || (beat.TargetMask&(1<<observer))!=0;
        private bool SpellFacingLeft(CrownBattleEvent beat,CrownUnitState actor,CrownMapDefinition map,int observer)
        {
            var target=SpellTargetVisible(beat,observer)?component.VisualUnits.Find(unit=>unit.Id==beat.Target):null;
            if(target==null || target==actor)return beat.ActorFacingLeft;
            if(beat.SpellEffect==ECrownSpellEffect.FrostWard)return beat.ActorFacingLeft;
            float delta=UnitPoint(target,map,beat.Cell).x-UnitPoint(actor,map).x;
            return Mathf.Approximately(delta,0)?beat.ActorFacingLeft:delta<0;
        }

        private void DrawSpellBeats(CrownBattleEvent first,CrownMapDefinition map,int observer)
        {
            float seconds=component.PresentationTime;
            int start=component.PresentationIndex,end=CrownPresentation.SpellEnd(component,first);
            var actor=component.VisualUnits.Find(unit=>unit.Id==first.Actor);
            var casting=SpellActorVisible(first,observer)?UnitDrawing(first.Actor):null;
            var art=DataApi.GetData<CrownPresentationData>();
            var latest=default(CrownBattleEvent);
            var previous=default(CrownBattleEvent);
            var feedback=default(CrownBattleEvent);
            float feedbackAge=0;
            // Visit hits in reverse order so the latest hit owns each victim's pose.
            for(int i=end-1;i>=start;)
            {
                int resultEnd=i+1;
                while(i>start && component.PresentationEvents[i].SpellBeat==0)i--;
                var beat=component.PresentationEvents[i];
                float age=seconds-CrownPresentation.SpellBeatStart(beat);
                float hitAge=seconds-CrownPresentation.SpellImpact(beat);
                bool seesActor=SpellActorVisible(beat,observer),seesTarget=SpellTargetVisible(beat,observer);
                uint cue=1u<<(beat.SpellBeat-1);
                bool frost=beat.SpellEffect is ECrownSpellEffect.FrostNova or ECrownSpellEffect.Frostfall;
                bool ward=beat.SpellEffect==ECrownSpellEffect.FrostWard;
                if(ward && beat.SpellBeat==1 && age>=TaskOnceCrownSkillAreaBarrier.WardRelease && !component.PresentationBlocked && (seesActor || seesTarget) && (CombatCursor.SpellReleaseCues&1)==0)
                {CombatCursor.SpellReleaseCues|=1;PlayAnimationAudio("Crown_Sophia_Ward",1);}
                if(beat.SpellEffect!=ECrownSpellEffect.ForestFire && age>=0 && casting!=null && seesActor && (!(ward || frost) || beat.SpellBeat==1))
                {
                    if(latest.SpellBeat==0)latest=beat;
                    else if(previous.SpellBeat==0)previous=beat;
                }
                if(beat.SpellEffect!=ECrownSpellEffect.ForestFire && !ward && (frost?hitAge>=0:age>=CrownPresentation.SpellRelease) && !component.PresentationBlocked &&
                    (seesActor || seesTarget && beat.SpellEffect!=ECrownSpellEffect.Ignite || frost && (beat.CellMask&(1<<observer))!=0) &&
                    (CombatCursor.SpellReleaseCues&cue)==0)
                {
                    CombatCursor.SpellReleaseCues|=cue;
                    if(frost)PlayAnimationAudio(DataApi.GetData<CrownAttackCsvData>(beat.AttackId).ReactionAudioKey,1);
                    if(beat.SpellEffect==ECrownSpellEffect.Ignite)PlayAnimationAudio("Crown_Sfx_BombReleaseHeavy",.72f);
                    if(beat.SpellEffect==ECrownSpellEffect.Bloodlust)PlayAnimationAudio("Crown_Priest_HolyBurst",.60f);
                }
                if(hitAge>=0)
                    for(int j=resultEnd-1;j>i;j--)
                    {
                        var result=component.PresentationEvents[j];
                        if(result.KnowledgeCaptured && (result.ObserverMask&(1<<observer))==0)continue;
                        if(CrownPresentation.IsCenteredFireblast(result) && result.HpLoss+result.ShieldLoss+result.TemporaryShieldLoss>0 &&
                            !component.PresentationBlocked && CombatCursor.ElementalSoundHits.Add((result.Target,beat.SpellBeat)))
                        {
                            var options=AudioPlayOptions.Default;
                            options.GroupKey="Combat";
                            PlayElementalImpact(CrownHitType.FireLight,options);
                        }
                        if(result.Target==first.Actor && (result.Kind is "治疗" or "区域治疗") && feedback.Kind==null && hitAge<CrownPresentation.FeedbackSeconds)
                        {feedback=result;feedbackAge=hitAge;continue;}
                        if(!CrownPresentation.IsDamage(result) && result.Kind is not ("治疗" or "区域治疗"))continue;
                        var target=component.VisualUnits.Find(unit=>unit.Id==result.Target);
                        if(target==null || UnitDrawing(target.Id)==null || !animatedTargets.Add(target.Id))continue;
                        result.StrikeIndex=beat.SpellBeat;
                        if(frost)result.HitPresentation|=CrownHitPresentationOptions.MuteSound;
                        int frame=-1;
                        DrawEventTarget(result,actor,target,hitAge,0,
                            Mathf.Clamp01(hitAge/CrownPresentation.FeedbackSeconds),art,map,ref frame);
                    }
                i--;
            }
            if(casting==null || actor==null || latest.SpellBeat==0)return;
            animatedActor=actor.Id;
            casting.Animate(Vector2.zero,1,feedback.Kind==null?"":"+"+(-feedback.HpLoss),
                Mathf.Clamp01(feedbackAge/CrownPresentation.FeedbackSeconds));
            var clip=component.Animations.Event(component,latest.SubjectId,CrownBoardRules.UnitData(actor).VisualId,latest);
            var pose=clip.Frames[0];
            var sprite=Sprite(pose.SpriteKey);
            if(sprite==null)return;
            var style=CrownPresentation.Style(component,clip,latest,actor,null);
            if(style.Echo.Enabled && latest.SpellEffect is not (ECrownSpellEffect.FrostNova or ECrownSpellEffect.Frostfall))
            {
                style.Echo.Duration=clip.Duration;
                style.Echo.FromAlpha*=.48f;
            }
            float poseAge=seconds-CrownPresentation.SpellBeatStart(latest);
            if(poseAge<(latest.SpellEffect==ECrownSpellEffect.Frostfall?pose.Seconds:clip.Duration))
            {
                casting.Pose(sprite,pose,SpellFacingLeft(latest,actor,map,observer));
                if(latest.SpellEffect!=ECrownSpellEffect.Frostfall)casting.Present(style,poseAge,actor,null);
            }
            else casting.ClearPoseEcho();
            if(previous.SpellBeat>0)
                casting.ShowPreviousSpellEcho(sprite,pose,SpellFacingLeft(previous,actor,map,observer),style.Echo,seconds-CrownPresentation.SpellBeatStart(previous));
        }

        private void RenderSpellSurfaces(CrownBattleEvent first,CrownBattleState state,CrownMapDefinition map,int observer,ref int count)
        {
            var material=CrownUnitController.ElementalSurface;
            if(material==null)return;
            float hitAge=-1;
            for(int i=component.PresentationIndex,end=CrownPresentation.SpellEnd(component,first);i<end;i++)
            {
                var beat=component.PresentationEvents[i];
                if(beat.SpellBeat==0)
                {
                    if(CrownPresentation.IsCenteredFireblast(beat))RenderFireblastCells(beat,hitAge,state,map,observer,ref count);
                    continue;
                }
                hitAge=component.PresentationTime-CrownPresentation.SpellImpact(beat);
                if(beat.SpellEffect==ECrownSpellEffect.FrostWard)
                {
                    RenderFrostWard(beat,state,map,observer,material,hitAge,ref count);
                    continue;
                }
                if(beat.SpellEffect is ECrownSpellEffect.FrostNova or ECrownSpellEffect.Frostfall)
                {
                    if(!beat.KnowledgeCaptured || (beat.CellMask&(1<<observer))!=0)
                        RenderFrostSpell(beat,map,material,hitAge,ref count);
                    if(beat.SpellEffect==ECrownSpellEffect.Frostfall && beat.SpellBeat==1 && SpellActorVisible(beat,observer))
                        RenderFrostStaff(beat,map,observer,material,ref count);
                    continue;
                }
                if(!SpellTargetVisible(beat,observer))continue;
                var target=component.VisualUnits.Find(unit=>unit.Id==beat.Target);
                var drawing=UnitDrawing(beat.Target);
                if(target==null || drawing==null)continue;
                float flash=Mathf.Lerp(.3f,1,CrownPreferences.Current.Flash);
                if(beat.SpellEffect==ECrownSpellEffect.Bloodlust && hitAge>=0 && hitAge<CrownPresentation.BloodlustEffectSeconds)
                {
                    var footprint=CrownBoardRules.Footprint(target,beat.Cell);
                    var size=new Vector2(footprint.Width,footprint.Height)*48;
                    var rise=Mathf.Sqrt(size.x*size.y)*.82f;
                    float depth=size.y*.145f, height=rise+depth*2+3;
                    var anchor=UnitPoint(target,map,beat.Cell)+Vector2.down*(48*((footprint.Height-1)*.5f+.425f));
                    AreaItem(count++).Surface(material,anchor+Vector2.up*(height*.5f),new Vector2(size.x*1.28f,height),0,
                        new Vector4(-1,hitAge/CrownPresentation.BloodlustEffectSeconds,depth/height,flash));
                }
                if(beat.SpellEffect!=ECrownSpellEffect.Ignite || !SpellActorVisible(beat,observer) ||
                    hitAge>=0 || hitAge<-(CrownPresentation.IgniteFlight+.15f))continue;
                var caster=UnitDrawing(beat.Actor);
                var source=component.VisualUnits.Find(unit=>unit.Id==beat.Actor);
                if(caster==null || source==null || !drawing.HasDrawnUnit)continue;
                var clip=component.Animations.Event(component,beat.SubjectId,CrownBoardRules.UnitData(source).VisualId,beat);
                var pose=clip.Frames[0];
                var sprite=Sprite(pose.SpriteKey);
                if(sprite==null)continue;
                bool left=SpellFacingLeft(beat,source,map,observer);
                var origin=caster.SpellReleasePoint(sprite,pose,left);
                var contact=drawing.SpellGeometryCenter;
                float progress=1+hitAge/CrownPresentation.IgniteFlight;
                if(progress<0)
                {
                    float charge=Mathf.Clamp01(1+progress*CrownPresentation.IgniteFlight/.15f);
                    AreaItem(count++).Surface(material,origin,Vector2.one*30,0,new Vector4(-2,charge,0,flash));
                    continue;
                }
                var min=Vector2.Min(origin,contact)-Vector2.one*19;
                var max=Vector2.Max(origin,contact)+new Vector2(19,67);
                var span=max-min;
                var from=new Vector2((origin.x-min.x)/span.x,(origin.y-min.y)/span.y);
                var to=new Vector2((contact.x-min.x)/span.x,(contact.y-min.y)/span.y);
                AreaItem(count++).Surface(material,(min+max)*.5f,span,0,new Vector4(-3,progress,48/span.y,flash),
                    spellLayout:new Vector4(from.x,from.y,to.x,to.y),spellScale:span);
            }
        }

        private void RenderFrostSpell(CrownBattleEvent beat,CrownMapDefinition map,Material material,float hitAge,ref int count)
        {
            var center=MapPoint(beat.Cell,map);
            if(beat.SpellEffect==ECrownSpellEffect.FrostNova)
            {
                if(hitAge>=0 && hitAge<1)
                    AreaItem(count++).Surface(material,center,Vector2.one*(96*(beat.FrostWidth==3?1.9f:1.45f)),0,new Vector4(-6,hitAge,0,0));
                return;
            }
            const float flight=1f/3;
            if(hitAge < -flight)return;
            float width=beat.FrostWidth,height=beat.FrostHeight,scale=Mathf.Sqrt(width*height);
            var cursor=FindCombatEffects(component.CurrentPresentation)?.Playback??CombatCursor;
            if(!cursor.FrostGround.HasValue)
            {
                var drawing=UnitDrawing(beat.Target);
                cursor.FrostGround=drawing!=null && drawing.HasDrawnUnit
                    ?drawing.SpellFootPoint():center+new Vector2((width-1)*24,-20);
            }
            var feet=cursor.FrostGround.Value;
            feet.x-=beat.FrostAngle/48f*5.52f*width;
            float shape=(beat.FrostVariation&255)/255f,facet=(beat.FrostVariation>>8)/255f;
            float length=38*scale*Mathf.Lerp(.82f,1.18f,shape);
            float angle=beat.FrostAngle*Mathf.Deg2Rad;
            var axis=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
            float progress=Mathf.Clamp01(1+hitAge/flight);
            float penetration=.065f*Mathf.Clamp01(hitAge/.05f);
            var tip=feet+axis*(96*(1-progress*progress)-length*penetration);
            AreaItem(count++).Surface(material,tip+axis*(length*.5f),new Vector2(length*.21f,length),-beat.FrostAngle,new Vector4(-7,penetration,shape,facet));
            if(hitAge>=0)
                AreaItem(count++).Surface(material,feet+Vector2.up*(5*scale),new Vector2(43,30)*scale,0,new Vector4(-8,hitAge,shape,facet));
        }

        private void RenderFrostWard(CrownBattleEvent beat,CrownBattleState state,CrownMapDefinition map,int observer,
            Material material,float hitAge,ref int count)
        {
            var recipient=UnitDrawing(beat.Target);
            if(hitAge>=0 && hitAge<.58f && SpellTargetVisible(beat,observer) && recipient!=null &&
                recipient.SpellBodySurface(out var frame,out var rect,out bool mirrored))
                AreaItem(count++).Surface(material,rect.center,rect.size,0,new Vector4(-11,hitAge/.58f,mirrored?-1:1,0),spellFrame:frame);
            if(beat.SpellBeat!=1)return;
            var actor=component.VisualUnits.Find(unit=>unit.Id==beat.Actor);
            if(actor==null)return;
            float time=component.PresentationTime;
            if(time<TaskOnceCrownSkillAreaBarrier.WardRelease || time>=1)return;
            if(time<TaskOnceCrownSkillAreaBarrier.WardSettle)
            {
                var caster=UnitDrawing(beat.Actor);
                if(caster==null || !SpellActorVisible(beat,observer))return;
                var clip=component.Animations.Event(component,beat.SubjectId,CrownBoardRules.UnitData(actor).VisualId,beat);
                var pose=clip.Frames[0];
                var sprite=Sprite(pose.SpriteKey);
                if(sprite==null)return;
                var tip=clip.SpellFocusPoint;
                var center=caster.SpellFramePoint(sprite,pose,beat.ActorFacingLeft,tip);
                AreaItem(count++).Surface(material,center,Vector2.one*30.72f,0,new Vector4(-12,
                    Mathf.InverseLerp(TaskOnceCrownSkillAreaBarrier.WardRelease,TaskOnceCrownSkillAreaBarrier.WardSettle,time),0,0));
                return;
            }
            float phase=(time-TaskOnceCrownSkillAreaBarrier.WardSettle)/TaskOnceCrownSkillAreaBarrier.WardExpand;
            int radius=beat.FrostWidth;
            var axes=TaskOnceCrownSkillAreaBarrier.WardAxes(map,actor.Cell,radius,phase);
            for(int dy=-radius;dy<=radius;dy++)
                for(int dx=-radius+Mathf.Abs(dy);dx<=radius-Mathf.Abs(dy);dx++)
                {
                    var cell=new CrownCell(actor.Cell.X+dx,actor.Cell.Y+dy);
                    if(cell.X<0 || cell.Y<0 || cell.X>=map.Width || cell.Y>=map.Height || !CrownBoardRules.CellVisible(state,observer,cell))continue;
                    AreaItem(count++).Surface(material,MapPoint(cell,map),Vector2.one*48,0,new Vector4(-10,phase,0,0),ground:true,
                        spellLayout:new Vector4(dx/axes.x,-dy/axes.y,.5f/axes.x,.5f/axes.y),spellScale:Vector2.one);
                }
        }

        private void RenderFrostStaff(CrownBattleEvent beat,CrownMapDefinition map,int observer,Material material,ref int count)
        {
            var actor=component.VisualUnits.Find(unit=>unit.Id==beat.Actor);
            var caster=UnitDrawing(beat.Actor);
            if(actor==null || caster==null)return;
            var clip=component.Animations.Event(component,beat.SubjectId,CrownBoardRules.UnitData(actor).VisualId,beat);
            float phase=component.PresentationTime/clip.Frames[0].Seconds;
            if(phase>=1)return;
            var pose=clip.Frames[0];
            var sprite=Sprite(pose.SpriteKey);
            if(sprite==null)return;
            var tip=clip.SpellFocusPoint;
            bool left=SpellFacingLeft(beat,actor,map,observer);
            var origin=caster.SpellFramePoint(sprite,pose,left,tip);
            var axis=caster.SpellFramePoint(sprite,pose,left,tip+Vector2.right)-origin;
            AreaItem(count++).Surface(material,origin,Vector2.one*axis.magnitude,0,new Vector4(-9,phase,left?-1:1,0));
        }

        private void RenderSpellStatuses(ref int count)
        {
            foreach(var pair in drawnUnits)
            {
                var drawing=UnitDrawing(pair.Key);
                if(drawing==null || !drawing.HasDrawnUnit)continue;
                drawing.SetBurningSurface(pair.Value.Hp>0 && CrownBuffRules.IsBurning(pair.Value),surfaceClock);
                // The visual snapshot gates onset. The actual status also gates turn-end expiry,
                // which may occur during an exclusive presentation with no event for this unit.
                actualUnits.TryGetValue(pair.Key,out var actual);
                drawing.SetFrozenSurface(pair.Value.Hp>0 && CrownBuffRules.IsFrozen(pair.Value) &&
                    CrownBuffRules.IsFrozen(actual),surfaceClock);
                bool stunned=pair.Value.Hp>0 && CrownBuffRules.IsStunned(pair.Value) && CrownBuffRules.IsStunned(actual);
                if(drawing.StunSurface(stunned,surfaceClock,
                    out var frame,out var rect,out var parameters,out var head))
                    AreaItem(count++).Surface(CrownUnitController.ElementalSurface,rect.center,rect.size,0,parameters,
                        spellLayout:head,spellFrame:frame);
            }
        }

        private void RenderChainBlast(CrownBattleState state,CrownMapDefinition map,int observer,ref int count)
        {
            int index=component.PresentationIndex;
            if(index>=component.PresentationEvents.Count)return;
            var entry=component.PresentationEvents[index];
            if(!entry.ChainBlast || entry.KnowledgeCaptured && (entry.ObserverMask&(1<<observer))==0)return;
            float elapsed=component.PresentationTime-CrownPresentation.ImpactAt(component,entry);
            if(elapsed<0)return;
            var track=component.Playback;
            if(track.BlastEvent!=index)
            {
                CrownChainBlast.Schedule(track.BlastPulses,entry,component.PresentationRevision,index);
                track.BlastEvent=index;
                track.BlastAudioMask=0;
            }
            var center=MapPoint(entry.ChainBlastCenter,map);
            for(int i=0;i<track.BlastPulses.Count;i++)
            {
                var pulse=track.BlastPulses[i];
                float age=elapsed-pulse.Time;
                if(age<0)continue;
                bool visible=pulse.Cell.Equals(entry.ChainBlastCenter) || CrownBoardRules.CellVisible(state,observer,pulse.Cell);
                if(visible && age<pulse.Duration)
                    AreaItem(count++).ChainBlast(center+pulse.Offset*48,48*1.55f*pulse.Size,age/pulse.Duration,pulse.Variation);
                uint bit=1u<<i;
                if(component.PresentationBlocked || (track.BlastAudioMask&bit)!=0)continue;
                track.BlastAudioMask|=bit;
                if(!visible || age>=pulse.Duration)continue;
                var sound=AudioPlayOptions.Default;
                sound.GroupKey="Combat";
                sound.Volume=.52f*(.65f+.35f*pulse.Size);
                sound.Pitch=Mathf.Lerp(.95f,1.05f,pulse.Variation);
                blastAudio.PlayAnimationAudio("Crown_Sfx_ChainBlast",sound);
            }
        }
        private void BeginCellWave(CrownBattleEvent e)
        {
            if(e.SpellEventCount>0 || e.PropagationCells==null || e.PropagationCells.Length==0)return;
            foreach(var style in DataApi.GetData<CrownPresentationData>().PropagatingCells)
                if(style.SkillId==e.PropagationSkillId && style.Material!=null)
                {
                    activeCellWaves.Add((e.PropagationCells,style,surfaceClock));
                    return;
                }
        }
        private void RenderCellWaves(CrownMapDefinition map,int observer,ref int count)
        {
            for(int i=activeCellWaves.Count-1;i>=0;i--)
            {
                var wave=activeCellWaves[i];
                float elapsed=surfaceClock-wave.start;
                float end=wave.cells[wave.cells.Length-1].Depth*wave.style.SecondsPerLayer+wave.style.FadeSeconds;
                if(elapsed>=end){activeCellWaves.RemoveAt(i);continue;}
                DrawCellWave(wave.cells,wave.style,elapsed,end,map,observer,ref count);
            }
        }
        private void DrawCellWave(CrownPropagationCell[] cells,CrownPresentationData.PropagatingCellStyle style,
            float elapsed,float end,CrownMapDefinition map,int observer,ref int count)
        {
            if(elapsed>=end || style.Material==null)return;
            foreach(var cell in cells)
            {
                if((cell.VisibilityMask&(1<<observer))==0)continue;
                float ignition=cell.Depth*style.SecondsPerLayer;
                if(elapsed<ignition)continue;
                float phase=Mathf.InverseLerp(ignition,end,elapsed);
                AreaItem(count++).Surface(style.Material,MapPoint(cell.Cell,map)+style.Offset,style.Size,0,
                    new Vector4(phase,cell.Cell.X,cell.Cell.Y,CrownPreferences.Current.Flash));
            }
        }
        private void RenderChannelLinks(CrownBattleState state,CrownMapDefinition map,int observer,ref int count)
        {
            var art=DataApi.GetData<CrownPresentationData>();
            var styles=art.ChannelLinks;
            foreach(var caster in state.Units)
            {
                var channel=caster.Channel;
                if(channel==null || caster.Hp<=0 || !CrownBoardRules.UnitVisible(state,observer,caster))continue;
                var target=state.Units.Find(unit=>unit.Id==channel.TargetUnitId);
                if(target==null || target.Hp<=0 || !CrownBoardRules.UnitVisible(state,observer,target))continue;
                foreach(var style in styles)
                {
                    if(style.SkillId!=channel.SkillId || style.Material==null)continue;
                    float sign=caster.FacingLeft?-1:1;
                    var casterOffset=new Vector2(sign*style.CasterOffset.x,style.CasterOffset.y);
                    if(component.ChannelAnimations.TryGetValue(caster.Id,out var pose) &&
                        pose.Clip?.ActionSettings.FrameEffectOrigins?.Length>0)
                    {
                        if(pose.Clip.ActionSettings.FrameEffectOrigin(pose.Frame) is not Vector2 origin)break;
                        var layout=art.Find(CrownBoardRules.UnitData(caster).VisualId);
                        if(layout.MirrorForFacing(caster.FacingLeft))origin.x=2*layout.FacingCenterX-origin.x;
                        casterOffset=origin;
                    }
                    var end=(unitDrawings.TryGetValue(caster.Id,out var casterView)?casterView.DrawPosition:UnitPoint(caster,map))+casterOffset;
                    var start=(unitDrawings.TryGetValue(target.Id,out var targetView)?targetView.DrawPosition:UnitPoint(target,map))+
                        new Vector2(sign*style.TargetOffset.x,style.TargetOffset.y);
                    var delta=end-start;
                    if(delta.sqrMagnitude<1)break;
                    AreaItem(count++).Surface(style.Material,(start+end)*.5f,new Vector2(delta.magnitude,style.Width),
                        Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,new Vector4(surfaceClock,delta.magnitude,caster.Id,CrownPreferences.Current.Flash));
                    break;
                }
            }
        }
        private void DrawAreaHints(CrownMapDefinition map,CrownUnitState unit,CrownSkillCsvData skill,CrownCell cell)
        {
            if(CrownSkillRules.Error(component.State,unit,skill,null,cell)!=null)return;
            var cells=SimplePool<System.Collections.Generic.List<CrownCell>>.Alloc();var old=SimplePool<System.Collections.Generic.HashSet<CrownCell>>.Alloc();cells.Clear();old.Clear();
            try
            {
                var existing=CrownDelayedAreaRules.At(component.State,cell);
                if(existing!=null){CrownDelayedAreaRules.Cells(map,cell,existing.Spec,existing.Injections,cells);old.UnionWith(cells);}
                CrownDelayedAreaRules.Preview(component.State,unit,skill,cell,cells);
                foreach(var target in cells)PaintTarget(map,target,1,old.Contains(target)?new Color(.65f,.3f,.9f,.3f):new Color(.95f,.7f,.25f,.55f));
            }
            finally{cells.Clear();cells.CollectToPool();old.Clear();old.CollectToPool();}
        }
        private void DrawInspectedArea(CrownMapDefinition map)
        {
            var state=component.VisualSnapshot?component.VisualKnowledge.State:component.State;
            var area=infoCell.HasValue?CrownDelayedAreaRules.At(state,infoCell.Value):null;
            if(area==null || !CrownBoardRules.CellVisible(state,CrownObserver.Player(component.State),area.Cell))return;
            var cells=SimplePool<System.Collections.Generic.List<CrownCell>>.Alloc();cells.Clear();
            try{CrownDelayedAreaRules.Cells(map,area.Cell,area.Spec,area.Injections,cells);foreach(var cell in cells)if(CrownBoardRules.CellVisible(state,CrownObserver.Player(component.State),cell))PaintTarget(map,cell,1,new Color(.65f,.3f,.9f,.35f));}
            finally{cells.Clear();cells.CollectToPool();}
        }
    }
}
