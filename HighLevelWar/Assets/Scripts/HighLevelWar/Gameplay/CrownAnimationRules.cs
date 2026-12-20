using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Presentation-only random source; never advances battle RNG.</summary>
    public sealed class CrownAnimationChoices
    {
        private static readonly Unity.Profiling.ProfilerMarker prepareCurrentMarker=new("HighLevelWar.Animation.PrepareCurrent");
        private static readonly Unity.Profiling.ProfilerMarker requestClipMarker=new("HighLevelWar.Animation.RequestClip");
        private readonly Dictionary<(string,string,int,bool,bool),CrownAnimationData> choices=new();
        private readonly Random random=new();
        private readonly Dictionary<(CrownAnimationData,int,int,bool,bool,bool,int,int,string,bool,double),CrownAnimationPresentationStyle> presentationStyles=new();
        private readonly Dictionary<(CrownAnimationData,CrownPoseRecovery,int),CrownAnimationPresentationStyle> recoveryStyles=new();
        private CrownDelayedAreaState burstArea;
        private CrownDelayedAreaBurstStyle burstStyle;
        private FrameAnimationResourceScope resources=new();
        public bool ResourcesEnabled;
        public bool IsLoading=>resources.IsLoading;
        public bool Prepare(CrownAnimationData animation)
        {
            using var profile=requestClipMarker.Auto();
            if(!ResourcesEnabled || animation==null)return true;
            bool ready=resources.Request(animation);
            if(!string.IsNullOrEmpty(animation.ActionSettings.ProjectileId))
            {
                var row=CrownProjectileCsvData.Require(animation.ActionSettings.ProjectileId);
                if(!string.IsNullOrEmpty(row.AnimationId))ready=Prepare(DataApi.GetData<CrownAnimationData>(row.AnimationId)) && ready;
                var strong=row.Strong;
                if(!ReferenceEquals(row,strong) && !string.IsNullOrEmpty(strong.AnimationId))ready=Prepare(DataApi.GetData<CrownAnimationData>(strong.AnimationId)) && ready;
            }
            return ready;
        }
        private int revision=-1,eventIndex=-1;
        public void Clear(){resources.Dispose();resources=new();choices.Clear();presentationStyles.Clear();recoveryStyles.Clear();burstArea=null;burstStyle=default;revision=eventIndex=-1;}
        public CrownDelayedAreaBurstStyle AreaBurst(CrownBattleComponent battle,CrownBattleEvent e)
        {
            if(revision!=battle.PresentationRevision || eventIndex!=battle.PresentationIndex)
            {Clear();revision=battle.PresentationRevision;eventIndex=battle.PresentationIndex;}
            if(!ReferenceEquals(burstArea,e.Area))
            {burstStyle=CrownDelayedAreaPresentation.Resolve(e);burstArea=e.Area;}
            return burstStyle;
        }
        public CrownAnimationPresentationStyle RecoveryStyle(CrownAnimationData clip,CrownPoseRecovery recovery,CrownBattleEvent e,CrownUnitState actor)
        {
            var key=(clip,recovery,actor.Id);
            if(!recoveryStyles.TryGetValue(key,out var style))
            {
                recovery.Validate();
                if(!TaskBlackboardInjection.TryParse(recovery.Parameters,out var parameters,out var error))throw new InvalidOperationException(error);
                style=CrownAnimationPresentationStyles.Resolve(clip,e,actor,null,false,false,recovery.TaskKey,parameters);
                if(style.Duration>recovery.Seconds+.00001f)throw new InvalidOperationException("Recovery presentation exceeds its declared hold");
                recoveryStyles.Add(key,style);
            }
            return style;
        }
        public CrownAnimationPresentationStyle Style(CrownBattleComponent battle,CrownAnimationData animation,CrownBattleEvent e,
            CrownUnitState actor,CrownUnitState interaction,bool contactAttack,bool meleeAttack)
        {
            if(revision!=battle.PresentationRevision || eventIndex!=battle.PresentationIndex)
            {Clear();revision=battle.PresentationRevision;eventIndex=battle.PresentationIndex;}
            var key=(animation,actor?.Id??-1,interaction?.Id??-1,CrownPresentation.IsFatalImpact(e),contactAttack,meleeAttack,e.Pose.Enabled?e.Pose.Frame:-1,e.StrikeIndex,e.AttackId,e.HasPresentationValue,e.PresentationValue);
            if(!presentationStyles.TryGetValue(key,out var style))
            {
                int previous=-1;float hold=-1,span=0;
                bool ordinary=!e.Pose.Enabled && animation.Kind==CrownAnimationKind.Action && actor?.Id==e.Actor && (CrownEventKind.IsDirectAttack(e.Kind));
                if(ordinary)
                {
                    hold=CrownPresentation.LastStrike(battle,e)?0:e.VolleyInterval>0?e.VolleyInterval:.6f;
                    foreach(int index in battle.ScatterEventIndices)
                    {
                        var prior=battle.PresentationEvents[index];
                        if(prior.Actor==e.Actor && prior.AttackId==e.AttackId && prior.Kind==e.Kind && prior.StrikeIndex==e.StrikeIndex-1)
                            previous=Style(battle,animation,prior,actor,interaction,contactAttack,meleeAttack).Frame;
                    }
                }
                if(animation.Kind==CrownAnimationKind.Hit && CrownPresentation.IsMultiStrike(e))
                {CrownPresentation.ReactionWindow(battle,e,out float first,out float last);span=last-first;}
                // Module attacks share the authored forward motion, including shots. Weapon tags remain unchanged.
                bool forward=meleeAttack || ordinary && !string.IsNullOrEmpty(e.ActorModuleId);
                style=CrownAnimationPresentationStyles.Resolve(animation,e,actor,interaction,contactAttack,forward,
                    animation.PresentationTaskKey,animation.PresentationInjection,previous,hold,span);
                if(actor?.Id==e.Actor && CrownProjectileSystem.IsAttack(e) && e.ChainIndex<=1 &&
                    animation.Kind is CrownAnimationKind.Action or CrownAnimationKind.SkillAction)
                {
                    var attack=CrownAnimationRules.AttackDefinition(e,CrownBoardRules.UnitData(actor));
                    if(attack.AttackEffectTask=="")style.Overlay=default;
                    else if(attack.AttackEffectTask!=null && attack.AttackEffectTask!="Inherit")
                    {
                        var effect=CrownAnimationPresentationStyles.Resolve(animation,e,actor,interaction,contactAttack,meleeAttack,
                            attack.AttackEffectTask,attack.AttackEffectBlackboard,overlayOnly:true,overlayFrame:style.Frame).Overlay;
                        effect.Shader=animation.OverlayShader;
                        effect.Validate();
                        style.Overlay=effect;
                    }
                    else if(attack.AttackEffectBlackboard.Count>0 && style.Overlay.Animation!=null)
                    {
                        style.Overlay.EffectOffset=animation.EffectOffset(attack.AttackEffectBlackboard);
                        style.Overlay.BindOrigin(animation.ActionSettings,e.Pose.Enabled?e.Pose.Frame:style.Frame);
                    }
                }
                if(e.Kind==CrownPresentation.UnitOverlayEventKind && animation.Kind==CrownAnimationKind.Impact)
                {
                    style.Overlay=new CrownAnimationOverlay { Animation=animation, PlaybackRate=1, Opacity=1, EffectOffset=animation.EffectOffset() };
                    style.Overlay.BindOrigin(animation.ActionSettings,style.Frame);
                    style.Overlay.Validate();
                }
                if(e.Kind==CrownPresentation.UnitOverlayEventKind && e.Spawn!=null && actor!=null && style.Overlay.Animation!=null)
                {
                    var footprint=CrownAnimationPresentationStyles.Resolve(style.Overlay.Animation,e,actor,interaction,false,false,
                        "CrownAnimationImpactFootprint",default);
                    style.ImpactFootprintScale=footprint.ImpactFootprintScale;
                }
                presentationStyles.Add(key,style);
            }
            return style;
        }
        public CrownAnimationData Event(CrownBattleComponent battle,string group,string visual,CrownBattleEvent e,int maximumHp=1,bool attackPose=false)
        {
            if(revision!=battle.PresentationRevision || eventIndex!=battle.PresentationIndex)
            {Clear();revision=battle.PresentationRevision;eventIndex=battle.PresentationIndex;}
            bool heavyHit=CrownPresentation.IsFatalImpact(e) ||
                (e.HitType==CrownHitType.Physical
                    ?(CrownPresentation.IsMultiStrike(e)?CrownPresentation.LastStrike(battle,e):CrownPresentation.IsHeavyHit(e.HpLoss,maximumHp))
                    :e.HitType==CrownHitType.FireHeavy);
            var key=(group,visual,group is "Hit" or "Death"?e.Target:-1,group=="Hit" && heavyHit,attackPose);
            if(!attackPose && group=="Move" && choices.TryGetValue(key,out var previous))
            {
                var moving=battle.VisualUnits.Find(u=>u.Id==e.Actor)??battle.State.Units.Find(u=>u.Id==e.Actor);
                if(previous.VisualId!="*" && previous.VisualId!=CrownUnitModelRules.MovementPoses(moving).UnitId)
                {
                    Clear();revision=battle.PresentationRevision;eventIndex=battle.PresentationIndex;
                }
            }
            if(!choices.TryGetValue(key,out var animation))
            {
                if(attackPose)
                    animation=CrownAnimationRules.SelectAttackPose(group,visual,e.HeavyAttack,heavyHit,random);
                else
                {
                    var actor=battle.VisualUnits.Find(u=>u.Id==e.Actor)??battle.State.Units.Find(u=>u.Id==e.Actor);
                    animation=CrownAnimationRules.Select(group,visual,e.HeavyAttack,heavyHit,e.Kind==CrownEventKind.Move,random,
                        useMovementModel:group!="Move" || CrownMovementPresentation.UsesMovementModel(actor));
                }
                choices.Add(key,animation);
            }
            if(ResourcesEnabled)Prepare(animation);
            return animation;
        }

        internal CrownAnimationData TossLanding(CrownBattleComponent battle,CrownBattleEvent flight,CrownUnitState unit)
        {
            var model=CrownBoardRules.UnitData(unit).Model;
            return model!=null && model.ActionGroups.ContainsKey("TossLanding")
                ?Event(battle,"TossLanding",model.VisualId,flight):null;
        }

        // Prepare the existing event's selected resources before advancing its business clock.
        public bool PrepareCurrent(CrownBattleComponent battle,CrownBattleEvent e)
        {
            using var profile=prepareCurrentMarker.Auto();
            if(e.Kind==CrownEventKind.Death)return true;
            if(!ResourcesEnabled)return true;
            if(revision!=battle.PresentationRevision || eventIndex!=battle.PresentationIndex)
            {Clear();revision=battle.PresentationRevision;eventIndex=battle.PresentationIndex;}
            if(e.Kind==CrownEventKind.TerritoryDamage)
                for(int i=battle.PresentationIndex,end=CrownPresentation.TerritoryBatchEnd(battle);i<end;i++)
                {
                    var entry=battle.PresentationEvents[i];var victim=battle.VisualUnits.Find(u=>u.Id==entry.Target);
                    if(victim==null)continue;
                    var stats=CrownBoardRules.UnitData(victim);
                    _=Event(battle,CrownAnimationRules.IdleGroup(victim),stats.VisualId,entry);
                    _=CrownPresentation.ResolveHitReaction(battle,entry,victim,null);
                }
            CrownPresentation.BeginMovement(battle,e);
            var displacementImpact=CrownPresentation.DisplacementImpact(battle,e);
            if(displacementImpact.HasValue)PrepareCurrent(battle,displacementImpact.Value);
            if(CrownProjectileSystem.IsAttack(e))
                CrownProjectileSystem.Prepare(battle,e,CrownProjectileSystem.Animation(battle,e));
            _=CrownPresentation.Duration(battle,e);
            if(e.Kind==CrownEventKind.AreaBurst && e.Area!=null)
            {
                var burst=AreaBurst(battle,e);
                Prepare(burst.UsesChaosOrb?CrownDelayedAreaPresentation.Loop(e.Area):burst.Overlay.Animation);
            }
            for(int i=battle.PresentationIndex+1,end=CrownPresentation.AreaBatchEnd(battle,e);i<end;i++)
            {
                var result=battle.PresentationEvents[i];
                if(e.AreaFlightSeconds>0 && result.Kind==CrownSkillTossRules.FlightKind && result.HasDisplacement)
                {
                    var passenger=battle.VisualUnits.Find(u=>u.Id==result.Target);
                    if(passenger!=null)TossLanding(battle,result,passenger);
                    continue;
                }
                if(result.Kind!=CrownEventKind.AreaDamage && result.Kind!=CrownEventKind.AreaHeal && result.Kind!=CrownEventKind.Heal &&
                    !(e.Kind==CrownPresentation.ChargeContactKind && CrownPresentation.IsDamage(result)))continue;
                var victim=battle.VisualUnits.Find(u=>u.Id==result.Target);
                if(victim==null)continue;
                var source=e.Area==null?battle.VisualUnits.Find(u=>u.Id==result.Actor):null;
                var stats=CrownBoardRules.UnitData(victim);
                _=Event(battle,CrownAnimationRules.IdleGroup(victim),stats.VisualId,result);
                _=CrownPresentation.ResolveHitReaction(battle,result,victim,source);
                if((e.AreaFlightSeconds>0 || e.Kind==CrownPresentation.ChargeContactKind) && source!=null && !string.IsNullOrEmpty(result.AttackId))
                {
                    var visual=CrownBoardRules.UnitData(source).VisualId;
                    var group=CrownAnimationRules.AttackDefinition(result,CrownBoardRules.UnitData(source)).ImpactAnimationGroupId;
                    if(!string.IsNullOrEmpty(group))_=Event(battle,group,visual,result);
                }
            }
            var injection=CrownDelayedAreaPresentation.ConcurrentInjection(battle,e);
            var injectionArea=injection?.Area??(e.Kind==CrownEventKind.AreaInjected?e.Area:null);
            if(injectionArea!=null)
            {
                Prepare(CrownDelayedAreaPresentation.Loop(injectionArea));
                Prepare(CrownDelayedAreaPresentation.Loop(injectionArea,Math.Max(0,injectionArea.Injections-1)));
                Prepare(CrownDelayedAreaPresentation.Injection(injectionArea).Animation);
            }
            var actor=battle.VisualUnits.Find(u=>u.Id==e.Actor);
            var target=battle.VisualUnits.Find(u=>u.Id==e.Target);
            if(e.Kind==CrownEventKind.Summon && e.Spawn?.IsCompanionRelease==true)
            {
                Prepare(DataApi.GetData<CrownAnimationData>("Werewolf_GreyWolf_Move"));
                Prepare(DataApi.GetData<CrownAnimationData>("Werewolf_GreyWolf_Idle"));
                _=Event(battle,"Idle",e.Spawn.SeparatedOwner.VisualId,e);
            }
            var entrance=CrownAnimationRules.SummonEntrance(battle,e,actor);
            if(entrance!=null)
            {
                Prepare(entrance);
                Prepare(CrownPresentation.Style(battle,entrance,e,actor,actor).Overlay.Animation);
                var stats=CrownBoardRules.UnitData(actor);
                _=Event(battle,CrownAnimationRules.IdleGroup(actor),stats.VisualId,e);
            }
            if(actor!=null && e.Kind==CrownEventKind.SkillAnimation && !string.IsNullOrEmpty(e.SubjectId))
            {
                var action=Event(battle,e.SubjectId,CrownBoardRules.UnitData(actor).VisualId,e);
                var style=CrownPresentation.Style(battle,action,e,actor,target);
                Prepare(style.Overlay.Animation);
                Prepare(style.InteractionOverlay.Animation);
                Prepare(style.InteractionBackdrop.Animation);
                if(e.Spawn?.Stats!=null && target!=null)
                    _=Event(battle,CrownAnimationRules.IdleGroup(target),e.Spawn.Stats.VisualId,e);
            }
            if(e.Kind==CrownPresentation.UnitOverlayEventKind)
            {
                if(e.Spawn!=null && actor!=null)
                    _=Event(battle,CrownAnimationRules.IdleGroup(actor),CrownBoardRules.UnitData(actor).VisualId,e);
                var overlay=CrownAnimationRules.UnitOverlay(e.SubjectId);
                Prepare(overlay);
                Prepare(CrownPresentation.Style(battle,overlay,e,actor,actor).Overlay.Animation);
            }
            if(actor!=null && e.Kind==CrownEventKind.Move)
                _=Event(battle,e.SubjectId==CrownPresentation.ChargeRunGroup?e.SubjectId:"Move",CrownBoardRules.UnitData(actor).VisualId,e);
            if(actor!=null && e.Kind==CrownPresentation.ChargeContactKind)
                _=Event(battle,CrownPresentation.ChargeRunGroup,CrownBoardRules.UnitData(actor).VisualId,e);
            if(actor!=null && e.Kind==CrownEventKind.AreaDamage && !string.IsNullOrEmpty(e.AttackId))
            {
                string impact=CrownAnimationRules.AttackDefinition(e,CrownBoardRules.UnitData(actor)).ImpactAnimationGroupId;
                if(!string.IsNullOrEmpty(impact))_=Event(battle,impact,CrownBoardRules.UnitData(actor).VisualId,e);
            }
            if(actor!=null && CrownProjectileSystem.IsAttack(e))
            {
                if(!string.IsNullOrEmpty(e.ActorModuleId))
                    _=Event(battle,CrownAnimationRules.IdleGroup(actor,e.ActorModelId),e.ActorModelId,e);
                var attack=CrownAnimationRules.AttackDefinition(e,CrownBoardRules.UnitData(actor));
                Prepare(CrownPresentation.Style(battle,CrownAnimationRules.Action(battle,e,actor),e,actor,target).Overlay.Animation);
                if(!string.IsNullOrEmpty(attack.ImpactAnimationGroupId))
                    _=Event(battle,attack.ImpactAnimationGroupId,CrownBoardRules.UnitData(actor).VisualId,e);
            }
            if(target!=null && CrownPresentation.ResolveHitReaction(battle,e,target,actor).Enabled)
            {
                var stats=CrownBoardRules.UnitData(target);
                _=Event(battle,CrownAnimationRules.IdleGroup(target),stats.VisualId,e);
            }
            PrepareFlight(battle.Projectile);
            foreach(var flight in battle.ScatterProjectiles)PrepareFlight(flight);
            foreach(int index in battle.ScatterEventIndices)
            {
                var entry=battle.PresentationEvents[index];
                if(actor!=null && entry.Pose.Enabled)
                {
                    var pose=CrownAnimationRules.Action(battle,entry,actor);Prepare(pose);
                    if(entry.Pose.Frame>=pose.Frames.Length)throw new InvalidOperationException("Pose outside formal bank: "+pose.Id);
                    var recovery=Event(battle,entry.Pose.Recovery.Group,CrownBoardRules.UnitData(actor).VisualId,entry);
                    Prepare(RecoveryStyle(recovery,entry.Pose.Recovery,entry,actor).Overlay.Animation);
                }
                var victim=battle.VisualUnits.Find(u=>u.Id==entry.Target);
                if(victim==null || entry.HpLoss+entry.ShieldLoss+entry.TemporaryShieldLoss<=0)continue;
                var stats=CrownBoardRules.UnitData(victim);
                _=CrownPresentation.ResolveHitReaction(battle,entry,victim,actor);
                _=Event(battle,CrownAnimationRules.IdleGroup(victim),stats.VisualId,entry);
            }
            if(actor!=null && (CrownProjectileSystem.IsAttack(e) || CrownDeliveryEffects.IsPotion(e.Delivery)))
                _=Event(battle,CrownAnimationRules.IdleGroup(actor),CrownBoardRules.UnitData(actor).VisualId,e);
            bool wholeHeadquarters=e.Kind==CrownEventKind.CapitalUpgrade&&CrownPresentation.HasWholeHeadquarters(battle.State,e);
            if(wholeHeadquarters)
            {
                var clip=CrownWholeSettlementRules.HeadquartersClip(battle.State,e);Prepare(clip);
                if(clip!=null){Prepare(CrownAnimationRules.Presentation("Upgrade-Smoke"));Prepare(CrownAnimationRules.Presentation("Upgrade-Mallet"));Prepare(CrownAnimationRules.Presentation("Upgrade-Fireworks"));}
            }
            if(e.Kind==CrownEventKind.Festival || e.Kind==CrownEventKind.CapitalUpgrade&&!wholeHeadquarters)Prepare(CrownAnimationRules.Presentation("Upgrade-Fireworks"));
            if(e.Kind==CrownEventKind.CapitalUpgrade&&!wholeHeadquarters)
            {
                var building=battle.State.Buildings.Find(b=>b.Id==CrownBoardRules.BuildingAt(battle.State,e.Cell)?.Id);
                if(building!=null && building.Owner>=0)
                    Prepare(CrownHeadquartersCsvData.Get(battle.State.Armies[building.Owner].Info.Faction,e.HpAfter-1).UpgradeAnimation);
                Prepare(CrownAnimationRules.Presentation("Upgrade-Smoke"));Prepare(CrownAnimationRules.Presentation("Upgrade-Mallet"));
            }
            if(CrownSettlementPresentation.IsAnimated(e) && e.Settlement!=null)
            {
                var definition=CrownBoardRules.Map(battle.State).Buildings.Find(b=>b.Id==e.Settlement.BuildingId);
                if(definition!=null)
                {
                    var transition=CrownSettlementTransitionCsvData.Require(definition,e);
                    if(transition.Kind==ECrownSettlementTransitionKind.Build)
                        Prepare(CrownAnimationRules.Presentation("Upgrade-Mallet"));
                }
            }
            // Re-requesting reports shared preparation errors rather than leaving the clock stuck silently.
            foreach(var choice in choices.Values)Prepare(choice);
            return !resources.IsLoading;
        }
        private void PrepareFlight(CrownProjectileFlight flight)
        {
            if(!flight.HasProjectile)return;
            Prepare(flight.Animation);
            if(flight.SurfaceDefinition==null)resources.RequestSprite(flight.SpriteKey);
            resources.RequestSprite(flight.TetherKey);
        }
    }

    public static class CrownAnimationRules
    {
        private static Dictionary<string,List<CrownAnimationData>> candidateGroups;
        private static long candidateVersion;
        private static volatile bool candidatesDirty;
        private static readonly List<CrownAnimationData> emptyCandidates=new(0);

        // Unity may validate serialized properties on its loading thread.
        internal static void MarkCandidatesDirty()=>candidatesDirty=true;
        internal static void ReleaseCandidates()=>candidateGroups=null;

        private static List<CrownAnimationData> Candidates(string group)
        {
            long version=DataApi.GetRegistrationVersion<CrownAnimationData>();
            if(candidateGroups==null || candidateVersion!=version || candidatesDirty)
            {
                candidatesDirty=false;
                var groups=new Dictionary<string,List<CrownAnimationData>>(StringComparer.Ordinal);
                foreach(var clip in DataApi.GetEnumerator<CrownAnimationData>())
                {
                    if(clip.GroupId==null)continue;
                    if(!groups.TryGetValue(clip.GroupId,out var clips))groups.Add(clip.GroupId,clips=new List<CrownAnimationData>());
                    clips.Add(clip);
                }
                candidateGroups=groups;candidateVersion=version;
            }
            return candidateGroups.TryGetValue(group,out var candidates)?candidates:emptyCandidates;
        }

        public static string IdleGroup(CrownUnitState unit)=>IdleGroup(unit,null);
        public static string IdleGroup(CrownUnitState unit,string displayedModel)
        {
            if(unit==null || unit.Hp<=0 || !CrownBuffRules.IsFatigued(unit))return "Idle";
            var model=CrownUnitModelRules.ForVisual(displayedModel??CrownBoardRules.UnitData(unit).VisualId);
            return string.IsNullOrEmpty(model.Group("Fatigue",true))?"Idle":"Fatigue";
        }
        internal static CrownAnimationData UnitOverlay(string id)
        {
            var clip=DataApi.GetData<CrownAnimationData>(id);
            if(clip==null || clip.Kind is not (CrownAnimationKind.Presentation or CrownAnimationKind.Impact))
                throw new InvalidOperationException("Missing unit overlay animation: "+id);
            return clip;
        }
        public static CrownAnimationData Presentation(string id)
        {
            var clip=DataApi.GetData<CrownAnimationData>(id);
            if(clip==null || clip.Kind!=CrownAnimationKind.Presentation)
                throw new InvalidOperationException("Missing presentation animation: "+id);
            return clip;
        }
        private static readonly Random ambientRandom=new();
        internal static CrownAnimationData SelectAttackPose(string key,string visual,bool heavyAttack,bool heavyHit,Random random)
        {
            var model=CrownUnitModelRules.ForVisual(visual);
            if(!model.ActionGroups.TryGetValue(key,out var group))return null;
            return SelectCandidate(group,model.VisualId,heavyAttack,heavyHit,false,random,allowMissing:true,attackOnly:true);
        }
        public static CrownAnimationData Select(string group,string visual,bool heavyAttack=false,bool heavyHit=false,bool moving=false,Random random=null,bool allowMissing=false,bool useMovementModel=true)
        {
            if(group!="Projectile")
            {
                var model=CrownUnitModelRules.ForVisual(visual);
                if(moving && !useMovementModel && !string.IsNullOrEmpty(model.MoveVisualId))model=CrownUnitModelRules.ForVisual(model.VisualId);
                group=model.Group(group,allowMissing);
                if(string.IsNullOrEmpty(group))return null;
                visual=model.VisualId;
                if(moving && !string.IsNullOrEmpty(model.MoveVisualId))visual=model.MoveVisualId;
            }
            return SelectCandidate(group,visual,heavyAttack,heavyHit,moving,random,allowMissing);
        }
        private static CrownAnimationData SelectCandidate(string group,string visual,bool heavyAttack,bool heavyHit,bool moving,Random random,bool allowMissing,bool attackOnly=false)
        {
            var context=TaskApi.CreateContext<TaskContextCrownAnimation>();
            try
            {
                context.SetEvent(heavyAttack,heavyHit,moving);
                random??=ambientRandom;
                CrownAnimationData selected=null;int count=0;
                foreach(var candidate in Candidates(group))
                {
                    if(candidate.VisualId!=visual && candidate.VisualId!="*")continue;
                    if(attackOnly && candidate.Kind!=CrownAnimationKind.Action)continue;
                    var result=TaskApi.RunImmediate(candidate.ConditionTask,context);
                    if(result==ETaskRunState.Failed)continue;
                    if(result!=ETaskRunState.Succeeded)throw new InvalidOperationException("Animation condition must complete immediately: "+candidate.Id);
                    // Reservoir sampling gives every eligible row equal probability, without temporary lists.
                    if(random.Next(++count)==0)selected=candidate;
                }
                if(selected==null && !allowMissing)throw new InvalidOperationException("No eligible animation: "+visual+" / "+group);
                return selected;
            }
            finally{context.CollectToPool();}
        }
        public static CrownAnimationData Movement(CrownUnitState unit)
            =>Select("Move",CrownBoardRules.UnitData(unit).VisualId,moving:true,useMovementModel:CrownMovementPresentation.UsesMovementModel(unit));
        public static int MovementFrameAt(CrownAnimationData clip,float seconds)
            =>clip.PlaybackSequence.LoopFrameAt(seconds/clip.Duration);
        public static CrownAnimationData Action(CrownBattleComponent battle,CrownBattleEvent e,CrownUnitState actor)
        {
            var stats=CrownBoardRules.UnitData(actor);
            if(!string.IsNullOrEmpty(e.ActorModuleId))
                return battle.Animations.Event(battle,CrownAttackCsvData.Find(e.AttackId).AnimationGroupId,e.ActorModelId,e);
            if(e.Pose.Enabled)return battle.Animations.Event(battle,e.Pose.AnimationGroup,stats.VisualId,e);
            if(!string.IsNullOrWhiteSpace(e.AttackPoseGroup))
            {
                var pose=battle.Animations.Event(battle,e.AttackPoseGroup,stats.VisualId,e,attackPose:true);
                if(pose!=null)return pose;
            }
            return battle.Animations.Event(battle,new CrownAttackProfile(stats,e.AttackId).AnimationGroup,stats.VisualId,e);
        }
        public static CrownAnimationData OptionalEvent(CrownBattleComponent battle,string group,CrownUnitState unit,CrownBattleEvent e)
        {
            if(unit==null)return null;
            string modelId=CrownBoardRules.UnitData(unit).VisualId;
            if(string.IsNullOrEmpty(CrownUnitModelRules.ForVisual(modelId).Group(group,true)))return null;
            return battle.Animations.Event(battle,group,modelId,e);
        }
        public static CrownAnimationData SummonEntrance(CrownBattleComponent battle,CrownBattleEvent e,CrownUnitState actor)
        {
            if(e.Kind!=CrownEventKind.Summon)return null;
            var clip=OptionalEvent(battle,"Spawn",actor,e);
            return clip!=null && (clip.Kind==CrownAnimationKind.SkillAction ||
                clip.Kind==CrownAnimationKind.Presentation && clip.ActionSettings.SpawnReveal!=UnityEngine.Vector2.zero)?clip:null;
        }
        public static CrownAttackCsvData AttackDefinition(CrownBattleEvent e,ICrownUnitStats stats)
            =>new CrownAttackProfile(stats,e.AttackId).Definition;
    }
}

