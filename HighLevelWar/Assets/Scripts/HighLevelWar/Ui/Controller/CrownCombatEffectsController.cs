using System.Collections.Generic;
using BbxCommon;
using UnityEngine;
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
            public int ReactionFrame=-1,ActionSoundFrame=-1,ImpactSoundFrame=-1,OverlaySoundFrame=-1,InteractionOverlayFrame=-1,BackdropFrame=-1,ActionPoseStrike=-1;
            public int FocusedRevision=-1,FocusedEvent=-1;
            public float FocusStartTime;
            public uint SpellReleaseCues;
            public Vector2? FrostGround;
            public readonly int[] ScatterReactionFrames=new int[CrownSettlementAttributeInfo.MaximumAttackCount];
            public readonly bool[] ScatterImpactPlayed=new bool[CrownSettlementAttributeInfo.MaximumAttackCount];
            public readonly List<AudioHandle> ReactionSounds=new(6);
            public readonly Dictionary<int,int> AreaReactionFrames=new();
            public readonly HashSet<(int Target,int Strike,string Task)> ImpactTaskTargets=new();
            public readonly HashSet<int> DeathSoundUnits=new();
            public readonly HashSet<(int Target,int Strike)> ElementalSoundHits=new();
            public void Clear()
            {
                foreach(var sound in ReactionSounds)AudioApi.Stop(sound);ReactionSounds.Clear();
                AreaReactionFrames.Clear();
                DeathSoundUnits.Clear();ElementalSoundHits.Clear();ImpactTaskTargets.Clear();
                SoundedRevision=SoundedEvent=ReactionRevision=ReactionEvent=ReactionFrame=ActionSoundFrame=ImpactSoundFrame=OverlaySoundFrame=InteractionOverlayFrame=BackdropFrame=ActionPoseStrike=FocusedRevision=FocusedEvent=-1;
                FocusStartTime=0;SpellReleaseCues=0;FrostGround=null;System.Array.Clear(ScatterImpactPlayed,0,ScatterImpactPlayed.Length);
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
            foreach(var image in m_View.TetherLinks)image.enabled=false;
        }
        public void DrawTether(CrownProjectileFlight flight,float seconds,Vector2 mapOrigin,Sprite sprite)
        {
            if(!flight.Visible || string.IsNullOrEmpty(flight.TetherKey))return;
            var attachment=(Vector2)(Quaternion.Euler(0,0,flight.RotationAt(seconds))*new Vector3((flight.MirrorSprite?1:-1)*flight.Size*.42f,0));
            var tetherOrigin=flight.TetherOrigin??flight.Start;
            DrawTether(mapOrigin+tetherOrigin*48,mapOrigin+flight.Position*48+attachment,sprite,new Vector2(8,5));
        }
        public void DrawTether(Vector2 origin,Vector2 end,Sprite sprite,Vector2 size)
        {
            var links=m_View.TetherLinks;
            var delta=end-origin;
            int count=Mathf.Min(links.Length,Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/size.x)));
            float angle=Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg;
            for(int i=0;i<count;i++)
            {
                var link=links[i];link.sprite=sprite;link.enabled=true;link.preserveAspect=false;
                link.rectTransform.anchoredPosition=origin+delta*((i+.5f)/count);
                link.rectTransform.sizeDelta=new Vector2(delta.magnitude/count+2,size.y);
                link.rectTransform.localRotation=Quaternion.Euler(0,0,angle);link.color=Color.white;
            }
        }
        protected override void OnUiClose(){Track=null;TrackRevision=-1;Playback.Clear();ClearImages();}
    }
}
