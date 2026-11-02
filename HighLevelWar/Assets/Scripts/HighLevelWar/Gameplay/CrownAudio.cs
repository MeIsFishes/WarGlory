using BbxCommon;
namespace HighLevelWar
{
    public static class CrownAudio
    {
        public const string LightHitKey="Crown_Hit_Light",HeavyHitKey="Crown_Hit_Heavy";
        public static AudioHandle PlayAnimationSound(string key,float volume)
            =>AudioApi.Play(key,AnimationSoundOptions(volume));
        private static AudioPlayOptions AnimationSoundOptions(float volume)
        {
            var options=AudioPlayOptions.Default;
            options.Loop=false;
            options.Volume=CrownPreferences.Current.Effects*volume;
            options.GroupKey="CrownEffects";options.ConcurrencyKey="UnitReaction";
            options.MaxConcurrent=6;options.ConcurrencyVolumeFalloff=.65f;
            return options;
        }
        private static AudioHandle PlayFoley(string key,string group,float volume)
        {
            var options=AudioPlayOptions.Default;options.Volume=CrownPreferences.Current.Effects*volume;
            options.GroupKey="CrownEffects";options.ConcurrencyKey=group;options.MaxConcurrent=2;options.ConcurrencyVolumeFalloff=.5f;
            return AudioApi.Play(key,options);
        }
        public static void Play(string cue)
        {
            string foley=cue switch {"Move"=>"footstep_grass_000","Heavy"=>"impactWood_heavy_000","Magic"=>"impactGlass_heavy_000",_=>null};
            if(foley!=null){PlayFoley(foley,cue,.7f);return;}
            var options=AudioPlayOptions.Default;options.Volume=CrownPreferences.Current.Effects;options.GroupKey="CrownEffects";
            options.ConcurrencyKey=cue;options.MaxConcurrent=3;options.ConcurrencyVolumeFalloff=.2f;
            AudioApi.Play("Crown_Sfx_"+cue,options);
        }
    }
}
