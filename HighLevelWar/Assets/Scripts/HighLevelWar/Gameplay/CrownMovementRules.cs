using BbxCommon;
namespace HighLevelWar
{
    public static class CrownMovementRules
    {
        private static readonly Unity.Profiling.ProfilerMarker tickMarker=new("HighLevelWar.Logic.Movement");
        public static bool TryStart(CrownBattleComponent c,CrownAction action)
        {
            var s=c.State;
            if(!CrownActionScheduling.CanStart(c,action))return false;
            if(action.SequentialIntent && (c.Movements.Count>0 || s.Phase!=CrownPhase.Ready))return false;
            if((s.Phase!=CrownPhase.Ready && !(s.Phase==CrownPhase.Presenting && s.PresentationPlayer==s.CurrentPlayer && s.PhaseAfterPresentation==CrownPhase.Ready && s.Winner==-2)) ||
                action.Kind is not (CrownActionKind.Wait or CrownActionKind.Attack or CrownActionKind.Heal or CrownActionKind.Scatter or CrownActionKind.AttackSettlementDefense))return false;
            var unit=s.Units.Find(u=>u.Id==action.Unit);
            if(unit==null || unit.Acted || unit.Owner!=s.CurrentPlayer || action.Player!=s.CurrentPlayer || c.MovementFor(unit.Id)!=null)return false;
            if(!action.QueuedIntent && action.Revision!=s.Revision)return false;
            if(action.QueuedIntent && action.QueuedOwnTurn!=s.Armies[action.Player].Info.OwnTurn)return false;
            if(action.Kind is CrownActionKind.Attack or CrownActionKind.Heal && !s.Units.Exists(x=>x.Id==action.Target && x.Hp>0))return false;
            if(action.Kind==CrownActionKind.AttackSettlementDefense &&
                CrownSettlementDefenseRules.AttackProblem(s,unit,action.Destination,CrownBoardRules.Map(s).Buildings.Find(site=>site.Id==action.Building),action.AttackId,out _)!=null)return false;
            if(action.Path==null || action.Path.Count==0)return false;
            if(CrownBoardRules.ValidatePath(s,unit,action.Path,action.Destination)!=null)return false;
            float speed=CrownUnitModelRules.MovementPoses(unit).MovementSpeed;
            var move=ObjectPool<CrownMoveFlight>.Alloc();move.Action=action;move.Origin=unit.Cell;move.Path.AddRange(action.Path);move.Speed=speed;
            move.FacingLeft=unit.FacingLeft;
            // Commit through the ordinary rules before another unit plans its move.
            // The flight owns only the visual path; the destination is occupied now.
            var commit=new CrownAction{Kind=CrownActionKind.Wait,Player=unit.Owner,Revision=s.Revision,Unit=unit.Id,Destination=action.Destination,Path=action.Path,SkipMovementPresentation=true};
            CrownPresentation.Capture(c);
            var priorPhase=s.Phase;s.Phase=CrownPhase.Ready;
            string error=CrownActionRules.Execute(s,commit);
            CrownActionScheduling.Seal(c);
            if(priorPhase==CrownPhase.Presenting && s.Phase!=CrownPhase.Presenting)s.Phase=CrownPhase.Presenting;
            c.ViewedResourceChange.SetValue(default);c.PresentationIndex=0;c.PresentationTime=0;
            if(error!=null){CrownPresentation.ClearSnapshot(c);move.CollectToPool();return false;}
            // Hidden blockers can stop the authoritative move short of its intent.
            // Animate only the portion the unit actually completed.
            if(!unit.Cell.Equals(action.Destination))
            {
                int end=move.Path.IndexOf(unit.Cell);
                move.Path.RemoveRange(end+1,move.Path.Count-end-1);
            }
            try
            {
                if(move.Path.Count>0)
                {
                    move.PresentationOperation=CrownMovementPresentation.Begin(unit);
                    move.Speed=CrownUnitModelRules.MovementPoses(unit).MovementSpeed;
                    c.Movements.Add(move);UpdateFacing(unit,move);
                }
            }
            catch{CrownMovementPresentation.End(unit,unit.MovementPresentationOperation);move.CollectToPool();throw;}
            if(c.PresentationEvents.Count>0)
            {if(CrownActionScheduling.CanPresent(c,c.CurrentPresentation))CrownPresentation.RevealParticipants(c);}
            else{CrownPresentation.SynchronizeUnit(c,unit.Id);CrownPresentation.ClearSnapshot(c);}
            c.SchedulingVersion++;s.PendingMovements=c.Movements.Count;
            if(move.Path.Count>0)CrownUnitChanges.Notify(s,CrownUnitChangeKind.MovementStarted,unit);
            else move.CollectToPool();
            c.Changed.SetValue(c.Changed.Value+1);return true;
        }
        private static void UpdateFacing(CrownUnitState unit,CrownMoveFlight move)
        {
            int step=System.Math.Min(move.Path.Count-1,(int)System.Math.Floor(move.Distance));
            if(step==move.FacingStep)return;
            // Process crossed corners too when a large tick skips several segments.
            for(int i=move.FacingStep+1;i<=step;i++)
            {
                var from=i==0?move.Origin:move.Path[i-1];var to=move.Path[i];
                move.FacingLeft=CrownBoardRules.HorizontalFacing(move.FacingLeft,to.X-from.X);
            }
            move.FacingLeft=CrownUnitModelRules.MovementPoses(unit).ResolveFacing(move.FacingLeft);
            move.FacingStep=step;
        }
        public static void Tick(CrownBattleComponent c,float seconds)
        {
            using var profile=tickMarker.Auto();
            if(c.Movements.Count==0)return;
            for(int n=c.Movements.Count-1;n>=0;n--)
            {
                var move=c.Movements[n];
                var unit=c.State.Units.Find(u=>u.Id==move.Action.Unit);
                if(unit==null || unit.Hp<=0)
                {CrownMovementPresentation.End(unit,move.PresentationOperation);c.Movements.RemoveAt(n);c.State.PendingMovements=c.Movements.Count;CrownUnitChanges.Notify(c.State,CrownUnitChangeKind.MovementEnded,unit,unitId:move.Action.Unit);move.CollectToPool();continue;}
                string visual=CrownUnitModelRules.MovementPoses(unit).UnitId;
                if(move.Animation!=null && move.Animation.VisualId!="*" && move.Animation.VisualId!=visual)
                {
                    move.AnimationResources?.Dispose();move.AnimationResources=null;
                    move.Animation=CrownAnimationRules.Movement(unit);
                    // Preserve this operation's phase without replaying the old model's past cues.
                    move.SoundFrame=CrownAnimationRules.MovementFrameAt(move.Animation,move.Time)-1;
                }
                move.Animation??=CrownAnimationRules.Movement(unit);
                if(c.Animations.ResourcesEnabled)
                {
                    move.AnimationResources??=new FrameAnimationResourceScope();
                    if(!move.AnimationResources.Request(move.Animation))continue;
                }
                move.Time+=System.Math.Max(0,seconds);UpdateFacing(unit,move);
            }
            // Logical movement was committed at launch. Completion only releases
            // the animation and submits an optional action from the current cell.
            while(c.Movements.Count>0)
            {
                int i=-1;float remaining=float.MaxValue;
                for(int n=0;n<c.Movements.Count;n++)
                {
                    var candidate=c.Movements[n];float arrival=candidate.Path.Count/candidate.Speed-candidate.Time;
                    if(arrival<=0 && (arrival<remaining || arrival==remaining && (i<0 || candidate.Action.Unit<c.Movements[i].Action.Unit)))
                    {i=n;remaining=arrival;}
                }
                if(i<0)break;
                var move=c.Movements[i];
                var s=c.State;var unit=s.Units.Find(u=>u.Id==move.Action.Unit);var follow=move.Action;
                CrownMovementPresentation.End(unit,move.PresentationOperation);
                var visual=c.VisualUnits.Find(u=>u.Id==move.Action.Unit);
                if(unit!=null && visual!=null){visual.Cell=unit.Cell;visual.FacingLeft=move.FacingLeft;}
                if(CrownActionScheduling.CanSchedule(c) && unit!=null && unit.Owner==s.CurrentPlayer && !unit.Acted)
                {
                    if(follow.Kind!=CrownActionKind.Wait && !unit.Acted)
                    {
                        follow.Destination=unit.Cell;follow.Path=new System.Collections.Generic.List<CrownCell>();
                        follow.QueuedIntent=true;follow.QueuedOwnTurn=s.Armies[unit.Owner].Info.OwnTurn;
                        if(follow.SequentialIntent)
                        {var tail=SimplePool<System.Collections.Generic.List<CrownAction>>.Alloc();tail.Clear();while(c.Commands.Count>0)tail.Add(c.Commands.Dequeue());c.Commands.Enqueue(follow);foreach(var command in tail)c.Commands.Enqueue(command);tail.Clear();tail.CollectToPool();}
                        else c.Commands.Enqueue(follow);
                    }
                }
                c.Movements.RemoveAt(i);CrownUnitChanges.Notify(s,CrownUnitChangeKind.MovementEnded,unit);s.PendingMovements=c.Movements.Count;move.CollectToPool();c.Changed.SetValue(c.Changed.Value+1);
                c.SchedulingVersion++;
            }
        }
    }
}
