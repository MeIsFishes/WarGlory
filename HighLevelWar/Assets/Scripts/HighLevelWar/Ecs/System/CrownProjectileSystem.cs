using System;
using BbxCommon;
using Unity.Entities;
using UnityEngine;

namespace HighLevelWar
{
    internal static class CrownAttackTimeline
    {
        // BEGIN WORKBENCH ATTACK TIMING
        // Keep these deterministic scalar functions portable. The workbench build generates its sampler from this block.
        internal const float DefaultStrikeInterval=.6f;
        internal const float FeedbackSeconds=1.15f;
        internal const float FlashSeconds=.12f;
        internal const float DeathSoundDelay=.3f;
        internal const float BlastHitDelay=.6f;
        internal const float BlastTravelSeconds=1f;
        internal const float BlastTimeScatter=.2f;
        internal const float BlastPulseSeconds=.42f;
        internal const int BlastSteps=5;
        internal const float SweepLeadCells=.5f;

        internal static float TravelDelay(float descent,float hold)
        {
            return descent+hold;
        }

        internal static float StrikeAt(int index,float interval)
        {
            return Math.Max(0,index)*(interval>0?interval:DefaultStrikeInterval);
        }
        internal static float ReleaseAt(float strikeAt,float contact)
        {
            return strikeAt+contact;
        }
        internal static float ImpactAt(float releaseAt,float flightSeconds)
        {
            return releaseAt+flightSeconds;
        }
        internal static float ReactionAt(float impactAt,float delay)
        {
            return impactAt+delay;
        }
        internal static float ReactionSpan(float poseSeconds,float effectSeconds)
        {
            return Math.Max(FeedbackSeconds,Math.Max(poseSeconds,effectSeconds));
        }
        internal static float ActionEnd(float poseEnd,float reactionAt,float reactionSeconds)
        {
            return Math.Max(poseEnd,reactionAt+reactionSeconds);
        }
        internal static bool HeavyReaction(int hpLoss,int maxHp)
        {
            return hpLoss>3 && maxHp>0 && hpLoss*10.0>=maxHp;
        }
        internal static bool HighRoll(int roll,int minimum,int maximum)
        {
            return roll>minimum*.5+maximum*.5;
        }
        internal static float ElementalReactionSeconds(CrownHitType hitType)
        {
            if(hitType==CrownHitType.FireHeavy)return 1.5f;
            if(hitType==CrownHitType.FrostHeavy || hitType==CrownHitType.LightningHeavy)return 2f;
            if(hitType==CrownHitType.FireLight || hitType==CrownHitType.FrostLight || hitType==CrownHitType.LightningLight)return 1.2f;
            return 0;
        }
        internal static float ElementalEffectSeconds(CrownHitType hitType)
        {
            if(hitType==CrownHitType.FireLight || hitType==CrownHitType.LightningLight)return .9f;
            if(hitType==CrownHitType.FrostLight)return 1.12f;
            return ElementalReactionSeconds(hitType);
        }
        internal static float RemainingReaction(float poseSeconds,float reactionSeconds,float firstImpact,float currentImpact)
        {
            return Math.Max(poseSeconds,reactionSeconds-(currentImpact-firstImpact));
        }
        internal static double BlastPulseAt(double nominal,double sample)
        {
            double earliest=Math.Max(0,nominal-BlastTimeScatter);
            return earliest+(nominal+BlastTimeScatter-earliest)*sample;
        }
        internal static float BlastVisualSpan(float travel,float pulse)
        {
            return travel+BlastTimeScatter+pulse;
        }
        internal static double ArcLength(double dx,double dy,double height,double u)
        {
            if(height<.00001)return Math.Sqrt(dx*dx+dy*dy)*u;
            double first=dy+4*height;
            double curvature=8*height;
            return (ArcPrimitive(first,dx)-ArcPrimitive(first-curvature*u,dx))/curvature;
        }
        internal static double ArcHeightAt(double height,double progress)
        {
            return 4*height*progress*(1-progress);
        }
        internal static double ArcPrimitive(double y,double x)
        {
            double a=Math.Abs(x);
            if(a<1e-8)return .5*y*Math.Abs(y);
            double root=Math.Sqrt(a*a+y*y);
            double v=y/a;
            double asinh=Math.Sign(v)*Math.Log(Math.Abs(v)+Math.Sqrt(v*v+1));
            return .5*(y*root+a*a*asinh);
        }
        internal static double ArcProgress(double dx,double dy,double height,double distance)
        {
            double lo=0;
            double hi=1;
            for(int i=0;i<20;i++)
            {
                double middle=(lo+hi)*.5;
                if(ArcLength(dx,dy,height,middle)<distance)lo=middle;
                else hi=middle;
            }
            return (lo+hi)*.5;
        }
        internal static double BallisticSeconds(double startY,double endY,double height,double gravity,double scale)
        {
            double apex=Math.Max(startY,endY)+height;
            return (Math.Sqrt(2*gravity*(apex-startY))+Math.Sqrt(2*gravity*(apex-endY)))/gravity*scale;
        }
        internal static double BallisticVelocityY(double startY,double endY,double gravity,double seconds)
        {
            return (endY-startY)/seconds+gravity*seconds*.5;
        }
        internal static double ApexVelocityY(double startY,double endY,double height,double gravity)
        {
            return Math.Sqrt(2*gravity*(Math.Max(startY,endY)+height-startY));
        }
        // END WORKBENCH ATTACK TIMING
    }

    /// <summary>Reusable presentation flight, owned by the pooled battle component. Coordinates are cells, Y up.</summary>
    public sealed class CrownProjectileFlight
    {
        public int Revision=-1,EventIndex=-1;
        public Vector2 Start,End,Position,Tangent;
        public Vector2 Velocity,Acceleration;
        public bool HasBallisticTrajectory,ImpactApplied;
        public float Height,Speed,ReleaseTime,Length,FlightSeconds;
        private float arrivalTime;
        internal float SurfaceEndTime=>CrownAttackTimeline.ReactionAt(arrivalTime,SurfaceDefinition?.SurfaceAfterglow??0);
        public bool HasProjectile,Visible,Arrived;
        public bool Beam;
        public float BeamHoldSeconds;
        public CrownProjectileCsvData SurfaceDefinition;
        public float TravelStart=>CrownAttackTimeline.ReleaseAt(ReleaseTime,
            CrownAttackTimeline.TravelDelay(SurfaceDefinition?.DescentSeconds??0,SurfaceDefinition?.HoldSeconds??0));
        public string SpriteKey;
        public string TetherKey;
        public Vector2? TetherOrigin;
        public float Size;
        public CrownAnimationData Animation;
        public int AnimationEventFrame=-1;
        // Extra pellets use the track's idle scatter slots, without creating extra combat events.
        private CrownProjectileFlight[] pellets;
        internal int PelletCount {get;private set;}
        internal void Spread(CrownProjectileFlight[] slots,RectInt area,CrownProjectileStyle style,CrownBattleEvent hit)
        {
            // Use only immutable shot inputs. Repainting or replaying a shot never advances battle RNG.
            uint seed=unchecked((uint)(Revision*73856093 ^ EventIndex*19349663 ^ hit.Actor*83492791 ^ hit.Target*65837 ^ hit.DamageRoll))|1u;
            float Sample()
            {
                seed^=seed<<13;seed^=seed>>17;seed^=seed<<5;
                return (seed>>8)*(1f/16777216);
            }
            pellets=slots;
            PelletCount=7+(int)(Sample()*5);
            // Cell coordinates mark centers. Sample the entire clipped rectangle in Y-up space.
            var topLeft=new Vector2(area.xMin-.5f,.5f-area.yMin);
            for(int i=0;i<PelletCount;i++)
            {
                var destination=topLeft+new Vector2(Sample()*area.width,-Sample()*area.height);
                var pellet=slots[i];
                pellet.HasProjectile=true;pellet.Size=Size;
                pellet.Revision=Revision;
                pellet.Configure(Start,destination,style,ReleaseTime);
            }
        }
        public void Reset(){pellets=null;PelletCount=0;Revision=EventIndex=AnimationEventFrame=-1;Start=End=Position=Tangent=Velocity=Acceleration=default;Height=Speed=ReleaseTime=Length=FlightSeconds=Size=arrivalTime=SpinSpeed=BeamHoldSeconds=0;HasProjectile=Visible=Arrived=HasBallisticTrajectory=ImpactApplied=ReturnsToCaster=MirrorSprite=Beam=false;SpriteKey=TetherKey=null;TetherOrigin=null;Animation=null;SurfaceDefinition=null;}
        public Vector2 Point(float u)=>Vector2.LerpUnclamped(Start,End,u)+Vector2.up*(float)CrownAttackTimeline.ArcHeightAt(Height,u);
        // Exact integral of |P'(u)| for P(u)=A+(B-A)u+(0,4hu(1-u)).
        public double ArcLength(double u)
        {
            var delta=End-Start;
            return CrownAttackTimeline.ArcLength(delta.x,delta.y,Height,u);
        }
        public void Configure(Vector2 start,Vector2 end,float height,float speed,float release)
        {
            HasBallisticTrajectory=false;
            Start=start;End=end;Height=height;Speed=speed;ReleaseTime=release;
            Length=(float)ArcLength(1);FlightSeconds=Length/speed;arrivalTime=CrownAttackTimeline.ImpactAt(ReleaseTime,FlightSeconds);Position=start;Tangent=end-start;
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
                    // The entire smoke fan and the hit appear together on the firing frame.
                    if(SurfaceDefinition.VisualMode==CrownProjectileVisualMode.Fan)FlightSeconds=0;
                    else FlightSeconds+=CrownAttackTimeline.TravelDelay(SurfaceDefinition.DescentSeconds,SurfaceDefinition.HoldSeconds);
                    arrivalTime=CrownAttackTimeline.ImpactAt(ReleaseTime,FlightSeconds);
                }
                return;
            }
            style.Validate();Start=start;End=end;Height=style.ArcHeight;Speed=style.Speed;ReleaseTime=release;
            HasBallisticTrajectory=true;Velocity=style.Velocity;Acceleration=style.Acceleration;
            FlightSeconds=style.FlightSeconds;arrivalTime=CrownAttackTimeline.ImpactAt(release,FlightSeconds);Position=start;Tangent=Velocity;
        }
        public void Advance(float eventTime)
        {
            if(!HasProjectile){Visible=false;Arrived=true;return;}
            for(int i=0;i<PelletCount;i++)pellets[i].Advance(eventTime);
            // Store the boundary once at the same float precision as the presentation clock.
            // Recomputing a sum in a comparison can retain extended precision on Mono.
            Visible=HasProjectile && eventTime>=ReleaseTime-(SurfaceDefinition?.SurfaceCharge??0) && eventTime<arrivalTime;
            Arrived=eventTime>=arrivalTime;
            if(Arrived && SurfaceDefinition!=null && eventTime<SurfaceEndTime)Visible=true;
            if(Beam)
            {
                Visible=HasProjectile && eventTime>=ReleaseTime && eventTime<arrivalTime+BeamHoldSeconds;
                float progress=Arrived?1:Mathf.InverseLerp(TravelStart,arrivalTime,eventTime);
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
            float distance=Mathf.Clamp((eventTime-ReleaseTime)*Speed,0,Length);
            var delta=End-Start;
            float u=Arrived?1:eventTime<=ReleaseTime?0:(float)CrownAttackTimeline.ArcProgress(delta.x,delta.y,Height,distance);
            Position=Point(u);Tangent=End-Start+Vector2.up*(4*Height*(1-2*u));
        }
        public void Delay(float seconds){ReleaseTime=CrownAttackTimeline.ReleaseAt(seconds,ReleaseTime);arrivalTime+=seconds;}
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
        // Healing rolls can also come from standalone recovery skills without an authored attack.
        public static bool IsAttack(CrownBattleEvent e)
            =>CrownEventKind.IsStrike(e.Kind) || e.Kind==CrownEventKind.ScatterMiss ||
                (e.Kind==CrownEventKind.Heal && e.HasDamageRoll && !string.IsNullOrEmpty(e.AttackId));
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
            if((e.Kind==CrownEventKind.Scatter || e.Kind==CrownEventKind.ScatterMiss) && flight.SurfaceDefinition==null)flight.Size*=.5f;
            bool scatter=e.Kind==CrownEventKind.Scatter || e.Kind==CrownEventKind.ScatterMiss;
            bool volley=CrownPresentation.IsMultiStrike(e);
            if((!scatter && !volley) || e.StrikeIndex!=1 || e.StrikeCount<1 || e.StrikeCount<2 && !e.Pose.Enabled)return;
            component.ScatterFrameIndex=component.PresentationIndex;
            for(int i=component.PresentationIndex;i<component.PresentationEvents.Count;i++)
            {
                var entry=component.PresentationEvents[i];
                if(i>component.PresentationIndex && IsAttack(entry) && (entry.Actor!=e.Actor || entry.AttackId!=e.AttackId || entry.StrikeIndex==1))break;
                if(entry.Actor==e.Actor && entry.AttackId==e.AttackId && (scatter?(entry.Kind==CrownEventKind.Scatter || entry.Kind==CrownEventKind.ScatterMiss):entry.Kind==e.Kind))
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
                    (component.PresentationEvents[component.ScatterEndIndex].Kind is CrownEventKind.TemporaryShield or CrownEventKind.Death))component.ScatterEndIndex++;
            if(scatter && component.ScatterEventIndices.Count!=e.StrikeCount)throw new InvalidOperationException("Incomplete scatter journal");
        }

        private static bool PrepareChain(CrownBattleComponent component,CrownBattleEvent first,CrownAttackAnimation animation)
        {
            if(animation==null || first.ChainIndex>1 || first.StrikeCount>1 || first.Pose.Enabled)return false;
            int head=component.PresentationIndex, hop=2;
            for(int i=head+1;i<component.PresentationEvents.Count;i++)
            {
                var entry=component.PresentationEvents[i];
                if(entry.Kind is CrownEventKind.Death or CrownEventKind.TemporaryShield or CrownEventKind.ShieldExpired)continue;
                if(entry.ChainIndex!=hop || !IsAttack(entry) || !entry.HasEffectOrigin ||
                   entry.Actor!=first.Actor || entry.AttackId!=first.AttackId || entry.Kind!=first.Kind)break;
                if(hop==2)
                {
                    component.ScatterFrameIndex=head;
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
            bool facingLeft=actor!=null && CrownPresentation.FacesLeft(component,actor.Id);
            bool mirror=actor!=null && poses.MirrorForFacing(facingLeft);
            var actorCenter=actor==null?Vector2.zero:CrownBoardRules.Footprint(actor).Center;
            var origin=chainStart??(e.HasEffectOrigin?e.EffectOrigin:new Vector2(actorCenter.x,-actorCenter.y));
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
            try
            {
                var source=actor==null?null:CrownAnimationRules.Action(component,e,actor);
                var model=chainStart.HasValue || e.HasEffectOrigin?null:poses;
                int frame=0;
                if(model!=null && source.ActionSettings.FrameEffectOrigins?.Length>1)
                    frame=e.Pose.Enabled?e.Pose.Frame:source.ActionSettings.PlaySkillFrameSequence?source.FrameAt(animation.ContactTime):
                        CrownPresentation.Style(component,source,e,actor,target).Frame;
                var style=CrownProjectileStyles.Resolve(projectileId,source,e,actor,target,origin,end,model,facingLeft,frame,attack.AttackEffectBlackboard);
                var start=style.Start;
                if(e.Kind==CrownEventKind.Heal && attack.InheritsProjectile && !style.Beam)return;
                if(!attack.InheritsProjectile && style.ReturnProjectile && animation.Frames.Length!=1)
                    throw new InvalidOperationException("Returning projectile requires one release pose: "+source.Id);
                var clip=string.IsNullOrEmpty(style.AnimationId)?null:DataApi.GetData<CrownAnimationData>(style.AnimationId)
                    ??throw new InvalidOperationException("Missing configured projectile animation: "+style.AnimationId);
                if(clip!=null)
                {
                    if(clip.Kind!=CrownAnimationKind.Presentation)throw new InvalidOperationException("Projectile animation must be Presentation: "+clip.Id);
                    clip.Validate();
                    foreach(var clipFrame in clip.Frames)
                    {
                        if(clipFrame.Scale!=1 || clipFrame.Offset.x!=0 || clipFrame.Offset.y!=0 || clipFrame.SourceUv!=new Rect(0,0,1,1))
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
                    start=edge+(near-edge).normalized*CrownAttackTimeline.SweepLeadCells+baseline;
                    end=new Vector2(e.Cell.X,-e.Cell.Y)+baseline;
                }
                flight.HasProjectile=true;flight.SpriteKey=string.IsNullOrEmpty(style.SpriteKey)?clip?.Frames[0].SpriteKey:style.SpriteKey;
                flight.Size=style.Size;flight.TetherKey=style.TetherKey;
                flight.TetherOrigin=style.TetherOrigin;
                flight.Animation=clip;
                if(style.SurfaceDefinition?.VisualMode==CrownProjectileVisualMode.Fan && flight==component.Projectile &&
                    e.Kind==CrownEventKind.Attack && e.StrikeCount==1 && e.ChainIndex==0 && e.AimArea.width>0 && e.AimArea.height>0)
                {
                    var map=CrownBoardRules.Map(component.State);
                    var area=e.AimArea;
                    // Collapse a wholly off-board row onto the last occupied edge of the primary.
                    if(area.xMax<=0 || area.yMax<=0 || area.xMin>=map.Width || area.yMin>=map.Height)
                        area=new RectInt(area.x+area.width/2,area.y+area.height/2,1,1);
                    area.SetMinMax(new Vector2Int(Mathf.Clamp(area.xMin,0,map.Width-1),Mathf.Clamp(area.yMin,0,map.Height-1)),
                        new Vector2Int(Mathf.Clamp(area.xMax,1,map.Width),Mathf.Clamp(area.yMax,1,map.Height)));
                    end=new Vector2(area.center.x-.5f,.5f-area.center.y);
                    flight.Configure(start,end,style,animation.ContactTime);
                    flight.Spread(component.ScatterProjectiles,area,style,e);
                }
                else flight.Configure(start,end,style,e.ChainIndex>1?0:animation?.ContactTime??0);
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
            =>e.PresentationCaptured && (CrownEventKind.IsStrike(e.Kind)) &&
              (e.HitPresentation&CrownHitPresentationOptions.KeepFacing)==0;
    }
}
