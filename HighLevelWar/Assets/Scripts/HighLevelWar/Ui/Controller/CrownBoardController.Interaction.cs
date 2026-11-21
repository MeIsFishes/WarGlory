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
        private readonly List<CrownSkillCsvData> skillBarSkills=new();
        private readonly List<string> activeSkillIds=new();
        private int passiveSkillCount;
        private static readonly KeyCode[] SkillHotkeys={KeyCode.Z,KeyCode.X,KeyCode.C,KeyCode.V,KeyCode.B,KeyCode.N,KeyCode.M};
        private static readonly string[] SkillHotkeyLabels=Array.ConvertAll(SkillHotkeys,key=>key.ToString());
        private readonly Action[] skillHotkeyCallbacks=new Action[SkillHotkeys.Length];
        private bool skillHotkeysRegistered;
        private int skillHotkeyFrame=-1,skillHotkeyIndex=-1;
        private void SetSkillHotkeys(bool registered)
        {
            if(skillHotkeysRegistered==registered)return;
            for(int i=0;i<SkillHotkeys.Length;i++)
            {
                if(registered)
                {
                    int slot=i;
                    skillHotkeyCallbacks[i]??=()=>{skillHotkeyIndex=slot;skillHotkeyFrame=Time.frameCount;};
                    InputApi.RegisterHotkey(skillHotkeyCallbacks[i],InputApi.EHotkeyType.Independent,(int)SkillHotkeys[i]);
                }
                else InputApi.UnregisterHotkey(skillHotkeyCallbacks[i],InputApi.EHotkeyType.Independent,(int)SkillHotkeys[i]);
            }
            skillHotkeysRegistered=registered;skillHotkeyFrame=skillHotkeyIndex=-1;
        }
        private bool HandleSkillHotkey()
        {
            if(skillHotkeyFrame!=Time.frameCount || skillHotkeyIndex<0 || skillHotkeyIndex>=activeSkillIds.Count ||
                selectedUnits.Count!=1 || !m_View.SkillPanel.gameObject.activeInHierarchy || !CanNavigate() || !CanAct() ||
                Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
                Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt))return false;
            var unit=component.State.Units.Find(x=>x.Id==selected);
            string id=activeSkillIds[skillHotkeyIndex];
            if(unit==null || unit.Owner!=component.State.CurrentPlayer || component.UnitQueued(unit.Id) || !unit.Skills.Exists(x=>x.Id==id))return false;
            skillHotkeyFrame=-1;SelectSkill(id);return true;
        }
        private void ReorderSkillBar(CrownUnitState unit)
        {
            skillBarSkills.Clear();activeSkillIds.Clear();passiveSkillCount=0;
            if(unit==null)return;
            foreach(var owned in unit.Skills)skillBarSkills.Add(DataApi.GetData<CrownSkillCsvData>(owned.Id));
            // Stable partition of the UI snapshot; never mutate the authoritative skill list.
            for(int i=0;i<skillBarSkills.Count;i++)
                if(skillBarSkills[i].IsPassive)
                {
                    if(i!=passiveSkillCount){var skill=skillBarSkills[i];skillBarSkills.RemoveAt(i);skillBarSkills.Insert(passiveSkillCount,skill);}
                    passiveSkillCount++;
                }
            for(int i=passiveSkillCount;i<skillBarSkills.Count;i++)activeSkillIds.Add(skillBarSkills[i].Id);
        }
        private readonly List<CrownUnitOrderPlan> orderPlans=new();
        private readonly Dictionary<int,Dictionary<CrownCell,int>> groupReachable=new();
        private readonly HashSet<CrownCell> groupMoveCells=new();
        private readonly HashSet<CrownCell> movePreviewCells=new();
        private static void AddMovePreviewCells(CrownBattleState state,CrownUnitState unit,IEnumerable<CrownCell> anchors,HashSet<CrownCell> output)
        {
            foreach(var anchor in anchors)
            {
                if(anchor.Equals(unit.Cell) || CrownBoardRules.Occupant(state,unit,anchor,false,true)!=null)continue;
                var footprint=CrownBoardRules.Footprint(unit,anchor);
                for(int i=0;i<footprint.Width*footprint.Height;i++)output.Add(footprint.CellAt(i));
            }
        }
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
            if(!m_Destroying)
                foreach(int id in foregroundCandidates)
                {
                    var drawing=UnitDrawing(id);
                    if(drawing!=null)drawing.SetForeground(m_View.UnitLayer,m_View.OverlayLayer,m_View.ForegroundStatus,false);
                }
            unitForeground.Clear();foregroundPriorities.Clear();combatUnits.Clear();
            if(!m_Destroying && spriteViewport!=null)spriteViewport.SetForegroundVisible(false);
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
                AddMovePreviewCells(state,unit,cells.Keys,groupMoveCells);
                CrownAttackRules.Grid(state,unit,cells.Keys,groupAttackScratch);
                foreach(var hint in groupAttackScratch)
                {
                    if(hint.Value.IsHealing)healCells.Add(hint.Key);else attackCells.Add(hint.Key);
                    if(!attackHints.ContainsKey(hint.Key))attackHints.Add(hint.Key,hint.Value);
                }
            }
        }
        private string selectedSkill;
        private int relocationTarget=-1;
        private Vector2 leftPress,rightPress,lastPan;
        private float leftTime,rightTime;
        private bool leftHeld,rightHeld,boxing,rightPanned;
        private bool combatWanted;
        private int combatTarget=-1,combatRevision=-1,combatSelection=-1;
        private string combatSkill;
        private string recruitUnit,recruitSite;
        private int recruitTargetsRevision=-1,recruitTargetsChanged=-1;
        private CrownUnitFootprint recruitFootprint;
        private CrownCell? recruitHover;
        private readonly Dictionary<CrownCell,string> recruitTargets=new();
        private readonly HashSet<CrownCell> recruitSiteCells=new(),recruitAnchors=new();
        private Camera InputCamera {get{var canvas=GetComponentInParent<Canvas>();return canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;}}
        public void BeginRecruitPlacement(string unitId,string buildingId=null)
        {
            var state=component?.State;
            if(string.IsNullOrEmpty(unitId) || state==null || state.Phase!=CrownPhase.Ready || state.Winner!=-2 ||
                component.TurnBannerPending || component.Commands.Count>0 || !CrownObserver.CanControl(state) ||
                CrownUnitBonusRules.Pending(state,state.CurrentPlayer)!=null)return;
            var unit=CrownAttributeRules.ForPlayer(state,state.CurrentPlayer,unitId);
            if(unit==null)return;
            ClearRecruitPlacement();
            recruitUnit=unitId;
            recruitSite=buildingId;
            recruitFootprint=new CrownUnitFootprint(default,unit);
            RefreshRecruitTargets();
            if(recruitTargets.Count==0)
            {
                ClearRecruitPlacement();
                PostBattleMessage(LocApi.GetLocText("CROWN_RECRUIT_NO_PLACEMENT"));
                CrownAudio.Play("Invalid");
                Refresh();
                return;
            }
            UiApi.GetUiController<CrownProductionController>()?.Hide();
            UiApi.GetUiController<CrownUnitOverviewController>()?.Hide();
            CloseHeroMenu();
            ClearSelection();
            selectionPlayer=state.CurrentPlayer;
            selectionTurn=state.Armies[state.CurrentPlayer].Info.OwnTurn;
            pointerPreviewDirty=true;
            Refresh();
        }
        private void ClearRecruitPlacement()
        {
            recruitUnit=recruitSite=null;
            recruitHover=null;
            recruitTargetsRevision=recruitTargetsChanged=-1;
            recruitTargets.Clear();recruitSiteCells.Clear();recruitAnchors.Clear();
        }
        private bool CancelRecruitPlacement()
        {
            if(recruitUnit==null)return false;
            ClearRecruitPlacement();
            leftHeld=rightHeld=false;
            pointerPreviewDirty=true;
            Refresh();
            return true;
        }
        private void RefreshRecruitTargets()
        {
            var state=component.State;
            if(recruitTargetsRevision==state.Revision && recruitTargetsChanged==component.Changed.Value)return;
            recruitTargetsRevision=state.Revision;
            recruitTargetsChanged=component.Changed.Value;
            recruitTargets.Clear();recruitSiteCells.Clear();
            var stats=CrownAttributeRules.ForPlayer(state,state.CurrentPlayer,recruitUnit);
            foreach(var definition in CrownBoardRules.Map(state).Buildings)
            {
                if(recruitSite!=null && definition.Id!=recruitSite)continue;
                var building=CrownBoardRules.Building(state,definition.Id);
                if(building?.Owner!=state.CurrentPlayer ||
                    CrownEconomyRules.RecruitProblems(state,building,stats,choosePlacement:true).Count!=0)continue;
                recruitAnchors.Clear();
                CrownEconomyRules.CollectRecruitPlacements(state,building,definition,stats,recruitAnchors);
                foreach(var anchor in recruitAnchors)recruitTargets.TryAdd(anchor,definition.Id);
                recruitSiteCells.Add(definition.Anchor);
                foreach(var cell in definition.Members)recruitSiteCells.Add(cell);
            }
        }
        private CrownCell RecruitAnchor(Vector2 point,CrownMapDefinition map)
        {
            var anchor=MapPointerCenter(point,map)-recruitFootprint.Center;
            return new CrownCell(Mathf.FloorToInt(anchor.x+.5f),Mathf.FloorToInt(anchor.y+.5f));
        }
        private void ClickRecruitPlacement(Vector2 point,CrownMapDefinition map)
        {
            if(!CanAct() || component.State.Phase!=CrownPhase.Ready || component.Commands.Count>0)return;
            RefreshRecruitTargets();
            var anchor=RecruitAnchor(point,map);
            if(!recruitTargets.TryGetValue(anchor,out var building))return;
            var state=component.State;
            component.Commands.Enqueue(new CrownAction{Kind=CrownActionKind.Recruit,Player=state.CurrentPlayer,Revision=state.Revision,
                Building=building,RecruitId=recruitUnit,Destination=anchor,HasRecruitPlacement=true});
        }
        private bool RenderRecruitHints(CrownMapDefinition map)
        {
            if(recruitUnit==null)return false;
            if(recruitSite!=null && CrownBoardRules.Building(component.State,recruitSite)?.RecruitmentUsedThisTurn==true)
            {
                ClearRecruitPlacement();
                return false;
            }
            if(!CanAct() || component.State.Phase!=CrownPhase.Ready)return true;
            RefreshRecruitTargets();
            foreach(var cell in recruitSiteCells)ExtraHint(map,cell).ShowRecruitTile();
            if(recruitHover.HasValue)
            {
                var anchor=recruitHover.Value;
                var hint=ExtraHint(map,anchor);
                hint.Preview(null,0);
                hint.ShowDestinationFrame(new CrownUnitFootprint(anchor,recruitFootprint.Width,recruitFootprint.Height),
                    invalid:!recruitTargets.ContainsKey(anchor));
            }
            return true;
        }
        private void ResetInteraction()
        {
            ApplySelectionHudColors(HudRelation.Default);
            ClearRecruitPlacement();
            pointerHoverDelay.Reset();pointerMoveGoal=null;pointerPreviewDirty=true;
            ReorderSkillBar(null);skillHotkeyFrame=skillHotkeyIndex=-1;

            component?.State?.AttackPreviewCache?.Select(-1);
            ClearSkillBarPreview();ResetCombatPulse();selectedUnits.Clear();selectedSkill=null;relocationTarget=-1;tossSide=-1;CrownGroupOrderRules.Clear(orderPlans);
            groupReachable.Clear();groupMoveCells.Clear();groupAttackScratch.Clear();ClearUnitForeground();
            leftHeld=rightHeld=boxing=rightPanned=false;combatWanted=false;combatTarget=combatRevision=combatSelection=-1;combatSkill=null;combatExpanded=false;combatLanguage=null;combatViewportHeight=-1;combatHp=combatShield=combatTemporaryShield=-1;
            m_View.SelectionBox.gameObject.SetActive(false);m_View.CombatFade.alpha=0;m_View.SkillPanel.gameObject.SetActive(false);
            RefreshHeroProgression(null);
            ClearHeroFeedback();
            ClearBattleMessages();
        }
        private void PointerDown(PointerEventData data)
        {
            if(!CanNavigate())return;
            if(data.button==PointerEventData.InputButton.Left && recruitUnit==null){leftHeld=true;leftPress=data.position;leftTime=Time.unscaledTime;boxing=false;}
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
                bool clicked=rightHeld && !rightPanned && Time.unscaledTime-rightTime<CrownMapNavigation.HoldSeconds && CanNavigate();
                rightHeld=false;
                rightPanned=false;
                if(!clicked || CancelRecruitPlacement() || !PointerOnMap())return;
                if(CancelSkillSelection())return;
                if(PointerCell(data.position,out var cell))IssueOrder(cell,PointerGoal(data.position,cell));
            }
        }
        private bool PointerCell(Vector2 screen,out CrownCell cell)
        {
            cell=default;if(component?.State==null || !spriteViewport.ScreenToMap(screen,InputCamera,out var local))return false;
            var map=CrownBoardRules.Map(component.State);cell=MapPointerCell(local,map);return map.InBounds(cell);
        }
        private CrownCell MapPointerCell(Vector2 local,CrownMapDefinition map)
        {
            var point=MapPointerCenter(local,map);
            var skill=selectedSkill==null?null:DataApi.GetData<CrownSkillCsvData>(selectedSkill);
            if(relocationTarget>=0 && CrownSkillRelocationRules.Range(skill)>0)
            {
                var target=component.State.Units.Find(x=>x.Id==relocationTarget);
                if(target!=null)
                {
                    var footprint=CrownBoardRules.Footprint(target);
                    return CrownSkillAreaRules.SnapCell(point,footprint.Width,footprint.Height);
                }
            }
            return CrownSkillRules.SnapCastCell(skill,point);
        }
        private Vector2 PointerGoal(Vector2 screen,CrownCell fallback)
        {
            if(!spriteViewport.ScreenToMap(screen,InputCamera,out var local))return new Vector2(fallback.X,fallback.Y);
            var map=CrownBoardRules.Map(component.State);
            return MapPointerCenter(local,map);
        }
        private static Vector2 MapPointerCenter(Vector2 local,CrownMapDefinition map)
            =>new(local.x/48+map.Width*.5f-.5f,map.Height*.5f-local.y/48-.5f);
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
            float alpha=Mathf.MoveTowards(m_View.CombatFade.alpha,combatWanted?1:0,seconds/.1f);m_View.CombatFade.alpha=alpha;
            m_View.CombatPanel.anchoredPosition=new Vector2(-m_View.CombatPanel.rect.width*.5f-24+(1-alpha)*90,Mathf.Min(110,((RectTransform)transform).rect.height*.5f-m_View.CombatPanel.rect.height*.5f-24));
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
        private void IssueOrder(CrownCell cell,Vector2? goalCenter=null)
        {
            if(!CanAct() || selectedUnits.Count==0)return;
            if(selectedSkill!=null && selectedUnits.Count==1)
            {
                var skill=DataApi.GetData<CrownSkillCsvData>(selectedSkill);var unit=component.State.Units.Find(x=>x.Id==selected);
                int relocationRange=CrownSkillRelocationRules.Range(skill);
                if(relocationRange>0 && relocationTarget>=0)
                {
                    var moving=component.State.Units.Find(x=>x.Id==relocationTarget);
                    if(moving==null || moving.Hp<=0)
                    {relocationTarget=-1;ShowSkillProblem(LocApi.GetLocText("CROWN_SKILL_INVALID_TARGET"));Refresh();return;}
                    string problem=CrownSkillRules.Error(component.State,unit,skill,moving,moving.Cell);
                    if(problem!=null){ShowSkillProblem(problem);return;}
                    if(!CrownSkillRelocationRules.IsDestination(component.State,unit,moving,cell,relocationRange))
                    {ShowSkillProblem(LocApi.GetLocText("CROWN_SKILL_RELOCATION_INVALID"));return;}
                    QueueSkill(skill,moving.Id,cell);return;
                }
                if(CrownSkillTossRules.Enabled(skill))
                {
                    int side=CrownSkillTossRules.Side(unit,cell);
                    if(side>=0 && tossSide!=side){tossSide=side;hovered=cell;Refresh();return;}
                }
                var target=CrownBoardRules.UnitAt(component.State,cell);string error=CrownSkillRules.Error(component.State,unit,skill,target,cell);
                if(error!=null){ShowSkillProblem(error);return;}
                if(relocationRange>0)
                {
                    using var landings=CrownSkillRelocationRules.Destinations(component.State,unit,target,relocationRange).GetEnumerator();
                    if(!landings.MoveNext()){ShowSkillProblem(LocApi.GetLocText("CROWN_SKILL_RELOCATION_INVALID"));return;}
                    relocationTarget=target.Id;hovered=null;
                    PostBattleMessage(LocApi.GetLocText("CROWN_SKILL_RELOCATION_CHOOSE"));Refresh();return;
                }
                QueueSkill(skill,target?.Id??-1,cell);return;
            }
            CrownGroupOrderRules.Build(component,selectedUnits,cell,orderPlans,null,goalCenter??new Vector2(cell.X,cell.Y));
            foreach(var plan in orderPlans)
                component.QueueUnitIntent(new CrownAction{Kind=plan.Kind,Player=component.State.CurrentPlayer,Revision=component.State.Revision,Unit=plan.Unit,Target=plan.Target,Destination=plan.Destination,Path=new List<CrownCell>(plan.Path),AttackId=null});
            CrownGroupOrderRules.Clear(orderPlans);hovered=null;Refresh();CrownAudio.Play("Confirm");
        }
        private void SelectSkill(string id)
        {
            if(!CanAct() || selectedUnits.Count!=1)return;
            var skill=DataApi.GetData<CrownSkillCsvData>(id);var unit=component.State.Units.Find(x=>x.Id==selected);
            if(skill==null || skill.IsPassive || unit==null)return;
            if(component.UnitQueued(unit.Id)){ShowSkillProblem(LocApi.GetLocText("CROWN_SKILL_COMMAND_PENDING"));return;}
            string availability=CrownSkillRules.AvailabilityProblem(component.State,unit,skill);
            if(availability!=null){CancelSkillSelection();ShowSkillProblem(availability);return;}
            if(CrownSkillRules.IsInstant(component.State,unit,skill))
            {
                var target=skill.CastMode==ECrownSkillCastMode.Self?unit:null;
                string error=CrownSkillRules.Error(component.State,unit,skill,target,unit.Cell);
                if(error==null)QueueSkill(skill,target?.Id??-1,unit.Cell);
                else{CancelSkillSelection();ShowSkillProblem(error);}
            }
            else{selectedSkill=id;relocationTarget=-1;tossSide=-1;hovered=null;Refresh();}
        }
        private bool CancelSkillSelection()
        {
            if(selectedSkill==null)return false;
            selectedSkill=null;relocationTarget=-1;tossSide=-1;hovered=null;Refresh();
            return true;
        }
        private void QueueSkill(CrownSkillCsvData skill,int target,CrownCell cell)
        {
            component.QueueUnitIntent(new CrownAction{Kind=CrownActionKind.Skill,SkillId=skill.Id,Player=component.State.CurrentPlayer,Revision=component.State.Revision,Unit=selected,Target=target,Destination=cell,SequentialIntent=true});
            tossSide=-1;relocationTarget=-1;
            selectedSkill=null;hovered=null;Refresh();
        }
        private void ShowSkillProblem(string reason)
        {
            component.State.LastMessage=reason;
            PostBattleMessage(reason);
            CrownAudio.Play("Invalid");
        }
        private string SkillStatus(CrownUnitState unit,CrownSkillCsvData skill)
        {
            if(skill.IsPassive)return LocApi.GetLocText("CROWN_SKILL_PASSIVE_STATUS");
            int index=unit.Skills.FindIndex(x=>x.Id==skill.Id);int turns=Math.Max(0,(index<0?0:unit.Skills[index].ReadyOwnTurn)-component.State.Armies[unit.Owner].Info.OwnTurn);
            string status=CrownSkillRules.IsInstant(component.State,unit,skill)?
                LocApi.GetLocText("CROWN_SKILL_INSTANT_STATUS",CrownSkillRules.Cost(unit,skill),turns,LocApi.GetLocText(skill.UsesAttackAction?"CROWN_SKILL_USES_ATTACK":"CROWN_SKILL_FREE_ATTACK")):
                LocApi.GetLocText("CROWN_SKILL_STATUS",CrownSkillRules.Cost(unit,skill),turns,CrownSkillRules.MaximumRange(component.State,unit,skill),LocApi.GetLocText(skill.UsesAttackAction?"CROWN_SKILL_USES_ATTACK":"CROWN_SKILL_FREE_ATTACK"));
            int duration=CrownBuffRules.SkillStatusTurns(component.State,unit,skill.Id);
            if(duration>0)status+="\n"+LocApi.GetLocText("CROWN_SKILL_DURATION",duration);
            return status;
        }
        private void RefreshSkills(CrownUnitState unit)
        {
            RefreshHeroProgression(unit);
            ReorderSkillBar(unit);
            int count=skillBarSkills.Count;
            bool show=unit!=null && selectedUnits.Count==1 && count>0;
            m_View.SkillPanel.gameObject.SetActive(show);m_View.Skills.ModifyCount<CrownSkillItemController>(show?count:0);
            if(!show){ReorderSkillBar(null);m_View.SkillDivider.gameObject.SetActive(false);ClearSkillBarPreview();return;}
            bool divided=passiveSkillCount>0 && activeSkillIds.Count>0;
            LayoutSkillTray(count,divided?passiveSkillCount:0);
            var state=component.State;
            var caster=state.Units.Find(x=>x.Id==unit.Id);
            for(int i=0;i<skillBarSkills.Count;i++)
            {
                var skill=skillBarSkills[i];int activeIndex=i-passiveSkillCount;
                string hotkey=!skill.IsPassive && activeIndex<SkillHotkeyLabels.Length?SkillHotkeyLabels[activeIndex]:null;
                bool unavailable=!skill.IsPassive && CrownSkillRules.AvailabilityProblem(state,caster,skill)!=null;
                m_View.Skills.GetItem<CrownSkillItemController>(i).Bind(skill,i,skill.Id==selectedSkill,SelectSkill,
                    ()=>SkillStatus(caster??unit,skill),unavailable,SkillHover,CrownSkillRules.Cost(unit,skill),unit.UnitId,
                    CrownBuffRules.SkillStatusTurns(component.State,unit,skill.Id),hotkey,divided && !skill.IsPassive?CrownSkillItemView.GroupGap:0);
            }
        }
        private void LayoutSkillTray(int count,int leftCount=0)
        {
            var info=(RectTransform)m_View.UnitPanel.transform;float right=info.anchoredPosition.x+info.rect.width*(1-info.pivot.x);
            var infoSurface=info.GetComponent<UnityEngine.UI.Image>();var traySurface=m_View.SkillPanel.GetComponent<UnityEngine.UI.Image>();
            float infoInset=m_View.PanelVisibleBottomPadding/(infoSurface.pixelsPerUnit*infoSurface.pixelsPerUnitMultiplier);
            float trayInset=m_View.PanelVisibleBottomPadding/(traySurface.pixelsPerUnit*traySurface.pixelsPerUnitMultiplier);
            float bottom=info.anchoredPosition.y-info.rect.height*info.pivot.y+infoInset-trayInset;
            float contentWidth=count*CrownSkillItemView.ButtonSize+Mathf.Max(0,count-1)*CrownSkillItemView.Spacing;
            bool divided=leftCount>0 && leftCount<count;
            if(divided)contentWidth+=CrownSkillItemView.GroupGap;
            m_View.SkillDivider.gameObject.SetActive(divided);
            m_View.SkillDivider.rectTransform.anchoredPosition=new Vector2(leftCount*CrownSkillItemView.Stride-CrownSkillItemView.Spacing*.5f+CrownSkillItemView.GroupGap*.5f,0);
            float inset=CrownSkillItemView.Padding*2;
            float sidebarWidth=m_View.SkillSidebar.rect.width;
            float trayLeft=right-infoInset+8+sidebarWidth-trayInset;
            float width=contentWidth+inset,height=CrownSkillItemView.ButtonSize+inset;
            m_View.SkillPanel.sizeDelta=new Vector2(width,height);
            m_View.SkillPanel.anchoredPosition=new Vector2(trayLeft+width*.5f,bottom+height*m_View.SkillPanel.pivot.y);
            m_View.SkillViewport.sizeDelta=new Vector2(contentWidth,CrownSkillItemView.ButtonSize);
            ((RectTransform)m_View.Skills.transform).sizeDelta=new Vector2(contentWidth,CrownSkillItemView.ButtonSize);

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
            if(!combatWanted){combatTarget=-1;combatExpanded=false;m_View.CombatFade.blocksRaycasts=false;ResetCombatPulse();return;}
            bool expanded=Application.isFocused && (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt));
            string language=LocApi.GetCurrentLanguage();float viewportHeight=((RectTransform)transform).rect.height;
            if(combatTarget==target.Id && combatRevision==s.Revision && combatSelection==selected && combatSkill==selectedSkill && combatExpanded==expanded && combatLanguage==language && combatHp==target.Hp && combatShield==target.Shield && combatTemporaryShield==target.TemporaryShield && combatViewportHeight==viewportHeight)return;
            combatTarget=target.Id;combatRevision=s.Revision;combatSelection=selected;combatSkill=selectedSkill;combatExpanded=expanded;combatLanguage=language;
            combatHp=target.Hp;combatShield=target.Shield;combatTemporaryShield=target.TemporaryShield;combatViewportHeight=viewportHeight;
            CrownAttackProfile? profile=null;
            if(skillPreview)
            {
                // The visible candidate's payload is pure; never resolve a random skill target on hover.
                if(CrownSkillRules.Error(s,unit,skill,target,infoCell.Value)==null)
                    profile=new CrownAttackProfile(CrownBoardRules.UnitData(unit),skill.AttackId);
            }
            else if(CrownBoardRules.AttackPosition(s,unit,target,out var origin,null))
                profile=CrownAttackRules.Available(s,unit,CrownBoardRules.Distance(unit,origin,target),requestedId:null);
            CrownAttackData attackData=null;string extra=null;
            if(profile.HasValue)
            {
                attackData=s.AttackPreviewCache.Get(s,unit,target,profile.Value.Definition.Id);
                if(expanded && skillPreview && !string.IsNullOrEmpty(skill.PreviewTargetTask))
                {
                    var query=CrownSkillRules.PreviewTargets(s,unit,skill,target,infoCell.Value);
                    try{extra=ChainSummary(query);}finally{query.CollectToPool();}
                }
                else if(expanded && skillPreview && !string.IsNullOrEmpty(skill.TargetTask))extra=LocApi.GetLocText("CROWN_SKILL_TARGET_PREVIEW");
            }
            PresentCombatPreview(unit,target,attackData,extra,expanded);
        }
        private CrownCellHintController ExtraHint(CrownMapDefinition map,CrownCell cell,Vector2 offset=default)
        {
            if(hintCount>=m_View.CellHints.ItemWrapper.Count)m_View.CellHints.AddItem<CrownCellHintController>();
            var hint=m_View.CellHints.GetItem<CrownCellHintController>(hintCount++);hint.Bind(MapPoint(cell,map)+offset,false,false,0,Color.white);return hint;
        }
        private void RenderGroupAndSkillHints(CrownMapDefinition map)
        {
            if(RenderRecruitHints(map))return;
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
            bool previewFromIcon=hoveredSkill!=null && skillBarTarget==selected;
            var previewSkill=previewFromIcon?hoveredSkill:selectedSkill;
            if(previewSkill!=null && selectedUnits.Count==1)
            {
                var skill=DataApi.GetData<CrownSkillCsvData>(previewSkill);var unit=component.State.Units.Find(x=>x.Id==selected);
                if(skill==null || unit==null || !CanAct() || unit.Owner!=component.State.CurrentPlayer)return;
                var aim=previewFromIcon?null:hovered;
                if(CrownSkillTossRules.Enabled(skill)){DrawTossHints(unit,aim,map,previewFromIcon);return;}
                int relocationRange=CrownSkillRelocationRules.Range(skill);
                if(!previewFromIcon && relocationRange>0 && relocationTarget>=0)
                {
                    var moving=component.State.Units.Find(x=>x.Id==relocationTarget);
                    var color=new Color(.4f,.85f,1,.5f);
                    foreach(var cell in CrownSkillRelocationRules.Destinations(component.State,unit,moving,relocationRange))
                    {
                        var center=CrownSkillRelocationRules.Destination(moving,cell).Center;
                        ExtraHint(map,cell,new Vector2(center.x-cell.X,cell.Y-center.y)*48).Preview(null,1,0,null,null,color);
                    }
                    if(aim.HasValue && CrownSkillRelocationRules.IsDestination(component.State,unit,moving,aim.Value,relocationRange))
                    {
                        var area=CrownSkillRelocationRules.Destination(moving,aim.Value);
                        for(int i=0;i<area.Width*area.Height;i++)
                            ExtraHint(map,area.CellAt(i)).Preview(null,1,0,null,null,new Color(.4f,.85f,1,.9f));
                    }
                    return;
                }
                var grid=CrownSkillRules.QueryCells(component.State,unit,skill,aim??unit.Cell,aim.HasValue);
                try
                {
                    var color=grid.GridColor;
                    if(skill.CastMode!=ECrownSkillCastMode.Default || grid.TargetType==ECrownSkillTarget.Instant)
                    {
                        foreach(var cell in grid.HintCells)ExtraHint(map,cell).Preview(null,1,0,null,null,color);
                        if(grid.HintCells.Count==0)ExtraHint(map,unit.Cell).Preview(null,1,0,null,null,color);
                        if(skill.DelayedArea!=null)DrawAreaHints(map,unit,skill,unit.Cell);
                        return;
                    }
                    foreach(var cell in grid.Cells)
                    {
                        var center=CrownSkillRules.CastArea(skill,cell).Center;
                        ExtraHint(map,cell,new Vector2(center.x-cell.X,cell.Y-center.y)*48).Preview(null,1,0,null,null,color);
                    }
                    if(aim.HasValue && CrownSkillRules.Error(component.State,unit,skill,CrownBoardRules.UnitAt(component.State,aim.Value),aim.Value)==null)
                        foreach(var cell in grid.HintCells)ExtraHint(map,cell).Preview(null,1,0,null,null,new Color(color.r,color.g,color.b,Mathf.Min(1,color.a*2)));
                    if(aim.HasValue && skill.DelayedArea!=null)DrawAreaHints(map,unit,skill,aim.Value);
                    if(aim.HasValue && !string.IsNullOrEmpty(skill.PreviewTargetTask))
                        DrawChainHints(unit,skill,CrownBoardRules.UnitAt(component.State,aim.Value),aim.Value,map);
                }
                finally{grid.CollectToPool();}
                return;
            }
            if(selectedUnits.Count<2)return;
            foreach(var plan in orderPlans)
            {
                var unit=component.State.Units.Find(x=>x.Id==plan.Unit);
                var centerOffset=UnitPoint(unit,map)-MapPoint(unit.Cell,map);
                for(int n=-1;n<plan.Path.Count;n++)
                {
                    var cell=n<0?plan.Origin:plan.Path[n];var previous=n<=0?plan.Origin:plan.Path[n-1];var next=n+1<plan.Path.Count?plan.Path[n+1]:cell;
                    var hint=ExtraHint(map,cell);hint.PathGeometry(true,n<0?Vector2.zero:new Vector2(previous.X-cell.X,cell.Y-previous.Y),new Vector2(next.X-cell.X,cell.Y-next.Y),n==plan.Path.Count-1,centerOffset);
                    bool end=n>=0 && n==plan.Path.Count-1;
                    hint.Preview(end?Sprite(CrownUnitPortrait.Key(CrownBoardRules.UnitData(unit))):null,0,end?CrownPlayerColors.ForPlayer(component.State,unit.Owner):0,end?unit.UnitId:null,end?CrownBoardRules.UnitData(unit).VisualId:null);
                }
                if(plan.Target>=0 && plan.Kind==CrownActionKind.Attack)
                {var target=component.State.Units.Find(x=>x.Id==plan.Target);if(target!=null && !groupMoveCells.Contains(target.Cell))ExtraHint(map,target.Cell).Preview(null,6,0);}
            }
        }
    }
}
