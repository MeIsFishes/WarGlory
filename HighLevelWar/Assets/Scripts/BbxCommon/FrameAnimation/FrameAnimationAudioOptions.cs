using System;

namespace BbxCommon
{
    public static class FrameAnimationAudioOptions
    {
        public static AudioPlayOptions Create(float volume, float pitch, float pan, bool loop, int priority,
            string group, string concurrency, int maximum, float falloff)
        {
            if (!float.IsFinite(volume) || volume < 0 || volume > 1 || !float.IsFinite(pitch) || pitch <= 0 || pitch > 3 ||
                !float.IsFinite(pan) || pan < -1 || pan > 1 || priority < 0 || priority > 256 || maximum < 0 ||
                !float.IsFinite(falloff) || falloff < 0 || falloff > 1)
                throw new InvalidOperationException("Invalid animation audio options");
            var options = AudioPlayOptions.Default;
            options.Volume = volume; options.Pitch = pitch; options.PanStereo = pan; options.Loop = loop;
            options.Priority = priority; options.GroupKey = group ?? ""; options.ConcurrencyKey = concurrency ?? "";
            options.MaxConcurrent = maximum; options.ConcurrencyVolumeFalloff = falloff;
            return options;
        }
        public static AudioHandle Play(IFrameAnimationAudioOutput output, string key, AudioPlayOptions options)
        {
            if (output == null || string.IsNullOrWhiteSpace(key)) throw new InvalidOperationException("Animation sound requires a key and output scope");
            if (output is IFrameAnimationAudioOptionsOutput full) return full.PlayAnimationAudio(key, options);
            if (options.Loop || options.Pitch != 1 || options.PanStereo != 0 || options.Priority != 128 ||
                !string.IsNullOrEmpty(options.GroupKey) || !string.IsNullOrEmpty(options.ConcurrencyKey) ||
                options.MaxConcurrent != 0 || options.ConcurrencyVolumeFalloff != 0)
                throw new InvalidOperationException("Audio output does not support configured playback options");
            output.PlayAnimationAudio(key, options.Volume); return default;
        }
    }

}
