using BbxCommon;
using Unity.Entities;
namespace HighLevelWar
{
    [DisableAutoCreation]
    public partial class CrownAiSystem : EcsMixSystemBase
    {
        protected override void OnSystemUpdate()
        {
            if(HighLevelWarGameEngine.Instance!=null && !HighLevelWarGameEngine.Instance.StageGroupReady)return;
            var c=GetSingletonRawComponent<CrownBattleComponent>();
            // A slow planning frame occurred before submission; it must not consume
            // the launch delay of the action that was only just submitted.
            if(c!=null)c.AiActionDelay=(float)System.Math.Max(0,(c.AiActionNotBefore-System.Diagnostics.Stopwatch.GetTimestamp())/(double)System.Diagnostics.Stopwatch.Frequency);
            TickPlanning(c,0);
        }
        public static void TickPlanning(CrownBattleComponent c,float seconds)
        {
            var s=c?.State;
            if(s==null || c.TurnBannerPending || !CrownObserver.IsAi(s,s.CurrentPlayer) || !CrownActionScheduling.CanSchedule(c) || c.UiBlockers>0)return;
            c.AiActionDelay=System.Math.Max(0,c.AiActionDelay-System.Math.Max(0,seconds));
            foreach(var command in c.Commands)if(!CrownActionScheduling.IsUnitAction(command))return;
            if(c.AiPlanRevision!=s.Revision || c.AiPlanVersion!=c.SchedulingVersion || c.AiPlanPlayer!=s.CurrentPlayer || c.AiPlanTurn!=s.Armies[s.CurrentPlayer].Info.OwnTurn)
            {
                c.AiPreparedAction=null;
                var timer=System.Diagnostics.Stopwatch.StartNew();var action=CrownAiPlanner.Next(c);timer.Stop();
                c.AiThinkSeconds+=(float)timer.Elapsed.TotalSeconds;
                if(CrownActionScheduling.CanStart(c,action))c.AiPreparedAction=action;
                c.AiPlanRevision=s.Revision;c.AiPlanVersion=c.SchedulingVersion;c.AiPlanPlayer=s.CurrentPlayer;c.AiPlanTurn=s.Armies[s.CurrentPlayer].Info.OwnTurn;
                if(timer.Elapsed.TotalSeconds>1){s.LastMessage=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0533");c.Changed.SetValue(c.Changed.Value+1);}
            }
            if(!c.AiPreparedAction.HasValue || c.AiActionDelay>0)return;
            var prepared=c.AiPreparedAction.Value;c.AiPreparedAction=null;
            if(c.AiDeferredUnits.Contains(prepared.Unit))return;
            if(!CrownActionScheduling.CanStart(c,prepared))
            {
                if(CrownActionScheduling.IsUnitAction(prepared) && CrownActionScheduling.HasPendingActions(c))c.AiDeferredUnits.Add(prepared.Unit);
                return;
            }
            c.Commands.Enqueue(prepared);c.SchedulingVersion++;c.AiActionDelay=.3f;
            c.AiActionNotBefore=System.Diagnostics.Stopwatch.GetTimestamp()+(long)(.3*System.Diagnostics.Stopwatch.Frequency);
        }
    }
}
