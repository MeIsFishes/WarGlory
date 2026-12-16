using System;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public struct CrownAnimationDisplacement
    {
        public bool Enabled;
        public float Delay,Duration,ArcHeight,LiftHeight;
        public ECrownAnimationEase Ease;
        public Vector2 Travel(CrownBattleEvent e,float seconds)
        {
            float t=CrownAnimationPresentationStyles.EaseAt((seconds-Delay)/Duration,Ease);
            return new Vector2(e.Cell.X-e.DisplacementOrigin.X,e.DisplacementOrigin.Y-e.Cell.Y)*48*t+
                Vector2.up*(Mathf.Sin(t*Mathf.PI)*ArcHeight+Lift(seconds,t));
        }
        private float Lift(float seconds,float travel)
        {
            if(LiftHeight<=0)return 0;
            // First gain altitude above the departure cell, then dive to the landing cell.
            float rise=Mathf.SmoothStep(0,1,seconds/Delay);
            return LiftHeight*rise*(1-travel);
        }
    }
    [TaskComment("从已提交的位移事件输出纯表现轨迹；不修改单位占位")]
    public sealed class TaskOnceCrownAnimationDisplacement : TaskOnceBase
    {
        public float Delay,Duration=1,ArcHeight;
        public ECrownAnimationEase Ease;
        public enum EField { Delay,Duration,ArcHeight,Ease }
        protected override void RegisterFields()
        {
            RegisterField(EField.Delay,Delay,(f,c)=>Delay=ReadFloat(f,c));
            RegisterField(EField.Duration,Duration,(f,c)=>Duration=ReadFloat(f,c));
            RegisterField(EField.ArcHeight,ArcHeight,(f,c)=>ArcHeight=ReadFloat(f,c));
            RegisterField(EField.Ease,Ease,(f,c)=>Ease=ReadEnum<ECrownAnimationEase>(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownAnimationEvent)TaskContext;
            if(c.CombatEvent?.HasDisplacement!=true || c.PresentationStyle.Displacement.Enabled)return EOnceState.Failed;
            CrownAnimationPresentationStyles.ValidateTime(Delay,Duration,Ease);
            if(!float.IsFinite(ArcHeight) || ArcHeight<0)throw new ArgumentException("Invalid displacement arc");
            float liftTime=(float)c.GetBlackBoardDoubleValue("Lift.Seconds");
            float liftHeight=(float)c.GetBlackBoardDoubleValue("Lift.Height");
            if(!float.IsFinite(liftTime) || !float.IsFinite(liftHeight) || liftTime<0 || liftHeight<0 ||
                liftHeight>0 && liftTime==0)throw new ArgumentException("Invalid takeoff");
            c.PresentationStyle.Displacement=new CrownAnimationDisplacement{Enabled=true,Delay=Delay+liftTime,
                Duration=Duration,ArcHeight=ArcHeight,LiftHeight=liftHeight,Ease=Ease};
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){Delay=ArcHeight=0;Duration=1;Ease=default;}
    }
    [TaskComment("提交施放者姿态随目标位移的渐隐虚影；不持有UI或修改战局")]
    public sealed class TaskOnceCrownAnimationFollowEcho : TaskOnceBase
    {
        public float Duration=.8f,Opacity=.65f,ToScale=1;
        public enum EField { Duration,Opacity,ToScale }
        protected override void RegisterFields()
        {
            RegisterField(EField.Duration,Duration,(f,c)=>Duration=ReadFloat(f,c));
            RegisterField(EField.Opacity,Opacity,(f,c)=>Opacity=ReadFloat(f,c));
            RegisterField(EField.ToScale,ToScale,(f,c)=>ToScale=ReadFloat(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownAnimationEvent)TaskContext;
            if(c.HasEcho || c.Actor==null || c.Interaction==null || c.Actor==c.Interaction || !c.PresentationStyle.Displacement.Enabled)
                throw new InvalidOperationException("Follow echo requires an independent displacement target");
            var echo=new CrownAnimationEcho{Enabled=true,FollowDisplacement=true,Duration=Duration,FromScale=1,ToScale=ToScale,
                FromAlpha=Opacity,ToAlpha=0,Ease=ECrownAnimationEase.OutCubic,AlphaEase=ECrownAnimationEase.Linear};
            echo.Validate();c.PresentationStyle.Echo=echo;c.HasEcho=true;return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){Duration=.8f;Opacity=.65f;ToScale=1;}
    }
}
