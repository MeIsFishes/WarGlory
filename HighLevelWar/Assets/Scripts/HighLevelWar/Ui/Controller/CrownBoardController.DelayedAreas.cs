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
        private float surfaceClock;
        private readonly ScopedAudioOutput blastAudio=new();
        private void ClearAreaCompanions()
        {
            foreach(var companion in areaCompanions.Values)companion.CollectToPool();
            areaCompanions.Clear();seenAreaCompanions.Clear();activeCellWaves.Clear();surfaceClock=0;
            blastAudio.Prune(true);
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
                                    ConcurrencyKey="ChaosOrbLand",MaxConcurrent=4,ConcurrencyVolumeFalloff=.65f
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
            RenderCombatSurfaces(state,map,observer,ref count);
            RenderSpellStatuses(ref count);
            RenderCellWaves(map,observer,ref count);
            RenderChannelLinks(state,map,observer,ref count);
            for(int i=count;i<m_View.AreaEffects.ItemWrapper.Count;i++)m_View.AreaEffects.GetItem<CrownAreaEffectController>(i).Hide();
            EndAreaCompanions();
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
                    RenderFireblastCells(state,map,observer,ref count);
                    return;
                }
                foreach(var track in component.Presentations)
                    if(track.Started && CrownActionScheduling.CanPresent(component,track))
                    {
                        component.CurrentPresentation=track;
                        RenderChainBlast(state,map,observer,ref count);
                        RenderFireblastCells(state,map,observer,ref count);
                    }
            }
            finally{component.CurrentPresentation=selected;}
        }

        private void RenderFireblastCells(CrownBattleState state,CrownMapDefinition map,int observer,ref int count)
        {
            int index=component.PresentationIndex;
            if(index>=component.PresentationEvents.Count)return;
            var hit=component.PresentationEvents[index];
            if(hit.SpellEventCount>0){RenderSpellSurfaces(hit,state,map,observer,ref count);return;}
            RenderFireblastCells(hit,component.PresentationTime-CrownPresentation.ImpactAt(component,hit),state,map,observer,ref count);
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
                if(age>=0 && casting!=null && seesActor)
                {
                    if(latest.SpellBeat==0)latest=beat;
                    else if(previous.SpellBeat==0)previous=beat;
                }
                if(age>=CrownPresentation.SpellRelease && !component.PresentationBlocked &&
                    (seesActor || seesTarget && beat.SpellEffect!=ECrownSpellEffect.Ignite) &&
                    (CombatCursor.SpellReleaseCues&cue)==0)
                {
                    CombatCursor.SpellReleaseCues|=cue;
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
                            options.GroupKey="Combat";options.ConcurrencyKey="ElementalHit";
                            options.MaxConcurrent=5;options.ConcurrencyVolumeFalloff=.66f;
                            PlayElementalImpact(CrownHitType.FireLight,options);
                        }
                        if(result.Target==first.Actor && (result.Kind is "治疗" or "区域治疗") && feedback.Kind==null && hitAge<CrownPresentation.FeedbackSeconds)
                        {feedback=result;feedbackAge=hitAge;continue;}
                        if(!CrownPresentation.IsDamage(result) && result.Kind is not ("治疗" or "区域治疗"))continue;
                        var target=component.VisualUnits.Find(unit=>unit.Id==result.Target);
                        if(target==null || UnitDrawing(target.Id)==null || !animatedTargets.Add(target.Id))continue;
                        result.StrikeIndex=beat.SpellBeat;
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
            if(style.Echo.Enabled)
            {
                style.Echo.Duration=clip.Duration;
                style.Echo.FromAlpha*=.48f;
            }
            float poseAge=seconds-CrownPresentation.SpellBeatStart(latest);
            if(poseAge<clip.Duration)
            {
                casting.Pose(sprite,pose,SpellFacingLeft(latest,actor,map,observer));
                casting.Present(style,poseAge,actor,null);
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
                    out var frame,out var rect,out var parameters))
                    AreaItem(count++).Surface(CrownUnitController.ElementalSurface,rect.center,rect.size,0,parameters,
                        spellFrame:frame);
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
                sound.GroupKey="Combat";sound.ConcurrencyKey="ChainBlast";
                sound.ConcurrencyVolumeFalloff=.82f;
                sound.Volume=.52f*(.65f+.35f*pulse.Size);
                sound.Pitch=Mathf.Lerp(.95f,1.05f,pulse.Variation);
                blastAudio.PlayAnimationAudio("Crown_Sfx_ChainBlast",sound);
            }
        }
        private void BeginCellWave(CrownBattleEvent e)
        {
            if(e.PropagationCells==null || e.PropagationCells.Length==0)return;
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
                foreach(var cell in wave.cells)
                {
                    if((cell.VisibilityMask&(1<<observer))==0)continue;
                    float ignition=cell.Depth*wave.style.SecondsPerLayer;
                    if(elapsed<ignition)continue;
                    float phase=Mathf.InverseLerp(ignition,end,elapsed);
                    AreaItem(count++).Surface(wave.style.Material,MapPoint(cell.Cell,map)+wave.style.Offset,wave.style.Size,0,
                        new Vector4(phase,cell.Cell.X,cell.Cell.Y,CrownPreferences.Current.Flash));
                }
            }
        }
        private void RenderChannelLinks(CrownBattleState state,CrownMapDefinition map,int observer,ref int count)
        {
            var styles=DataApi.GetData<CrownPresentationData>().ChannelLinks;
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
                    var end=(unitDrawings.TryGetValue(caster.Id,out var casterView)?casterView.DrawPosition:UnitPoint(caster,map))+
                        new Vector2(sign*style.CasterOffset.x,style.CasterOffset.y);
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
