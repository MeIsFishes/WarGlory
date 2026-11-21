using System;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public static class CrownAnimationEvents
    {
        private const double HeroRecruitVolumeMultiplier=1.10;
        private static readonly System.Random random=new();
        public static bool Crossed(int frame,int previous,int current,int count,bool loop)=>loop
            ?Mathf.FloorToInt((current-frame)/(float)count)>Mathf.FloorToInt((previous-frame)/(float)count)
            :frame>previous && frame<=current;

        public static void Trigger(CrownAnimationData animation,FrameAnimationEvent entry,CrownUnitState actor,CrownUnitState interaction,
            CrownBattleEvent? combatEvent,IFrameAnimationAudioOutput audioOutput,System.Random choices=null)
        {
            var context=TaskApi.CreateContext<TaskContextCrownAnimationEvent>();
            try
            {
                context.Actor=actor;context.Interaction=interaction;context.Animation=animation;
                context.CombatEvent=combatEvent;context.AudioOutput=audioOutput;
                FrameAnimationEventInvoker.Prepare(entry,context,choices??random);
                if(entry.TaskKey=="CrownAnimationSound" &&
                    combatEvent is { Kind:CrownPresentation.UnitOverlayEventKind, Spawn:{ Summon:null } recruit } &&
                    CrownHeroRules.Definition(recruit.UnitId)!=null)
                {
                    const string volumeKey="Audio.Volume";
                    var volume=context.GetBlackBoardDoubleValue(volumeKey);
                    context.SetBlackBoardDoubleValue(volumeKey,Math.Min(1,volume*HeroRecruitVolumeMultiplier));
                }
                var state=FrameAnimationEventInvoker.InvokePrepared(entry,context);
                if(state!=ETaskRunState.Succeeded && state!=ETaskRunState.Failed)
                    throw new InvalidOperationException("Animation event must complete synchronously: "+entry.TaskKey);
            }
            finally{context.CollectToPool();}
        }
    }
}
