using System;
using BbxCommon;
using Unity.Entities;
using UnityEngine;

namespace HighLevelWar
{
    /// <summary>Reusable presentation flight, owned by the pooled battle component. Coordinates are cells, Y up.</summary>
    public sealed class CrownProjectileFlight
    {
        public int Revision=-1,EventIndex=-1;
        public Vector2 Start,End,Position,Tangent;
        public Vector2 Velocity,Acceleration;
        public bool HasBallisticTrajectory,ImpactApplied;
        public float Height,Speed,ReleaseTime,Length,FlightSeconds;
        private float arrivalTime;
        public bool HasProjectile,Visible,Arrived;
        public bool Beam;
        public float BeamHoldSeconds;
        public string SpriteKey;
        public float Size;
        public CrownAnimationData Animation;
        public int AnimationEventFrame=-1;
        public void Reset(){Revision=EventIndex=AnimationEventFrame=-1;Start=End=Position=Tangent=Velocity=Acceleration=default;Height=Speed=ReleaseTime=Length=FlightSeconds=Size=arrivalTime=SpinSpeed=BeamHoldSeconds=0;HasProjectile=Visible=Arrived=HasBallisticTrajectory=ImpactApplied=ReturnsToCaster=MirrorSprite=Beam=false;SpriteKey=null;Animation=null;}
        public Vector2 Point(float u)=>Vector2.LerpUnclamped(Start,End,u)+Vector2.up*(4*Height*u*(1-u));
        // Exact integral of |P'(u)| for P(u)=A+(B-A)u+(0,4hu(1-u)).
        public double ArcLength(double u)
        {
            var delta=End-Start;
            if(Height<.00001f)return delta.magnitude*u;
            double b=delta.y+4*Height,c=8*Height;
            return (Primitive(b,delta.x)-Primitive(b-c*u,delta.x))/c;
        }
        private static double Primitive(double y,double x)
        {
            double a=Math.Abs(x);if(a<1e-8)return .5*y*Math.Abs(y);
            double root=Math.Sqrt(a*a+y*y),v=y/a;
            double asinh=Math.Sign(v)*Math.Log(Math.Abs(v)+Math.Sqrt(v*v+1));
            return .5*(y*root+a*a*asinh);
        }
        public void Configure(Vector2 start,Vector2 end,float height,float speed,float release)
        {
            HasBallisticTrajectory=false;
            Start=start;End=end;Height=height;Speed=speed;ReleaseTime=release;
            Length=(float)ArcLength(1);FlightSeconds=Length/speed;arrivalTime=ReleaseTime+FlightSeconds;Position=start;Tangent=end-start;
        }
        public void Configure(Vector2 start,Vector2 end,CrownProjectileStyle style,float release)
        {
            Beam=style.Beam;BeamHoldSeconds=style.BeamHoldSeconds;
            if(!style.HasBallisticTrajectory){Configure(start,end,style.ArcHeight,style.Speed,release);return;}
            style.Validate();Start=start;End=end;Height=style.ArcHeight;Speed=style.Speed;ReleaseTime=release;
            HasBallisticTrajectory=true;Velocity=style.Velocity;Acceleration=style.Acceleration;
            FlightSeconds=style.FlightSeconds;arrivalTime=release+FlightSeconds;Position=start;Tangent=Velocity;
        }
        public void Advance(float eventTime)
        {
            if(!HasProjectile){Visible=false;Arrived=true;return;}
            // Store the boundary once at the same float precision as the presentation clock.
            // Recomputing a sum in a comparison can retain extended precision on Mono.
            Visible=HasProjectile && eventTime>=ReleaseTime && eventTime<arrivalTime;
            Arrived=eventTime>=arrivalTime;
            if(Beam)
            {
                Visible=HasProjectile && eventTime>=ReleaseTime && eventTime<arrivalTime+BeamHoldSeconds;
                float progress=FlightSeconds<=0?1:Mathf.Clamp01((eventTime-ReleaseTime)/FlightSeconds);
                Position=Vector2.Lerp(Start,End,progress);Tangent=End-Start;return;
            }
            if(ReturnsToCaster && Arrived && eventTime<arrivalTime+FlightSeconds)
            {
                Visible=true;
                float returning=Mathf.Clamp01((eventTime-arrivalTime)/FlightSeconds);
                Position=Point(1-returning);Tangent=Start-End-Vector2.up*(4*Height*(1-2*(1-returning)));
                return;
            }
            if(HasBallisticTrajectory)
            {
                float time=Mathf.Clamp(eventTime-ReleaseTime,0,FlightSeconds);
                Position=Arrived?End:Start+Velocity*time+Acceleration*(.5f*time*time);
                Tangent=Velocity+Acceleration*time;return;
            }
            float distance=Mathf.Clamp((eventTime-ReleaseTime)*Speed,0,Length),lo=0,hi=1;
            for(int i=0;i<20;i++){float middle=(lo+hi)*.5f;if(ArcLength(middle)<distance)lo=middle;else hi=middle;}
            float u=Arrived?1:eventTime<=ReleaseTime?0:(lo+hi)*.5f;
            Position=Point(u);Tangent=End-Start+Vector2.up*(4*Height*(1-2*u));
        }
        public void Delay(float seconds){ReleaseTime+=seconds;arrivalTime+=seconds;}
        public bool ReturnsToCaster;
        public bool MirrorSprite;
        public float SpinSpeed;
        public float RotationAt(float eventTime)
        {
            float elapsed=Mathf.Max(0,eventTime-ReleaseTime);
            if(!ReturnsToCaster)return Mathf.Atan2(Tangent.y,Tangent.x)*Mathf.Rad2Deg+SpinSpeed*elapsed;
            // Returning tools share the authored held sprite's forward axis. Their
            // spin must survive the velocity reversal and close at the catch pose.
            float duration=2*FlightSeconds;
            if(duration<=0)return 0;
            float turns=Mathf.Round(SpinSpeed*duration/360);
            float phase=Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/duration));
            return turns*360*phase*(MirrorSprite?-1:1);
        }
    }

    [DisableAutoCreation]
    public partial class CrownProjectileSystem : EcsMixSystemBase
    {
        protected override void OnSystemUpdate()
        {
            if(HighLevelWarGameEngine.Instance!=null && !HighLevelWarGameEngine.Instance.StageGroupReady)return;
            var component=GetSingletonRawComponent<CrownBattleComponent>();
            if(component?.State==null || component.PresentationBlocked)return;
            var preferences=CrownPreferences.Current;
            // One clock drives authored release, trajectory arrival and reaction; UI only renders the result.
            TickPresentation(component,UnityEngine.Time.unscaledDeltaTime,preferences.AnimationMode);
        }
        public static void TickPresentation(CrownBattleComponent component,float elapsed,int animationMode)
        {
            if(component?.State==null || component.TurnBannerPending)return;
            CrownChannelAnimations.Tick(component,Mathf.Max(0,elapsed));
            // AI planning runs on the main thread. A stalled frame must not consume
            // the entire newly submitted construction animation before it is drawn.
            if(component?.State?.Phase!=CrownPhase.Presenting || component.PresentationBlocked)return;
            CrownPresentation.Tick(component,Mathf.Clamp(elapsed,0,.1f),animationMode==1?2:1,false,animationMode==2);
        }
        // Passive turn-start healing has no healing roll or authored attack action.
        public static bool IsAttack(CrownBattleEvent e)=>e.Kind=="攻击" || e.Kind=="反击" || e.Kind=="散射" || e.Kind=="散射落空" || e.Kind=="治疗" && e.HasDamageRoll;
        public static CrownAttackAnimation Animation(CrownBattleComponent component,CrownBattleEvent e)
        {
            if(component==null || !IsAttack(e))return null;
            var actor=component.VisualUnits.Find(u=>u.Id==e.Actor)??component.State.Units.Find(u=>u.Id==e.Actor);
            if(actor==null)return null;
            return CrownAnimationRules.Action(component,e,actor).Action;
        }
        private static int AnimationFrame(CrownProjectileFlight flight,float eventTime)
        {
            if(flight.Animation==null || !flight.HasProjectile || eventTime<flight.ReleaseTime || flight.FlightSeconds<=0)return -1;
            // Arrival is exclusive: a frame beginning exactly as the projectile disappears is not shown or sounded.
            float span=flight.FlightSeconds+(flight.Beam?flight.BeamHoldSeconds:0);
            float elapsed=Mathf.Min(eventTime-flight.ReleaseTime,span);
            var sequence=flight.Animation.PlaybackSequence;
            int frame=sequence.LoopFrameAt(elapsed/sequence.Duration);
            if(eventTime>=flight.ReleaseTime+span)
                while(frame>=0 && (frame/sequence.Frames.Length)*sequence.Duration+sequence.TimeAt(frame%sequence.Frames.Length)>=span)
                    frame--;
            return frame;
        }
        public static string SpriteKey(CrownProjectileFlight flight,float eventTime)
        {
            int frame=AnimationFrame(flight,eventTime);
            return frame<0?flight.SpriteKey:flight.Animation.Frames[frame%flight.Animation.Frames.Length].SpriteKey;
        }
        public static void RunAnimationEvents(CrownBattleComponent component,CrownBattleEvent e,CrownUnitState actor,
            CrownUnitState interaction,IFrameAnimationAudioOutput audio)
        {
            if(component.State==null || component.PresentationBlocked || component.Animations.IsLoading)return;
            var flight=component.Projectile;
            if(flight.Revision!=component.PresentationRevision || flight.EventIndex!=component.PresentationIndex)return;
            int current=AnimationFrame(flight,component.PresentationTime);
            if(current<=flight.AnimationEventFrame)return;
            var clip=flight.Animation;
            // Visit every crossed frame, including multiple complete cycles, without replaying a redraw.
            for(int frame=flight.AnimationEventFrame+1;frame<=current;frame++)
            {
                foreach(var entry in clip.Events)
                    if(CrownAnimationEvents.Crossed(entry.Frame,frame-1,frame,clip.Frames.Length,true))
                        CrownAnimationEvents.Trigger(clip,entry,actor,interaction,e,audio);
                flight.AnimationEventFrame=frame;
            }
        }
        public static void Prepare(CrownBattleComponent component,CrownBattleEvent e,CrownAttackAnimation animation)
        {
            var flight=component.Projectile;
            if(flight.Revision==component.PresentationRevision && flight.EventIndex==component.PresentationIndex)return;
            component.ScatterEventIndices.Clear();component.ScatterEndIndex=component.PresentationIndex+1;
            foreach(var stone in component.ScatterProjectiles)stone.Reset();
            PrepareFlight(component,e,animation,flight,component.PresentationIndex);
            if(e.Kind=="散射" || e.Kind=="散射落空")flight.Size*=.5f;
            bool scatter=e.Kind=="散射" || e.Kind=="散射落空";
            bool volley=e.VolleyInterval>0 && e.Kind=="攻击";
            if((!scatter && !volley) || e.StrikeIndex!=1 || e.StrikeCount<1 || e.StrikeCount<2 && !e.Pose.Enabled)return;
            component.ScatterKnowledgeIndex=component.PresentationIndex;
            for(int i=component.PresentationIndex;i<component.PresentationEvents.Count;i++)
            {
                var entry=component.PresentationEvents[i];
                if(i>component.PresentationIndex && IsAttack(entry) && (entry.Actor!=e.Actor || entry.AttackId!=e.AttackId || entry.StrikeIndex==1))break;
                if(entry.Actor==e.Actor && entry.AttackId==e.AttackId && (scatter?(entry.Kind=="散射" || entry.Kind=="散射落空"):entry.Kind=="攻击"))
                {
                    if(component.ScatterEventIndices.Count>=component.ScatterProjectiles.Length)throw new InvalidOperationException("Scatter exceeds the authored nine-cell area");
                    var stone=component.ScatterProjectiles[component.ScatterEventIndices.Count];
                    PrepareFlight(component,entry,animation,stone,i);
                    if(scatter)stone.Size*=.5f;
                    stone.Delay((entry.StrikeIndex-1)*e.VolleyInterval);
                    component.ScatterEventIndices.Add(i);
                    component.ScatterEndIndex=i+1;
                    var victim=component.VisualUnits.Find(u=>u.Id==entry.Target);
                    if(victim!=null)
                    {
                        var shooter=component.VisualUnits.Find(u=>u.Id==e.Actor);
                        for(int p=0;p<component.VisualVisible.Length;p++)
                            if((entry.TargetMask&(1<<p))!=0)component.VisualVisible[p].Add(victim.Id);
                        if(shooter!=null)component.FacingLeft[victim.Id]=victim.Cell.X==shooter.Cell.X?!CrownPresentation.FacesLeft(component,shooter.Id):shooter.Cell.X<victim.Cell.X;
                    }
                    if(entry.StrikeIndex==e.StrikeCount){component.ScatterEndIndex=i+1;break;}
                }
            }
            if(e.Pose.Enabled)
                while(component.ScatterEndIndex<component.PresentationEvents.Count &&
                    (component.PresentationEvents[component.ScatterEndIndex].Kind is "临时护盾" or "死亡"))component.ScatterEndIndex++;
            if(scatter && component.ScatterEventIndices.Count!=e.StrikeCount)throw new InvalidOperationException("Incomplete scatter journal");
        }
        private static void PrepareFlight(CrownBattleComponent component,CrownBattleEvent e,CrownAttackAnimation animation,CrownProjectileFlight flight,int eventIndex)
        {
            flight.Reset();flight.Revision=component.PresentationRevision;flight.EventIndex=eventIndex;
            if(animation==null || string.IsNullOrEmpty(animation.ProjectileKey) || e.Kind=="治疗" && !animation.Beam)return;
            var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);
            if(actor==null)return;
            var art=DataApi.GetData<CrownPresentationData>();var poses=art.Find(CrownBoardRules.UnitData(actor).VisualId);
            var offset=animation.LaunchOffset;
            if(poses.MirrorForFacing(CrownPresentation.FacesLeft(component,actor.Id)))offset.x=2*poses.FacingCenterX-offset.x;
            var actorCenter=CrownBoardRules.Footprint(actor).Center;
            var start=new Vector2(actorCenter.x,-actorCenter.y)+offset/48;
            if(e.HasEffectOrigin)start=e.EffectOrigin;
            var end=new Vector2(e.Cell.X,-e.Cell.Y);
            var target=component.VisualUnits.Find(u=>u.Id==e.Target);
            if(target!=null)
            {
                var stats=CrownBoardRules.UnitData(target);
                var targetCenter=CrownBoardRules.Footprint(target).Center;
                end=new Vector2(targetCenter.x,-targetCenter.y)+art.Find(stats.VisualId).MapOffset/48;
            }
            try
            {
                var source=string.IsNullOrWhiteSpace(animation.ProjectileTaskKey)?null:CrownAnimationRules.Action(component,e,actor);
                var style=CrownProjectileStyles.Resolve(animation,source,e,actor,target,start,end);
                var clip=CrownAnimationRules.Select("Projectile",style.SpriteKey,heavyAttack:e.HeavyAttack,allowMissing:true);
                if(clip!=null)
                {
                    if(clip.Kind!=CrownAnimationKind.Presentation)throw new InvalidOperationException("Projectile animation must be Presentation: "+clip.Id);
                    clip.Validate();
                    foreach(var frame in clip.Frames)
                    {
                        if(frame.Scale!=1 || frame.Offset.x!=0 || frame.Offset.y!=0 || frame.SourceUv!=new Rect(0,0,1,1))
                            throw new InvalidOperationException("Projectile animation requires full sprites with default Scale/Offset: "+clip.Id);
                    }
                }
                flight.HasProjectile=true;flight.SpriteKey=style.SpriteKey;flight.Size=style.Size;
                flight.Animation=clip;
                flight.Configure(start,end,style,e.ChainIndex>1?0:animation.ContactTime);
                flight.ReturnsToCaster=animation.ReturnProjectile;
                flight.MirrorSprite=animation.ReturnProjectile&&poses.MirrorForFacing(CrownPresentation.FacesLeft(component,actor.Id));
                flight.SpinSpeed=animation.ProjectileSpinSpeed;
            }
            catch
            {
                // A failed selection must not cache an empty flight as a completed preparation.
                flight.Reset();throw;
            }
        }
    }
}
