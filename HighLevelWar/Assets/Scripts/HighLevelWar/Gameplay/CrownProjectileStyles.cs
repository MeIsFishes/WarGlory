using System;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public struct CrownProjectileStyle
    {
        public string SpriteKey;
        public float Speed,Size,ArcHeight;
        public bool Beam;
        public float BeamHoldSeconds;
        public bool HasBallisticTrajectory;
        public Vector2 Velocity,Acceleration;
        public float FlightSeconds;
        public void Validate()
        {
            if(BeamHoldSeconds<0 || !Finite(BeamHoldSeconds) || Beam && (ArcHeight!=0 || HasBallisticTrajectory))
                throw new InvalidOperationException("Invalid beam style");
            if(string.IsNullOrWhiteSpace(SpriteKey) || !CrownUnitPoses.PositiveFinite(Speed) ||
                !CrownUnitPoses.PositiveFinite(Size) || ArcHeight<0 || float.IsNaN(ArcHeight) || float.IsInfinity(ArcHeight))
                throw new InvalidOperationException("Invalid projectile style");
            if(HasBallisticTrajectory && (!Finite(Velocity.x) || !Finite(Velocity.y) ||
                !Finite(Acceleration.x) || !Finite(Acceleration.y) || !CrownUnitPoses.PositiveFinite(FlightSeconds)))
                throw new InvalidOperationException("Invalid ballistic trajectory");
        }
        internal static bool Finite(float value)=>!float.IsNaN(value) && !float.IsInfinity(value);
    }

    [TaskComment("同步提交投射物样式与可选的端点弹道解")]
    public sealed class TaskOnceCrownProjectileStyle : TaskOnceBase
    {
        public string SpriteKey;
        public float Speed,Size,ArcHeight,Gravity;
        public float FlightTimeScaleMin=1,FlightTimeScaleMax=1;
        public enum EField { SpriteKey,Speed,Size,ArcHeight,Gravity,FlightTimeScaleMin,FlightTimeScaleMax }
        protected override void RegisterFields()
        {
            RegisterField(EField.SpriteKey,SpriteKey,(f,c)=>SpriteKey=ReadString(f,c));
            RegisterField(EField.Speed,Speed,(f,c)=>Speed=ReadFloat(f,c));
            RegisterField(EField.Size,Size,(f,c)=>Size=ReadFloat(f,c));
            RegisterField(EField.ArcHeight,ArcHeight,(f,c)=>ArcHeight=ReadFloat(f,c));
            RegisterField(EField.Gravity,Gravity,(f,c)=>Gravity=ReadFloat(f,c));
            RegisterField(EField.FlightTimeScaleMin,FlightTimeScaleMin,(f,c)=>FlightTimeScaleMin=ReadFloat(f,c));
            RegisterField(EField.FlightTimeScaleMax,FlightTimeScaleMax,(f,c)=>FlightTimeScaleMax=ReadFloat(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var context=(TaskContextCrownAnimationEvent)TaskContext;
            if(context.HasProjectileStyle)throw new InvalidOperationException("Projectile style already submitted");
            var style=new CrownProjectileStyle{SpriteKey=SpriteKey,Speed=Speed,Size=Size,ArcHeight=ArcHeight};
            style.Validate();
            if(!CrownProjectileStyle.Finite(Gravity) || Gravity<0)throw new InvalidOperationException("Invalid projectile gravity");
            if(!CrownProjectileStyle.Finite(FlightTimeScaleMin) || !CrownProjectileStyle.Finite(FlightTimeScaleMax) ||
                FlightTimeScaleMin<1 || FlightTimeScaleMax<FlightTimeScaleMin)
                throw new InvalidOperationException("Invalid projectile flight time scale range");
            if(Gravity>0)
            {
                var start=context.ProjectileStart;var end=context.ProjectileEnd;
                if(!context.HasProjectileEndpoints || !CrownProjectileStyle.Finite(start.x) || !CrownProjectileStyle.Finite(start.y) ||
                    !CrownProjectileStyle.Finite(end.x) || !CrownProjectileStyle.Finite(end.y))
                    throw new InvalidOperationException("Ballistic projectile requires finite endpoints");
                double gravity=Gravity,apex=Math.Max(start.y,end.y)+(double)ArcHeight;
                double vy=Math.Sqrt(2*gravity*(apex-start.y));
                double seconds=(vy+Math.Sqrt(2*gravity*(apex-end.y)))/gravity;
                if(FlightTimeScaleMin!=1 || FlightTimeScaleMax!=1)
                {
                    double scale=FlightTimeScaleMin+(FlightTimeScaleMax-FlightTimeScaleMin)*LaunchSample(context);
                    seconds*=scale;
                    // Keep gravity identical between stones; variation changes the launch velocity and apex.
                    vy=((double)end.y-start.y)/seconds+gravity*seconds*.5;
                }
                if(seconds<=0 || double.IsNaN(seconds) || double.IsInfinity(seconds))
                    throw new InvalidOperationException("Ballistic projectile requires positive flight time");
                style.HasBallisticTrajectory=true;style.FlightSeconds=(float)seconds;
                style.Velocity=new Vector2((float)(((double)end.x-start.x)/seconds),(float)vy);
                style.Acceleration=new Vector2(0,-Gravity);style.Validate();
            }
            context.ProjectileStyle=style;context.HasProjectileStyle=true;
            return EOnceState.Succeeded;
        }
        private static double LaunchSample(TaskContextCrownAnimationEvent context)
        {
            unchecked
            {
                uint hash=2166136261;
                void Mix(int value){hash=(hash^(uint)value)*16777619;}
                Mix(BitConverter.SingleToInt32Bits(context.ProjectileStart.x));Mix(BitConverter.SingleToInt32Bits(context.ProjectileStart.y));
                Mix(BitConverter.SingleToInt32Bits(context.ProjectileEnd.x));Mix(BitConverter.SingleToInt32Bits(context.ProjectileEnd.y));
                if(context.CombatEvent.HasValue)
                {
                    var e=context.CombatEvent.Value;
                    Mix(e.Actor);Mix(e.Target);Mix(e.Player);Mix(e.Cell.X);Mix(e.Cell.Y);Mix(e.StrikeIndex);Mix(e.DamageRoll);
                    if(e.AttackId!=null)foreach(char c in e.AttackId)Mix(c);
                }
                // Avalanche even nearby endpoints/strike numbers, using only stable presentation inputs.
                hash^=hash>>16;hash*=0x7feb352d;hash^=hash>>15;hash*=0x846ca68b;hash^=hash>>16;
                return hash/(double)uint.MaxValue;
            }
        }
        protected override void OnTaskCollect(){SpriteKey=null;Speed=Size=ArcHeight=Gravity=0;FlightTimeScaleMin=FlightTimeScaleMax=1;}
    }

    public static class CrownProjectileStyles
    {
        public static CrownProjectileStyle Resolve(CrownAttackAnimation action,CrownAnimationData animation,
            CrownBattleEvent e,CrownUnitState actor,CrownUnitState interaction,Vector2? start=null,Vector2? end=null)
        {
            var fallback=new CrownProjectileStyle{SpriteKey=action.ProjectileKey,Speed=action.ProjectileSpeed,
                Size=action.ProjectileSize,ArcHeight=action.ArcHeight,Beam=action.Beam,BeamHoldSeconds=action.BeamHoldSeconds};
            if(string.IsNullOrWhiteSpace(action.ProjectileTaskKey)){fallback.Validate();return fallback;}
            var context=TaskApi.CreateContext<TaskContextCrownAnimationEvent>();
            try
            {
                context.Actor=actor;context.Interaction=interaction;context.Animation=animation;context.CombatEvent=e;
                context.ProjectileStart=start.GetValueOrDefault();context.ProjectileEnd=end.GetValueOrDefault();
                context.HasProjectileEndpoints=start.HasValue && end.HasValue;
                context.SetBlackBoardDoubleValue("Crown.Projectile.Normal.Gravity",0);
                context.SetBlackBoardDoubleValue("Crown.Projectile.Strong.Gravity",0);
                context.SetBlackBoardDoubleValue("Crown.Projectile.Normal.FlightTimeScaleMin",1);
                context.SetBlackBoardDoubleValue("Crown.Projectile.Normal.FlightTimeScaleMax",1);
                context.SetBlackBoardDoubleValue("Crown.Projectile.Strong.FlightTimeScaleMin",1);
                context.SetBlackBoardDoubleValue("Crown.Projectile.Strong.FlightTimeScaleMax",1);
                context.ApplyBlackBoardInjection(action.ProjectileInjection);
                // Asset parameters cannot replace settled combat facts.
                context.SetBlackBoardDoubleValue("Crown.Projectile.HasDamageRoll",e.HasDamageRoll?1:0);
                context.SetBlackBoardDoubleValue("Crown.Projectile.DamageRoll",e.DamageRoll);
                context.SetBlackBoardDoubleValue("Crown.Projectile.DamageMidpoint",((double)e.DamageMinimum+e.DamageMaximum)*.5);
                context.SetBlackBoardDoubleValue("Crown.Projectile.HpLoss",e.HpLoss);
                context.SetBlackBoardDoubleValue("Crown.Projectile.ShieldLoss",e.ShieldLoss);
                context.SetBlackBoardDoubleValue("Crown.Projectile.HeavyAttack",e.HeavyAttack?1:0);
                var state=TaskApi.RunImmediate(action.ProjectileTaskKey,context);
                if(state!=ETaskRunState.Succeeded || !context.HasProjectileStyle)
                    throw new InvalidOperationException("Projectile Task must synchronously submit one style: "+action.ProjectileTaskKey);
                var resolved=context.ProjectileStyle;
                resolved.Beam=action.Beam;resolved.BeamHoldSeconds=action.BeamHoldSeconds;resolved.Validate();
                return resolved;
            }
            finally{context.CollectToPool();}
        }
    }
}
