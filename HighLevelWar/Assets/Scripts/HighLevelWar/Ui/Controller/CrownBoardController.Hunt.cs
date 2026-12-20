using System;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private Material huntSurface;
        private enum HuntLayer { Mark, Whistle, Wind, Bite, Dust, Pierce, Heal, Echo, Rush, Pulse }
        private const int HuntFront=CrownSpriteOrder.Foreground+2;

        private void Hunt(ref int count,HuntLayer layer,Vector2 center,Vector2 size,float phase,
            float variant=0,float angle=0,float opacity=1,Sprite frame=null,int order=HuntFront)
        {
            if(huntSurface==null)
                huntSurface=Array.Find(ResourceApi.LoadNativeMaterials("Crown/Art/Effects/Blake"),
                    m=>m.name=="Crown_HuntSurface")??throw new InvalidOperationException("Crown_HuntSurface");
            if(layer!=HuntLayer.Mark)opacity*=Mathf.Lerp(.35f,1,CrownPreferences.Current.Flash);
            AreaItem(count++).Surface(huntSurface,center,size,angle,new Vector4((int)layer,phase,variant,opacity),
                spellFrame:frame,sortOrder:order);
        }

        private void RenderPrey(CrownUnitState unit,CrownUnitController drawing,ref int count)
        {
            if(unit.Hp<=0)return;
            int total=0;
            foreach(var buff in unit.Buffs)if(CrownMarkRules.IsMark(buff))total++;
            if(total==0 || !drawing.DewAnchors(out var head,out _))return;
            int slot=0;
            foreach(var buff in unit.Buffs)
            {
                if(!CrownMarkRules.IsMark(buff))continue;
                var at=head+new Vector2((slot++-(total-1)*.5f)*11,7);
                Hunt(ref count,HuntLayer.Mark,at,Vector2.one*13,0,buff.EffectAmount>0?1:0,order:HuntFront+1);
            }
        }

        private static Vector2 WolfOffset(Vector2 from,float time)
        {
            float t=Mathf.Clamp01(time/CrownCompanionRules.LeapSeconds);
            return from*(1-Mathf.SmoothStep(0,1,t))+Vector2.up*(56*t*(1-t));
        }

        private void DrawReleasedWolf(CrownUnitController wolf,CrownBattleEvent e,CrownMapDefinition map,float seconds)
        {
            var from=MapPoint(e.Spawn.Departure,map)-MapPoint(e.Cell,map);
            wolf.Animate(WolfOffset(from,seconds),1,"",0);
            bool landed=seconds>=CrownCompanionRules.LeapSeconds;
            var clip=DataApi.GetData<CrownAnimationData>(landed?"Werewolf_GreyWolf_Idle":"Werewolf_GreyWolf_Move");
            int index=landed?0:seconds<.065f?1:seconds<.22f?0:seconds<.35f?2:3;
            var frame=clip.Frames[index];
            wolf.Pose(Sprite(frame.SpriteKey),frame,from.x==0?e.Spawn.FacingLeft:from.x>0);
        }

        private void RenderHuntEvent(CrownBattleEvent hit,CrownMapDefinition map,ref int count)
        {
            float time=component.PresentationTime;
            if(hit.Kind==CrownEventKind.Summon && hit.Spawn?.IsCompanionRelease==true)
            {
                var wolf=UnitDrawing(hit.Target);
                if(wolf==null || !wolf.HasDrawnUnit)return;
                float age=time-CrownCompanionRules.LeapSeconds;
                if(age<0 && time>.055f && wolf.SpellBodySurface(out var frame,out var rect,out bool left))
                {
                    var from=MapPoint(hit.Spawn.Departure,map)-MapPoint(hit.Cell,map);
                    for(int i=2;i>=1;i--)
                    {
                        var delta=WolfOffset(from,time-.054f*i)-WolfOffset(from,time);
                        Hunt(ref count,HuntLayer.Echo,rect.center+delta,rect.size/1.6f,0,left?-1:1,
                            opacity:(.56f-.15f*i)*Mathf.Clamp01(-age/.065f),frame:frame,order:CrownSpriteOrder.Ghost);
                    }
                }
                if(age>=0 && age<.22f && wolf.DewAnchors(out _,out var ground))
                    Hunt(ref count,HuntLayer.Dust,ground+Vector2.up*2,new Vector2(58,19),age/.22f);
                return;
            }
            var flags=hit.HitPresentation;
            bool whistle=CrownAttackCsvData.HasCue(hit.AttackId,CrownAttackCsvData.Cue.Whistle),heavy=(flags&CrownHitPresentationOptions.HeavyArrow)!=0;
            bool pounce=(flags&CrownHitPresentationOptions.Pounce)!=0,pack=(flags&CrownHitPresentationOptions.PackHunt)!=0;
            bool fetch=(flags&CrownHitPresentationOptions.Fetch)!=0;
            if(!whistle && !heavy && !pounce && !pack && !fetch)return;
            var target=UnitDrawing(hit.Target);
            var actor=UnitDrawing(hit.Actor);
            if((whistle || heavy) && actor!=null && actor.HasDrawnUnit && component.Projectile.Visible)
            {
                var arrow=component.Projectile;
                float phase=Mathf.Clamp01((time-arrow.ReleaseTime)/Mathf.Max(.001f,arrow.FlightSeconds));
                float length=Mathf.Min(whistle?42:51,(arrow.Position-arrow.Start).magnitude*48+6);
                var tip=MapPoint(new CrownCell(0,0),map)+arrow.Position*48;
                var direction=arrow.Tangent.normalized;
                Hunt(ref count,whistle?HuntLayer.Whistle:HuntLayer.Wind,tip-direction*(length*.5f-5),
                    new Vector2(length,whistle?24:18),phase,angle:arrow.RotationAt(time));
            }
            if(target==null || !target.HasDrawnUnit || !target.DewAnchors(out var head,out var foot))return;
            var chest=Vector2.Lerp(foot,head,.52f);
            if(fetch)
            {
                float progress=time/CrownPresentation.Duration(component,hit);
                Hunt(ref count,HuntLayer.Heal,chest,new Vector2(42,52),progress);
                return;
            }
            float elapsed=time-CrownPresentation.ImpactAt(component,hit);
            if((whistle || pack) && hit.HpAfter>0 && elapsed>=0 && elapsed<.24f)
                Hunt(ref count,HuntLayer.Pulse,head+Vector2.up*7,Vector2.one*28,elapsed/.24f,pack?1:0);
            if(pounce && actor!=null && actor.DewAnchors(out _,out var origin))
            {
                var start=origin+Vector2.up*9;
                var axis=chest-start;
                float angle=Mathf.Atan2(axis.y,axis.x)*Mathf.Rad2Deg;
                float progress=Mathf.Clamp01(time/CrownFollowUpRules.PounceSeconds);
                // Only legacy combined frames need the upper-body mask.
                if(progress>.05f && elapsed<.035f && actor.SpellBodySurface(out var bite,out var bounds,out bool flipped))
                {
                    var echo=bounds.center-axis.normalized*(3+progress*6);
                    float mask=string.IsNullOrEmpty(hit.ActorModuleId)?2:1;
                    Hunt(ref count,HuntLayer.Echo,echo,bounds.size/1.6f,progress,flipped?-mask:mask,
                        opacity:.44f*Mathf.Clamp01(1-elapsed/.035f),frame:bite,order:CrownSpriteOrder.Ghost);
                }
                if(elapsed<.045f)
                    Hunt(ref count,HuntLayer.Rush,Vector2.Lerp(start,chest,progress*.52f),
                        new Vector2(Mathf.Max(1,axis.magnitude*progress),22),progress,angle:angle,
                        opacity:Mathf.Clamp01(1-elapsed/.045f));
                if(elapsed>=-.04f && elapsed<.2f)
                    Hunt(ref count,HuntLayer.Bite,chest,Vector2.one*35,(elapsed+.04f)/.24f,angle:axis.x<0?-12:12);
            }
            if(!heavy || elapsed<.035f || elapsed>=.235f)return;
            for(int i=component.PresentationIndex+1,end=CrownPresentation.AreaBatchEnd(component,hit);i<end;i++)
            {
                var other=component.PresentationEvents[i];
                if((other.HitPresentation&CrownHitPresentationOptions.PierceImpact)==0)continue;
                var victim=UnitDrawing(other.Target);
                if(victim==null || !victim.DewAnchors(out var top,out var bottom))continue;
                var center=(top+bottom)*.5f;
                var line=center-chest;
                Hunt(ref count,HuntLayer.Pierce,center,new Vector2(49,29),(elapsed-.035f)/.2f,
                    angle:Mathf.Atan2(line.y,line.x)*Mathf.Rad2Deg);
            }
        }
    }
}
