using System;
using System.Collections.Generic;

namespace BbxCommon
{
    public interface IFrameAnimationAudioOutput
    {
        void PlayAnimationAudio(string key, float volume);
    }

    /// <summary>An explicitly owned audio scope; collecting an event context does not truncate its sound.</summary>
    public sealed class FrameAnimationAudioScope : IFrameAnimationAudioOutput, IDisposable
    {
        private readonly List<AudioHandle> handles = new();
        private bool disposed;
        public void PlayAnimationAudio(string key, float volume)
        {
            if (disposed) throw new ObjectDisposedException(nameof(FrameAnimationAudioScope));
            for (int i = handles.Count - 1; i >= 0; i--)
                if (!AudioApi.IsPlaying(handles[i])) handles.RemoveAt(i);
            var handle = AudioApi.Play(key, volume);
            if (handle.IsValid) handles.Add(handle);
        }
        public void Stop()
        {
            foreach (var handle in handles) AudioApi.Stop(handle);
            handles.Clear();
        }
        public void Dispose() { if (disposed) return; Stop(); disposed = true; }
    }

    public class TaskContextFrameAnimationEvent : TaskContextBase
    {
        public FrameAnimationAsset Animation;
        public int Frame;
        public IFrameAnimationAudioOutput AudioOutput;
        public enum EField { Animation, Frame, AudioOutput }
        public override Type GetFieldEnumType() => typeof(EField);
        protected override void RegisterFields()
        {
            RegisterObject(EField.Animation, Animation);
            RegisterInt(EField.Frame, Frame);
            RegisterObject(EField.AudioOutput, AudioOutput);
        }
        protected override void OnContextCollect() { Animation = null; Frame = 0; AudioOutput = null; }
    }

    [TaskComment("播放指定音效；声音句柄由动画输出作用域管理")]
    public sealed class TaskOnceFrameAnimationSound : TaskOnceBase
    {
        public string Key;
        public float Volume = .7f;
        public enum EField { Key, Volume }
        protected override void RegisterFields()
        {
            RegisterField(EField.Key, Key, (f, c) => Key = ReadString(f, c));
            RegisterField(EField.Volume, Volume, (f, c) => Volume = ReadFloat(f, c));
        }
        protected override EOnceState OnExecute()
        {
            if (string.IsNullOrWhiteSpace(Key) || !float.IsFinite(Volume) || Volume < 0 || Volume > 1)
                throw new InvalidOperationException("Invalid animation audio parameters");
            var context = TaskContext as TaskContextFrameAnimationEvent;
            if (context?.AudioOutput == null) throw new InvalidOperationException("Animation sound requires an audio output scope");
            context.AudioOutput.PlayAnimationAudio(Key, Volume);
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect() { Key = null; Volume = .7f; }
    }
}
