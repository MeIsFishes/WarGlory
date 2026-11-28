using BbxCommon;
using System.Collections.Generic;
using UnityEngine;

namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private int tossSide=-1;
        private bool IsTossSelection=>selectedSkill!=null && CrownSkillTossRules.Enabled(DataApi.GetData<CrownSkillCsvData>(selectedSkill));
        private void DrawTossHints(CrownUnitState unit,CrownCell? aim,CrownMapDefinition map,bool previewFromIcon)
        {
            if(unit==null)return;
            int observer=CrownObserver.Player(component.State);
            var origin=CrownBoardRules.Footprint(unit);
            for(int side=0;side<4;side++)
            {
                if(!previewFromIcon && tossSide>=0 && side!=tossSide)continue;
                var grab=CrownSkillAreaRules.Side(origin,side,2,1);
                for(int i=0;i<grab.Width*grab.Height;i++)if(map.InBounds(grab.CellAt(i)) && CrownBoardRules.CellVisible(component.State,observer,grab.CellAt(i)))
                {
                    PaintTarget(map,grab.CellAt(i),1,new Color(1,.72f,.18f,.45f));
                }
            }
            if(!aim.HasValue || tossSide<0 || CrownSkillTossRules.Side(unit,aim.Value)!=tossSide)return;
            var cell=aim.Value;
            var targets=SimplePool<List<CrownSkillTossRules.Toss>>.Alloc();
            try
            {
                string error=CrownSkillTossRules.Plan(component.State,unit,cell,targets);
                foreach(var toss in targets)
                {
                    var from=CrownBoardRules.Footprint(toss.Unit);
                    var landing=CrownBoardRules.Footprint(toss.Unit,toss.Landing);
                    for(int i=0;i<from.Width*from.Height;i++)
                    {
                        var source=from.CellAt(i);var dest=landing.CellAt(i);
                        if(map.InBounds(source) && CrownBoardRules.CellVisible(component.State,observer,source))
                            PaintTarget(map,source,1,new Color(.85f,.5f,1,.6f));
                        if(map.InBounds(dest) && CrownBoardRules.CellVisible(component.State,observer,dest))
                            PaintTarget(map,dest,error==null?1:6,error==null?new Color(.3f,1,.6f,.6f):new Color(1,.3f,.25f,.6f));
                    }
                }
            }
            finally{targets.Clear();targets.CollectToPool();}
        }
        private void DrawTossBatch(CrownBattleEvent header,CrownMapDefinition map,int observer)
        {
            var actor=component.VisualUnits.Find(u=>u.Id==header.Actor);
            float seconds=component.PresentationTime;
            if(actor!=null && component.VisualVisible[observer].Contains(actor.Id) && UnitDrawing(actor.Id) is { } drawing)
            {
                var clip=component.Animations.Event(component,header.SubjectId,CrownBoardRules.UnitData(actor).VisualId,header);
                if(seconds<clip.Duration)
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
            if(seconds>=header.AreaFlightSeconds)
            {
                DrawSharedDamageBatch(start,end,header.AreaFlightSeconds,observer,map,includeSource:true);
                return;
            }
            var art=DataApi.GetData<CrownPresentationData>();
            for(int i=start;i<end;i++)
            {
                var flight=component.PresentationEvents[i];
                if(!flight.HasDisplacement || flight.Kind!=CrownSkillTossRules.FlightKind)continue;
                var victim=component.VisualUnits.Find(u=>u.Id==flight.Target);
                if(victim==null || !component.VisualVisible[observer].Contains(victim.Id) || !animatedTargets.Add(victim.Id))continue;
                int cursor=-1;
                DrawEventTarget(flight,actor,victim,seconds,header.AreaFlightSeconds,0,art,map,ref cursor);
            }
        }
    }
}
