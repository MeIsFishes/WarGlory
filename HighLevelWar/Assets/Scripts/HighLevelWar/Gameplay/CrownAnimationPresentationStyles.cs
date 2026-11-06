using System;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public enum ECrownAnimationEase { Linear,InCubic,OutCubic,InOutCubic,SmoothStep }
    public enum ECrownAnimationDirection { Facing,OppositeFacing,TowardInteraction,AwayFromInteraction,Right,Left,Up,Down }
    public enum ECrownOverlayAimMode { None,AtCell,CardinalToCell }

    public struct CrownAnimationMotion
    {
        public bool Enabled,HoldEnd;
        public ECrownAnimationDirection Direction;
        public ECrownAnimationEase Ease;
        public float FromDistance,ToDistance,Delay,Duration;
        public void Validate()
        {
            if(!Enabled)return;
            CrownAnimationPresentationStyles.ValidateTime(Delay,Duration,Ease);
            if(!CrownProjectileStyle.Finite(FromDistance) || !CrownProjectileStyle.Finite(ToDistance) ||
                !Enum.IsDefined(typeof(ECrownAnimationDirection),Direction))
                throw new InvalidOperationException("Invalid animation motion");
        }
        public Vector2 At(float seconds,bool facingLeft,CrownUnitState actor,CrownUnitState interaction)
        {
            if(!Enabled || seconds<Delay || !HoldEnd && seconds>=Delay+Duration)return Vector2.zero;
            float t=CrownAnimationPresentationStyles.EaseAt((seconds-Delay)/Duration,Ease);
            Vector2 direction;
            switch(Direction)
            {
                case ECrownAnimationDirection.Facing:direction=facingLeft?Vector2.left:Vector2.right;break;
                case ECrownAnimationDirection.OppositeFacing:direction=facingLeft?Vector2.right:Vector2.left;break;
                case ECrownAnimationDirection.Right:direction=Vector2.right;break;
                case ECrownAnimationDirection.Left:direction=Vector2.left;break;
                case ECrownAnimationDirection.Up:direction=Vector2.up;break;
                case ECrownAnimationDirection.Down:direction=Vector2.down;break;
                default:
                    if(actor==null || interaction==null)throw new InvalidOperationException("Interaction motion requires both participants");
                    var from=CrownBoardRules.Footprint(actor).Center;var to=CrownBoardRules.Footprint(interaction).Center;
                    direction=new Vector2(to.x-from.x,from.y-to.y).normalized;
                    if(Direction==ECrownAnimationDirection.AwayFromInteraction)direction=-direction;
                    break;
            }
            return direction*Mathf.Lerp(FromDistance,ToDistance,t);
        }
    }

    public struct CrownAnimationEcho
    {
        public bool Enabled;
        public float FromScale,ToScale,FromAlpha,ToAlpha,Delay,Duration;
        public ECrownAnimationEase Ease,AlphaEase;
        public void Validate()
        {
            if(!Enabled)return;
            CrownAnimationPresentationStyles.ValidateTime(Delay,Duration,Ease);
            if(!Enum.IsDefined(typeof(ECrownAnimationEase),AlphaEase))throw new InvalidOperationException("Invalid echo alpha easing");
            if(!CrownUnitPoses.PositiveFinite(FromScale) || !CrownUnitPoses.PositiveFinite(ToScale) ||
                !CrownProjectileStyle.Finite(FromAlpha) || !CrownProjectileStyle.Finite(ToAlpha) ||
                FromAlpha<0 || FromAlpha>1 || ToAlpha<0 || ToAlpha>1)
                throw new InvalidOperationException("Invalid animation echo");
        }
        public bool Sample(float seconds,out float scale,out float alpha)
        {
            scale=1;alpha=0;
            if(!Enabled || seconds<Delay || seconds>=Delay+Duration)return false;
            float t=CrownAnimationPresentationStyles.EaseAt((seconds-Delay)/Duration,Ease);
            scale=Mathf.Lerp(FromScale,ToScale,t);
            alpha=Mathf.Lerp(FromAlpha,ToAlpha,CrownAnimationPresentationStyles.EaseAt((seconds-Delay)/Duration,AlphaEase));
            return true;
        }
    }

    public struct CrownAnimationPresentationStyle
    {
        public CrownAnimationMotion Motion;
        public CrownAnimationEcho Echo;
        public CrownAnimationOverlay Overlay;
        public float Duration=>Mathf.Max(Mathf.Max(Motion.Enabled?Motion.Delay+Motion.Duration:0,Echo.Enabled?Echo.Delay+Echo.Duration:0),Overlay.Duration);
    }

    public struct CrownAnimationOverlay
    {
        public CrownAnimationData Animation;
        public float Delay,PlaybackRate,Opacity;
        public ECrownOverlayAimMode AimMode;
        public Vector2 OriginOffset;
        public float Duration=>Animation==null?0:Delay+Animation.Duration/PlaybackRate;
        public void Validate()
        {
            if(Animation==null)return;
            if(Animation.Kind!=CrownAnimationKind.Impact || !string.IsNullOrEmpty(Animation.PresentationTaskKey) ||
                !CrownProjectileStyle.Finite(Delay) || Delay<0 || !CrownUnitPoses.PositiveFinite(PlaybackRate) ||
                !CrownProjectileStyle.Finite(Opacity) || Opacity<0 || Opacity>1 || !CrownUnitPoses.PositiveFinite(Duration) ||
                !Enum.IsDefined(typeof(ECrownOverlayAimMode),AimMode) || !CrownProjectileStyle.Finite(OriginOffset.x) || !CrownProjectileStyle.Finite(OriginOffset.y))
                throw new InvalidOperationException("Invalid independent animation overlay");
        }
        public bool Sample(float seconds,out float localTime)
        {
            localTime=(seconds-Delay)*PlaybackRate;
            return Animation!=null && seconds>=Delay && localTime<Animation.Duration;
        }
    }

    [TaskComment("提交独立特效动画、延迟、倍率与透明度；人物姿态与特效使用独立序列，共用原表现时钟")]
    public sealed class TaskOnceCrownAnimationOverlay : TaskOnceBase
    {
        public string AnimationKey;
        public float Delay,PlaybackRate=1,Opacity=1;
        public ECrownOverlayAimMode AimMode;
        public float OriginOffsetX,OriginOffsetY;
        public enum EField { AnimationKey,Delay,PlaybackRate,Opacity,AimMode,OriginOffsetX,OriginOffsetY }
        protected override void RegisterFields()
        {
            RegisterField(EField.AnimationKey,AnimationKey,(f,c)=>AnimationKey=ReadString(f,c));
            RegisterField(EField.Delay,Delay,(f,c)=>Delay=ReadFloat(f,c));
            RegisterField(EField.PlaybackRate,PlaybackRate,(f,c)=>PlaybackRate=ReadFloat(f,c));
            RegisterField(EField.Opacity,Opacity,(f,c)=>Opacity=ReadFloat(f,c));
            RegisterField(EField.AimMode,AimMode,(f,c)=>AimMode=ReadEnum<ECrownOverlayAimMode>(f,c));
            RegisterField(EField.OriginOffsetX,OriginOffsetX,(f,c)=>OriginOffsetX=ReadFloat(f,c));
            RegisterField(EField.OriginOffsetY,OriginOffsetY,(f,c)=>OriginOffsetY=ReadFloat(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownAnimationEvent)TaskContext;
            if(c.HasOverlay)throw new InvalidOperationException("Animation overlay already submitted");
            var effect=DataApi.GetData<CrownAnimationData>(AnimationKey)
                ??throw new InvalidOperationException("Missing independent effect: "+AnimationKey);
            if(ReferenceEquals(effect,c.Animation))throw new InvalidOperationException("An overlay cannot reference its actor animation");
            var overlay=new CrownAnimationOverlay{Animation=effect,Delay=Delay,PlaybackRate=PlaybackRate,Opacity=Opacity,AimMode=AimMode,OriginOffset=new Vector2(OriginOffsetX,OriginOffsetY)};
            overlay.Validate();c.PresentationStyle.Overlay=overlay;c.HasOverlay=true;return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){AnimationKey=null;Delay=0;PlaybackRate=Opacity=1;AimMode=default;OriginOffsetX=OriginOffsetY=0;}
    }

    [TaskComment("同步提交当前动画所属单位的纯视觉位移，不改变棋盘格或持有UI")]
    public sealed class TaskOnceCrownAnimationMotion : TaskOnceBase
    {
        public bool Enabled,HoldEnd;
        public ECrownAnimationDirection Direction;
        public ECrownAnimationEase Ease;
        public float FromDistance,ToDistance,Delay,Duration;
        public enum EField { Enabled,HoldEnd,Direction,Ease,FromDistance,ToDistance,Delay,Duration }
        protected override void RegisterFields()
        {
            RegisterField(EField.Enabled,Enabled,(f,c)=>Enabled=ReadBool(f,c));
            RegisterField(EField.HoldEnd,HoldEnd,(f,c)=>HoldEnd=ReadBool(f,c));
            RegisterField(EField.Direction,Direction,(f,c)=>Direction=ReadEnum<ECrownAnimationDirection>(f,c));
            RegisterField(EField.Ease,Ease,(f,c)=>Ease=ReadEnum<ECrownAnimationEase>(f,c));
            RegisterField(EField.FromDistance,FromDistance,(f,c)=>FromDistance=ReadFloat(f,c));
            RegisterField(EField.ToDistance,ToDistance,(f,c)=>ToDistance=ReadFloat(f,c));
            RegisterField(EField.Delay,Delay,(f,c)=>Delay=ReadFloat(f,c));
            RegisterField(EField.Duration,Duration,(f,c)=>Duration=ReadFloat(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownAnimationEvent)TaskContext;
            if(c.HasMotion)throw new InvalidOperationException("Animation motion already submitted");
            var style=new CrownAnimationMotion{Enabled=Enabled,HoldEnd=HoldEnd,Direction=Direction,Ease=Ease,
                FromDistance=FromDistance,ToDistance=ToDistance,Delay=Delay,Duration=Duration};
            style.Validate();c.PresentationStyle.Motion=style;c.HasMotion=true;
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect()
        {Enabled=HoldEnd=false;Direction=default;Ease=default;FromDistance=ToDistance=Delay=Duration=0;}
    }

    [TaskComment("同步提交当前动画所属单位的虚影比例、透明度与时间，不持有UI")]
    public sealed class TaskOnceCrownAnimationEcho : TaskOnceBase
    {
        public bool Enabled;
        public float FromScale,ToScale,FromAlpha,ToAlpha,Delay,Duration;
        public ECrownAnimationEase Ease,AlphaEase;
        public enum EField { Enabled,FromScale,ToScale,FromAlpha,ToAlpha,Delay,Duration,Ease,AlphaEase }
        protected override void RegisterFields()
        {
            RegisterField(EField.Enabled,Enabled,(f,c)=>Enabled=ReadBool(f,c));
            RegisterField(EField.FromScale,FromScale,(f,c)=>FromScale=ReadFloat(f,c));
            RegisterField(EField.ToScale,ToScale,(f,c)=>ToScale=ReadFloat(f,c));
            RegisterField(EField.FromAlpha,FromAlpha,(f,c)=>FromAlpha=ReadFloat(f,c));
            RegisterField(EField.ToAlpha,ToAlpha,(f,c)=>ToAlpha=ReadFloat(f,c));
            RegisterField(EField.Delay,Delay,(f,c)=>Delay=ReadFloat(f,c));
            RegisterField(EField.Duration,Duration,(f,c)=>Duration=ReadFloat(f,c));
            RegisterField(EField.Ease,Ease,(f,c)=>Ease=ReadEnum<ECrownAnimationEase>(f,c));
            RegisterField(EField.AlphaEase,AlphaEase,(f,c)=>AlphaEase=ReadEnum<ECrownAnimationEase>(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownAnimationEvent)TaskContext;
            if(c.HasEcho)throw new InvalidOperationException("Animation echo already submitted");
            var style=new CrownAnimationEcho{Enabled=Enabled,FromScale=FromScale,ToScale=ToScale,FromAlpha=FromAlpha,
                ToAlpha=ToAlpha,Delay=Delay,Duration=Duration,Ease=Ease,AlphaEase=AlphaEase};
            style.Validate();c.PresentationStyle.Echo=style;c.HasEcho=true;
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect()
        {Enabled=false;FromScale=ToScale=FromAlpha=ToAlpha=Delay=Duration=0;Ease=AlphaEase=default;}
    }

    public static class CrownAnimationPresentationStyles
    {
        public static void ValidateTime(float delay,float duration,ECrownAnimationEase ease)
        {
            if(!CrownProjectileStyle.Finite(delay) || delay<0 || !CrownUnitPoses.PositiveFinite(duration) ||
                !CrownProjectileStyle.Finite(delay+duration) || !Enum.IsDefined(typeof(ECrownAnimationEase),ease))
                throw new InvalidOperationException("Invalid animation presentation timing");
        }
        public static float EaseAt(float t,ECrownAnimationEase ease)
        {
            t=Mathf.Clamp01(t);
            return ease switch
            {
                ECrownAnimationEase.Linear=>t,
                ECrownAnimationEase.InCubic=>t*t*t,
                ECrownAnimationEase.OutCubic=>1-Mathf.Pow(1-t,3),
                ECrownAnimationEase.InOutCubic=>t<.5f?4*t*t*t:1-Mathf.Pow(-2*t+2,3)/2,
                ECrownAnimationEase.SmoothStep=>t*t*(3-2*t),
                _=>throw new InvalidOperationException("Invalid animation easing")
            };
        }
        public static CrownAnimationPresentationStyle Resolve(CrownAnimationData animation,CrownBattleEvent e,
            CrownUnitState actor,CrownUnitState interaction,bool contactAttack,bool meleeAttack)
            =>Resolve(animation,e,actor,interaction,contactAttack,meleeAttack,animation.PresentationTaskKey,animation.PresentationInjection);
        public static CrownAnimationPresentationStyle Resolve(CrownAnimationData animation,CrownBattleEvent e,
            CrownUnitState actor,CrownUnitState interaction,bool contactAttack,bool meleeAttack,string taskKey,TaskBlackboardInjection parameters)
        {
            if(string.IsNullOrWhiteSpace(taskKey))return default;
            var context=TaskApi.CreateContext<TaskContextCrownAnimationEvent>();
            try
            {
                context.Actor=actor;context.Interaction=interaction;context.Animation=animation;context.CombatEvent=e;
                context.ApplyBlackBoardInjection(parameters);
                context.SetBlackBoardDoubleValue("Crown.Presentation.IsContactAttack",contactAttack?1:0);
                context.SetBlackBoardDoubleValue("Crown.Presentation.IsMeleeAttack",meleeAttack?1:0);
                context.SetBlackBoardDoubleValue("Crown.Presentation.IsNonFatal",e.Kind=="死亡" || CrownPresentation.IsFatalImpact(e)?0:1);
                if(TaskApi.RunImmediate(taskKey,context)!=ETaskRunState.Succeeded)
                    throw new InvalidOperationException("Animation presentation Task must complete synchronously: "+taskKey);
                var style=context.PresentationStyle;style.Motion.Validate();style.Echo.Validate();style.Overlay.Validate();return style;
            }
            finally{context.CollectToPool();}
        }
    }
}
