using System;
using System.Collections.Generic;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private readonly List<int> selectedUnits=new();
        private readonly List<CrownUnitOrderPlan> orderPlans=new();
        private readonly Dictionary<int,Dictionary<CrownCell,int>> groupReachable=new();
        private readonly HashSet<CrownCell> groupMoveCells=new();
        private readonly Dictionary<CrownCell,CrownAttackCsvData> groupAttackScratch=new();
        [Flags] private enum UnitForegroundReason { None=0,Movement=1,Action=2,Reaction=4,Selected=8,Hovered=16 }
        private readonly Dictionary<int,UnitForegroundReason> unitForeground=new();
        private bool combatForeground;
        private static int ForegroundPriority(UnitForegroundReason reasons,bool combat)
        {
            if(combat && (reasons&UnitForegroundReason.Action)!=0)return 5;
            if(combat && (reasons&UnitForegroundReason.Reaction)!=0)return 4;
            return (reasons&UnitForegroundReason.Hovered)!=0?3:(reasons&UnitForegroundReason.Selected)!=0?2:reasons!=0?1:0;
        }
        private readonly HashSet<int> foregroundCandidates=new();
        private readonly HashSet<int> combatUnits=new(),combatCandidates=new();
        private readonly HashSet<int> foregroundReactions=new();
        private int foregroundActor=-1,foregroundTarget=-1;
        private bool foregroundSampled,foregroundCombat;
        private readonly Dictionary<int,int> foregroundPriorities=new();
        private void SetUnitForeground(int id,UnitForegroundReason reasons)
        {
            unitForeground.TryGetValue(id,out var previous);
            int priority=ForegroundPriority(reasons,combatForeground);
            if(previous==reasons && foregroundPriorities.TryGetValue(id,out int oldPriority) && oldPriority==priority)return;
            if(reasons==UnitForegroundReason.None){unitForeground.Remove(id);foregroundPriorities.Remove(id);}
            else {unitForeground[id]=reasons;foregroundPriorities[id]=priority;}
            UnitDrawing(id)?.SetForeground(m_View.UnitLayer,m_View.OverlayLayer,m_View.ForegroundStatus,reasons!=0,priority);
            spriteViewport.SetForegroundVisible(unitForeground.Count>0);
        }
        private void SetUnitForegroundReason(int id,UnitForegroundReason mask,bool active)
        {
            if(id<0)return;unitForeground.TryGetValue(id,out var reasons);
            SetUnitForeground(id,active?reasons|mask:reasons&~mask);
        }
        // Invoked by UI/model refresh callbacks; only previous/current foreground participants are examined.
        private void RefreshUnitForeground()
        {
            if(component?.State==null)return;
            var state=component.State;var hover=infoCell.HasValue?CrownBoardRules.UnitAt(state,infoCell.Value):null;
            if(hover!=null && !CrownBoardRules.UnitVisible(state,CrownObserver.Player(state),hover))hover=null;
            foregroundCandidates.Clear();foreach(int id in unitForeground.Keys)foregroundCandidates.Add(id);
            foreach(int id in selectedUnits)foregroundCandidates.Add(id);
            foreach(var move in component.Movements)foregroundCandidates.Add(move.Action.Unit);
            if(hover!=null)foregroundCandidates.Add(hover.Id);
            foreach(int id in foregroundCandidates)
            {
                unitForeground.TryGetValue(id,out var reasons);
                reasons&=UnitForegroundReason.Action|UnitForegroundReason.Reaction;
                if(component.MovementFor(id)!=null)reasons|=UnitForegroundReason.Movement;
                if(selectedUnits.Contains(id))reasons|=UnitForegroundReason.Selected;
                if(hover?.Id==id)reasons|=UnitForegroundReason.Hovered;
                SetUnitForeground(id,reasons);
            }
        }
        // The presentation sampler supplies its small participant set; requests change only at its boundaries.
        private void RefreshCombatForeground()
        {
            if(foregroundSampled && foregroundActor==animatedActor && foregroundTarget==animatedTarget &&
                foregroundCombat==combatForeground && foregroundReactions.SetEquals(animatedTargets))return;
            foregroundSampled=true;foregroundActor=animatedActor;foregroundTarget=animatedTarget;foregroundCombat=combatForeground;
            foregroundReactions.Clear();foreach(int id in animatedTargets)foregroundReactions.Add(id);
            combatCandidates.Clear();foreach(int id in combatUnits)combatCandidates.Add(id);
            if(animatedActor>=0)combatCandidates.Add(animatedActor);
            if(animatedTarget>=0)combatCandidates.Add(animatedTarget);
            foreach(int id in animatedTargets)combatCandidates.Add(id);
            combatUnits.Clear();
            foreach(int id in combatCandidates)
            {
                unitForeground.TryGetValue(id,out var reasons);
                reasons&=~(UnitForegroundReason.Action|UnitForegroundReason.Reaction);
                if(id==animatedActor)reasons|=UnitForegroundReason.Action;
                if(id==animatedTarget || animatedTargets.Contains(id))reasons|=UnitForegroundReason.Reaction;
                if((reasons&(UnitForegroundReason.Action|UnitForegroundReason.Reaction))!=0)combatUnits.Add(id);
                SetUnitForeground(id,reasons);
            }
        }
        private void ClearUnitForeground()
        {
            foregroundCandidates.Clear();foreach(int id in unitForeground.Keys)foregroundCandidates.Add(id);
            foreach(int id in foregroundCandidates)UnitDrawing(id)?.SetForeground(m_View.UnitLayer,m_View.OverlayLayer,m_View.ForegroundStatus,false);
            unitForeground.Clear();foregroundPriorities.Clear();combatUnits.Clear();
            spriteViewport?.SetForegroundVisible(false);
            foregroundSampled=false;foregroundReactions.Clear();
        }
        private void BuildGroupPreviewCells()
        {
            groupMoveCells.Clear();
            if(selectedUnits.Count<2 || selectedSkill!=null || !CanAct() || pending.HasValue)return;
            var state=component.State;
            foreach(int id in selectedUnits)
            {
                var unit=state.Units.Find(x=>x.Id==id);
                if(unit==null || unit.Owner!=state.CurrentPlayer || unit.Acted || component.UnitQueued(id))continue;
                if(!groupReachable.TryGetValue(id,out var cells))
                {cells=CrownBoardRules.Reachable(state,unit,out _);groupReachable[id]=cells;}
                foreach(var cell in cells.Keys)
                    if(!cell.Equals(unit.Cell) && CrownBoardRules.Occupant(state,unit,cell,false,true)==null)groupMoveCells.Add(cell);
                CrownAttackRules.Grid(state,unit,cells.Keys,groupAttackScratch);
                foreach(var hint in groupAttackScratch)
                {
                    if(hint.Value.IsHealing)healCells.Add(hint.Key);else attackCells.Add(hint.Key);
                    if(!attackHints.ContainsKey(hint.Key))attackHints.Add(hint.Key,hint.Value);
                }
            }
        }
        private string selectedSkill;
        private Vector2 leftPress,rightPress,lastPan;
        private float leftTime,rightTime;
        private bool leftHeld,rightHeld,boxing,rightPanned;
        private bool combatWanted;
        private int combatTarget=-1,combatRevision=-1,combatSelection=-1;
        private string combatSkill;
        private Camera InputCamera {get{var canvas=GetComponentInParent<Canvas>();return canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;}}
        private void ResetInteraction()
        {
            pointerHoverDelay.Reset();pointerPreviewDirty=true;
            chainConfirmationStamp=null;
            component?.State?.AttackPreviewCache?.Select(-1);
            ClearSkillBarPreview();ResetCombatPulse();selectedUnits.Clear();selectedSkill=null;tossSide=-1;CrownGroupOrderRules.Clear(orderPlans);
            groupReachable.Clear();groupMoveCells.Clear();groupAttackScratch.Clear();ClearUnitForeground();
            leftHeld=rightHeld=boxing=rightPanned=false;combatWanted=false;combatTarget=combatRevision=combatSelection=-1;combatSkill=null;
            m_View.SelectionBox.gameObject.SetActive(false);m_View.CombatFade.alpha=0;m_View.SkillPanel.gameObject.SetActive(false);
            RefreshHeroProgression(null);
            ClearHeroFeedback();
        }
        private void PointerDown(PointerEventData data)
        {
            if(!CanNavigate())return;
            if(data.button==PointerEventData.InputButton.Left){leftHeld=true;leftPress=data.position;leftTime=Time.unscaledTime;boxing=false;}
            if(data.button==PointerEventData.InputButton.Right){rightHeld=true;rightPress=lastPan=data.position;rightTime=Time.unscaledTime;rightPanned=false;}
        }
        private void PointerUp(PointerEventData data)
        {
            if(data.button==PointerEventData.InputButton.Left)
            {
                leftHeld=false;
                if(boxing){FinishBox(data.position);data.eligibleForClick=false;draggedFrame=Time.frameCount;boxing=false;}
                m_View.SelectionBox.gameObject.SetActive(false);
            }
            if(data.button==PointerEventData.InputButton.Right)
            {
                rightHeld=false;
                if(selectedSkill==null && !rightPanned && Time.unscaledTime-rightTime<CrownMapNavigation.HoldSeconds && CanNavigate() && PointerOnMap() && PointerCell(data.position,out var cell))
                    IssueOrder(cell);
                rightPanned=false;
            }
        }
        private bool PointerCell(Vector2 screen,out CrownCell cell)
        {
            cell=default;if(component?.State==null || !spriteViewport.ScreenToMap(screen,InputCamera,out var local))return false;
            var map=CrownBoardRules.Map(component.State);cell=new CrownCell(Mathf.FloorToInt(local.x/48+map.Width*.5f),Mathf.FloorToInt(map.Height*.5f-local.y/48));return map.InBounds(cell);
        }
        private bool PointerOnMap()
        {
            if(EventSystem.current==null)return false;
            pointerData??=new PointerEventData(EventSystem.current);pointerData.position=Input.mousePosition;pointerHits.Clear();EventSystem.current.RaycastAll(pointerData,pointerHits);
            return pointerHits.Count>0 && pointerHits[0].gameObject.transform.IsChildOf(m_View.MapViewport);
        }
        private void UpdateInteraction(float seconds)
        {
            if(!CanNavigate()){leftHeld=rightHeld=boxing=false;m_View.SelectionBox.gameObject.SetActive(false);combatWanted=false;}
            else
            {
                if(leftHeld && Input.GetMouseButton(0) && Time.unscaledTime-leftTime>=CrownMapNavigation.HoldSeconds)
                {
                    boxing=true;RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,leftPress,InputCamera,out var a);
                    RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,Input.mousePosition,InputCamera,out var b);
                    m_View.SelectionBox.anchoredPosition=(a+b)*.5f;m_View.SelectionBox.sizeDelta=new Vector2(Mathf.Abs(b.x-a.x),Mathf.Abs(b.y-a.y));m_View.SelectionBox.gameObject.SetActive(true);
                }
                if(rightHeld && Input.GetMouseButton(1) && Time.unscaledTime-rightTime>=CrownMapNavigation.HoldSeconds)
                {
                    rightPanned=true;var current=(Vector2)Input.mousePosition;var canvas=GetComponentInParent<Canvas>();spriteViewport.Pan+=(current-lastPan)/canvas.scaleFactor;lastPan=current;ClampMap();
                }
                // The outer display edge remains navigable over ordinary HUD, including the top bar.
                // CanNavigate still blocks modal UI/text input; active mouse gestures suspend it.
                if(!leftHeld && !rightHeld && !Input.GetMouseButton(0) && !Input.GetMouseButton(1) && !Input.GetMouseButton(2))
                {
                    var direction=CrownMapNavigation.ScreenEdgeDirection();
                    if(direction!=Vector2.zero)
                    {
                        var before=spriteViewport.Pan;
                        spriteViewport.Pan+=direction*CrownPreferences.Current.PanSpeed*seconds;ClampMap();
                        CrownCursor.ReportEdgePan(spriteViewport.Pan-before);
                    }
                }
            }
            float alpha=Mathf.MoveTowards(m_View.CombatFade.alpha,combatWanted?1:0,seconds/.18f);m_View.CombatFade.alpha=alpha;
            m_View.CombatPanel.anchoredPosition=new Vector2(-234+(1-alpha)*90,Mathf.Min(110,((RectTransform)transform).rect.height*.5f-m_View.CombatPanel.rect.height*.5f-24));
        }
        private void FinishBox(Vector2 end)
        {
            if(!CanAct())return;ClearSelection();var s=component.State;
            var rect=Rect.MinMaxRect(Mathf.Min(leftPress.x,end.x),Mathf.Min(leftPress.y,end.y),Mathf.Max(leftPress.x,end.x),Mathf.Max(leftPress.y,end.y));
            foreach(var unit in s.Units)
            {
                if(unit.Hp<=0 || unit.Owner!=s.CurrentPlayer || !CrownBoardRules.UnitVisible(s,s.CurrentPlayer,unit))continue;
                var screen=spriteViewport.MapToScreen(MapPoint(unit.Cell,CrownBoardRules.Map(s)));
                if(rect.Contains(screen))selectedUnits.Add(unit.Id);
            }
            selectedUnits.Sort();selected=selectedUnits.Count>0?selectedUnits[0]:-1;
            if(selected>=0)destination=s.Units.Find(x=>x.Id==selected).Cell;
            pointerSuppressed=false;Refresh();
        }
        private void IssueOrder(CrownCell cell)
        {
            if(!CanAct() || selectedUnits.Count==0)return;
            if(selectedSkill!=null && selectedUnits.Count==1)
            {
                var skill=DataApi.GetData<CrownSkillCsvData>(selectedSkill);var unit=component.State.Units.Find(x=>x.Id==selected);
                if(CrownSkillTossRules.Enabled(skill))
                {
                    int side=CrownSkillTossRules.Side(unit,cell);
                    if(side>=0 && tossSide!=side){tossSide=side;hovered=cell;Refresh();return;}
                }
                var target=CrownBoardRules.UnitAt(component.State,cell);string error=CrownSkillRules.Error(component.State,unit,skill,target,cell);
                if(error!=null){ShowSkillProblem(error);return;}
                QueueSkill(skill,target?.Id??-1,cell);return;
            }
            CrownGroupOrderRules.Build(component,selectedUnits,cell,orderPlans,null);
            foreach(var plan in orderPlans)
                component.QueueUnitIntent(new CrownAction{Kind=plan.Kind,Player=component.State.CurrentPlayer,Revision=component.State.Revision,Unit=plan.Unit,Target=plan.Target,Destination=plan.Destination,Path=new List<CrownCell>(plan.Path),AttackId=null});
            CrownGroupOrderRules.Clear(orderPlans);hovered=null;Refresh();CrownAudio.Play("Confirm");
        }
        private void SelectSkill(string id)
        {
            tossSide=-1;
            if(!CanAct() || selectedUnits.Count!=1)return;
            var skill=DataApi.GetData<CrownSkillCsvData>(id);var unit=component.State.Units.Find(x=>x.Id==selected);
            if(skill==null || skill.IsPassive || unit==null || component.UnitQueued(unit.Id))return;
            selectedSkill=id;
            string availability=CrownSkillRules.AvailabilityProblem(component.State,unit,skill);
            if(availability!=null){hovered=null;Refresh();ShowSkillProblem(availability);return;}
            if(CrownSkillRules.IsInstant(component.State,unit,skill))
            {
                string error=CrownSkillRules.Error(component.State,unit,skill,null,unit.Cell);
                if(error==null)QueueSkill(skill,-1,unit.Cell);else ShowSkillProblem(error);
            }
            else{hovered=null;Refresh();}
        }
        private void QueueSkill(CrownSkillCsvData skill,int target,CrownCell cell)
        {
            if(CrownSkillTossRules.Enabled(skill))
            {
                pending=new CrownAction{Kind=CrownActionKind.Skill,SkillId=skill.Id,Player=component.State.CurrentPlayer,Revision=component.State.Revision,Unit=selected,Target=target,Destination=cell};
                hovered=cell;Refresh();ShowTossConfirmation();return;
            }
            if(skill.DelayedArea!=null)
            {
                pending=new CrownAction{Kind=CrownActionKind.Skill,SkillId=skill.Id,Player=component.State.CurrentPlayer,Revision=component.State.Revision,Unit=selected,Target=-1,Destination=cell};
                hovered=cell;Refresh();ShowAreaConfirmation(false);return;
            }
            if(!string.IsNullOrEmpty(skill.PreviewTargetTask))
            {
                pending=new CrownAction{Kind=CrownActionKind.Skill,SkillId=skill.Id,Player=component.State.CurrentPlayer,
                    Revision=component.State.Revision,Unit=selected,Target=target,Destination=cell};
                hovered=cell;Refresh();ShowChainConfirmation(false);return;
            }
            component.QueueUnitIntent(new CrownAction{Kind=CrownActionKind.Skill,SkillId=skill.Id,Player=component.State.CurrentPlayer,Revision=component.State.Revision,Unit=selected,Target=target,Destination=cell,SequentialIntent=true});
            selectedSkill=null;hovered=null;Refresh();
        }
        private void ShowSkillProblem(string reason)
        {
            component.State.LastMessage=reason;m_PendingHeroFeedback=reason;
            UpdateHeroFeedback(0);CrownAudio.Play("Invalid");
        }
        private string SkillStatus(CrownUnitState unit,CrownSkillCsvData skill)
        {
            if(skill.IsPassive)return LocApi.GetLocText("CROWN_SKILL_PASSIVE_STATUS");
            int index=unit.Skills.FindIndex(x=>x.Id==skill.Id);int turns=Math.Max(0,(index<0?0:unit.Skills[index].ReadyOwnTurn)-component.State.Armies[unit.Owner].Info.OwnTurn);
            string status=CrownSkillRules.IsInstant(component.State,unit,skill)?
                LocApi.GetLocText("CROWN_SKILL_INSTANT_STATUS",CrownSkillRules.Cost(unit,skill),turns,LocApi.GetLocText(skill.UsesAttackAction?"CROWN_SKILL_USES_ATTACK":"CROWN_SKILL_FREE_ATTACK")):
                LocApi.GetLocText("CROWN_SKILL_STATUS",CrownSkillRules.Cost(unit,skill),turns,CrownSkillRules.MaximumRange(component.State,unit,skill),LocApi.GetLocText(skill.UsesAttackAction?"CROWN_SKILL_USES_ATTACK":"CROWN_SKILL_FREE_ATTACK"));
            string problem=CrownSkillRules.AvailabilityProblem(component.State,unit,skill);
            int duration=CrownBuffRules.SkillStatusTurns(component.State,unit,skill.Id);
            if(duration>0)status+="\n"+LocApi.GetLocText("CROWN_SKILL_DURATION",duration);
            return problem==null?status:status+"\n"+problem;
        }
        private void RefreshSkills(CrownUnitState unit)
        {
            RefreshHeroProgression(unit);
            bool arrears=unit?.Buffs.Exists(b=>b.Kind==CrownBuffKind.Arrears)==true;
            bool frozen=CrownBuffRules.IsFrozen(unit);
            int count=unit==null?0:unit.Skills.Count+(arrears?1:0)+(frozen?1:0);
            bool show=unit!=null && selectedUnits.Count==1 && count>0;
            m_View.SkillPanel.gameObject.SetActive(show);m_View.Skills.ModifyCount<CrownSkillItemController>(show?count:0);
            if(!show){ClearSkillBarPreview();return;}
            LayoutSkillTray(count);
            for(int i=0;i<unit.Skills.Count;i++)
            {var skill=DataApi.GetData<CrownSkillCsvData>(unit.Skills[i].Id);m_View.Skills.GetItem<CrownSkillItemController>(i).Bind(skill,i,skill.Id==selectedSkill,SelectSkill,()=>SkillStatus(unit,skill),unit.Sp,SkillHover,CrownSkillRules.Cost(unit,skill),unit.UnitId,CrownBuffRules.SkillStatusTurns(component.State,unit,skill.Id));}
            int statusIndex=unit.Skills.Count;
            if(arrears){m_View.Skills.GetItem<CrownSkillItemController>(statusIndex).BindStatus("Crown_Skill_Arrears",
                LocApi.GetLocText("CROWN_UPKEEP_ARREARS"),LocApi.GetLocText("CROWN_UPKEEP_ARREARS_DESC",DataApi.GetData<CrownUnitCsvData>(unit.UnitId).GoldUpkeep),statusIndex);statusIndex++;}
            if(frozen)m_View.Skills.GetItem<CrownSkillItemController>(statusIndex).BindStatus("Crown_Status_Frozen",LocApi.GetLocText("CROWN_STATUS_FROZEN"),LocApi.GetLocText("CROWN_STATUS_FROZEN_DESC"),statusIndex);
        }
        private void LayoutSkillTray(int count)
        {
            var info=(RectTransform)m_View.UnitPanel.transform;float right=info.anchoredPosition.x+info.rect.width*(1-info.pivot.x);
            var infoSurface=info.GetComponent<UnityEngine.UI.Image>();var traySurface=m_View.SkillPanel.GetComponent<UnityEngine.UI.Image>();
            float infoInset=m_View.PanelVisibleBottomPadding/(infoSurface.pixelsPerUnit*infoSurface.pixelsPerUnitMultiplier);
            float trayInset=m_View.PanelVisibleBottomPadding/(traySurface.pixelsPerUnit*traySurface.pixelsPerUnitMultiplier);
            float bottom=info.anchoredPosition.y-info.rect.height*info.pivot.y+infoInset-trayInset;
            float contentWidth=count*CrownSkillItemView.ButtonSize+Mathf.Max(0,count-1)*CrownSkillItemView.Spacing;
            float inset=CrownSkillItemView.Padding*2;
            float sidebarWidth=m_View.SkillSidebar.rect.width;
            float trayLeft=right-infoInset+8+sidebarWidth-trayInset;
            float endWidth=m_View.EndTurn.gameObject.activeSelf?((RectTransform)m_View.EndTurn.transform).rect.width+16:0;
            float available=Mathf.Max(CrownSkillItemView.ButtonSize+inset,((RectTransform)transform).rect.width-trayLeft-24-endWidth);
            float width=Mathf.Min(contentWidth+inset,available),height=CrownSkillItemView.ButtonSize+inset;
            bool resized=!Mathf.Approximately(m_View.SkillScroll.content.rect.width,contentWidth) || !Mathf.Approximately(m_View.SkillPanel.rect.width,width);
            m_View.SkillPanel.sizeDelta=new Vector2(width,height);
            m_View.SkillPanel.anchoredPosition=new Vector2(trayLeft+width*.5f,bottom+height*m_View.SkillPanel.pivot.y);
            m_View.SkillScroll.viewport.sizeDelta=new Vector2(width-inset,CrownSkillItemView.ButtonSize);
            m_View.SkillScroll.content.sizeDelta=new Vector2(contentWidth,CrownSkillItemView.ButtonSize);
            if(resized)m_View.SkillScroll.horizontalNormalizedPosition=0;

        }
        private void RefreshCombatHover()
        {
            var s=component?.State;var unit=s?.Units.Find(x=>x.Id==selected);var target=infoCell.HasValue?CrownBoardRules.UnitAt(s,infoCell.Value):null;
            if(s!=null)
            {
                s.AttackPreviewCache??=ObjectPool<CrownAttackDataCache>.Alloc();
                s.AttackPreviewCache.Select(selectedUnits.Count==1 && unit!=null?unit.Id:-1);
            }
            var skill=selectedSkill==null?null:DataApi.GetData<CrownSkillCsvData>(selectedSkill);
            bool skillPreview=skill!=null && skill.SkillType!=ECrownSkillType.Other;
            combatWanted=s!=null && (selectedSkill==null || skillPreview) && selectedUnits.Count==1 && unit!=null && target!=null && (target!=unit || skillPreview && skill.SkillType==ECrownSkillType.Heal) && component.UiBlockers==0 && s.Phase==CrownPhase.Ready && CrownBoardRules.UnitVisible(s,CrownObserver.Player(s),target);
            if(!combatWanted){combatTarget=-1;ResetCombatPulse();return;}
            if(combatTarget==target.Id && combatRevision==s.Revision && combatSelection==selected && combatSkill==selectedSkill)return;
            combatTarget=target.Id;combatRevision=s.Revision;combatSelection=selected;combatSkill=selectedSkill;
            m_View.CombatTitle.text=LocApi.GetLocText("CROWN_COMBAT_TARGET",CrownBoardRules.UnitData(target).DisplayName);
            string text;CrownCombatPreviewDisplay display=default;
            CrownAttackProfile? profile=null;
            if(skillPreview)
            {
                // Do not run a random target task while hovering. Show this visible candidate's attack payload.
                if(CrownSkillRules.Error(s,unit,skill,target,infoCell.Value)==null)
                    profile=new CrownAttackProfile(CrownBoardRules.UnitData(unit),skill.AttackId);
            }
            else if(CrownBoardRules.AttackPosition(s,unit,target,out var origin,null))
                profile=CrownAttackRules.Available(s,unit,CrownBoardRules.Distance(unit,origin,target),requestedId:null);
            if(profile.HasValue)
            {
                var attackData=s.AttackPreviewCache.Get(s,unit,target,profile.Value.Definition.Id);
                display=CrownCombatPreviewDisplay.Build(attackData,target);text=display.Text;
                if(skillPreview && !string.IsNullOrEmpty(skill.PreviewTargetTask))
                {
                    var query=CrownSkillRules.PreviewTargets(s,unit,skill,target,infoCell.Value);
                    try{text+="\n\n"+ChainSummary(query);}finally{query.CollectToPool();}
                }
                else if(skillPreview && !string.IsNullOrEmpty(skill.TargetTask))text+="\n\n"+LocApi.GetLocText("CROWN_SKILL_TARGET_PREVIEW");
            }
            else text=LocApi.GetLocText("CROWN_COMBAT_UNAVAILABLE");
            ResetCombatPulse();
            if(profile.HasValue && !profile.Value.Definition.IsHealing)PreviewAttackBars(target,display);
            SetCombatVital(0,target.Hp,display.HpMinimum,display.HpMaximum,display.MinimumLethal,display.MaximumLethal);
            SetCombatVital(1,target.Shield,display.ShieldMinimum,display.ShieldMaximum,false,false);
            m_View.CombatDetails.text=text;
            m_View.CombatDetails.enableAutoSizing=false;m_View.CombatDetails.fontSize=23;
            float desired=m_View.CombatDetails.GetPreferredValues(text,354,0).y+90;
            float panelHeight=Mathf.Clamp(desired+126,450,Mathf.Max(450,((RectTransform)transform).rect.height-180));
            m_View.CombatPanel.sizeDelta=new Vector2(420,panelHeight);
            m_View.CombatTitle.rectTransform.anchoredPosition=new Vector2(0,panelHeight*.5f-46);
            float bodyHeight=panelHeight-120;m_View.CombatScroll.viewport.sizeDelta=new Vector2(354,bodyHeight);
            float contentHeight=Mathf.Max(bodyHeight,desired);
            m_View.CombatDetails.rectTransform.sizeDelta=new Vector2(354,contentHeight-82);m_View.CombatScroll.content.sizeDelta=new Vector2(354,contentHeight);m_View.CombatScroll.verticalNormalizedPosition=1;
        }

        private CrownCellHintController ExtraHint(CrownMapDefinition map,CrownCell cell)
        {
            if(hintCount>=m_View.CellHints.ItemWrapper.Count)m_View.CellHints.AddItem<CrownCellHintController>();
            var hint=m_View.CellHints.GetItem<CrownCellHintController>(hintCount++);hint.Bind(MapPoint(cell,map),false,false,0,Color.white);return hint;
        }
        private void RenderGroupAndSkillHints(CrownMapDefinition map)
        {
            DrawInspectedArea(map);
            var production=UiApi.GetUiController<CrownProductionController>();
            if(production.TryRitualFootprint(out var birth))
                for(int i=0;i<birth.Width*birth.Height;i++)
                    ExtraHint(map,birth.CellAt(i)).Preview(null,1,0,null,null,new Color(.4f,.85f,1f,.5f));
            if(selectedUnits.Count==1)
            {
                var state=component.State;var caster=state.Units.Find(x=>x.Id==selected);
                if(caster?.Channel?.Kind==ECrownChannelKind.Prayer && CrownBoardRules.UnitVisible(state,CrownObserver.Player(state),caster))
                {
                    var target=state.Units.Find(x=>x.Id==caster.Channel.TargetUnitId);
                    var color=new Color(1,.88f,.43f,.35f);
                    var origin=CrownBoardRules.Footprint(caster);
                    int range=CrownChannelRules.PrayerRange(caster,caster.Channel.AttackId);
                    for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
                    {var cell=new CrownCell(x,y);if(origin.DistanceTo(cell)<=range && CrownBoardRules.CellVisible(state,CrownObserver.Player(state),cell))ExtraHint(map,cell).Preview(null,1,0,null,null,color);}
                    if(target!=null && CrownBoardRules.UnitVisible(state,CrownObserver.Player(state),target))
                    {
                        var anchor=target.Cell;var hint=ExtraHint(map,anchor);hint.Preview(null,1,0,null,null,color);
                        if(caster!=target)
                        {
                            var from=new Vector2(caster.Cell.X-anchor.X,anchor.Y-caster.Cell.Y)*48;
                            var footprint=CrownBoardRules.Footprint(target);
                            hint.ChainGeometry(from,new Vector2((footprint.Width-1)*24,(footprint.Height-1)*24),1,new Color(1,.88f,.43f));
                        }
                    }
                }
            }
            if(IsAreaPending)
            {var a=pending.Value;DrawAreaHints(map,component.State.Units.Find(x=>x.Id==a.Unit),DataApi.GetData<CrownSkillCsvData>(a.SkillId),a.Destination);return;}
            if(IsTossPending)
            {var a=pending.Value;DrawTossHints(component.State.Units.Find(x=>x.Id==a.Unit),a.Destination,map);return;}
            if(IsChainPending)
            {
                var action=pending.Value;var state=component.State;
                var target=state.Units.Find(x=>x.Id==action.Target);
                DrawChainHints(state.Units.Find(x=>x.Id==action.Unit),DataApi.GetData<CrownSkillCsvData>(action.SkillId),
                    target,target==null?action.Destination:target.Cell,map);return;
            }
            if(selectedSkill!=null && selectedUnits.Count==1)
            {
                var skill=DataApi.GetData<CrownSkillCsvData>(selectedSkill);var unit=component.State.Units.Find(x=>x.Id==selected);
                if(skill==null || unit==null)return;
                if(CrownSkillTossRules.Enabled(skill)){DrawTossHints(unit,hovered??unit.Cell,map);return;}
                var grid=CrownSkillRules.QueryCells(component.State,unit,skill,hovered??unit.Cell);
                try
                {
                    if(grid.TargetType==ECrownSkillTarget.Instant)return;
                    var color=grid.GridColor;
                    foreach(var cell in grid.Cells)ExtraHint(map,cell).Preview(null,1,0,null,null,color);
                    if(hovered.HasValue && CrownSkillRules.Error(component.State,unit,skill,CrownBoardRules.UnitAt(component.State,hovered.Value),hovered.Value)==null)
                        foreach(var cell in grid.HintCells)ExtraHint(map,cell).Preview(null,1,0,null,null,new Color(color.r,color.g,color.b,Mathf.Min(1,color.a*2)));
                    if(hovered.HasValue && skill.DelayedArea!=null)DrawAreaHints(map,unit,skill,hovered.Value);
                    if(hovered.HasValue && !string.IsNullOrEmpty(skill.PreviewTargetTask))
                        DrawChainHints(unit,skill,CrownBoardRules.UnitAt(component.State,hovered.Value),hovered.Value,map);
                }
                finally{grid.CollectToPool();}
                return;
            }
            if(selectedUnits.Count<2)return;
            foreach(var plan in orderPlans)
            {
                for(int n=-1;n<plan.Path.Count;n++)
                {
                    var cell=n<0?plan.Origin:plan.Path[n];var previous=n<=0?plan.Origin:plan.Path[n-1];var next=n+1<plan.Path.Count?plan.Path[n+1]:cell;
                    var hint=ExtraHint(map,cell);hint.PathGeometry(true,n<0?Vector2.zero:new Vector2(previous.X-cell.X,cell.Y-previous.Y),new Vector2(next.X-cell.X,cell.Y-next.Y),n==plan.Path.Count-1);
                    var unit=component.State.Units.Find(x=>x.Id==plan.Unit);bool end=n>=0 && n==plan.Path.Count-1;
                    hint.Preview(end?Sprite(CrownUnitPortrait.Key(CrownBoardRules.UnitData(unit))):null,0,end?CrownPlayerColors.ForPlayer(component.State,unit.Owner):0,end?unit.UnitId:null,end?CrownBoardRules.UnitData(unit).VisualId:null);
                }
                if(plan.Target>=0 && plan.Kind==CrownActionKind.Attack)
                {var target=component.State.Units.Find(x=>x.Id==plan.Target);if(target!=null && !groupMoveCells.Contains(target.Cell))ExtraHint(map,target.Cell).Preview(null,6,0);}
            }
        }
    }
}

