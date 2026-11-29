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
        public CrownProjectileCsvData SurfaceDefinition;
        public float TravelStart=>ReleaseTime+(SurfaceDefinition?.DescentSeconds??0)+(SurfaceDefinition?.HoldSeconds??0);
        public string SpriteKey;
        public string TetherKey;
        public Vector2? TetherOrigin;
        public float Size;
        public CrownAnimationData Animation;
        public int AnimationEventFrame=-1;
        public void Reset(){Revision=EventIndex=AnimationEventFrame=-1;Start=End=Position=Tangent=Velocity=Acceleration=default;Height=Speed=ReleaseTime=Length=FlightSeconds=Size=arrivalTime=SpinSpeed=BeamHoldSeconds=0;HasProjectile=Visible=Arrived=HasBallisticTrajectory=ImpactApplied=ReturnsToCaster=MirrorSprite=Beam=false;SpriteKey=TetherKey=null;TetherOrigin=null;Animation=null;SurfaceDefinition=null;}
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
            SurfaceDefinition=style.SurfaceDefinition;
            if(!style.HasBallisticTrajectory)
            {
                Configure(start,end,style.ArcHeight,style.Speed,release);
                if(SurfaceDefinition!=null)
                {
                    FlightSeconds+=SurfaceDefinition.DescentSeconds+SurfaceDefinition.HoldSeconds;
                    arrivalTime=ReleaseTime+FlightSeconds;
                }
                return;
            }
            style.Validate();Start=start;End=end;Height=style.ArcHeight;Speed=style.Speed;ReleaseTime=release;
            HasBallisticTrajectory=true;Velocity=style.Velocity;Acceleration=style.Acceleration;
            FlightSeconds=style.FlightSeconds;arrivalTime=release+FlightSeconds;Position=start;Tangent=Velocity;
        }
        public void Advance(float eventTime)
        {
            if(!HasProjectile){Visible=false;Arrived=true;return;}
            // Store the boundary once at the same float precision as the presentation clock.
            // Recomputing a sum in a comparison can retain extended precision on Mono.
            Visible=HasProjectile && eventTime>=ReleaseTime-(SurfaceDefinition?.SurfaceCharge??0) && eventTime<arrivalTime;
            Arrived=eventTime>=arrivalTime;
            if(Arrived && SurfaceDefinition!=null && eventTime<arrivalTime+SurfaceDefinition.SurfaceAfterglow)Visible=true;
            if(Beam)
            {
                Visible=HasProjectile && eventTime>=ReleaseTime && eventTime<arrivalTime+BeamHoldSeconds;
                float progress=Mathf.InverseLerp(TravelStart,arrivalTime,eventTime);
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
        private static readonly Unity.Profiling.ProfilerMarker projectilePrepareMarker=new("HighLevelWar.Animation.ProjectilePrepare");
        protected override void OnSystemUpdate()
        {
            if(HighLevelWarGameEngine.Instance!=null && !HighLevelWarGameEngine.Instance.StageGroupReady)return;
            var component=GetSingletonRawComponent<CrownBattleComponent>();
            if(component?.State==null || component.PresentationBlocked)return;
            // One clock drives authored release, trajectory arrival and reaction; UI only renders the result.
            TickPresentation(component,UnityEngine.Time.unscaledDeltaTime);
        }
        public static void TickPresentation(CrownBattleComponent component,float elapsed)
        {
            if(component?.State==null || component.TurnBannerPending)return;
            CrownChannelAnimations.Tick(component,Mathf.Max(0,elapsed));
            // AI planning runs on the main thread. A stalled frame must not consume
            // the entire newly submitted construction animation before it is drawn.
            if(component?.State?.Phase!=CrownPhase.Presenting || component.PresentationBlocked)return;
            CrownPresentation.Tick(component,Mathf.Clamp(elapsed,0,.1f),false);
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
            using var profile=projectilePrepareMarker.Auto();
            var flight=component.Projectile;
            if(flight.Revision==component.PresentationRevision && flight.EventIndex==component.PresentationIndex)return;
            component.ScatterEventIndices.Clear();component.ScatterEndIndex=component.PresentationIndex+1;
            foreach(var stone in component.ScatterProjectiles)stone.Reset();
            PrepareFlight(component,e,animation,flight,component.PresentationIndex);
            if(PrepareChain(component,e,animation))return;
            if((e.Kind=="散射" || e.Kind=="散射落空") && flight.SurfaceDefinition==null)flight.Size*=.5f;
            bool scatter=e.Kind=="散射" || e.Kind=="散射落空";
            bool volley=CrownPresentation.IsMultiStrike(e);
            if((!scatter && !volley) || e.StrikeIndex!=1 || e.StrikeCount<1 || e.StrikeCount<2 && !e.Pose.Enabled)return;
            component.ScatterKnowledgeIndex=component.PresentationIndex;
            for(int i=component.PresentationIndex;i<component.PresentationEvents.Count;i++)
            {
                var entry=component.PresentationEvents[i];
                if(i>component.PresentationIndex && IsAttack(entry) && (entry.Actor!=e.Actor || entry.AttackId!=e.AttackId || entry.StrikeIndex==1))break;
                if(entry.Actor==e.Actor && entry.AttackId==e.AttackId && (scatter?(entry.Kind=="散射" || entry.Kind=="散射落空"):entry.Kind==e.Kind))
                {
                    if(component.ScatterEventIndices.Count>=component.ScatterProjectiles.Length)throw new InvalidOperationException("Attack group exceeds the configured strike limit");
                    var stone=component.ScatterProjectiles[component.ScatterEventIndices.Count];
                    PrepareFlight(component,entry,animation,stone,i);
                    if(scatter && stone.SurfaceDefinition==null)stone.Size*=.5f;
                    stone.Delay(volley?CrownPresentation.StrikeDelay(entry):(entry.StrikeIndex-1)*e.VolleyInterval);
                    component.ScatterEventIndices.Add(i);
                    component.ScatterEndIndex=i+1;
                    RevealBatchTarget(component,entry);
                    if(entry.StrikeIndex==e.StrikeCount){component.ScatterEndIndex=i+1;break;}
                }
            }
            if(e.Pose.Enabled)
                while(component.ScatterEndIndex<component.PresentationEvents.Count &&
                    (component.PresentationEvents[component.ScatterEndIndex].Kind is "临时护盾" or "死亡"))component.ScatterEndIndex++;
            if(scatter && component.ScatterEventIndices.Count!=e.StrikeCount)throw new InvalidOperationException("Incomplete scatter journal");
        }

        private static bool PrepareChain(CrownBattleComponent component,CrownBattleEvent first,CrownAttackAnimation animation)
        {
            if(animation==null || first.ChainIndex>1 || first.StrikeCount>1 || first.Pose.Enabled)return false;
            int head=component.PresentationIndex, hop=2;
            for(int i=head+1;i<component.PresentationEvents.Count;i++)
            {
                var entry=component.PresentationEvents[i];
                if(entry.Kind is "死亡" or "临时护盾" or "临时护盾到期")continue;
                if(entry.ChainIndex!=hop || !IsAttack(entry) || !entry.HasEffectOrigin ||
                   entry.Actor!=first.Actor || entry.AttackId!=first.AttackId || entry.Kind!=first.Kind)break;
                if(hop==2)
                {
                    component.ScatterKnowledgeIndex=head;
                    component.ScatterEventIndices.Add(head);
                    PrepareFlight(component,first,animation,component.ScatterProjectiles[0],head);
                    RevealBatchTarget(component,first);
                }
                int slot=component.ScatterEventIndices.Count;
                if(slot>=component.ScatterProjectiles.Length)throw new InvalidOperationException("Chain exceeds the presentation attack limit");
                var previous=component.ScatterProjectiles[slot-1];
                var next=component.ScatterProjectiles[slot];
                PrepareFlight(component,entry,Animation(component,entry),next,i,previous.HasProjectile?previous.End:null);
                next.Delay(previous.ReleaseTime+previous.FlightSeconds+(slot==1 && !previous.HasProjectile?animation.ContactTime:0));
                component.ScatterEventIndices.Add(i);
                component.ScatterEndIndex=i+1;
                RevealBatchTarget(component,entry);
                hop++;
            }
            return hop>2;
        }

        private static void RevealBatchTarget(CrownBattleComponent component,CrownBattleEvent entry)
        {
            if(!component.VisualUnits.Exists(u=>u.Id==entry.Target))return;
            for(int p=0;p<component.VisualVisible.Length;p++)
                if((entry.TargetMask&(1<<p))!=0)component.VisualVisible[p].Add(entry.Target);
        }

        private static void PrepareFlight(CrownBattleComponent component,CrownBattleEvent e,CrownAttackAnimation animation,CrownProjectileFlight flight,int eventIndex,Vector2? chainStart=null)
        {
            flight.Reset();flight.Revision=component.PresentationRevision;flight.EventIndex=eventIndex;
            if(animation==null && !e.IsBuildingAttack)return;
            var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);
            var attack=e.IsBuildingAttack ? DataApi.GetData<CrownAttackCsvData>(e.AttackId) :
                actor==null ? null : CrownAnimationRules.AttackDefinition(e,CrownBoardRules.UnitData(actor));
            if(attack==null)return;
            string projectileId=attack.ResolveProjectileId(animation);
            if(string.IsNullOrEmpty(projectileId))return;
            var art=DataApi.GetData<CrownPresentationData>();var poses=actor==null?null:art.Find(CrownBoardRules.UnitData(actor).VisualId);
            var offset=animation?.LaunchOffset??Vector2.zero;
            bool mirror=actor!=null && poses.MirrorForFacing(CrownPresentation.FacesLeft(component,actor.Id));
            if(mirror)offset.x=2*poses.FacingCenterX-offset.x;
            var actorCenter=actor==null?Vector2.zero:CrownBoardRules.Footprint(actor).Center;
            var start=new Vector2(actorCenter.x,-actorCenter.y)+offset/48;
            if(chainStart.HasValue)start=chainStart.Value;
            else if(e.HasEffectOrigin)start=e.EffectOrigin;
            var end=new Vector2(e.Cell.X,-e.Cell.Y);
            var target=component.VisualUnits.Find(u=>u.Id==e.Target);
            if(target!=null)
            {
                var stats=CrownBoardRules.UnitData(target);
                var targetCenter=CrownBoardRules.Footprint(target).Center;
                var targetPoses=art.Find(stats.VisualId);
                var centerOffset=targetPoses.MapOffset;
                if(attack.ImpactAtTargetCenter)
                {
                    var reaction=CrownPresentation.ResolveHitReaction(component,e,target,actor);
                    // The renderer places the sprite bounds center on its registered pose origin.
                    var pose=reaction.Enabled && !reaction.KeepIdle?reaction.Animation:
                        component.Animations.Event(component,CrownAnimationRules.IdleGroup(target),stats.VisualId,e);
                    var frame=pose?.Frames[0];
                    bool left=IsDamageFacingCaptured(e)?e.TargetFacingLeft:CrownPresentation.FacesLeft(component,target.Id);
                    centerOffset=targetPoses.RegisteredCenter(frame?.Offset??Vector2.zero,left)
                        +(reaction.EchoOnly?Vector2.zero:reaction.Style.Motion.At(0,left,target,actor)*48);
                }
                end=new Vector2(targetCenter.x,-targetCenter.y)+centerOffset/48;
            }
            if(projectileId=="Projectile_NOR_IceSpear")
            {
                var travel=end-start;
                float clearance=DataApi.GetData<CrownProjectileCsvData>(projectileId).Size*.105f/48;
                start+=travel.normalized*Mathf.Min(clearance,travel.magnitude*.25f);
            }
            try
            {
                var source=actor==null?null:CrownAnimationRules.Action(component,e,actor);
                var style=CrownProjectileStyles.Resolve(projectileId,source,e,actor,target,start,end);
                if(e.Kind=="治疗" && attack.InheritsProjectile && !style.Beam)return;
                if(!attack.InheritsProjectile && style.ReturnProjectile && animation.Frames.Length!=1)
                    throw new InvalidOperationException("Returning projectile requires one release pose: "+source.Id);
                var clip=string.IsNullOrEmpty(style.AnimationId)?null:DataApi.GetData<CrownAnimationData>(style.AnimationId)
                    ??throw new InvalidOperationException("Missing configured projectile animation: "+style.AnimationId);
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
                if(style.SurfaceDefinition?.DescendAtTarget==true)
                {
                    end+=Vector2.up*(style.SurfaceDefinition.GroundOffset/48);
                    start=end;
                }
                else if(style.SurfaceDefinition?.SweepsGround==true)
                {
                    var first=e.HasAimCell?e.AimCell:component.PresentationEvents[component.PresentationIndex].Cell;
                    var footprint=CrownBoardRules.Footprint(actor);
                    var edge=new Vector2(Mathf.Clamp(first.X,footprint.Anchor.X,footprint.Right),
                        -Mathf.Clamp(first.Y,footprint.Top,footprint.Bottom));
                    var near=new Vector2(first.X,-first.Y);
                    var baseline=Vector2.up*(style.SurfaceDefinition.GroundOffset/48);
                    start=edge+(near-edge).normalized*.5f+baseline;
                    end=new Vector2(e.Cell.X,-e.Cell.Y)+baseline;
                }
                flight.HasProjectile=true;flight.SpriteKey=string.IsNullOrEmpty(style.SpriteKey)?clip?.Frames[0].SpriteKey:style.SpriteKey;
                flight.Size=style.Size;flight.TetherKey=style.TetherKey;
                if(animation?.OverrideTetherOrigin==true && !string.IsNullOrEmpty(style.TetherKey))
                {
                    var tether=animation.TetherOriginOffset;
                    if(mirror)tether.x=2*poses.FacingCenterX-tether.x;
                    flight.TetherOrigin=new Vector2(actorCenter.x,-actorCenter.y)+tether/48;
                }
                flight.Animation=clip;
                flight.Configure(start,end,style,e.ChainIndex>1?0:animation?.ContactTime??0);
                flight.ReturnsToCaster=style.ReturnProjectile;
                flight.MirrorSprite=style.ReturnProjectile && mirror;
                flight.SpinSpeed=style.SpinSpeed;
            }
            catch
            {
                // A failed selection must not cache an empty flight as a completed preparation.
                flight.Reset();throw;
            }
        }

        private static bool IsDamageFacingCaptured(CrownBattleEvent e)
            =>e.KnowledgeCaptured && (e.Kind is "攻击" or "反击" or "散射") &&
              (e.HitPresentation&CrownHitPresentationOptions.KeepFacing)==0;
    }
}
