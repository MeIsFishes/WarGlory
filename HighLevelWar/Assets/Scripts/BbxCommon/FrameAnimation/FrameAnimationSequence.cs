using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BbxCommon
{
    [Serializable]
    public sealed class FrameAnimationSequence
    {
        public FrameAnimationFrame[] Frames = Array.Empty<FrameAnimationFrame>();
        public float DefaultFrameSeconds = .1f;
        public FrameAnimationEvent[] Events = Array.Empty<FrameAnimationEvent>();
        public FrameAnimationDependency[] Dependencies = Array.Empty<FrameAnimationDependency>();
        [NonSerialized] private FrameAnimationFrame[] indexedFrames;
        [NonSerialized] private float indexedFallback,compiledDuration;
        [NonSerialized] private Func<float,int> sample;

        private void PrepareIndex()
        {
            if(ReferenceEquals(indexedFrames,Frames) && indexedFallback==DefaultFrameSeconds && sample!=null)return;
            sample=FrameAnimationTiming.CompileSampler(Frames,DefaultFrameSeconds);
            compiledDuration=FrameAnimationTiming.TimeAt(Frames,DefaultFrameSeconds,Frames.Length);
            indexedFrames=Frames;indexedFallback=DefaultFrameSeconds;
        }
        internal void InvalidateTimeIndex()
        {indexedFrames=null;sample=null;FrameAnimationTiming.Invalidate(Frames);}
        public float Duration {get{PrepareIndex();return compiledDuration;}}
        public int FrameAt(float seconds){PrepareIndex();return sample(seconds);}
        public float TimeAt(int frame) => FrameAnimationTiming.TimeAt(Frames, DefaultFrameSeconds, frame);
        public int LoopFrameAt(float cycles)
        {
            cycles = Mathf.Max(0, cycles);
            int cycle = Mathf.FloorToInt(cycles);
            return cycle * Frames.Length + FrameAt((cycles - cycle) * Duration);
        }

        public void Validate(string id)
        {
            if (Frames == null || Frames.Length == 0 || Events == null || Dependencies == null || !Positive(DefaultFrameSeconds))
                throw new ArgumentException(id + ": invalid frame animation sequence");
            foreach (var frame in Frames)
            {
                if (frame == null || string.IsNullOrWhiteSpace(frame.SpriteKey) || !Positive(frame.Scale) ||
                    !Positive(frame.Seconds) || !Finite(frame.Offset) || !Finite(frame.GroundMotion) ||
                    !float.IsFinite(frame.RasterPadding) || frame.RasterPadding < 0)
                    throw new ArgumentException(id + ": invalid frame animation frame");
                var uv = frame.SourceUv;
                if (!float.IsFinite(uv.x) || !float.IsFinite(uv.y) || !Positive(uv.width) || !Positive(uv.height) ||
                    uv.x < 0 || uv.y < 0 || uv.xMax > 1.00001f || uv.yMax > 1.00001f)
                    throw new ArgumentException(id + ": invalid animation source UV");
                var head = frame.Head;
                if (!head.Equals(Vector3.zero) && (!Finite((Vector2)head) || !Positive(head.z) ||
                    head.x < 0 || head.x > 1 || head.y < 0 || head.y > 1 || head.z > .5f))
                    throw new ArgumentException(id + ": invalid animation head circle for " + frame.SpriteKey);
                var foot = frame.Foot;
                if (!foot.Equals(Vector4.zero) && !(foot.z >= 0 && foot.z <= foot.x && foot.x <= foot.w &&
                    foot.z < foot.w && foot.w <= 1 && foot.y >= 0 && foot.y <= 1))
                    throw new ArgumentException(id + ": invalid animation foot annotation for " + frame.SpriteKey);
                if (!frame.FootEdgeYOffsets.Equals(Vector2.zero))
                {
                    frame.GetFootSpan(false, out var left, out var right);
                    if (foot.Equals(Vector4.zero) || !(left.y >= 0 && left.y <= 1 && right.y >= 0 && right.y <= 1))
                        throw new ArgumentException(id + ": invalid animation foot endpoints for " + frame.SpriteKey);
                }
            }
            foreach (var entry in Events)
                if (entry == null) throw new ArgumentException(id + ": null animation event");
                else entry.Validate(id, Frames.Length);
            foreach(var dependency in Dependencies)
                if(dependency==null || string.IsNullOrWhiteSpace(dependency.Key) || !Enum.IsDefined(typeof(FrameAnimationDependencyKind),dependency.Kind))
                    throw new ArgumentException(id+": invalid animation dependency");
            InvalidateTimeIndex();
            _ = Duration;
        }

        internal FrameAnimationSequence Copy()
        {
            var copy = new FrameAnimationSequence { DefaultFrameSeconds = DefaultFrameSeconds,
                Frames = new FrameAnimationFrame[Frames.Length], Events = new FrameAnimationEvent[Events.Length],
                Dependencies=new FrameAnimationDependency[Dependencies.Length] };
            for (int i = 0; i < Frames.Length; i++) copy.Frames[i] = Frames[i].Copy();
            for (int i = 0; i < Events.Length; i++) copy.Events[i] = Events[i].Copy();
            for(int i=0;i<Dependencies.Length;i++)copy.Dependencies[i]=new FrameAnimationDependency{Kind=Dependencies[i].Kind,Key=Dependencies[i].Key};
            return copy;
        }

        private static bool Positive(float value) => float.IsFinite(value) && value > 0;
        private static bool Finite(Vector2 value) => float.IsFinite(value.x) && float.IsFinite(value.y);
    }

    public enum FrameAnimationDependencyKind { Sprite, Audio, Task }
    [Serializable]
    public sealed class FrameAnimationDependency
    {
        public FrameAnimationDependencyKind Kind;
        public string Key;
    }

    /// <summary>Pure time queries; no playback clock, event dispatch, or strong ownership of authoring arrays.</summary>
    public static class FrameAnimationTiming
    {
        private sealed class Timeline
        {
            internal float Fallback;
            internal float[] Starts;
            internal float BoundaryTolerance;
        }
        private static readonly ConditionalWeakTable<FrameAnimationFrame[], Timeline> timelines = new();

        internal static void Invalidate(FrameAnimationFrame[] frames)
        {
            if (frames != null) timelines.Remove(frames);
        }

        private static Timeline Get(FrameAnimationFrame[] frames, float fallback)
        {
            if (frames == null || frames.Length == 0) throw new ArgumentException("Animation requires frames");
            if (timelines.TryGetValue(frames, out var cached) && cached.Fallback == fallback) return cached;
            var starts = new float[frames.Length + 1];
            for (int i = 0; i < frames.Length; i++)
                starts[i + 1] = starts[i] + (frames[i].Seconds > 0 ? frames[i].Seconds : fallback);
            if (!float.IsFinite(starts[frames.Length]) || starts[frames.Length] <= 0)
                throw new ArgumentException("Animation duration must be positive and finite");
            timelines.Remove(frames);
            cached = new Timeline { Fallback = fallback, Starts = starts,
                BoundaryTolerance=starts[frames.Length]*frames.Length*2e-7f };
            timelines.Add(frames, cached);
            return cached;
        }

        public static float TimeAt(FrameAnimationFrame[] frames, float fallback, int frame)
            => Get(frames, fallback).Starts[Mathf.Clamp(frame, 0, frames.Length)];

        public static int FrameAt(FrameAnimationFrame[] frames, float fallback, float seconds)
            => Sample(Get(frames,fallback),frames,fallback,seconds);

        internal static Func<float,int> CompileSampler(FrameAnimationFrame[] frames,float fallback)
        {
            var timeline=Get(frames,fallback);
            return seconds=>Sample(timeline,frames,fallback,seconds);
        }
        private static int Sample(Timeline timeline,FrameAnimationFrame[] frames,float fallback,float seconds)
        {
            var starts = timeline.Starts;
            if (float.IsNaN(seconds)) throw new ArgumentException("Invalid animation sample time");
            int low = 0, high = frames.Length;
            while (low + 1 < high)
            {
                int middle = low + (high - low) / 2;
                if (seconds < starts[middle]) high = middle;
                else low = middle;
            }
            // The former sampler subtracted float durations. Close to a boundary its
            // rounding can differ from summing starts. Preserve those existing event
            // crossings; ordinary queries remain a binary lookup.
            if(Mathf.Abs(seconds-starts[low])<=timeline.BoundaryTolerance ||
                Mathf.Abs(seconds-starts[low+1])<=timeline.BoundaryTolerance)
            {
                for(int i=0;i<frames.Length-1;i++)
                {
                    float duration=frames[i].Seconds>0?frames[i].Seconds:fallback;
                    if(seconds<duration)return i;
                    seconds-=duration;
                }
                return frames.Length-1;
            }
            return low;
        }
    }
}
