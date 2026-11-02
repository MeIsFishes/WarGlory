using BbxCommon;
using Unity.Entities;
namespace HighLevelWar
{
    [DisableAutoCreation]
    public partial class CrownAudioSystem : EcsMixSystemBase
    {
        protected override void OnSystemUpdate()
        {
            var front=GetSingletonRawComponent<CrownFrontEndComponent>();if(front==null)return;
            if(!front.MusicStarted)
            {
                front.MusicStarted=true;front.Music=AudioApi.SetBgm("Crown_Music_Empire",.6f,true);
            }
            AudioApi.SetVolume(front.Music,CrownPreferences.Current.Music);UnityEngine.AudioListener.volume=CrownPreferences.Current.Master;
        }
    }
}
