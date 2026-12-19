using System;
using BbxCommon;

namespace HighLevelWar
{
    public struct CrownDelayedAreaBurstStyle
    {
        public CrownAnimationOverlay Overlay;
        public bool UsesChaosOrb;
        public float Duration=>UsesChaosOrb?CrownDelayedAreaPresentation.ChaosBurstSeconds:Overlay.Duration;
    }

    public static class CrownDelayedAreaPresentation
    {
        public const float ChaosBurstSeconds=3.5f,ChaosRelease=.44f,ChaosRainStart=.90f,ChaosFirstLanding=2.05f;
        public static bool IsChaosOrb(CrownDelayedAreaState area)=>!string.IsNullOrEmpty(area.SkillId) &&
            DataApi.GetData<CrownSkillCsvData>(area.SkillId)?.EffectBlackboard.GetString("AreaBurstStyle")=="ChaosOrb";
        public static int BurstBatchEnd(CrownBattleComponent battle)
        {
            int index=battle.PresentationIndex;var events=battle.PresentationEvents;
            if(index>=events.Count || events[index].Kind!=CrownEventKind.AreaBurst)return index;
            return Math.Min(events.Count,index+1+Math.Max(0,events[index].AreaResultCount));
        }
        public static float CameraSeconds(CrownBattleComponent battle)=>Math.Max(0,battle.EventCameraPanSeconds);
        public static float ImpactAt(CrownBattleComponent battle,CrownBattleEvent e)
        {
            var style=battle.Animations.AreaBurst(battle,e);
            if(style.UsesChaosOrb)return CameraSeconds(battle)+ChaosFirstLanding;
            var overlay=style.Overlay;
            return CameraSeconds(battle)+overlay.Delay+(overlay.Duration-overlay.Delay)*.5f;
        }
        // Adjacent cast/area events share one presentation clock; keep both journal entries.
        public static CrownBattleEvent? ConcurrentInjection(CrownBattleComponent battle,CrownBattleEvent e)
        {
            if(e.Kind!=CrownEventKind.SkillAnimation && e.Kind!=CrownEventKind.AreaInjected)return null;
            var events=battle.PresentationEvents;int index=events.IndexOf(e);
            if(e.Kind==CrownEventKind.AreaInjected)index--;
            if(index<0 || index+1>=events.Count)return null;
            var cast=events[index];var injection=events[index+1];
            return cast.Kind==CrownEventKind.SkillAnimation && injection.Kind==CrownEventKind.AreaInjected && injection.Area!=null && cast.Actor==injection.Actor
                ?injection:(CrownBattleEvent?)null;
        }
        public static CrownAnimationData Loop(CrownDelayedAreaState area,int injections=-1)
        {
            string key=area.Spec.Stage(injections<0?area.Injections:injections).AnimationKey;
            return string.IsNullOrEmpty(key)?null:DataApi.GetData<CrownAnimationData>(key);
        }
        public static CrownAnimationOverlay Injection(CrownDelayedAreaState area)
        {
            var loop=Loop(area);
            if(string.IsNullOrEmpty(loop?.InteractionAnimationKey))return default;
            var animation=DataApi.GetData<CrownAnimationData>(loop.InteractionAnimationKey)
                ??throw new InvalidOperationException("Missing area interaction animation: "+loop.InteractionAnimationKey);
            var overlay=new CrownAnimationOverlay{Animation=animation,PlaybackRate=1,Opacity=1};
            overlay.Validate();return overlay;
        }
        // Resolve a captured event's level once; the Task submits visual output only.
        public static CrownDelayedAreaBurstStyle Resolve(CrownBattleEvent e)
        {
            var spec=e.Area.Spec;var stage=spec.Stage(e.Area.Injections);
            string task=spec.BurstTaskKey,key=stage.BurstAnimationKey;
            if(string.IsNullOrEmpty(key))return default;
            if(string.IsNullOrWhiteSpace(task))throw new InvalidOperationException("Area burst animation requires a presentation Task");
            var context=TaskApi.CreateContext<TaskContextCrownAnimationEvent>();
            try
            {
                context.CombatEvent=e;
                context.SetBlackBoardObjectValue("Burst.AnimationKey",key);
                if(TaskApi.RunImmediate(task,context)!=ETaskRunState.Succeeded || !context.HasOverlay)
                    throw new InvalidOperationException("Area burst Task must synchronously submit an animation: "+task);
                var result=new CrownDelayedAreaBurstStyle{Overlay=context.PresentationStyle.Overlay,UsesChaosOrb=IsChaosOrb(e.Area)};
                result.Overlay.Validate();
                if(result.Overlay.AimMode!=ECrownOverlayAimMode.None || !CrownUnitPoses.PositiveFinite(result.Overlay.Animation.EffectSize))
                    throw new InvalidOperationException("Invalid area burst presentation output");
                return result;
            }
            finally{context.CollectToPool();}
        }
    }
}
