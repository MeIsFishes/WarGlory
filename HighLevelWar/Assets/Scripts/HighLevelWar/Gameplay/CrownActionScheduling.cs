using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>One committed action's presentation journal. Combat is still resolved once, on the main thread.</summary>
    public sealed class CrownPresentationTrack : PooledObject
    {
        public readonly List<CrownBattleEvent> Events=new();
        public readonly HashSet<int> Participants=new();
        public readonly List<CrownPresentation.KnowledgeFrame> KnowledgeFrames=new();
        public readonly CrownAnimationChoices Animations=new();
        public readonly CrownProjectileFlight Projectile=new();
        public readonly CrownProjectileFlight[] ScatterProjectiles=new CrownProjectileFlight[CrownSettlementAttributeInfo.MaximumAttackCount];
        public CrownPresentationTrack(){for(int i=0;i<ScatterProjectiles.Length;i++)ScatterProjectiles[i]=new CrownProjectileFlight();}
        public readonly List<int> ScatterEventIndices=new();
        public int Revision=-1,PresentationIndex,ScatterEndIndex,ScatterKnowledgeIndex;
        public int MovingActor=-1,MovementEvent=-1;
        public float PresentationTime,CompletedMoveSeconds;
        public bool ImpactShown,Sealed,Exclusive,Started;
        protected override void OnCollect()
        {
            Events.Clear();Participants.Clear();foreach(var frame in KnowledgeFrames)frame.CollectToPool();KnowledgeFrames.Clear();
            Animations.Clear();Animations.ResourcesEnabled=false;Projectile.Reset();foreach(var stone in ScatterProjectiles)stone.Reset();
            ScatterEventIndices.Clear();Revision=-1;PresentationIndex=ScatterEndIndex=ScatterKnowledgeIndex=0;
            MovingActor=MovementEvent=-1;PresentationTime=CompletedMoveSeconds=0;ImpactShown=Sealed=Exclusive=Started=false;
        }
    }

    /// <summary>Shared availability rules for human intents, AI planning and command execution.</summary>
    public static class CrownActionScheduling
    {
        public static bool IsUnitAction(CrownAction action)=>action.Kind is CrownActionKind.Wait or CrownActionKind.Attack or CrownActionKind.Heal or CrownActionKind.Scatter or CrownActionKind.Skill;
        public static bool HasPendingActions(CrownBattleComponent c)
            =>c.Commands.Count>0 || c.Movements.Count>0 || c.Presentations.Count>0 || c.State.Phase==CrownPhase.Presenting;
        public static bool CanSchedule(CrownBattleComponent c)
        {
            var s=c?.State;
            return s!=null && s.Winner==-2 && (s.Phase==CrownPhase.Ready ||
                s.Phase==CrownPhase.Presenting && s.PresentationPlayer==s.CurrentPlayer && s.PhaseAfterPresentation==CrownPhase.Ready);
        }
        public static bool UnitBusy(CrownBattleComponent c,int id)
        {
            if(id<=0)return false;
            if(c.MovementFor(id)!=null)return true;
            foreach(var move in c.Movements)
                if(move.Action.Kind is CrownActionKind.Attack or CrownActionKind.Heal && move.Action.Target==id)return true;
            foreach(var track in c.Presentations)
                foreach(var e in track.Sealed?track.Events:c.State.Events)
                    if(e.Actor==id || e.Target==id)return true;
            // Also support presentations created by the ordinary rules-only/editor entry.
            if(c.Presentations.Count==0 && c.State.Phase==CrownPhase.Presenting)
                foreach(var e in c.State.Events)if(e.Actor==id || e.Target==id)return true;
            return false;
        }
        public static bool CanStart(CrownBattleComponent c,CrownAction action)
        {
            if(!CanSchedule(c) || action.Player!=c.State.CurrentPlayer)return false;
            if(CrownUnitBonusRules.Pending(c.State,c.State.CurrentPlayer)!=null && action.Kind!=CrownActionKind.AssignUnitBonus)return false;
            bool active=c.Movements.Count>0 || c.State.Phase==CrownPhase.Presenting;
            if(!IsUnitAction(action))return !active;
            foreach(var track in c.Presentations)if(track.Exclusive)return false;
            if(action.SequentialIntent && active || UnitBusy(c,action.Unit))return false;
            if(action.Kind is CrownActionKind.Attack or CrownActionKind.Heal)
            {
                if(UnitBusy(c,action.Target))return false;
                // An incoming move-then-attack already reserves its target for its follow-up.
                foreach(var move in c.Movements)
                    if(move.Action.Kind is CrownActionKind.Attack or CrownActionKind.Heal && move.Action.Target==action.Target)return false;
            }
            if(action.Kind==CrownActionKind.Scatter)
            {
                var map=CrownBoardRules.Map(c.State);var center=new CrownCell(action.Target%map.Width,action.Target/map.Width);
                var area=new CrownUnitFootprint(new CrownCell(center.X-1,center.Y+1),3,3);
                foreach(var unit in c.VisualSnapshot?c.VisualUnits:c.State.Units)
                    if(CrownBoardRules.Footprint(unit).Overlaps(area) && UnitBusy(c,unit.Id))return false;
            }
            if(action.Kind==CrownActionKind.Skill && active)
            {
                var actor=c.State.Units.Find(u=>u.Id==action.Unit);var skill=DataApi.GetData<CrownSkillCsvData>(action.SkillId);
                if(actor==null || skill==null || UnitBusy(c,action.Target))return false;
                if(!string.IsNullOrEmpty(skill.PreviewTargetTask))
                {
                    var preview=CrownSkillRules.PreviewTargets(c.State,actor,skill,c.State.Units.Find(u=>u.Id==action.Target),action.Destination);
                    try
                    {
                        if(preview.Problem!=null)return false;
                        foreach(var cell in preview.TargetCells)
                            foreach(var unit in c.VisualSnapshot?c.VisualUnits:c.State.Units)
                                if(CrownBoardRules.Footprint(unit).Contains(cell) && UnitBusy(c,unit.Id))return false;
                    }
                    finally{preview.CollectToPool();}
                }
                else
                {
                    var grid=CrownSkillRules.QueryCells(c.State,actor,skill,action.Destination);
                    try
                    {
                        if(grid.TargetType==ECrownSkillTarget.Cell)
                            foreach(var cell in grid.HintCells)
                                foreach(var unit in c.VisualSnapshot?c.VisualUnits:c.State.Units)
                                    if(CrownBoardRules.Footprint(unit).Contains(cell) && UnitBusy(c,unit.Id))return false;
                    }
                    finally{grid.CollectToPool();}
                }
            }
            return true;
        }
        public static bool CanPresent(CrownBattleComponent c,CrownPresentationTrack track)
        {
            if(c.TurnBannerPending)return false;
            foreach(var move in c.Movements)if(track.Participants.Contains(move.Action.Unit))return false;
            // Secondary effects (for example kill-triggered healing) are known after
            // the ordinary rules commit. Their shared participants retain event order.
            foreach(var earlier in c.Presentations)
            {
                if(earlier==track)return true;
                if(earlier.Exclusive || earlier.Participants.Overlaps(track.Participants))return false;
            }
            return true;
        }
        public static void Seal(CrownBattleComponent c)
        {
            var track=c.CurrentPresentation;if(track==null || track.Sealed)return;
            track.Events.AddRange(c.State.Events);track.Revision=c.State.Revision;track.Sealed=true;
            foreach(var e in track.Events){if(e.Actor>0)track.Participants.Add(e.Actor);if(e.Target>0)track.Participants.Add(e.Target);}
            c.SchedulingVersion++;
        }
    }
}
