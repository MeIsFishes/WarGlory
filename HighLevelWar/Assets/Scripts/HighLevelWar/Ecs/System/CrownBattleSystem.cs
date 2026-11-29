using BbxCommon;
using Unity.Entities;

namespace HighLevelWar
{
    [DisableAutoCreation]
    public partial class CrownBattleSystem : EcsMixSystemBase
    {
        private static readonly Unity.Profiling.ProfilerMarker tickCommandsMarker=new("HighLevelWar.Logic.Commands");
        public static bool IgnoresTerrain(ICrownUnitStats unit)
            =>(unit.TagFlags & CrownUnitFlags.IgnoreTerrain)!=0;

        // Shared by authoritative movement, path previews and recruitment placement.
        public static int TerrainMovementCost(CrownMapDefinition map,ICrownUnitStats unit,CrownCell cell)
            =>!map.InBounds(cell)?-1:IgnoresTerrain(unit)?1:CrownBoardRules.Cost(map,cell,unit.Movement);

        public static int TerrainBonus(ICrownUnitStats unit,int bonus)
            =>unit.FootprintWidth>1 || unit.FootprintHeight>1 || IgnoresTerrain(unit)?0:bonus;

        private static bool sReady(CrownBattleComponent c)=>c.State.Phase==CrownPhase.Ready && c.Movements.Count==0;

        protected override void OnSystemUpdate()
        {
            if(HighLevelWarGameEngine.Instance!=null && !HighLevelWarGameEngine.Instance.StageGroupReady)return;
            var c=GetSingletonRawComponent<CrownBattleComponent>();
            TickCommands(c,UnityEngine.Time.unscaledDeltaTime);
        }
        public static void TickCommands(CrownBattleComponent c,float seconds)
        {
            using var profile=tickCommandsMarker.Auto();
            if(c?.State==null)return;
            if(c.TurnBannerPending)return;
            if(!c.PresentationBlocked)CrownMovementRules.Tick(c,seconds);

            // A queued duplicate must not replace the snapshots of an action still being shown.
            // A modal can open after the AI has planned this frame but before the
            // queued command is consumed. Human confirmations inside production
            // pages still execute; only the computer waits for those pages to close.
            if(c.UiBlockers>0 && !CrownObserver.CanControl(c.State))return;
            int queued=c.Commands.Count;
            while(queued-->0)
            {
                var command=c.Commands.Dequeue();
                // Pending mandatory assignments invalidate ordinary queued intents, including sequential chains.
                // Do not let a stale front command prevent the confirmation behind it from executing.
                if(CrownUnitBonusRules.Pending(c.State,c.State.CurrentPlayer)!=null && command.Kind!=CrownActionKind.AssignUnitBonus)continue;
                if(command.Player==c.State.CurrentPlayer && (!command.QueuedIntent || command.QueuedOwnTurn==c.State.Armies[command.Player].Info.OwnTurn))c.Commands.Enqueue(command);
            }
            if(c.Commands.Count==0)return;
            bool sequential=c.Commands.Peek().SequentialIntent;
            int pendingCount=sequential?0:c.Commands.Count;
            if(sequential && sReady(c) && CrownMovementRules.TryStart(c,c.Commands.Peek())){c.Commands.Dequeue();return;}
            for(int i=0;i<pendingCount;i++)
            {
                if(c.Commands.Peek().SequentialIntent)break;
                var pending=c.Commands.Dequeue();
                if(!CrownMovementRules.TryStart(c,pending))c.Commands.Enqueue(pending);
            }
            if(c.Commands.Count==0)return;
            // A blocked exchange must not hold up independent queued actions.
            int waiting=c.Commands.Count;
            while(waiting-->0 && !CrownActionScheduling.CanStart(c,c.Commands.Peek()))
            {
                if(c.Commands.Peek().SequentialIntent)return;
                c.Commands.Enqueue(c.Commands.Dequeue());
            }
            if(!CrownActionScheduling.CanStart(c,c.Commands.Peek()))return;
            var action=c.Commands.Dequeue();var s=c.State;
            if(action.QueuedIntent)
            {
                if(action.Player!=s.CurrentPlayer || action.QueuedOwnTurn!=s.Armies[s.CurrentPlayer].Info.OwnTurn || !CrownActionScheduling.CanSchedule(c))
                {c.Commands.Clear();return;}
                action.Revision=s.Revision;
                var actor=s.Units.Find(u=>u.Id==action.Unit);
                if(actor==null || actor.Hp<=0 || (action.Kind is CrownActionKind.Attack or CrownActionKind.Heal) && !s.Units.Exists(x=>x.Id==action.Target && x.Hp>0))return;
                if(action.Kind!=CrownActionKind.Skill && action.Kind!=CrownActionKind.BuyHeroUpgrade && actor!=null)action.Path=CrownBoardRules.Path(s,actor,action.Destination);
            }
            CrownPresentation.Capture(c);
            c.CurrentPresentation.Exclusive=!CrownActionScheduling.IsUnitAction(action);
            var priorPhase=s.Phase;s.Phase=CrownPhase.Ready;
            var previousLog=s.History.Count>0?s.History[s.History.Count-1]:null;
            string error=CrownActionRules.Execute(s,action);
            if(error==null)
                foreach(var entry in s.Events)
                    if(entry.RecruitmentSiteName!=null)c.RecruitmentCommitted.SetValue(entry);
            CrownActionScheduling.Seal(c);
            if(priorPhase==CrownPhase.Presenting && (error!=null || s.Phase!=CrownPhase.Presenting))s.Phase=CrownPhase.Presenting;
            c.ViewedResourceChange.SetValue(default);
            UnityEngine.Debug.Log("[CrownFlow] execute action="+action.Kind+" revision="+s.Revision+" player="+action.Player+" phase="+s.Phase+" result="+(error??"accepted"));
            if(error==null && s.History.Count>0 && s.History[s.History.Count-1]!=previousLog)
                foreach(var line in s.History[s.History.Count-1].ForPlayer(CrownObserver.Player(s)))UnityEngine.Debug.Log("[CrownFlow] event revision="+s.Revision+" "+line);
            c.PresentationIndex=0;c.PresentationTime=0;
            if(error!=null || c.PresentationEvents.Count==0)
            {
                if(error==null)CrownPresentation.SynchronizeUnit(c,action.Unit);
                CrownPresentation.ClearSnapshot(c);
                if(error==null)c.NotifyPresentationCompleted();
            }
            else if(CrownActionScheduling.CanPresent(c,c.CurrentPresentation))CrownPresentation.RevealParticipants(c);
            if(error!=null)
            {
                if(action.Kind==CrownActionKind.Skill && action.QueuedIntent && CrownObserver.CanControl(s))
                {
                    if(c.SkillFailure.Value==error)c.SkillFailure.SetDirty();
                    else c.SkillFailure.SetValue(error);
                }
                CrownAudio.Play("Invalid");
            }
            else if(action.Kind==CrownActionKind.EndTurn)CrownAudio.Play("Turn");
            c.Changed.SetValue(c.Changed.Value+1);
            if(action.Kind==CrownActionKind.EndTurn || s.Winner!=-2)c.Commands.Clear();
        }

    }
}
