using BbxCommon;
using System.Collections.Generic;
using UnityEngine;

namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private int tossSide=-1;
        private bool IsTossSelection=>selectedSkill!=null && CrownSkillTossRules.Enabled(DataApi.GetData<CrownSkillCsvData>(selectedSkill));
        private void DrawTossHints(CrownUnitState unit,CrownCell? aim,CrownMapDefinition map,bool previewFromIcon,CrownSkillCsvData skill)
        {
            if(unit==null)return;
            int observer=CrownObserver.Player(component.State);
            ColorUtility.TryParseHtmlString(skill.CastCellBlackboard.GetString("GridColor"),out var gridColor);
            var origin=CrownBoardRules.Footprint(unit);
            for(int side=0;side<4;side++)
            {
                if(!previewFromIcon && tossSide>=0 && side!=tossSide)continue;
                var grab=CrownSkillTossRules.Grab(origin,side,skill);
                for(int i=0;i<grab.Width*grab.Height;i++)if(map.InBounds(grab.CellAt(i)))
                {
                    PaintTarget(map,grab.CellAt(i),1,gridColor);
                }
            }
            if(!aim.HasValue || tossSide<0 || CrownSkillTossRules.Side(unit,aim.Value,skill)!=tossSide)return;
            var cell=aim.Value;
            var targets=SimplePool<List<CrownSkillTossRules.Toss>>.Alloc();
            try
            {
                string error=CrownSkillTossRules.PlanProblemKey(component.State,unit,cell,targets,skill);
                foreach(var toss in targets)
                {
                    var from=CrownBoardRules.Footprint(toss.Unit);
                    var landing=CrownBoardRules.Footprint(toss.Unit,toss.Landing);
                    for(int i=0;i<from.Width*from.Height;i++)
                    {
                        var source=from.CellAt(i);var dest=landing.CellAt(i);
                        if(map.InBounds(source))
                            PaintTarget(map,source,1,new Color(.85f,.5f,1,.6f));
                        if(map.InBounds(dest))
                            PaintTarget(map,dest,error==null?1:6,error==null?new Color(.3f,1,.6f,.6f):new Color(1,.3f,.25f,.6f));
                    }
                }
            }
            finally{targets.Clear();targets.CollectToPool();}
        }
        // Keep the replacement sprite on the same arc and presentation clock as a displaced unit.
        private static Vector2 DisplacementPosition(CrownBattleEvent movement,float progress)
        {
            var start=new Vector2(movement.DisplacementOrigin.X,-movement.DisplacementOrigin.Y);
            var end=new Vector2(movement.Cell.X,-movement.Cell.Y);
            return Vector2.Lerp(start,end,progress)*48+Vector2.up*(Mathf.Sin(progress*Mathf.PI)*80);
        }

        private CrownAnimationData TossAction(CrownBattleEvent header,CrownUnitState actor)
            =>component.Animations.Event(component,header.SubjectId,CrownBoardRules.UnitData(actor).VisualId,header);

        private CrownAnimationData LandingDuringHit(CrownBattleEvent header,CrownUnitState target)
        {
            for(int i=component.PresentationIndex+1,end=CrownPresentation.AreaBatchEnd(component,header);i<end;i++)
            {
                var flight=component.PresentationEvents[i];
                if(flight.Target!=target.Id || !flight.HasDisplacement || flight.Kind!=CrownSkillTossRules.FlightKind)continue;
                var actor=component.VisualUnits.Find(u=>u.Id==header.Actor);
                if(actor==null)return null;
                var action=TossAction(header,actor);
                return string.IsNullOrEmpty(action.ActionSettings.ProjectileId)?null:component.Animations.TossLanding(component,flight,target);
            }
            return null;
        }

        private void RenderTossLandingDust(CrownBattleEvent header,ref int count)
        {
            float age=component.PresentationTime-header.AreaFlightSeconds;
            if(age<0 || component.PresentationWasSkipped)return;
            var actor=component.VisualUnits.Find(u=>u.Id==header.Actor);
            if(actor==null || string.IsNullOrEmpty(TossAction(header,actor).ActionSettings.ProjectileId))return;
            for(int i=component.PresentationIndex+1,end=CrownPresentation.AreaBatchEnd(component,header);i<end;i++)
            {
                var flight=component.PresentationEvents[i];
                if(!flight.HasDisplacement || flight.Kind!=CrownSkillTossRules.FlightKind)continue;
                var drawing=UnitDrawing(flight.Target);
                if(drawing==null || !drawing.HasDrawnUnit)continue;
                var passenger=component.VisualUnits.Find(u=>u.Id==flight.Target);
                if(passenger==null)continue;
                var landing=component.Animations.TossLanding(component,flight,passenger);
                if(landing==null || age>=landing.Duration)continue;
                Hunt(ref count,HuntLayer.Dust,drawing.SpellFootPoint()+Vector2.up*5,
                    new Vector2(86,28),age/landing.Duration,variant:1);
            }
        }

        private void DrawLandingPose(int unitId,CrownAnimationData landing,float elapsed)
        {
            if(elapsed<0 || elapsed>=landing.Duration)return;
            var frame=landing.Frames[0];
            UnitDrawing(unitId)?.Pose(Sprite(frame.SpriteKey),frame,CrownPresentation.FacesLeft(component,unitId));
        }

        private void DrawTossBatch(CrownBattleEvent header,CrownMapDefinition map,int observer)
        {
            var actor=component.VisualUnits.Find(u=>u.Id==header.Actor);
            float seconds=component.PresentationTime;
            CrownProjectileCsvData projectile=null;
            if(actor!=null)
            {
                var clip=TossAction(header,actor);
                if(!string.IsNullOrEmpty(clip.ActionSettings.ProjectileId))
                    projectile=CrownProjectileCsvData.Require(clip.ActionSettings.ProjectileId);
                if(seconds<clip.Duration && UnitDrawing(actor.Id) is { } drawing)
                {
                    animatedActor=actor.Id;
                    int index=CrownPresentation.SkillAnimationFrame(clip,seconds);
                    var frame=clip.Frames[index];
                    drawing.Pose(Sprite(frame.SpriteKey),frame,CrownPresentation.FacesLeft(component,actor.Id));
                    RunAnimationEvents(clip,actionSoundFrame,index,false,actor,null,header);
                    actionSoundFrame=index;
                }
            }
            int start=component.PresentationIndex+1,end=CrownPresentation.AreaBatchEnd(component,header);
            float landed=seconds-header.AreaFlightSeconds;
            if(landed>=0)
            {
                DrawSharedDamageBatch(start,end,header.AreaFlightSeconds,observer,map,includeSource:true);
                if(projectile==null)return;
            }
            var art=DataApi.GetData<CrownPresentationData>();
            int spriteIndex=0;
            for(int i=start;i<end;i++)
            {
                var flight=component.PresentationEvents[i];
                if(!flight.HasDisplacement || flight.Kind!=CrownSkillTossRules.FlightKind)continue;
                var victim=component.VisualUnits.Find(u=>u.Id==flight.Target);
                if(victim==null)continue;
                if(landed>=0)
                {
                    var landing=component.Animations.TossLanding(component,flight,victim);
                    if(landing==null || landed>=landing.Duration)continue;
                    // Contact belongs to the passenger even when damage already owns its pose.
                    if(!component.PresentationBlocked && !component.PresentationWasSkipped &&
                        CombatCursor.ImpactTaskTargets.Add((victim.Id,flight.StrikeIndex,landing.Id)))
                        RunAnimationEvents(landing,-1,0,false,victim,actor,flight);
                    if(animatedTargets.Add(victim.Id))
                        DrawLandingPose(victim.Id,landing,landed);
                    continue;
                }
                if(!animatedTargets.Add(victim.Id))continue;
                if(projectile!=null && UnitDrawing(victim.Id) is { } body)
                {
                    // The normal per-sample reset restores the body before impact, skip or interruption.
                    body.Animate(Vector2.zero,0,"",0);
                    var image=spriteIndex==0?CombatProjectile:CombatScatterProjectiles[spriteIndex-1];
                    spriteIndex++;
                    bool left=flight.Cell.X<flight.DisplacementOrigin.X;
                    var position=DisplacementPosition(flight,Mathf.Clamp01(seconds/header.AreaFlightSeconds));
                    var tint=CrownBoardRules.UnitData(victim).Model?.TossTint??Color.white;
                    BindProjectileSprite(image,projectile.SpriteKey);
                    PlaceFlyingSprite(image,projectile.Size,MapPoint(default,map)+position,
                        left,seconds*projectile.SpinSpeed*(left?1:-1),tint);
                    continue;
                }
                int cursor=-1;
                DrawEventTarget(flight,actor,victim,seconds,header.AreaFlightSeconds,0,art,map,ref cursor);
            }
        }
    }
}
