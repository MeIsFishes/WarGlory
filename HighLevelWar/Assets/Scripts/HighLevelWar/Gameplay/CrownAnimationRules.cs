using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Presentation-only random source; never advances battle RNG.</summary>
    public sealed class CrownAnimationChoices
    {
        private readonly Dictionary<(string,string,int,bool),CrownAnimationData> choices=new();
        private readonly Random random=new();
        private readonly Dictionary<(CrownAnimationData,int,int,bool,bool,bool),CrownAnimationPresentationStyle> presentationStyles=new();
        private readonly Dictionary<(CrownAnimationData,CrownPoseRecovery,int),CrownAnimationPresentationStyle> recoveryStyles=new();
        private FrameAnimationResourceScope resources=new();
        public bool ResourcesEnabled;
        public bool IsLoading=>resources.IsLoading;
        public bool Prepare(CrownAnimationData animation)=>!ResourcesEnabled || animation==null || resources.Request(animation);
        private int revision=-1,eventIndex=-1;
        public void Clear(){resources.Dispose();resources=new();choices.Clear();presentationStyles.Clear();recoveryStyles.Clear();revision=eventIndex=-1;}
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
            var key=(animation,actor?.Id??-1,interaction?.Id??-1,e.Kind=="死亡" || CrownPresentation.IsFatalImpact(e),contactAttack,meleeAttack);
            if(!presentationStyles.TryGetValue(key,out var style))
            {style=CrownAnimationPresentationStyles.Resolve(animation,e,actor,interaction,contactAttack,meleeAttack);presentationStyles.Add(key,style);}
            return style;
        }
        public CrownAnimationData Event(CrownBattleComponent battle,string group,string visual,CrownBattleEvent e,int maximumHp=1)
        {
            if(revision!=battle.PresentationRevision || eventIndex!=battle.PresentationIndex)
            {Clear();revision=battle.PresentationRevision;eventIndex=battle.PresentationIndex;}
            bool heavyHit=e.Kind=="死亡" || CrownPresentation.IsFatalImpact(e) || CrownPresentation.IsHeavyHit(e.HpLoss,maximumHp);
            var key=(group,visual,group=="Hit"?e.Target:-1,group=="Hit" && heavyHit);
            if(group=="Move" && choices.TryGetValue(key,out var previous))
            {
                var moving=battle.VisualUnits.Find(u=>u.Id==e.Actor)??battle.State.Units.Find(u=>u.Id==e.Actor);
                if(previous.VisualId!="*" && previous.VisualId!=CrownUnitModelRules.MovementPoses(moving).UnitId)
                {
                    Clear();revision=battle.PresentationRevision;eventIndex=battle.PresentationIndex;
                }
            }
            if(!choices.TryGetValue(key,out var animation))
            {
                var actor=battle.VisualUnits.Find(u=>u.Id==e.Actor)??battle.State.Units.Find(u=>u.Id==e.Actor);
                animation=CrownAnimationRules.Select(group,visual,e.HeavyAttack,heavyHit,e.Kind=="移动",random,
                    useMovementModel:group!="Move" || CrownMovementPresentation.UsesMovementModel(actor));
                choices.Add(key,animation);
            }
            if(ResourcesEnabled)resources.Request(animation);
            return animation;
        }

        // Prepare the existing event's selected resources before advancing its business clock.
        public bool PrepareCurrent(CrownBattleComponent battle,CrownBattleEvent e)
        {
            if(!ResourcesEnabled)return true;
            if(revision!=battle.PresentationRevision || eventIndex!=battle.PresentationIndex)
            {Clear();revision=battle.PresentationRevision;eventIndex=battle.PresentationIndex;}
            CrownPresentation.BeginMovement(battle,e);
            _=CrownPresentation.Duration(battle,e,false);
            if(CrownProjectileSystem.IsAttack(e))
                CrownProjectileSystem.Prepare(battle,e,CrownProjectileSystem.Animation(battle,e));
            var actor=battle.VisualUnits.Find(u=>u.Id==e.Actor);
            var target=battle.VisualUnits.Find(u=>u.Id==e.Target);
            if(actor!=null && e.Kind=="技能动画" && !string.IsNullOrEmpty(e.SubjectId))
            {
                var action=Event(battle,e.SubjectId,CrownBoardRules.UnitData(actor).VisualId,e);
                Prepare(CrownPresentation.Style(battle,action,e,actor,target).Overlay.Animation);
            }
            if(actor!=null && e.Kind=="移动")_ =Event(battle,"Move",CrownBoardRules.UnitData(actor).VisualId,e);
            if(actor!=null && e.Kind=="区域伤害" && !string.IsNullOrEmpty(e.AttackId))
            {
                string impact=CrownAnimationRules.AttackDefinition(e,CrownBoardRules.UnitData(actor)).ImpactAnimationGroupId;
                if(!string.IsNullOrEmpty(impact))_=Event(battle,impact,CrownBoardRules.UnitData(actor).VisualId,e);
            }
            if(actor!=null && CrownProjectileSystem.IsAttack(e))
            {
                var attack=CrownAnimationRules.AttackDefinition(e,CrownBoardRules.UnitData(actor));
                _=Event(battle,attack.AnimationGroupId,CrownBoardRules.UnitData(actor).VisualId,e);
                Prepare(CrownPresentation.Style(battle,CrownAnimationRules.Action(battle,e,actor),e,actor,target).Overlay.Animation);
                if(!string.IsNullOrEmpty(attack.ImpactAnimationGroupId))
                    _=Event(battle,attack.ImpactAnimationGroupId,CrownBoardRules.UnitData(actor).VisualId,e);
            }
            if(target!=null && (e.Kind=="死亡" || (e.Kind=="攻击" || e.Kind=="反击" || e.Kind=="散射" || e.Kind=="区域伤害") && (e.HpLoss+e.ShieldLoss+e.TemporaryShieldLoss>0 || CrownPresentation.PoseAttack(battle,e))))
            {
                var stats=CrownBoardRules.UnitData(target);
                _=Event(battle,"Hit",stats.VisualId,e,stats.Hp);
                _=Event(battle,"Idle",stats.VisualId,e);
            }
            Prepare(battle.Projectile.Animation);
            foreach(var flight in battle.ScatterProjectiles)Prepare(flight.Animation);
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
                _=Event(battle,"Hit",stats.VisualId,entry,stats.Hp);
                _=Event(battle,"Idle",stats.VisualId,entry);
            }
            if(actor!=null && CrownProjectileSystem.IsAttack(e))
                _=Event(battle,"Idle",CrownBoardRules.UnitData(actor).VisualId,e);
            bool wholeHeadquarters=e.Kind=="主城升级"&&CrownPresentation.HasWholeHeadquarters(battle.State,e);
            if(wholeHeadquarters)
            {
                var clip=CrownWholeSettlementRules.HeadquartersClip(battle.State,e);Prepare(clip);
                if(clip!=null){Prepare(CrownAnimationRules.Presentation("Upgrade-Smoke"));Prepare(CrownAnimationRules.Presentation("Upgrade-Mallet"));Prepare(CrownAnimationRules.Presentation("Upgrade-Fireworks"));}
            }
            if(e.Kind=="村庄庆典" || e.Kind=="主城升级"&&!wholeHeadquarters)Prepare(CrownAnimationRules.Presentation("Upgrade-Fireworks"));
            if(e.Kind=="主城升级"&&!wholeHeadquarters)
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
                    var faction=e.Player>=0?battle.State.Armies[e.Player].Info.Faction:CrownFaction.Empire;
                    var whole=CrownWholeSettlementRules.TransitionClip(CrownSettlementLayoutCsvData.Find(CrownBoardRules.Map(battle.State).Id,definition.TemplateId),faction,transition);
                    Prepare(whole);
                    string upgrade=whole?.SettlementBody?.UpgradeAnimationId;
                    if(!string.IsNullOrEmpty(upgrade))Prepare(CrownAnimationRules.Presentation(upgrade));
                    if(transition.Kind==ECrownSettlementTransitionKind.Cancel ||
                        transition.Kind==ECrownSettlementTransitionKind.Demolish && !string.IsNullOrEmpty(transition.ActionVisualId))
                        Prepare(CrownAnimationRules.Presentation(CrownSettlementPresentation.SiteDemolitionId));
                    foreach(string id in transition.AnimationIds)Prepare(CrownAnimationRules.Presentation(id));
                    Prepare(CrownAnimationRules.Presentation("Upgrade-Smoke"));Prepare(CrownAnimationRules.Presentation("Upgrade-Mallet"));
                }
            }
            // Re-requesting reports shared preparation errors rather than leaving the clock stuck silently.
            foreach(var choice in choices.Values)resources.Request(choice);
            return !resources.IsLoading;
        }
    }

    public static class CrownAnimationRules
    {
        public static CrownAnimationData Presentation(string id)
        {
            var clip=DataApi.GetData<CrownAnimationData>(id);
            if(clip==null || clip.Kind!=CrownAnimationKind.Presentation)
                throw new InvalidOperationException("Missing presentation animation: "+id);
            return clip;
        }
        private static readonly Random ambientRandom=new();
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
            var context=TaskApi.CreateContext<TaskContextCrownAnimation>();
            try
            {
                context.SetEvent(heavyAttack,heavyHit,moving);
                random??=ambientRandom;
                CrownAnimationData selected=null;int count=0;
                foreach(var candidate in DataApi.GetEnumerator<CrownAnimationData>())
                {
                    if(candidate.GroupId!=group || candidate.VisualId!=visual && candidate.VisualId!="*")continue;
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
            return battle.Animations.Event(battle,e.Pose.Enabled?e.Pose.AnimationGroup:AttackDefinition(e,stats).AnimationGroupId,stats.VisualId,e);
        }
        public static CrownAnimationData OptionalEvent(CrownBattleComponent battle,string group,CrownUnitState unit,CrownBattleEvent e)
        {
            if(unit==null)return null;
            string modelId=CrownBoardRules.UnitData(unit).VisualId;
            if(string.IsNullOrEmpty(CrownUnitModelRules.ForVisual(modelId).Group(group,true)))return null;
            return battle.Animations.Event(battle,group,modelId,e);
        }
        public static CrownAttackCsvData AttackDefinition(CrownBattleEvent e,ICrownUnitStats stats)
            =>new CrownAttackProfile(stats,e.AttackId).Definition;
    }
}

