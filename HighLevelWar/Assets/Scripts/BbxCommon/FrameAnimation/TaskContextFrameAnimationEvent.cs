using System;
using System.Collections.Generic;

namespace BbxCommon
{
    public interface IFrameAnimationAudioOutput
    {
        void PlayAnimationAudio(string key, float volume);
    }

    /// <summary>Optional full playback contract. The caller still owns the returned voice.</summary>
    public interface IFrameAnimationAudioOptionsOutput : IFrameAnimationAudioOutput
    {
        AudioHandle PlayAnimationAudio(string key, AudioPlayOptions options);
        void StopAnimationAudio(AudioHandle handle);
    }

    /// <summary>An explicitly owned audio scope; collecting an event context does not truncate its sound.</summary>
    public sealed class FrameAnimationAudioScope : IFrameAnimationAudioOptionsOutput, IDisposable
    {
        private readonly List<AudioHandle> handles = new();
        private bool disposed;
        public void PlayAnimationAudio(string key, float volume)
        { var options = AudioPlayOptions.Default; options.Volume = volume; PlayAnimationAudio(key, options); }
        public AudioHandle PlayAnimationAudio(string key, AudioPlayOptions options)
        {
            if (disposed) throw new ObjectDisposedException(nameof(FrameAnimationAudioScope));
            for (int i = handles.Count - 1; i >= 0; i--)
                if (!AudioApi.IsPlaying(handles[i])) handles.RemoveAt(i);
            var handle = AudioApi.Play(key, options);
            if (handle.IsValid) handles.Add(handle);
            return handle;
        }
        public void StopAnimationAudio(AudioHandle handle) { AudioApi.Stop(handle); handles.Remove(handle); }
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
        public float Pitch = 1, PanStereo, ConcurrencyVolumeFalloff;
        public bool Loop;
        public int Priority = 128, MaxConcurrent;
        public string GroupKey = "", ConcurrencyKey = "";
        public enum EField { Key, Volume, Loop, Pitch, PanStereo, Priority, GroupKey, ConcurrencyKey, MaxConcurrent, ConcurrencyVolumeFalloff }
        protected override void RegisterFields()
        {
            RegisterField(EField.Key, Key, (f, c) => Key = ReadString(f, c));
            RegisterField(EField.Volume, Volume, (f, c) => Volume = ReadFloat(f, c));
            RegisterField(EField.Loop, Loop, (f, c) => Loop = ReadBool(f, c));
            RegisterField(EField.Pitch, Pitch, (f, c) => Pitch = ReadFloat(f, c));
            RegisterField(EField.PanStereo, PanStereo, (f, c) => PanStereo = ReadFloat(f, c));
            RegisterField(EField.Priority, Priority, (f, c) => Priority = ReadInt(f, c));
            RegisterField(EField.GroupKey, GroupKey, (f, c) => GroupKey = ReadString(f, c));
            RegisterField(EField.ConcurrencyKey, ConcurrencyKey, (f, c) => ConcurrencyKey = ReadString(f, c));
            RegisterField(EField.MaxConcurrent, MaxConcurrent, (f, c) => MaxConcurrent = ReadInt(f, c));
            RegisterField(EField.ConcurrencyVolumeFalloff, ConcurrencyVolumeFalloff, (f, c) => ConcurrencyVolumeFalloff = ReadFloat(f, c));
        }
        protected override EOnceState OnExecute()
        {
            var context = TaskContext as TaskContextFrameAnimationEvent;
            var options = FrameAnimationAudioOptions.Create(Volume, Pitch, PanStereo, Loop, Priority, GroupKey, ConcurrencyKey, MaxConcurrent, ConcurrencyVolumeFalloff);
            FrameAnimationAudioOptions.Play(context?.AudioOutput, Key, options);
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect()
        { Key = null; Volume = .7f; Pitch = 1; Loop = false; PanStereo = ConcurrencyVolumeFalloff = 0; Priority = 128; MaxConcurrent = 0; GroupKey = ConcurrencyKey = ""; }
    }
}
