using System;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public enum ECrownAnimationEase { Linear,InCubic,OutCubic,InOutCubic,SmoothStep }
    public enum ECrownAnimationDirection { Facing,OppositeFacing,TowardInteraction,AwayFromInteraction,Right,Left,Up,Down }
    public enum ECrownOverlayAimMode { None,AtCell,CardinalToCell,HorizontalSweepToCell,HorizontalToCell }
    public enum ECrownOverlayPlacement { ActorOrigin,ActorToCapturedArea,InteractionOrigin,InteractionBackdrop }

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
        public bool Enabled,FollowDisplacement;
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
        public bool HasFrame;
        public int Frame;
        public float HoldSeconds;
        public CrownAnimationMotion Motion;
        public CrownAnimationEcho Echo;
        public CrownAnimationOverlay Overlay,InteractionOverlay,InteractionBackdrop;
        public CrownAnimationDisplacement Displacement;
        public CrownGroundImpactPlacement? GroundImpact;
        internal int ImpactFootprintScale;
        public int ImpactSizeMultiplier=>ImpactFootprintScale>0?ImpactFootprintScale:1;
        public bool AlignImpactToFeet=>ImpactFootprintScale>0;
        public float Duration=>Mathf.Max(Mathf.Max(Mathf.Max(Motion.Enabled?Motion.Delay+Motion.Duration:0,Echo.Enabled?Echo.Delay+Echo.Duration:0),
            Mathf.Max(Overlay.Duration,Mathf.Max(InteractionOverlay.Duration,InteractionBackdrop.Duration))),Displacement.Enabled?Displacement.Delay+Displacement.Duration:0);
    }

    public readonly struct CrownGroundImpactPlacement
    {
        public readonly CrownCell Cell;
        public readonly Vector2 OffsetInCells;
        public readonly bool Mirror;

        public CrownGroundImpactPlacement(CrownCell cell, Vector2 offsetInCells, bool mirror)
        {
            Cell=cell;
            OffsetInCells=offsetInCells;
            Mirror=mirror;
        }
    }

    [TaskComment("将命中特效锚定在已结算目标格，以射击朝向镜像水平偏移和贴图")]
    public sealed class TaskOnceCrownGroundImpactPlacement : TaskOnceBase
    {
        public float HorizontalCells,DownCells;
        public enum EField { HorizontalCells,DownCells }
        protected override void RegisterFields()
        {
            RegisterField(EField.HorizontalCells,HorizontalCells,(f,c)=>HorizontalCells=ReadFloat(f,c));
            RegisterField(EField.DownCells,DownCells,(f,c)=>DownCells=ReadFloat(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var context=(TaskContextCrownAnimationEvent)TaskContext;
            if(context.Animation is not CrownAnimationData { Kind:CrownAnimationKind.Impact } ||
                context.CombatEvent is not CrownBattleEvent hit || context.Interaction==null ||
                context.PresentationStyle.GroundImpact.HasValue)
                throw new InvalidOperationException("Ground impact placement requires a hit and its source");
            if(!float.IsFinite(HorizontalCells) || !float.IsFinite(DownCells) ||
                Mathf.Abs(HorizontalCells)>.5f || Mathf.Abs(DownCells)>.5f)
                throw new InvalidOperationException("Ground impact offset falls outside the target cell");
            bool left=hit.PresentationCaptured?hit.ActorFacingLeft:context.Interaction.FacingLeft;
            context.PresentationStyle.GroundImpact=new CrownGroundImpactPlacement(hit.Cell,
                new Vector2(left?-HorizontalCells:HorizontalCells,-DownCells),left);
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){HorizontalCells=DownCells=0;}
    }

    [TaskComment("按附着目标占地的短边提交命中特效等比倍率")]
    public sealed class TaskOnceCrownImpactFootprintScale : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var context=(TaskContextCrownAnimationEvent)TaskContext;
            if(context.Animation is not CrownAnimationData { Kind:CrownAnimationKind.Impact } || context.Actor==null)
                throw new InvalidOperationException("Impact footprint scale requires a target impact animation and its attached unit");
            if(context.PresentationStyle.ImpactFootprintScale!=0)
                throw new InvalidOperationException("Impact footprint scale already submitted");
            var footprint=CrownBoardRules.Footprint(context.Actor);
            context.PresentationStyle.ImpactFootprintScale=Mathf.Min(footprint.Width,footprint.Height);
            return EOnceState.Succeeded;
        }
    }

    [TaskComment("同步提交主体候选帧索引；只读当前动画，结果由表现缓存复用")]
    public sealed class TaskOnceCrownAnimationFrame : TaskOnceBase
    {
        public int Frame;
        public float HoldSeconds,FinalHoldSeconds;
        public enum EField { Frame,HoldSeconds,FinalHoldSeconds }
        protected override void RegisterFields()
        {
            RegisterField(EField.Frame,Frame,(f,c)=>Frame=ReadInt(f,c));
            RegisterField(EField.HoldSeconds,HoldSeconds,(f,c)=>HoldSeconds=ReadFloat(f,c));
            RegisterField(EField.FinalHoldSeconds,FinalHoldSeconds,(f,c)=>FinalHoldSeconds=ReadFloat(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var context=(TaskContextCrownAnimationEvent)TaskContext;
            if(context.PresentationStyle.HasFrame)throw new InvalidOperationException("Animation frame already submitted");
            if(context.Animation==null || Frame<0 || Frame>=context.Animation.Frames.Length)
                throw new InvalidOperationException("Animation candidate frame outside its configured list");
            context.PresentationStyle.Frame=Frame;context.PresentationStyle.HasFrame=true;
            if(!CrownProjectileStyle.Finite(HoldSeconds) || HoldSeconds<0 || !CrownProjectileStyle.Finite(FinalHoldSeconds) || FinalHoldSeconds<0)
                throw new InvalidOperationException("Invalid attack hold configuration");
            float hold=HoldSeconds>0?HoldSeconds:FinalHoldSeconds;
            if(!CrownProjectileStyle.Finite(hold) || hold<0)throw new InvalidOperationException("Invalid attack hold time");
            context.PresentationStyle.HoldSeconds=hold;
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){Frame=0;HoldSeconds=FinalHoldSeconds=0;}
    }

    public struct CrownAnimationOverlay
    {
        public CrownAnimationData Animation;
        public CrownShaderPresentation Shader;
        public float Delay,PlaybackRate,Opacity,FadeOutSeconds;
        public ECrownOverlayAimMode AimMode;
        public ECrownOverlayPlacement Placement;
        // Keep the Task delta separate so selecting another pose never accumulates offsets.
        public Vector2 EffectOffset,OriginOffset;
        internal void BindOrigin(CrownAnimationActionSettings settings,int frame)
        {
            if(Animation==null)return;
            UseFrameOrigin=settings.FrameEffectOrigin(frame).HasValue;
            OriginOffset=settings.EffectOrigin(frame,EffectOffset);
        }
        public float UniformScale;
        public bool UseFrameOrigin;
        public float Duration=>Animation==null?0:Delay+Animation.Duration/PlaybackRate+FadeOutSeconds;
        public bool FacesLeftForAim(Vector2 delta,bool facingLeft)=>Mathf.Abs(delta.x)>Mathf.Abs(delta.y)?delta.x<0:facingLeft;
        public bool ReverseForAim(Vector2 delta,bool facingLeft)=>AimMode==ECrownOverlayAimMode.HorizontalSweepToCell &&
            FacesLeftForAim(delta,facingLeft);
        public float VisualTime(float localTime,bool reverse)=>Mathf.Clamp(reverse?Animation.Duration-localTime-.00001f:localTime,0,Mathf.Max(0,Animation.Duration-.00001f));
        public float OpacityAt(float seconds)=>Opacity*(FadeOutSeconds>0?
            1-Mathf.Clamp01((seconds-Delay-Animation.Duration/PlaybackRate)/FadeOutSeconds):1);
        public void Validate()
        {
            if(Animation==null)return;
            if(Animation.Kind!=CrownAnimationKind.Impact || !string.IsNullOrEmpty(Animation.PresentationTaskKey) ||
                !CrownProjectileStyle.Finite(Delay) || Delay<0 || !CrownUnitPoses.PositiveFinite(PlaybackRate) ||
                !CrownProjectileStyle.Finite(Opacity) || Opacity<0 || Opacity>1 || !CrownUnitPoses.PositiveFinite(Duration) ||
                !Enum.IsDefined(typeof(ECrownOverlayAimMode),AimMode) || !Enum.IsDefined(typeof(ECrownOverlayPlacement),Placement) ||
                !CrownProjectileStyle.Finite(FadeOutSeconds) || FadeOutSeconds<0 ||
                !CrownProjectileStyle.Finite(OriginOffset.x) || !CrownProjectileStyle.Finite(OriginOffset.y))
                throw new InvalidOperationException("Invalid independent animation overlay");
        }
        public bool Sample(float seconds,out float localTime)
        {
            localTime=(seconds-Delay)*PlaybackRate;
            return Animation!=null && seconds>=Delay && seconds<Duration;
        }
    }

    [TaskComment("提交独立特效动画、延迟、倍率与透明度；人物姿态与特效使用独立序列，共用原表现时钟")]
    public sealed class TaskOnceCrownAnimationOverlay : TaskOnceBase
    {
        public string AnimationKey;
        public float Delay,PlaybackRate=1,Opacity=1,FadeOutSeconds;
        public ECrownOverlayAimMode AimMode;
        public ECrownOverlayPlacement Placement;
        public float EffectOffsetX,EffectOffsetY,UniformScale=1;
        public enum EField { AnimationKey,Delay,PlaybackRate,Opacity,AimMode,EffectOffsetX,EffectOffsetY,FadeOutSeconds,Placement,UniformScale }
        protected override void RegisterFields()
        {
            RegisterField(EField.AnimationKey,AnimationKey,(f,c)=>AnimationKey=ReadString(f,c));
            RegisterField(EField.Delay,Delay,(f,c)=>Delay=ReadFloat(f,c));
            RegisterField(EField.PlaybackRate,PlaybackRate,(f,c)=>PlaybackRate=ReadFloat(f,c));
            RegisterField(EField.Opacity,Opacity,(f,c)=>Opacity=ReadFloat(f,c));
            RegisterField(EField.AimMode,AimMode,(f,c)=>AimMode=ReadEnum<ECrownOverlayAimMode>(f,c));
            RegisterField(EField.EffectOffsetX,EffectOffsetX,(f,c)=>EffectOffsetX=ReadFloat(f,c));
            RegisterField(EField.EffectOffsetY,EffectOffsetY,(f,c)=>EffectOffsetY=ReadFloat(f,c));
            RegisterField(EField.FadeOutSeconds,FadeOutSeconds,(f,c)=>FadeOutSeconds=ReadFloat(f,c));
            RegisterField(EField.UniformScale,UniformScale,(f,c)=>UniformScale=ReadFloat(f,c));
            RegisterField(EField.Placement,Placement,(f,c)=>Placement=ReadEnum<ECrownOverlayPlacement>(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownAnimationEvent)TaskContext;
            bool interaction=Placement==ECrownOverlayPlacement.InteractionOrigin;
            bool backdrop=Placement==ECrownOverlayPlacement.InteractionBackdrop;
            if(backdrop?c.PresentationStyle.InteractionBackdrop.Animation!=null:
                interaction?c.PresentationStyle.InteractionOverlay.Animation!=null:c.HasOverlay)
                throw new InvalidOperationException("Animation overlay already submitted for "+Placement);
            var effect=DataApi.GetData<CrownAnimationData>(AnimationKey)
                ??throw new InvalidOperationException("Missing independent effect: "+AnimationKey);
            if(ReferenceEquals(effect,c.Animation))throw new InvalidOperationException("An overlay cannot reference its actor animation");
            var delta=new Vector2(EffectOffsetX,EffectOffsetY);
            var overlay=new CrownAnimationOverlay{Animation=effect,Delay=Delay,PlaybackRate=PlaybackRate,Opacity=Opacity,AimMode=AimMode,
                EffectOffset=delta,OriginOffset=delta,FadeOutSeconds=FadeOutSeconds,Placement=Placement};
            overlay.Validate();
            if(backdrop)
            {
                if(!CrownUnitPoses.PositiveFinite(UniformScale) || AimMode!=ECrownOverlayAimMode.None ||
                    effect.ImpactSurface!=null || effect.ImpactShader!=null)
                    throw new InvalidOperationException("Target backdrop requires a sprite sequence and positive scale");
                overlay.UniformScale=UniformScale;
                c.PresentationStyle.InteractionBackdrop=overlay;
            }
            else if(interaction)c.PresentationStyle.InteractionOverlay=overlay;
            else{c.PresentationStyle.Overlay=overlay;c.HasOverlay=true;}
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){AnimationKey=null;Delay=FadeOutSeconds=0;PlaybackRate=Opacity=1;AimMode=default;Placement=default;EffectOffsetX=EffectOffsetY=0;UniformScale=1;}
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
            CrownUnitState actor,CrownUnitState interaction,bool contactAttack,bool meleeAttack,string taskKey,TaskBlackboardInjection parameters,
            int previousFrame=-1,float attackHoldSeconds=-1,float reactionSpan=0,bool overlayOnly=false,int overlayFrame=0)
        {
            if(string.IsNullOrWhiteSpace(taskKey))return default;
            var context=TaskApi.CreateContext<TaskContextCrownAnimationEvent>();
            try
            {
                context.Actor=actor;context.Interaction=interaction;context.Animation=animation;context.CombatEvent=e;
                if(animation.Frames==null || animation.Frames.Length==0)throw new InvalidOperationException("Empty animation candidate list: "+animation.Id);
                bool explicitPose=e.Pose.Enabled && actor?.Id==e.Actor &&
                    (animation.Kind==CrownAnimationKind.Action || animation.Kind==CrownAnimationKind.SkillAction);
                context.FirstCandidateFrame=explicitPose?e.Pose.Frame:0;
                context.LastCandidateFrame=explicitPose?e.Pose.Frame:animation.Kind==CrownAnimationKind.Action?animation.Frames.Length-1:0;
                if(context.FirstCandidateFrame<0 || context.LastCandidateFrame>=animation.Frames.Length)
                    throw new InvalidOperationException("Explicit pose outside animation candidate list: "+animation.Id);
                if(overlayOnly)
                {
                    var defaults=animation.EffectOffset();
                    context.SetBlackBoardDoubleValue("EffectOffsetX",defaults.x);
                    context.SetBlackBoardDoubleValue("EffectOffsetY",defaults.y);
                }
                context.ApplyBlackBoardInjection(parameters);
                var direction=actor==null?default:CrownSkillAreaRules.Cardinal(actor.Cell,e.Cell);
                context.SetBlackBoardDoubleValue("Crown.Presentation.AimVertical",direction.Y);
                context.SetBlackBoardDoubleValue("Crown.Presentation.HasExplicitPose",explicitPose?1:0);
                if(e.HasPresentationValue && !double.IsFinite(e.PresentationValue))throw new InvalidOperationException("Invalid presentation value snapshot");
                context.SetBlackBoardDoubleValue("Crown.Presentation.HasValue",e.HasPresentationValue?1:0);
                context.SetBlackBoardDoubleValue("Crown.Presentation.Value",e.HasPresentationValue?e.PresentationValue:0);
                context.PreviousCandidateFrame=explicitPose?-1:previousFrame;
                context.AttackHoldSeconds=attackHoldSeconds>=0?attackHoldSeconds:explicitPose?e.Pose.Seconds:animation.PoseSeconds(0);
                context.ReactionDuration=(float)context.GetBlackBoardDoubleValue("Motion.Duration")+reactionSpan;
                context.SetBlackBoardDoubleValue("Crown.Presentation.IsContactAttack",contactAttack?1:0);
                context.SetBlackBoardDoubleValue("Crown.Presentation.IsMeleeAttack",meleeAttack?1:0);
                context.SetBlackBoardDoubleValue("Crown.Presentation.IsNonFatal",CrownPresentation.IsFatalImpact(e)?0:1);
                if(TaskApi.RunImmediate(taskKey,context)!=ETaskRunState.Succeeded)
                    throw new InvalidOperationException("Animation presentation Task must complete synchronously: "+taskKey);
                var style=context.PresentationStyle;
                style.Overlay.BindOrigin(animation.ActionSettings,explicitPose?e.Pose.Frame:overlayOnly?overlayFrame:style.Frame);
                style.Motion.Validate();style.Echo.Validate();style.Overlay.Validate();
                if(overlayOnly && !context.HasOverlay)
                    throw new InvalidOperationException("Attack effect Task must submit an overlay: "+taskKey);
                if(!overlayOnly && animation.Kind==CrownAnimationKind.Action && animation.Frames.Length>1 && !style.HasFrame)
                    throw new InvalidOperationException("Attack presentation Task must select one candidate frame: "+animation.Id);
                return style;
            }
            finally{context.CollectToPool();}
        }
    }
}
