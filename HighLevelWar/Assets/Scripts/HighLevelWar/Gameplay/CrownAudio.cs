using BbxCommon;
namespace HighLevelWar
{
    public static class CrownAudio
    {
        private sealed class MutedOutput : IFrameAnimationAudioOptionsOutput
        {
            public void PlayAnimationAudio(string key,float volume) { }
            public AudioHandle PlayAnimationAudio(string key,AudioPlayOptions options)=>default;
            public void StopAnimationAudio(AudioHandle handle) { }
        }
        internal static readonly IFrameAnimationAudioOptionsOutput MutedAnimationOutput=new MutedOutput();

        private sealed class CueOutput : IFrameAnimationAudioOptionsOutput
        {
            public void PlayAnimationAudio(string key,float volume)
            {var options=AudioPlayOptions.Default;options.Volume=volume;PlayAnimationAudio(key,options);}
            public AudioHandle PlayAnimationAudio(string key,AudioPlayOptions options)=>PlayAnimationSound(key,options);
            public void StopAnimationAudio(AudioHandle handle)=>AudioApi.Stop(handle);
        }
        private static readonly CueOutput cues=new();
        public static AudioHandle PlayAnimationSound(string key,AudioPlayOptions options)
        {
            options.Volume*=CrownPreferences.Current.Effects;
            return AudioApi.Play(key,options);
        }
        public static void PlayTask(string task,IFrameAnimationAudioOutput output,CrownAnimationData animation=null)
        {
            if(string.IsNullOrWhiteSpace(task))return;
            var context=TaskApi.CreateContext<TaskContextCrownAnimationEvent>();
            try
            {
                context.AudioOutput=output;context.Animation=animation;
                if(TaskApi.RunImmediate(task,context)!=ETaskRunState.Succeeded)
                    throw new System.InvalidOperationException("Sound Task failed: "+task);
            }
            finally{context.CollectToPool();}
        }
        public static void PlayTask(string task)=>PlayTask(task,cues);
        public static void Play(string cue)=>PlayTask("CrownSound"+cue);
        public static void PlayModelDeath(CrownUnitModelCsvData model,IFrameAnimationAudioOutput output)
        {
            if(model==null || model.DeathSoundKeys.Length==0)return;
            var context=TaskApi.CreateContext<TaskContextCrownAnimationEvent>();
            try
            {
                context.AudioOutput=output;context.SetBlackBoardDoubleValue("Audio.Volume",1);
                foreach(string key in model.DeathSoundKeys)
                {
                    context.SetBlackBoardObjectValue("Audio.Key",key);
                    if(TaskApi.RunImmediate("CrownAnimationSound",context)!=ETaskRunState.Succeeded)
                        throw new System.InvalidOperationException("Model death sound Task failed: "+model.Id);
                }
            }
            finally{context.CollectToPool();}
        }
        public static void PlayBattleEvent(string kind,IFrameAnimationAudioOutput output)
        {
            var config=DataApi.GetData<CrownPresentationData>();
            if(config==null)return;
            foreach(var sound in config.BattleSounds)
                if(sound.EventKind==kind){PlayTask(sound.TaskKey,output);return;}
        }
    }
}
