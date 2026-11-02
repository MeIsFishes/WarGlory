using System.Collections.Generic;
using BbxCommon;
namespace HighLevelWar
{
    public sealed class CrownCombatEffectsController : CrownUiControllerBase<CrownCombatEffectsView>
    {
        public CrownCombatEffectsView Effects=>m_View;
        public CrownPresentationTrack Track;
        public int TrackRevision=-1;
        public readonly Cursor Playback=new();
        public sealed class Cursor
        {
            public int SoundedRevision=-1,SoundedEvent=-1,ReactionRevision=-1,ReactionEvent=-1;
            public int ReactionFrame=-1,ActionSoundFrame=-1,ImpactSoundFrame=-1,OverlaySoundFrame=-1,ActionPoseStrike=-1;
            public int FocusedRevision=-1,FocusedEvent=-1;
            public float FocusStartTime;
            public readonly int[] ScatterReactionFrames=new int[9];
            public readonly bool[] ScatterImpactPlayed=new bool[9];
            public readonly List<AudioHandle> ReactionSounds=new(6);
            public void Clear()
            {
                foreach(var sound in ReactionSounds)AudioApi.Stop(sound);ReactionSounds.Clear();
                SoundedRevision=SoundedEvent=ReactionRevision=ReactionEvent=ReactionFrame=ActionSoundFrame=ImpactSoundFrame=OverlaySoundFrame=ActionPoseStrike=FocusedRevision=FocusedEvent=-1;
                FocusStartTime=0;System.Array.Clear(ScatterImpactPlayed,0,ScatterImpactPlayed.Length);
                for(int i=0;i<ScatterReactionFrames.Length;i++)ScatterReactionFrames[i]=-1;
            }
        }
        public void Bind(CrownPresentationTrack track)
        {if(Track==track && TrackRevision==track.Revision)return;Playback.Clear();Track=track;TrackRevision=track.Revision;}
        public void ClearImages()
        {
            m_View.Projectile.enabled=m_View.MapImpact.enabled=m_View.MapFeedback.enabled=false;
            foreach(var image in m_View.ScatterProjectiles)image.enabled=false;
            foreach(var image in m_View.ScatterImpacts)image.enabled=false;
        }
        protected override void OnUiClose(){Track=null;TrackRevision=-1;Playback.Clear();ClearImages();}
    }
}
