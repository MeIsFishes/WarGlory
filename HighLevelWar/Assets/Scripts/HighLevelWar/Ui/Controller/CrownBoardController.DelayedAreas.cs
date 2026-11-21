using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;
namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private readonly Dictionary<(int id,bool burst),CrownAnimationCompanion> areaCompanions=new();
        private readonly HashSet<(int id,bool burst)> seenAreaCompanions=new();
        private void ClearAreaCompanions()
        {
            foreach(var companion in areaCompanions.Values)companion.CollectToPool();
            areaCompanions.Clear();seenAreaCompanions.Clear();
        }
        private void StopAreaCompanion((int id,bool burst) key)
        {
            if(!areaCompanions.TryGetValue(key,out var old))return;
            areaCompanions.Remove(key);old.CollectToPool();
        }
        private void AreaCompanion(CrownDelayedAreaState area,CrownAnimationData animation,bool burst,bool injecting=false)
        {
            if(animation==null || string.IsNullOrWhiteSpace(animation.CompanionTaskKey))return;
            var key=(area.Id,burst);
            // Destruction precedes creation: an explosion must never share its original orb's scope.
            StopAreaCompanion((area.Id,!burst));
            seenAreaCompanions.Add(key);
            if(areaCompanions.TryGetValue(key,out var value) && !value.Matches(animation))
            {StopAreaCompanion(key);value=null;}
            if(value==null)
            {
                if(component.PresentationBlocked)return;
                value=ObjectPool<CrownAnimationCompanion>.Alloc();
                try{value.Initialize(animation);areaCompanions.Add(key,value);}
                catch{value.CollectToPool();throw;}
            }
            if(injecting && !component.PresentationBlocked)value.Interact(animation,((long)component.PresentationRevision<<32)|(uint)component.PresentationIndex);
        }
        private CrownAnimationData AreaAnimation(CrownDelayedAreaState area)
        {
            return CrownDelayedAreaPresentation.Loop(area);
        }
        private void EndAreaCompanions()
        {
            var expired=SimplePool<List<(int id,bool burst)>>.Alloc();expired.Clear();
            try
            {
                foreach(var key in areaCompanions.Keys)if(!seenAreaCompanions.Contains(key))expired.Add(key);
                foreach(var key in expired)StopAreaCompanion(key);
            }
            finally{expired.Clear();expired.CollectToPool();}
        }
        private CrownAreaEffectController AreaItem(int index)
        {
            if(index>=m_View.AreaEffects.ItemWrapper.Count)m_View.AreaEffects.AddItem<CrownAreaEffectController>();
            var item=m_View.AreaEffects.GetItem<CrownAreaEffectController>(index);item.Show();return item;
        }
        private void RenderDelayedAreas()
        {
            if(component?.State==null || component.State.Phase==CrownPhase.Finished){ClearAreaCompanions();return;}
            seenAreaCompanions.Clear();
            var state=component.VisualSnapshot?component.VisualKnowledge.State:component.State;var map=CrownBoardRules.Map(state);
            int observer=CrownObserver.Player(component.State),count=0;
            CrownBattleEvent? current=!component.TurnBannerPending && component.State.Phase==CrownPhase.Presenting && component.PresentationIndex<component.PresentationEvents.Count?component.PresentationEvents[component.PresentationIndex]:null;
            var concurrent=current.HasValue?CrownDelayedAreaPresentation.ConcurrentInjection(component,current.Value):null;
            bool castingInjection=concurrent.HasValue && current.Value.Kind=="技能动画";
            if(castingInjection)current=concurrent;
            foreach(var area in state.DelayedAreas)
                if(CrownBoardRules.CellVisible(state,observer,area.Cell) && !(current.HasValue && current.Value.Area?.Id==area.Id))
                {
                    AreaCompanion(area,AreaAnimation(area),false);
                    AreaItem(count++).Orb(area,MapPoint(area.Cell,map),Time.unscaledTime);
                }
            if(current.HasValue && current.Value.Area!=null)
            {
                var e=current.Value;var area=e.Area;
                bool injecting=e.Kind=="区域注入" && (!concurrent.HasValue || castingInjection);
                float duration=injecting?CrownDelayedAreaPresentation.Injection(area).Duration:CrownPresentation.Duration(component,e);
                float progress=duration>0?Mathf.Clamp01(component.PresentationTime/duration):1;
                if(e.Kind=="区域爆炸")
                {
                    var style=component.Animations.AreaBurst(component,e);
                    float burstTime=component.PresentationTime-CrownDelayedAreaPresentation.CameraSeconds(component);
                    bool visible=e.KnowledgeCaptured?(e.CellMask&(1<<observer))!=0:CrownBoardRules.CellVisible(state,observer,area.Cell);
                    bool ready=component.Animations.PrepareCurrent(component,e);
                    if(visible && (burstTime<0 || !ready))
                    {
                        AreaCompanion(area,AreaAnimation(area),false);
                        AreaItem(count++).Orb(area,MapPoint(area.Cell,map),Time.unscaledTime);
                    }
                    else if(ready && visible && style.Overlay.Sample(burstTime,out _))
                    {
                        AreaCompanion(area,style.Overlay.Animation,true);
                        AreaItem(count++).Burst(style.Overlay,MapPoint(area.Cell,map),burstTime,area);
                    }
                }
                else if(CrownBoardRules.CellVisible(state,observer,area.Cell))
                {
                    bool ready=!injecting || component.Animations.PrepareCurrent(component,component.PresentationEvents[component.PresentationIndex]);
                    AreaCompanion(area,AreaAnimation(area),false,injecting && ready);
                    if(injecting)
                    {
                        // The stream reaches the receiver after its first three of twelve frames.
                        // Keep the captured previous stage until contact, then fade out before fading in.
                        float oldOpacity=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,.625f,progress));
                        float newOpacity=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.625f,1,progress));
                        var position=MapPoint(area.Cell,map);
                        AreaItem(count++).Orb(area,position,component.PresentationTime,opacity:oldOpacity,injections:Math.Max(0,area.Injections-1));
                        AreaItem(count++).Orb(area,position,component.PresentationTime,opacity:newOpacity);
                    }
                    else AreaItem(count++).Orb(area,MapPoint(area.Cell,map),Time.unscaledTime,progress);
                    if(injecting && ready)
                    {
                        var energy=CrownDelayedAreaPresentation.Injection(area);
                        if(energy.Sample(component.PresentationTime,out _))
                            AreaItem(count++).Inject(energy,MapPoint(area.Cell,map),component.PresentationTime);
                    }
                }
            }
            RenderLifeDrainLinks(state,map,observer,ref count);
            for(int i=count;i<m_View.AreaEffects.ItemWrapper.Count;i++)m_View.AreaEffects.GetItem<CrownAreaEffectController>(i).Hide();
            EndAreaCompanions();
        }
        private void RenderLifeDrainLinks(CrownBattleState state,CrownMapDefinition map,int observer,ref int count)
        {
            const string spriteKey="Crown_Morgan_LifeDrain_Link";
            foreach(var caster in state.Units)
            {
                var channel=caster.Channel;
                if(channel?.Kind!=ECrownChannelKind.LifeDrain || caster.Hp<=0 ||
                    !CrownBoardRules.UnitVisible(state,observer,caster))continue;
                var target=state.Units.Find(unit=>unit.Id==channel.TargetUnitId);
                if(target==null || target.Hp<=0 || !CrownBoardRules.UnitVisible(state,observer,target))continue;
                var end=(unitDrawings.TryGetValue(caster.Id,out var casterView)?casterView.DrawPosition:UnitPoint(caster,map))+
                    new Vector2(caster.FacingLeft?-14:14,26);
                var start=(unitDrawings.TryGetValue(target.Id,out var targetView)?targetView.DrawPosition:UnitPoint(target,map))+Vector2.up*15;
                float clock=Time.unscaledTime+caster.Id*.13f;
                AreaItem(count++).Link(spriteKey,start,end,16,new Color(.83f,.68f,1,.86f));
                float pulse=Mathf.Repeat(clock*1.3f,1);
                AreaItem(count++).Link(spriteKey,Vector2.Lerp(start,end,Mathf.Max(0,pulse-.18f)),
                    Vector2.Lerp(start,end,Mathf.Min(1,pulse+.18f)),10,new Color(1,.83f,1,Mathf.Sin(pulse*Mathf.PI)));
            }
        }
        private void DrawAreaHints(CrownMapDefinition map,CrownUnitState unit,CrownSkillCsvData skill,CrownCell cell)
        {
            if(CrownSkillRules.Error(component.State,unit,skill,null,cell)!=null)return;
            var cells=SimplePool<System.Collections.Generic.List<CrownCell>>.Alloc();var old=SimplePool<System.Collections.Generic.HashSet<CrownCell>>.Alloc();cells.Clear();old.Clear();
            try
            {
                var existing=CrownDelayedAreaRules.At(component.State,cell);
                if(existing!=null){CrownDelayedAreaRules.Cells(map,cell,existing.Spec,existing.Injections,cells);old.UnionWith(cells);}
                CrownDelayedAreaRules.Preview(component.State,unit,skill,cell,cells);
                foreach(var target in cells)ExtraHint(map,target).Preview(null,1,0,null,null,old.Contains(target)?new Color(.65f,.3f,.9f,.3f):new Color(.95f,.7f,.25f,.55f));
            }
            finally{cells.Clear();cells.CollectToPool();old.Clear();old.CollectToPool();}
        }
        private void DrawInspectedArea(CrownMapDefinition map)
        {
            var state=component.VisualSnapshot?component.VisualKnowledge.State:component.State;
            var area=infoCell.HasValue?CrownDelayedAreaRules.At(state,infoCell.Value):null;
            if(area==null || !CrownBoardRules.CellVisible(state,CrownObserver.Player(component.State),area.Cell))return;
            var cells=SimplePool<System.Collections.Generic.List<CrownCell>>.Alloc();cells.Clear();
            try{CrownDelayedAreaRules.Cells(map,area.Cell,area.Spec,area.Injections,cells);foreach(var cell in cells)if(CrownBoardRules.CellVisible(state,CrownObserver.Player(component.State),cell))ExtraHint(map,cell).Preview(null,1,0,null,null,new Color(.65f,.3f,.9f,.35f));}
            finally{cells.Clear();cells.CollectToPool();}
        }
    }
}
