using System;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public struct CrownProjectileStyle
    {
        public string SpriteKey,AnimationId;
        [NonSerialized] public CrownProjectileCsvData SurfaceDefinition;
        public string TetherKey;
        public bool ReturnProjectile;
        public float SpinSpeed;
        public float Speed,Size,ArcHeight;
        public bool Beam;
        public float BeamHoldSeconds;
        public bool HasBallisticTrajectory;
        public Vector2 Velocity,Acceleration;
        [NonSerialized] public Vector2 Start;
        [NonSerialized] public Vector2? TetherOrigin;
        public float FlightSeconds;
        public void Validate()
        {
            if(!Finite(SpinSpeed) || Beam && ReturnProjectile)throw new InvalidOperationException("Invalid projectile return/spin mode");
            if(BeamHoldSeconds<0 || !Finite(BeamHoldSeconds) || Beam && (ArcHeight!=0 || HasBallisticTrajectory))
                throw new InvalidOperationException("Invalid beam style");
            if(SurfaceDefinition==null && string.IsNullOrWhiteSpace(SpriteKey) && string.IsNullOrWhiteSpace(AnimationId) || !CrownUnitPoses.PositiveFinite(Speed) ||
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
        public string ProjectileId;
        public float EffectOffsetX,EffectOffsetY;
        public enum EField { ProjectileId,EffectOffsetX,EffectOffsetY }
        protected override void RegisterFields()
        {
            RegisterField(EField.ProjectileId,ProjectileId,(f,c)=>ProjectileId=ReadString(f,c));
            RegisterField(EField.EffectOffsetX,EffectOffsetX,(f,c)=>EffectOffsetX=ReadFloat(f,c));
            RegisterField(EField.EffectOffsetY,EffectOffsetY,(f,c)=>EffectOffsetY=ReadFloat(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var context=(TaskContextCrownAnimationEvent)TaskContext;
            if(context.HasProjectileStyle)throw new InvalidOperationException("Projectile style already submitted");
            var row=CrownProjectileCsvData.Require(ProjectileId);row.Validate();
            float Gravity=row.Gravity,ArcHeight=row.ArcHeight,FlightTimeScaleMin=row.FlightTimeScaleMin,FlightTimeScaleMax=row.FlightTimeScaleMax;
            var style=new CrownProjectileStyle{SpriteKey=row.SpriteKey,AnimationId=row.AnimationId,SurfaceDefinition=row.HasSurface?row:null,Speed=row.Speed,Size=row.Size,ArcHeight=row.ArcHeight,
                Beam=row.Beam,BeamHoldSeconds=row.BeamHoldSeconds,ReturnProjectile=row.ReturnProjectile,SpinSpeed=row.SpinSpeed,TetherKey=row.TetherKey};
            style.Validate();
            // Resolve before computing clearance, velocity or the deterministic ballistic sample.
            if(context.ProjectileModel is { } model && context.Animation is CrownAnimationData source)
            {
                var origin=context.ProjectileStart;
                var delta=new Vector2(EffectOffsetX,EffectOffsetY);
                var settings=source.ActionSettings;
                var point=settings.EffectOrigin(context.Frame,delta);
                context.ProjectileStart=origin+model.EffectPoint(point,context.ProjectileFacingLeft)/48;
                if(settings.OverrideTetherOrigin && !string.IsNullOrEmpty(style.TetherKey))
                    style.TetherOrigin=origin+model.EffectPoint(settings.EffectOrigin(context.Frame,delta,true),context.ProjectileFacingLeft)/48;
            }
            if(row.LaunchClearance>0 && context.HasProjectileEndpoints)
            {
                var travel=context.ProjectileEnd-context.ProjectileStart;
                context.ProjectileStart+=travel.normalized*Math.Min(row.Size/48*row.LaunchClearance,travel.magnitude*.25f);
            }
            style.Start=context.ProjectileStart;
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
                bool randomized=FlightTimeScaleMin!=1 || FlightTimeScaleMax!=1;
                double scale=!randomized?1:
                    FlightTimeScaleMin+(FlightTimeScaleMax-FlightTimeScaleMin)*LaunchSample(context);
                double seconds=CrownAttackTimeline.BallisticSeconds(start.y,end.y,ArcHeight,Gravity,scale);
                if(seconds<=0 || double.IsNaN(seconds) || double.IsInfinity(seconds))
                    throw new InvalidOperationException("Ballistic projectile requires positive flight time");
                style.HasBallisticTrajectory=true;style.FlightSeconds=(float)seconds;
                // Keep gravity identical between stones; variation changes the launch velocity and apex.
                style.Velocity=new Vector2((float)(((double)end.x-start.x)/seconds),
                    (float)(randomized?CrownAttackTimeline.BallisticVelocityY(start.y,end.y,Gravity,seconds):
                        CrownAttackTimeline.ApexVelocityY(start.y,end.y,ArcHeight,Gravity)));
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
        protected override void OnTaskCollect(){ProjectileId=null;EffectOffsetX=EffectOffsetY=0;}
    }

    public static class CrownProjectileStyles
    {
        public static CrownProjectileStyle Resolve(CrownAttackAnimation action,CrownAnimationData animation,
            CrownBattleEvent e,CrownUnitState actor,CrownUnitState interaction,Vector2? start=null,Vector2? end=null)
            =>Resolve(action.ProjectileId,animation,e,actor,interaction,start,end);

        public static CrownProjectileStyle Resolve(string projectileId,CrownAnimationData animation,
            CrownBattleEvent e,CrownUnitState actor,CrownUnitState interaction,Vector2? start=null,Vector2? end=null,
            CrownUnitPoses model=null,bool facingLeft=false,int frame=0,TaskBlackboardInjection effectParameters=null)
        {
            var definition=CrownProjectileCsvData.Require(projectileId);
            var context=TaskApi.CreateContext<TaskContextCrownAnimationEvent>();
            try
            {
                context.Actor=actor;context.Interaction=interaction;context.Animation=animation;context.CombatEvent=e;
                context.ProjectileStart=start.GetValueOrDefault();context.ProjectileEnd=end.GetValueOrDefault();
                context.HasProjectileEndpoints=start.HasValue && end.HasValue;
                context.ProjectileModel=model;context.ProjectileFacingLeft=facingLeft;context.Frame=frame;
                var delta=model==null?Vector2.zero:animation.EffectOffset(effectParameters);
                context.SetBlackBoardDoubleValue("EffectOffsetX",delta.x);
                context.SetBlackBoardDoubleValue("EffectOffsetY",delta.y);
                context.SetBlackBoardObjectValue("Crown.Projectile.Normal.Id",definition.Id);
                context.SetBlackBoardObjectValue("Crown.Projectile.Strong.Id",definition.Strong.Id);
                // Asset parameters cannot replace settled combat facts.
                context.SetBlackBoardDoubleValue("Crown.Projectile.HasDamageRoll",e.HasDamageRoll?1:0);
                context.SetBlackBoardDoubleValue("Crown.Projectile.DamageRoll",e.DamageRoll);
                context.SetBlackBoardDoubleValue("Crown.Projectile.DamageMidpoint",((double)e.DamageMinimum+e.DamageMaximum)*.5);
                context.SetBlackBoardDoubleValue("Crown.Projectile.HpLoss",e.HpLoss);
                context.SetBlackBoardDoubleValue("Crown.Projectile.ShieldLoss",e.ShieldLoss);
                context.SetBlackBoardDoubleValue("Crown.Projectile.HeavyAttack",e.HeavyAttack?1:0);
                var state=TaskApi.RunImmediate("CrownProjectileStyle",context);
                if(state!=ETaskRunState.Succeeded || !context.HasProjectileStyle)
                    throw new InvalidOperationException("Projectile Task must synchronously submit one style: "+projectileId);
                var resolved=context.ProjectileStyle;
                resolved.Validate();
                return resolved;
            }
            finally{context.CollectToPool();}
        }
    }
}
