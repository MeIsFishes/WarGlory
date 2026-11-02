using System;
using BbxCommon;
using UnityEngine;
namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private string m_AreaConfirmationStamp;
        private bool IsAreaPending=>pending.HasValue && pending.Value.Kind==CrownActionKind.Skill && DataApi.GetData<CrownSkillCsvData>(pending.Value.SkillId)?.DelayedArea!=null;
        private CrownAreaEffectController AreaItem(int index)
        {
            if(index>=m_View.AreaEffects.ItemWrapper.Count)m_View.AreaEffects.AddItem<CrownAreaEffectController>();
            var item=m_View.AreaEffects.GetItem<CrownAreaEffectController>(index);item.Show();return item;
        }
        private void RenderDelayedAreas()
        {
            if(component?.State==null)return;
            var state=component.VisualSnapshot?component.VisualKnowledge.State:component.State;var map=CrownBoardRules.Map(state);
            int observer=CrownObserver.Player(component.State),count=0;
            CrownBattleEvent? current=component.State.Phase==CrownPhase.Presenting && component.PresentationIndex<component.PresentationEvents.Count?component.PresentationEvents[component.PresentationIndex]:null;
            foreach(var area in state.DelayedAreas)
                if(CrownBoardRules.CellVisible(state,observer,area.Cell) && !(current?.Kind=="区域爆炸" && current.Value.Area?.Id==area.Id))
                    AreaItem(count++).Orb(area,MapPoint(area.Cell,map),Time.unscaledTime);
            if(current.HasValue && current.Value.Area!=null)
            {
                var e=current.Value;var area=e.Area;float progress=Mathf.Clamp01(component.PresentationTime/(e.Kind=="区域爆炸"?1.15f:.65f));
                if(e.Kind=="区域爆炸")
                {
                    foreach(var drop in e.AreaDrops)
                        if(CrownBoardRules.CellVisible(state,observer,drop.Cell))AreaItem(count++).Drop(area.Spec.DropKey,MapPoint(area.Cell,map),MapPoint(drop.Cell,map),(drop.KnownMask&(1<<observer))!=0?drop.Kind:0,progress);
                }
                else if(CrownBoardRules.CellVisible(state,observer,area.Cell))
                {
                    // Replace the old strength during injection, without drawing a duplicate orb.
                    int index=-1;for(int i=0;i<state.DelayedAreas.Count;i++)if(state.DelayedAreas[i].Id==area.Id)index=i;
                    if(index<0)AreaItem(count++).Orb(area,MapPoint(area.Cell,map),Time.unscaledTime,progress);
                    else
                    {
                        for(int i=0;i<count;i++){var item=m_View.AreaEffects.GetItem<CrownAreaEffectController>(i);if(Vector2.Distance(((RectTransform)item.transform).anchoredPosition,MapPoint(area.Cell,map))<.1f){item.Orb(area,MapPoint(area.Cell,map),Time.unscaledTime);break;}}
                    }
                    if(e.Kind=="区域注入")AreaItem(count++).Charge(area,MapPoint(new CrownCell(Mathf.RoundToInt(e.EffectOrigin.x),Mathf.RoundToInt(-e.EffectOrigin.y)),map),MapPoint(area.Cell,map),progress);
                }
            }
            for(int i=count;i<m_View.AreaEffects.ItemWrapper.Count;i++)m_View.AreaEffects.GetItem<CrownAreaEffectController>(i).Hide();
        }
        private string AreaStamp(CrownAction action,CrownUnitState unit)
        {
            var area=CrownDelayedAreaRules.At(component.State,action.Destination);
            return component.State.Revision+":"+action.Destination+":"+(area==null?"new":area.Id+":"+area.Injections+":"+area.ReadyOwnTurn)+":"+(unit==null?"missing":unit.Sp+":"+unit.Acted+":"+unit.Cell);
        }
        private void ShowAreaConfirmation(bool changed)
        {
            var action=pending.Value;var state=component.State;var unit=state.Units.Find(x=>x.Id==action.Unit);var skill=DataApi.GetData<CrownSkillCsvData>(action.SkillId);
            action.Revision=state.Revision;pending=action;
            string error=CrownSkillRules.Error(state,unit,skill,null,action.Destination);
            m_AreaConfirmationStamp=AreaStamp(action,unit);
            string text=(changed?LocApi.GetLocText("CROWN_AREA_CHANGED")+"\n":"")+(error??CrownDelayedAreaRules.PreviewSummary(state,skill,action.Destination));
            hovered=action.Destination;ShowConfirmation(text,action.Destination.X<CrownBoardRules.Map(state).Width*.5f?450:-450);m_View.Confirm.interactable=error==null;
        }
        private bool ConfirmArea()
        {
            var action=pending.Value;var unit=component.State.Units.Find(x=>x.Id==action.Unit);var skill=DataApi.GetData<CrownSkillCsvData>(action.SkillId);
            if(AreaStamp(action,unit)!=m_AreaConfirmationStamp || CrownSkillRules.Error(component.State,unit,skill,null,action.Destination)!=null)
            {ShowAreaConfirmation(true);return false;}
            return true;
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
