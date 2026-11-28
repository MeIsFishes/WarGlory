using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>One presentation instance owns its sounds independently of pooled view indices and levels.</summary>
    public sealed class CrownAnimationCompanion : PooledObject,IFrameAnimationAudioOptionsOutput
    {
        private readonly List<AudioHandle> handles=new();
        private string taskKey;
        private long interactionToken=long.MinValue;
        private IFrameAnimationAudioOptionsOutput output;
        private bool impactPlayed;
        public bool Matches(CrownAnimationData animation)=>taskKey==animation.CompanionTaskKey;
        public void Initialize(CrownAnimationData animation,IFrameAnimationAudioOptionsOutput audio=null)
        {
            taskKey=animation.CompanionTaskKey;output=audio;
            CrownAudio.PlayTask(taskKey,this,animation);
        }
        public void Interact(CrownAnimationData animation,long token)
        {
            if(interactionToken==token)return;
            interactionToken=token;
            CrownAudio.PlayTask(animation.InteractionTaskKey,this,animation);
        }
        public void Impact(string key,AudioPlayOptions options)
        {
            if(impactPlayed)return;
            impactPlayed=true;
            PlayAnimationAudio(key,options);
        }
        public void PlayAnimationAudio(string key,float volume)
        {var options=AudioPlayOptions.Default;options.Volume=volume;PlayAnimationAudio(key,options);}
        public AudioHandle PlayAnimationAudio(string key,AudioPlayOptions options)
        {
            if(output==null)for(int i=handles.Count-1;i>=0;i--)if(!AudioApi.IsPlaying(handles[i]))handles.RemoveAt(i);
            var handle=output!=null?output.PlayAnimationAudio(key,options):CrownAudio.PlayAnimationSound(key,options);
            if(handle.IsValid)handles.Add(handle);
            return handle;
        }
        public void StopAnimationAudio(AudioHandle handle)
        {if(output!=null)output.StopAnimationAudio(handle);else AudioApi.Stop(handle);handles.Remove(handle);}
        protected override void OnCollect()
        {
            foreach(var handle in handles)if(output!=null)output.StopAnimationAudio(handle);else AudioApi.Stop(handle);
            handles.Clear();output=null;taskKey=null;interactionToken=long.MinValue;impactPlayed=false;
        }
    }
}
