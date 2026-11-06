using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Consumes committed events only. Skipping never resolves a second combat.</summary>
    public static partial class CrownPresentation
    {
        public static float TerritorySecondsPerCell=>DataApi.GetData<CrownPresentationData>()?.TerritorySecondsPerCell??.8f;
        public static float CaptureFlagDropSeconds=>DataApi.GetData<CrownPresentationData>()?.CaptureFlagDropSeconds??.45f;
        // A presentation journal owned by the battle component, separate from the rules state.
        public sealed class KnowledgeFrame : PooledObject
        {
            public readonly CrownBattleState State=new();
            public HashSet<int>[] Visible={new(),new()};
            public int Actor,CaptureProgress,TemporaryArmor,TemporaryMove,Revision;
            public long MovementSpent;
            public CrownCell ActorCell;
            public string CaptureBuilding;
            public bool Acted,Moved;
            public void Read(CrownBattleState source,int actorId)
            {
                Revision=source.Revision;CrownDelayedAreaRules.Copy(source,State);
                State.MapId=source.MapId;State.Fog=source.Fog;State.CurrentPlayer=source.CurrentPlayer;State.Round=source.Round;
                State.ActiveMap=CrownBoardRules.Map(source);
                if(State.Armies.Length!=source.Armies.Length)
                {
                    State.Armies=new CrownArmyState[source.Armies.Length];State.Intel=new CrownIntel[source.Armies.Length];Visible=new HashSet<int>[source.Armies.Length];
                    for(int i=0;i<State.Armies.Length;i++){State.Armies[i]=new CrownArmyState();State.Intel[i]=new CrownIntel();Visible[i]=new HashSet<int>();}
                }
                for(int p=0;p<source.Armies.Length;p++)
                {
                    var a=source.Intel[p];var b=State.Intel[p];
                    Copy(a.VisibleCells,b.VisibleCells);Copy(a.RevealedUnits,b.RevealedUnits);
                    Copy(a.BuildingOwners,b.BuildingOwners);Copy(a.HeadquartersTiers,b.HeadquartersTiers);Copy(a.CaptureProgress,b.CaptureProgress);
                    Copy(a.ExploredCells,b.ExploredCells);Copy(a.BuildingObservedRevision,b.BuildingObservedRevision);Copy(a.CapturePlayers,b.CapturePlayers);Copy(a.Prosperity,b.Prosperity);
                    while(b.Settlements.Count<a.Settlements.Count)b.Settlements.Add(new CrownSettlementKnowledge());
                    if(b.Settlements.Count>a.Settlements.Count)b.Settlements.RemoveRange(a.Settlements.Count,b.Settlements.Count-a.Settlements.Count);
                    for(int i=0;i<a.Settlements.Count;i++)CrownSettlementConstructionRules.CopyKnowledge(a.Settlements[i],b.Settlements[i]);
                    var from=source.Armies[p];var to=State.Armies[p];
                    to.Info.Control=from.Info.Control;to.Info.Team=from.Info.Team;to.Info.Defeated=from.Info.Defeated;
                    to.Info.Faction=from.Info.Faction;to.Info.ColorRgb=from.Info.ColorRgb;to.Economy.Food=from.Economy.Food;to.Economy.Gold=from.Economy.Gold;
                    to.Economy.Tribute=from.Economy.Tribute;
                    to.Info.AbilityUsed=from.Info.AbilityUsed;
                    to.Progression.Research=from.Progression.Research;
                    to.Info.OwnTurn=from.Info.OwnTurn;
                    to.Economy.IncomeFood=from.Economy.IncomeFood;to.Economy.IncomeGold=from.Economy.IncomeGold;
                    to.Economy.IncomeTribute=from.Economy.IncomeTribute;
                    Visible[p].Clear();foreach(var u in source.Units)if(CrownBoardRules.UnitVisible(source,p,u))Visible[p].Add(u.Id);
                }
                while(State.Buildings.Count<source.Buildings.Count)State.Buildings.Add(new CrownBuildingState());
                if(State.Buildings.Count>source.Buildings.Count)State.Buildings.RemoveRange(source.Buildings.Count,State.Buildings.Count-source.Buildings.Count);
                for(int i=0;i<source.Buildings.Count;i++)
                {
                    var from=source.Buildings[i];var to=State.Buildings[i];
                    to.Prosperity=from.Prosperity;to.CapturePoints=from.CapturePoints;to.CaptureOwner=from.CaptureOwner;to.Id=from.Id;to.Owner=from.Owner;to.Tier=from.Tier;to.Order=from.Order;to.Remaining=from.Remaining;
                    to.UnitId=from.UnitId;to.ProductionTotal=from.ProductionTotal;to.ProductionRemaining=from.ProductionRemaining;
                    to.RecruitmentUsedThisTurn=from.RecruitmentUsedThisTurn;
                    to.UsedBuilds=from.UsedBuilds;to.ConstructionStageId=from.ConstructionStageId;
                    to.SubmittedTurn=from.SubmittedTurn;to.PaidFood=from.PaidFood;to.PaidGold=from.PaidGold;
                    to.SubmittedOwner=from.SubmittedOwner;
                    to.PaidTribute=from.PaidTribute;
                    to.CompletedConstruction.Clear();foreach(var built in from.CompletedConstruction)to.CompletedConstruction.Add(built.Copy());
                }
                CrownTerritoryRules.Capture(source,State);
                Actor=actorId;var actor=source.Units.Find(u=>u.Id==actorId);
                if(actor!=null){ActorCell=actor.Cell;CaptureProgress=actor.CaptureProgress;CaptureBuilding=actor.CaptureBuilding;Acted=actor.Acted;Moved=actor.Moved;TemporaryArmor=actor.TemporaryArmor;TemporaryMove=actor.TemporaryMove;MovementSpent=actor.MovementSpent;}
            }
            private static void Copy(List<int> from,List<int> to){to.Clear();to.AddRange(from);}
            protected override void OnCollect()
            {
                CrownDelayedAreaRules.Clear(State);
                State.MapId=null;State.ActiveMap=null;Actor=CaptureProgress=TemporaryArmor=TemporaryMove=0;MovementSpent=0;ActorCell=default;CaptureBuilding=null;Acted=Moved=false;
                foreach(var visible in Visible)visible.Clear();
                foreach(var army in State.Armies)army.Progression.Research=default;
                foreach(var intel in State.Intel){intel.VisibleCells.Clear();intel.RevealedUnits.Clear();intel.BuildingOwners.Clear();intel.HeadquartersTiers.Clear();intel.CaptureProgress.Clear();intel.ExploredCells.Clear();intel.BuildingObservedRevision.Clear();intel.CapturePlayers.Clear();intel.Prosperity.Clear();}
                foreach(var intel in State.Intel)intel.Settlements.Clear();
                foreach(var building in State.Buildings){building.Id=building.ConstructionStageId=null;building.CompletedConstruction.Clear();building.UsedBuilds=0;}
            }
        }
        public static void RecordKnowledge(CrownBattleState s,CrownBattleEvent e)
        {
            if(s.PresentationFrames==null)return;
            var frame=ObjectPool<KnowledgeFrame>.Alloc();frame.Read(s,e.Actor);s.PresentationFrames.Add(frame);
        }
        public static void Capture(CrownBattleComponent component)
        {
            component.PresentationWasSkipped=false;
            if(component.CurrentPresentation!=null)CrownActionScheduling.Seal(component);
            var track=ObjectPool<CrownPresentationTrack>.Alloc();
            track.Animations.ResourcesEnabled=component.Animations.ResourcesEnabled;
            component.Presentations.Add(track);component.CurrentPresentation=track;
            var s=component.State;
            if(component.VisualVisible.Length!=s.Armies.Length)
            {
                component.VisualVisible=new HashSet<int>[s.Armies.Length];
                for(int i=0;i<component.VisualVisible.Length;i++)component.VisualVisible[i]=new HashSet<int>();
            }
            foreach(var source in s.Units)
            {
                if(component.VisualUnits.Exists(u=>u.Id==source.Id))continue;
                var u=ObjectPool<CrownUnitState>.Alloc();u.Id=source.Id;u.UnitId=source.UnitId;u.Owner=source.Owner;u.Cell=source.Cell;u.Hp=source.Hp;u.Shield=source.Shield;u.Acted=source.Acted;u.Moved=source.Moved;u.MovementSpent=source.MovementSpent;
                CrownAttributeRules.CopySnapshot(source,u);
                CrownHeroRules.CopyProgression(source,u);
                u.Sp=source.Sp;u.Skills.Clear();foreach(var skill in source.Skills)u.Skills.Add(new CrownUnitSkillState{Id=skill.Id,ReadyOwnTurn=skill.ReadyOwnTurn});
                u.FormationShieldRemaining=source.FormationShieldRemaining;u.FormationShieldGrantedTurn=source.FormationShieldGrantedTurn;
                u.CaptureProgress=source.CaptureProgress;u.CaptureBuilding=source.CaptureBuilding;u.Healed=source.Healed;u.Buffs.Clear();u.Buffs.AddRange(source.Buffs);u.TemporaryArmor=source.TemporaryArmor;u.TemporaryMove=source.TemporaryMove;component.VisualUnits.Add(u);
                for(int p=0;p<s.Armies.Length;p++)if(CrownBoardRules.UnitVisible(s,p,source))component.VisualVisible[p].Add(u.Id);
            }
            var initial=ObjectPool<KnowledgeFrame>.Alloc();initial.Read(s,0);component.KnowledgeFrames.Add(initial);component.VisualKnowledge=initial;
            s.PresentationFrames=component.KnowledgeFrames;
            component.VisualSnapshot=true;component.ImpactShown=false;
        }
        public static void ClearAllSnapshots(CrownBattleComponent component)
        {
            while(component.Presentations.Count>0)
            {component.CurrentPresentation=component.Presentations[component.Presentations.Count-1];ClearSnapshot(component);}
            ClearSnapshot(component);
        }
        public static void SetResourcesEnabled(CrownBattleComponent component,bool enabled)
        {
            component.Animations.ResourcesEnabled=enabled;
            if(!enabled)component.Animations.Clear();
            foreach(var track in component.Presentations)
            {track.Animations.ResourcesEnabled=enabled;if(!enabled)track.Animations.Clear();}
        }
        public static void SynchronizeUnit(CrownBattleComponent component,int id)
        {
            var actual=component.State.Units.Find(u=>u.Id==id);var visual=component.VisualUnits.Find(u=>u.Id==id);
            if(actual!=null && visual!=null)
            {
                visual.Cell=actual.Cell;visual.Acted=actual.Acted;visual.Moved=actual.Moved;visual.MovementSpent=actual.MovementSpent;
                visual.Hp=actual.Hp;visual.Shield=actual.Shield;visual.Sp=actual.Sp;
                visual.CaptureProgress=actual.CaptureProgress;visual.CaptureBuilding=actual.CaptureBuilding;
                visual.TemporaryArmor=actual.TemporaryArmor;visual.TemporaryMove=actual.TemporaryMove;
                visual.Buffs.Clear();visual.Buffs.AddRange(actual.Buffs);
            }
            if(component.KnowledgeFrames.Count>0)
            {var frame=component.KnowledgeFrames[component.KnowledgeFrames.Count-1];frame.Read(component.State,id);ApplyKnowledge(component,frame);}
        }
        public static void ClearSnapshot(CrownBattleComponent component)
        {
            var track=component.CurrentPresentation;
            if(track!=null)
            {
                // Keep the most recent knowledge frame alive until the shared visual snapshot ends.
                if(track.KnowledgeFrames.Contains(component.VisualKnowledge))
                {track.KnowledgeFrames.Remove(component.VisualKnowledge);component.RetainedKnowledge.Add(component.VisualKnowledge);}
                component.Presentations.Remove(track);component.CurrentPresentation=null;track.CollectToPool();component.SchedulingVersion++;
                if(component.Presentations.Count>0)
                {component.CurrentPresentation=component.Presentations[0];component.State.PresentationFrames=null;return;}
            }
            if(component.State!=null)CrownChannelAnimations.Tick(component,0,true);else CrownChannelAnimations.Clear(component);
            component.Projectile.Reset();component.Animations.Clear();component.ScatterEventIndices.Clear();component.ScatterEndIndex=0;
            foreach(var stone in component.ScatterProjectiles)stone.Reset();
            if(component.State!=null)component.State.PresentationFrames=null;
            component.VisualKnowledge=null;
            foreach(var frame in component.KnowledgeFrames)frame.CollectToPool();component.KnowledgeFrames.Clear();
            foreach(var frame in component.RetainedKnowledge)frame.CollectToPool();component.RetainedKnowledge.Clear();
            foreach(var u in component.VisualUnits)u.CollectToPool();component.VisualUnits.Clear();
            foreach(var visible in component.VisualVisible)visible.Clear();component.VisualSnapshot=false;component.ImpactShown=false;
            component.MovingActor=component.MovementEvent=-1;component.CompletedMoveSeconds=0;
            component.SkillFacingActor=-1;component.ScatterKnowledgeIndex=0;
        }
        public static void RevealParticipants(CrownBattleComponent component)
        {
            if(component.CurrentPresentation!=null)component.CurrentPresentation.Started=true;
            if(component.PresentationIndex>=component.PresentationEvents.Count)return;
            var e=component.PresentationEvents[component.PresentationIndex];
            if(e.ChannelStateCaptured)
            {
                var caster=component.VisualUnits.Find(u=>u.Id==e.Actor);
                if(caster!=null)caster.Channel=e.ChannelAfter?.Copy();
            }
            if(e.Spawn!=null)
            {
                var snapshot=e.Spawn;
                var spawned=component.VisualUnits.Find(u=>u.Id==snapshot.Id);
                if(spawned==null){spawned=ObjectPool<CrownUnitState>.Alloc();component.VisualUnits.Add(spawned);}
                spawned.Id=snapshot.Id;spawned.UnitId=snapshot.UnitId;spawned.Owner=snapshot.Owner;spawned.Cell=snapshot.Cell;
                spawned.Hp=snapshot.Hp;spawned.Shield=snapshot.Shield;spawned.Summon=snapshot.Summon.Copy();
                spawned.Attributes??=new CrownUnitStats();spawned.Attributes.CopyFrom(snapshot.Stats);spawned.AttributesReady=true;
            }
            BeginMovement(component,e);
            if(e.Kind=="遭遇阻挡" && component.PresentationIndex+1<component.KnowledgeFrames.Count)
            {
                var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);
                if(actor!=null)actor.Cell=component.KnowledgeFrames[component.PresentationIndex+1].ActorCell;
            }
            if(e.KnowledgeCaptured)
            {
                for(int p=0;p<component.VisualVisible.Length;p++)
                {
                    if((e.ActorMask&(1<<p))!=0)component.VisualVisible[p].Add(e.Actor);else component.VisualVisible[p].Remove(e.Actor);
                    if(e.Target!=e.Actor){if((e.TargetMask&(1<<p))!=0)component.VisualVisible[p].Add(e.Target);else component.VisualVisible[p].Remove(e.Target);}
                }
                return;
            }
            {
                if(e.Kind!="攻击" && e.Kind!="反击" && e.Kind!="散射" && e.Kind!="遭遇阻挡")return;
                var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);var target=component.VisualUnits.Find(u=>u.Id==e.Target);
                for(int p=0;p<component.VisualVisible.Length;p++)
                {
                    if((actor!=null && actor.Owner==p)||(target!=null && target.Owner==p))
                    {if(actor!=null)component.VisualVisible[p].Add(actor.Id);if(target!=null)component.VisualVisible[p].Add(target.Id);}
                }
            }
        }
        public static bool FacesLeft(CrownBattleComponent component,int unitId)=>component.FacingLeft.TryGetValue(unitId,out bool left) && left;
        public static void FaceTowards(CrownBattleComponent component,int unitId,CrownCell origin,CrownCell target)
        {
            if(target.X!=origin.X)component.FacingLeft[unitId]=target.X<origin.X;
        }
        public static void FaceSkillTarget(CrownBattleComponent component,CrownAction action)
        {
            var actor=component.VisualUnits.Find(u=>u.Id==action.Unit);
            var skill=DataApi.GetData<CrownSkillCsvData>(action.SkillId);
            if(actor==null || skill==null)return;
            if(!CrownSkillRules.IsInstant(component.State,actor,skill))
                FaceTowards(component,actor.Id,actor.Cell,action.Destination);
            component.SkillFacingActor=actor.Id;
        }
        public static CrownUnitPoses MovementPoses(CrownBattleComponent component,CrownBattleEvent e)
        {
            var actor=component.VisualUnits.Find(u=>u.Id==e.Actor)??component.State.Units.Find(u=>u.Id==e.Actor);
            var poses=actor==null?null:CrownUnitModelRules.MovementPoses(actor);
            if(poses==null || !CrownUnitPoses.PositiveFinite(poses.MovementSpeed) || !CrownUnitPoses.PositiveFinite(1/poses.MovementSpeed))throw new InvalidOperationException("Missing or invalid movement presentation: "+actor?.UnitId);
            return poses;
        }
        internal static void BeginMovement(CrownBattleComponent component,CrownBattleEvent e)
        {
            if(component.MovementEvent==component.PresentationIndex)return;
            var previous=component.VisualUnits.Find(u=>u.Id==component.MovingActor);
            if(previous!=null)CrownMovementPresentation.End(previous,previous.MovementPresentationOperation);
            component.MovementEvent=component.PresentationIndex;
            if(e.Kind!="移动")
            {
                component.MovingActor=-1;component.CompletedMoveSeconds=0;
                if(CrownProjectileSystem.IsAttack(e))
                {
                      if(e.Pose.Enabled)component.FacingLeft[e.Actor]=e.Pose.FacingLeft;
                    var fighter=component.VisualUnits.Find(u=>u.Id==e.Actor);
                    if(fighter!=null && component.SkillFacingActor!=e.Actor && e.Cell.X!=fighter.Cell.X && (!e.KnowledgeCaptured || (e.ActorMask&(1<<CrownObserver.Player(component.State)))!=0))
                        FaceTowards(component,e.Actor,fighter.Cell,e.Cell);
                    if(fighter!=null && e.Target!=e.Actor && component.SkillFacingActor!=e.Target && (e.Kind=="攻击" || e.Kind=="反击" || e.Kind=="散射") &&
                        (!e.KnowledgeCaptured || (e.TargetMask&(1<<CrownObserver.Player(component.State)))!=0))
                    {
                        var defender=component.VisualUnits.Find(u=>u.Id==e.Target);
                        if(defender!=null)
                            component.FacingLeft[e.Target]=fighter.Cell.X==defender.Cell.X
                                ?!FacesLeft(component,e.Actor):fighter.Cell.X<defender.Cell.X;
                    }
                }
                return;
            }
            if(component.MovingActor!=e.Actor){component.MovingActor=e.Actor;component.CompletedMoveSeconds=0;}
            int observer=CrownObserver.Player(component.State);
            if(e.KnowledgeCaptured && (e.ActorMask&(1<<observer))==0)return;
            var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);
            if(actor!=null)
            {CrownMovementPresentation.Begin(actor);FaceTowards(component,e.Actor,actor.Cell,e.Cell);}
        }
        public const float FeedbackSeconds=1.15f;
        public static CrownHeadquartersCsvData.Level UpgradeConfiguration(CrownBattleState state,CrownBattleEvent e)
        {
            var definition=CrownBoardRules.BuildingAt(state,e.Cell);
            var building=CrownBoardRules.Building(state,definition.Id);
            return CrownHeadquartersCsvData.Get(state.Armies[building.Owner].Info.Faction,e.HpAfter-1);
        }
        public static bool IsHeavyHit(int hpLoss,int maxHp)=>hpLoss>3 && maxHp>0 && (long)hpLoss*10>=maxHp;

        public static CrownAnimationPresentationStyle Style(CrownBattleComponent component,CrownAnimationData clip,
            CrownBattleEvent e,CrownUnitState owner,CrownUnitState interaction)
        {
            bool contact=PoseAttack(component,e);
            var attacker=component.VisualUnits.Find(u=>u.Id==e.Actor);
            bool melee=contact && attacker!=null && string.IsNullOrEmpty(CrownAnimationRules.Action(component,e,attacker).ActionSettings.ProjectileKey);
            return component.Animations.Style(component,clip,e,owner,interaction,contact,melee);
        }
        public static float PoseDuration(CrownBattleComponent component,CrownAnimationData clip,CrownBattleEvent e,
            CrownUnitState owner,CrownUnitState interaction)=>Math.Max(e.Pose.Enabled && owner?.Id==e.Actor?e.Pose.Seconds:clip.PoseSeconds(),Style(component,clip,e,owner,interaction).Duration);
        public static bool PoseAttack(CrownBattleComponent component,CrownBattleEvent e)
        {
            if(e.Pose.Enabled)return true;
            if(e.Kind!="攻击" && e.Kind!="反击" && e.Kind!="散射" && e.Kind!="散射落空")return false;
            var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);
            if(actor==null)return false;
            var clip=CrownAnimationRules.Action(component,e,actor);
            return clip.Kind==CrownAnimationKind.Action;
        }
        public static bool IsFatalImpact(CrownBattleEvent e)=>!e.SuppressHitReaction && (e.Kind=="攻击" || e.Kind=="反击" || e.Kind=="散射") && e.Target>=0 && e.HpAfter<=0 && e.HpLoss>0;
        private static float ReactionSeconds(CrownBattleComponent component,CrownBattleEvent e)
        {
            float duration=FeedbackSeconds;
            if(e.SuppressHitReaction)return duration;
            var source=component.VisualUnits.Find(u=>u.Id==e.Actor)??component.State.Units.Find(u=>u.Id==e.Actor);
            if(source!=null && CrownProjectileSystem.IsAttack(e))
            {
                var sourceStats=CrownBoardRules.UnitData(source);
                string group=CrownAnimationRules.AttackDefinition(e,sourceStats).ImpactAnimationGroupId;
                if(!string.IsNullOrEmpty(group))duration=Math.Max(duration,component.Animations.Event(component,group,sourceStats.VisualId,e).Duration);
            }
            var target=component.VisualUnits.Find(u=>u.Id==e.Target)??component.State.Units.Find(u=>u.Id==e.Target);
            if(target==null)return duration;
            bool fatal=IsFatalImpact(e),single=PoseAttack(component,e);
            if(!fatal && e.HpLoss+e.ShieldLoss+e.TemporaryShieldLoss<=0 && !single)return duration;
            var stats=CrownBoardRules.UnitData(target);
            var clip=component.Animations.Event(component,"Hit",stats.VisualId,e,stats.Hp);
            return Math.Max(duration,PoseDuration(component,clip,e,target,component.VisualUnits.Find(u=>u.Id==e.Actor)));
        }
        public static bool DeathAlreadyPresented(CrownBattleComponent component,CrownBattleEvent e)
        {
            if(e.Kind!="死亡" || component.PresentationIndex==0)return false;
            // Scatter resolves several targets before appending the death journal entries.
            for(int i=component.PresentationIndex-1;i>=0;i--)
            {
                var previous=component.PresentationEvents[i];
                if(previous.Target!=e.Target)continue;
                if(IsFatalImpact(previous))return true;
                if(previous.Kind=="死亡")return false;
            }
            return false;
        }
        public static float Duration(CrownBattleComponent component,CrownBattleEvent e,bool simple=false)
        {
            if(e.HasDisplacement)return .9f;
            if(e.Kind=="占领完成")return CaptureFlagDropSeconds+TerritorySecondsPerCell;
            if(e.Kind=="持续施法")return 0;
            if(e.Area!=null)return e.Kind=="区域爆炸"?1.15f:.65f;
            if(e.Kind is "区域伤害" or "区域治疗" or "疆域伤害")return FeedbackSeconds;
            if(e.Pose.Enabled)
            {
                float span=Math.Max(e.ActionDuration,e.FixedImpactTime+ReactionSeconds(component,e));
                var owner=component.VisualUnits.Find(u=>u.Id==e.Actor);
                var other=component.VisualUnits.Find(u=>u.Id==e.Target);
                if(owner!=null && CrownProjectileSystem.IsAttack(e))
                {
                    span=Math.Max(span,PoseDuration(component,CrownAnimationRules.Action(component,e,owner),e,owner,other));
                    if(other!=null && e.HpLoss+e.ShieldLoss+e.TemporaryShieldLoss>0)
                        span=Math.Max(span,e.FixedImpactTime+ReactionSeconds(component,e));
                }
                return span;
            }
            if(CrownSettlementPresentation.IsAnimated(e))
            {
                var definition=CrownBoardRules.Map(component.State).Buildings.Find(b=>b.Id==e.Settlement?.BuildingId)
                    ??throw new InvalidOperationException("Missing settlement presentation definition");
                var map=CrownBoardRules.Map(component.State);
                int owner=e.Player;
                float duration=CrownSettlementLayoutCsvData.Find(map.Id,definition.TemplateId)!=null?
                    CrownWholeSettlementRules.Duration(e,definition,owner>=0?component.State.Armies[owner].Info.Faction:CrownFaction.Empire,map.Id):
                    CrownSettlementPresentation.Duration(e,definition);
                return CrownSettlementLayoutCsvData.HasTemplate(definition.TemplateId)?duration:Math.Max(.38f,duration);
            }
            if(e.Kind=="技能动画")
            {if(string.IsNullOrEmpty(e.SubjectId))return 0;var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);return actor==null?.38f:PoseDuration(component,component.Animations.Event(component,e.SubjectId,CrownBoardRules.UnitData(actor).VisualId,e),e,actor,component.VisualUnits.Find(u=>u.Id==e.Target));}
            if(e.Kind is "召唤" or "召唤完成" or "撤离")
            {
                var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);
                var clip=CrownAnimationRules.OptionalEvent(component,e.Kind=="撤离"?"Departure":"Spawn",actor,e);
                return clip?.Duration??.38f;
            }
            if(e.Kind=="死亡")
            {
                if(DeathAlreadyPresented(component,e))return 0;
                var target=component.VisualUnits.Find(u=>u.Id==e.Target)??component.State.Units.Find(u=>u.Id==e.Target);
                var stats=CrownBoardRules.UnitData(target);
                return PoseDuration(component,component.Animations.Event(component,"Hit",stats.VisualId,e,stats.Hp),e,target,component.VisualUnits.Find(u=>u.Id==e.Actor));
            }
            var attack=CrownProjectileSystem.Animation(component,e);
            if(attack!=null)
            {
                float feedback=ReactionSeconds(component,e);
                float impact=ImpactAt(component,e,simple);
                float actorDuration=attack.ReturnProjectile?Math.Max(attack.Duration,attack.ContactTime+2*component.Projectile.FlightSeconds):attack.Duration;
                var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);
                if(actor!=null)
                {
                    var clip=CrownAnimationRules.Action(component,e,actor);
                    actorDuration=Math.Max(actorDuration,Style(component,clip,e,actor,component.VisualUnits.Find(u=>u.Id==e.Target)).Duration);
                }
                if(e.ChainIndex>1)actorDuration=0;
                return Math.Max(actorDuration,impact+feedback);
            }
            if(e.Kind=="主城升级"&&HasWholeHeadquarters(component.State,e))
            {var clip=CrownWholeSettlementRules.HeadquartersClip(component.State,e);return clip==null?0:clip.Duration+CrownAnimationRules.Presentation("Upgrade-Fireworks").Duration;}
            return e.Kind=="村庄庆典"?CrownAnimationRules.Presentation("Upgrade-Fireworks").Duration:e.Kind=="主城升级"?UpgradeConfiguration(component.State,e).UpgradeDuration+CrownAnimationRules.Presentation("Upgrade-Fireworks").Duration:e.Kind=="移动"?1/MovementPoses(component,e).MovementSpeed:CrownProjectileSystem.IsAttack(e)?FeedbackSeconds:.38f;
        }
        public static bool HasWholeHeadquarters(CrownBattleState state,CrownBattleEvent entry)
        {
            var map=CrownBoardRules.Map(state);var building=map.Buildings.Find(x=>x.Headquarters&&x.Anchor.Equals(entry.Cell));
            return building!=null&&CrownSettlementLayoutCsvData.Find(map.Id,building.TemplateId)!=null;
        }
        // Authored actions retain their complete timeline in every presentation mode.
        public static float ImpactAt(CrownBattleComponent component,CrownBattleEvent e,bool simple=false)
        {
            if(e.HasDisplacement)return Duration(component,e,simple);
            if(e.Kind=="占领完成")return CaptureFlagDropSeconds;
            if(e.Pose.Enabled)return e.FixedImpactTime;
            if(CrownSettlementPresentation.IsAnimated(e))return Duration(component,e,simple);
            if(e.Kind=="技能动画" && !string.IsNullOrEmpty(e.SubjectId))
            {
                var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);
                if(actor!=null)
                {
                    var clip=component.Animations.Event(component,e.SubjectId,CrownBoardRules.UnitData(actor).VisualId,e);
                    return 0;
                }
            }
            var attack=CrownProjectileSystem.Animation(component,e);
            if(attack!=null)
            {
                CrownProjectileSystem.Prepare(component,e,attack);
                float release=component.Projectile.HasProjectile?component.Projectile.ReleaseTime:attack.ContactTime;
                return release+component.Projectile.FlightSeconds;
            }
            return e.Kind=="主城升级"?(HasWholeHeadquarters(component.State,e)?CrownWholeSettlementRules.HeadquartersClip(component.State,e)?.Duration??0:UpgradeConfiguration(component.State,e).UpgradeDuration):CrownProjectileSystem.IsAttack(e)?0:Duration(component,e,simple)*.55f;
        }
        public static float ScatterImpactAt(CrownBattleComponent component,int stoneIndex)
        {
            var stone=component.ScatterProjectiles[stoneIndex];
            var fixedEvent=component.PresentationEvents[component.ScatterEventIndices[stoneIndex]];
            if(fixedEvent.Pose.Enabled)return fixedEvent.FixedImpactTime;
            return stone.HasProjectile?stone.ReleaseTime+stone.FlightSeconds:
                ImpactAt(component,component.PresentationEvents[component.ScatterEventIndices[stoneIndex]]);
        }
        public static float ScatterDuration(CrownBattleComponent component,int stoneIndex,bool simple=false)
        {
            var e=component.PresentationEvents[component.ScatterEventIndices[stoneIndex]];
            float feedback=e.Kind=="散射落空"?.35f:ReactionSeconds(component,e);
            var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);
            float actorDuration=actor==null?0:PoseDuration(component,CrownAnimationRules.Action(component,e,actor),e,actor,component.VisualUnits.Find(u=>u.Id==e.Target));
            return Math.Max(Math.Max(e.ActionDuration,actorDuration),ScatterImpactAt(component,stoneIndex)+feedback);
        }
        private static void Apply(CrownBattleComponent component,CrownBattleEvent e,bool complete)
            =>Apply(component,e,complete,component.PresentationIndex);
        private static void Apply(CrownBattleComponent component,CrownBattleEvent e,bool complete,int eventIndex)
            =>Apply(component,e,complete,eventIndex,true);
        private static void Apply(CrownBattleComponent component,CrownBattleEvent e,bool complete,int eventIndex,bool knowledge)
        {
            var target=component.VisualUnits.Find(u=>u.Id==e.Target);
            if(e.HasDisplacement && target!=null)target.Cell=e.Cell;
            if(e.Kind=="SP恢复" && target!=null)target.Sp=e.SpAfter;
            if((e.Kind is "临时护盾" or "临时护盾到期") && target!=null)target.TemporaryShield=e.TemporaryShieldAfter;
            if(e.Kind=="移动" && complete)
            {
                component.CompletedMoveSeconds+=Duration(component,e);
                var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);
                if(actor!=null){actor.Cell=e.Cell;CrownMovementPresentation.End(actor,actor.MovementPresentationOperation);}
            }
            if(e.Kind is "区域伤害" or "区域治疗" or "疆域伤害" || e.Kind=="攻击" || e.Kind=="反击" || e.Kind=="散射" || e.Kind=="治疗")
            {
                if(target!=null){target.Hp=e.HpAfter;target.Shield=e.ShieldAfter;if(e.Kind!="治疗" && e.Kind!="区域治疗")target.TemporaryShield=e.TemporaryShieldAfter;}
            }
            if((e.Kind=="死亡" || e.Kind=="撤离" || IsFatalImpact(e)) && complete && target!=null){component.VisualUnits.Remove(target);target.CollectToPool();}
            if(knowledge && (complete || e.Kind!="移动" && e.Kind!="死亡" && !CrownSettlementPresentation.IsAnimated(e)))
                ApplyEventKnowledge(component,e,eventIndex);
            if(e.Kind=="占领完成" && (!component.ImpactShown || component.PresentationWasSkipped))
            {
                var definition=CrownBoardRules.Map(component.State).Buildings.Find(b=>b.Id==e.SubjectId);
                if(definition!=null)
                {
                    CrownTerritoryListener.Flush(component,definition);
                    if(component.VisualKnowledge!=null)CrownTerritoryRules.FlushDirty(component.VisualKnowledge.State,definition);
                    if(!component.PresentationWasSkipped)
                    {
                        if(component.CaptureFlagLanded.Value.Equals(e))component.CaptureFlagLanded.SetDirty();
                        else component.CaptureFlagLanded.SetValue(e);
                    }
                }
            }
        }
        private static void ApplyEventKnowledge(CrownBattleComponent component,CrownBattleEvent e,int eventIndex)
        {
            if(eventIndex+1<component.KnowledgeFrames.Count)
            {
                var frame=component.KnowledgeFrames[eventIndex+1];ApplyKnowledge(component,frame);
                var actor=component.VisualUnits.Find(u=>u.Id==frame.Actor);
                if(actor!=null && e.Kind!="攻击" && e.Kind!="反击" && e.Kind!="散射")
                {
                    actor.Cell=frame.ActorCell;actor.CaptureProgress=frame.CaptureProgress;actor.CaptureBuilding=frame.CaptureBuilding;
                    actor.Acted=frame.Acted;actor.Moved=frame.Moved;actor.TemporaryArmor=frame.TemporaryArmor;actor.TemporaryMove=frame.TemporaryMove;
                    if(e.Kind=="技能动画")actor.MovementSpent=frame.MovementSpent;
                }
            }
        }
        private static void ApplyKnowledge(CrownBattleComponent component,KnowledgeFrame frame)
        {
            if(component.VisualKnowledge!=null && component.VisualKnowledge.Revision>frame.Revision)return;
            if(component.VisualKnowledge!=null && component.VisualKnowledge!=frame)
                CrownTerritoryRules.CopyCommitted(component.VisualKnowledge.State,frame.State);
            component.VisualKnowledge=frame;
            for(int p=0;p<component.VisualVisible.Length;p++)
            {
                component.VisualVisible[p].Clear();component.VisualVisible[p].UnionWith(frame.Visible[p]);
                // Participants of this exchange remain visible until the whole action ends.
                int visibleThrough=component.ScatterEventIndices.Count>1?component.ScatterEndIndex-1:component.PresentationIndex;
                for(int i=0;i<=visibleThrough && i<component.PresentationEvents.Count;i++)
                {
                    var prior=component.PresentationEvents[i];
                    if(prior.Kind!="攻击" && prior.Kind!="反击" && prior.Kind!="散射" && prior.Kind!="遭遇阻挡")continue;
                    if((prior.ActorMask&(1<<p))!=0)component.VisualVisible[p].Add(prior.Actor);
                    if((prior.TargetMask&(1<<p))!=0)component.VisualVisible[p].Add(prior.Target);
                }
                foreach(var other in component.Presentations)
                {
                    if(other==component.CurrentPresentation)continue;
                    int through=other.ScatterEventIndices.Count>1?other.ScatterEndIndex-1:other.PresentationIndex;
                    for(int i=0;i<=through && i<other.Events.Count;i++)
                    {
                        var prior=other.Events[i];
                        if((prior.ActorMask&(1<<p))!=0)component.VisualVisible[p].Add(prior.Actor);
                        if((prior.TargetMask&(1<<p))!=0)component.VisualVisible[p].Add(prior.Target);
                    }
                }
            }
        }
        private static void ShowResult(CrownBattleComponent component)
        {
            if(component.KnowledgeFrames.Count!=component.PresentationEvents.Count+2)return;
            ApplyKnowledge(component,component.KnowledgeFrames[component.KnowledgeFrames.Count-1]);
            foreach(var unit in component.VisualUnits)
            {
                if(!component.PresentationEvents.Exists(e=>e.Actor==unit.Id || e.Target==unit.Id))continue;
                var final=component.State.Units.Find(u=>u.Id==unit.Id);if(final==null)continue;
                unit.Acted=final.Acted;unit.Moved=final.Moved;unit.MovementSpent=final.MovementSpent;unit.Healed=final.Healed;unit.Buffs.Clear();unit.Buffs.AddRange(final.Buffs);
                unit.Sp=final.Sp;unit.TemporaryShield=final.TemporaryShield;unit.TemporaryShieldExpiresOnOwnTurn=final.TemporaryShieldExpiresOnOwnTurn;
                unit.FormationShieldRemaining=final.FormationShieldRemaining;unit.FormationShieldGrantedTurn=final.FormationShieldGrantedTurn;
                unit.CaptureProgress=final.CaptureProgress;unit.CaptureBuilding=final.CaptureBuilding;
                unit.TemporaryArmor=final.TemporaryArmor;unit.TemporaryMove=final.TemporaryMove;
            }
        }
        public static void Tick(CrownBattleComponent component,float seconds,float speed,bool skip,bool simple=false)
        {
            if(component==null || component.TurnBannerPending)return;
            if(component.Presentations.Count==0){TickCurrent(component,seconds,speed,skip,simple);return;}
            CrownActionScheduling.Seal(component);
            for(int i=0;i<component.Presentations.Count;)
            {
                var track=component.Presentations[i];component.CurrentPresentation=track;
                if(!CrownActionScheduling.CanPresent(component,track)){i++;continue;}
                TickCurrent(component,seconds,speed,skip,simple);
                if(i<component.Presentations.Count && component.Presentations[i]==track)i++;
            }
            component.CurrentPresentation=component.Presentations.Count>0?component.Presentations[0]:null;
        }
        private static void TickCurrent(CrownBattleComponent component,float seconds,float speed,bool skip,bool simple)
        {
            var state=component?.State;
            if(state==null || state.Phase!=CrownPhase.Presenting)return;
            if(component.PresentationModalBlocked)return;
            if(component.CurrentPresentation!=null && !component.CurrentPresentation.Started)RevealParticipants(component);
            if(!skip && component.PresentationIndex<component.PresentationEvents.Count &&
                !component.Animations.PrepareCurrent(component,component.PresentationEvents[component.PresentationIndex]))return;
            int previous=component.PresentationIndex;
            bool construction=component.PresentationIndex<component.PresentationEvents.Count &&
                (component.PresentationEvents[component.PresentationIndex].Kind=="主城升级" || component.PresentationEvents[component.PresentationIndex].Kind=="建筑完成");
            component.PresentationTime+=Math.Max(0,seconds)*(construction?1:Math.Max(.1f,speed));
            if(skip)
            {
                component.PresentationWasSkipped=true;
                // Consume the existing visual path so its final facing matches normal playback.
                while(component.PresentationIndex<component.PresentationEvents.Count)
                {
                    var current=component.PresentationEvents[component.PresentationIndex];BeginMovement(component,current);
                    Apply(component,current,true);component.PresentationIndex++;
                }
            }
            else
            {
                while(component.PresentationIndex<component.PresentationEvents.Count)
                {
                    var current=component.PresentationEvents[component.PresentationIndex];BeginMovement(component,current);float duration=Duration(component,current,simple);
                    CrownProjectileSystem.Prepare(component,current,CrownProjectileSystem.Animation(component,current));
                    if(component.ScatterEventIndices.Count>1 || component.ScatterEventIndices.Count==1 && current.Pose.Enabled)
                    {
                        bool changed=false;
                        for(int i=0;i<component.ScatterEventIndices.Count;i++)
                        {
                            int index=component.ScatterEventIndices[i];var stone=component.ScatterProjectiles[i];
                            duration=Math.Max(duration,ScatterDuration(component,i,simple));
                            stone.Advance(component.PresentationTime);
                            if(!stone.ImpactApplied && component.PresentationTime>=ScatterImpactAt(component,i))
                            {
                                Apply(component,component.PresentationEvents[index],false,index,false);stone.ImpactApplied=true;changed=true;
                            }
                        }
                        component.Projectile.Advance(component.PresentationTime);
                        // Keep journal knowledge monotonic when later stones arrive before earlier ones.
                        for(int i=0;i<component.ScatterEventIndices.Count;i++)
                        {
                            int index=component.ScatterEventIndices[i];
                            if(!component.ScatterProjectiles[i].ImpactApplied)break;
                            int through=i+1<component.ScatterEventIndices.Count?component.ScatterEventIndices[i+1]-1:component.ScatterEndIndex-1;
                            while(component.ScatterKnowledgeIndex<=through)
                            {
                                int next=component.ScatterKnowledgeIndex++;
                                ApplyEventKnowledge(component,component.PresentationEvents[next],next);
                                if(component.PresentationEvents[next].Kind is "临时护盾" or "临时护盾到期")Apply(component,component.PresentationEvents[next],true,next,false);
                            }
                        }
                        if(changed)component.Changed.SetValue(component.Changed.Value+1);
                        if(component.PresentationTime<duration)break;
                        for(int i=component.PresentationIndex;i<component.ScatterEndIndex;i++)
                        {component.NotifyPresentationEventCompleting(component.PresentationEvents[i]);Apply(component,component.PresentationEvents[i],true,i);}
                        component.PresentationTime-=duration;component.PresentationIndex=component.ScatterEndIndex;
                        component.ScatterEventIndices.Clear();component.ImpactShown=false;
                        if(component.PresentationIndex==component.PresentationEvents.Count)ShowResult(component);
                        RevealParticipants(component);
                        if(component.PresentationIndex<component.PresentationEvents.Count && !component.Animations.PrepareCurrent(component,component.PresentationEvents[component.PresentationIndex]))break;
                        continue;
                    }
                    component.Projectile.Advance(component.PresentationTime);
                    if(component.PresentationTime>=duration && current.Kind!="占领完成")component.NotifyPresentationEventCompleting(current);
                    if(component.PresentationTime>=ImpactAt(component,current,simple) && (!component.Projectile.HasProjectile || component.Projectile.Arrived) && !component.ImpactShown)
                    {
                        Apply(component,current,false);component.ImpactShown=true;component.Changed.SetValue(component.Changed.Value+1);
                        // Allow the board to consume the landed flag's territory update before testing wave completion.
                        if(current.Kind=="占领完成" && component.Terrain!=null)
                        {component.PresentationTime=Math.Min(component.PresentationTime,CaptureFlagDropSeconds);break;}
                    }
                    if(component.PresentationTime<duration)break;
                    // The map wave has a distance-dependent duration. Do not spill its wait time into the next event.
                    if(current.Kind=="占领完成" && component.Terrain?.Factions.IsTransitioning==true)
                    {component.PresentationTime=duration;break;}
                    if(current.Kind=="占领完成")component.NotifyPresentationEventCompleting(current);
                    Apply(component,current,true);component.PresentationTime-=duration;component.PresentationIndex++;component.ImpactShown=false;
                    if(component.PresentationIndex==component.PresentationEvents.Count)ShowResult(component);
                    RevealParticipants(component);
                    if(component.PresentationIndex<component.PresentationEvents.Count && !component.Animations.PrepareCurrent(component,component.PresentationEvents[component.PresentationIndex]))break;
                }
            }
            if(component.PresentationIndex>=component.PresentationEvents.Count && (skip || component.PresentationTime>=.2f))
            {
                state.Phase=component.Presentations.Count>1?CrownPhase.Presenting:state.Winner==-2?state.PhaseAfterPresentation:CrownPhase.Finished;
                if(state.Phase!=CrownPhase.Presenting){state.PresentationPlayer=0;state.PhaseAfterPresentation=CrownPhase.Ready;}
                CrownResourceRules.UpdateObserver(state);
                UnityEngine.Debug.Log("[CrownFlow] presentation-complete revision="+state.Revision+" phase="+state.Phase+" player="+state.CurrentPlayer);
                if(state.Phase==CrownPhase.Finished)component.Commands.Clear();
                ClearSnapshot(component);
                component.NotifyPresentationCompleted();
                component.Changed.SetValue(component.Changed.Value+1);
            }
            if(previous!=component.PresentationIndex)component.Changed.SetValue(component.Changed.Value+1);
        }
    }
}
