using System.Collections.Generic;
using Action = System.Action;
using System.Text;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.EventSystems;
namespace HighLevelWar
{
    public sealed partial class CrownBoardController : CrownDropdownControllerBase<CrownBoardView>, IFrameAnimationAudioOptionsOutput
    {
        private static readonly Unity.Profiling.ProfilerMarker refreshAnimationMarker=new("HighLevelWar.Board.RefreshAnimation");
        private static readonly Unity.Profiling.ProfilerMarker attackPoseMarker=new("HighLevelWar.Animation.ApplyActionPose");
        private static readonly Unity.Profiling.ProfilerMarker frameEventsMarker=new("HighLevelWar.Animation.FrameEvents");
        private static readonly Unity.Profiling.ProfilerMarker reactionBeginMarker=new("HighLevelWar.Animation.BeginReaction");
        private static readonly Unity.Profiling.ProfilerMarker combatEffectsMarker=new("HighLevelWar.Animation.CombatEffects");
        private static readonly Unity.Profiling.ProfilerMarker boardUpdateMarker=new("HighLevelWar.Board.Update");
        private static readonly Unity.Profiling.ProfilerMarker unitDrawingsMarker=new("HighLevelWar.Board.UnitDrawings");
        private static readonly Unity.Profiling.ProfilerMarker battleAnimationMarker=new("HighLevelWar.Board.BattleAnimation");
        private static readonly Unity.Profiling.ProfilerMarker cellInfoMarker=new("HighLevelWar.UI.CellInfo");
        private static readonly Unity.Profiling.ProfilerMarker hudLayoutMarker=new("HighLevelWar.UI.HudLayout");
        public const float UnitInfoWidth=760;
        public const float UnitInfoHeight=380;
        public const float UnitInfoBottomMargin=12;
        public const float UnitTitleLeft=32;
        private const float HeroUnitTitleLeft=88;
        private CrownBattleComponent component;
        private CrownBattleSpriteViewport spriteViewport;
        private bool finalMapBorrowed;
        private Vector2 finalMapPosition;
        private float finalMapZoom;
        private Vector2 focusStart,focusEnd;
        private Material terrainSurface;
        private Material rockSurface;
        private Material headquartersRoadMaterial;
        public float ResourceBarHeight=>m_View.ResourcePanel.rect.height;
        internal RectTransform ResourceBar=>m_View.ResourcePanel;
        internal Vector3 UnitInfoVisibleTop
        {
            get
            {
                var panel=(RectTransform)m_View.UnitPanel.transform;
                return panel.TransformPoint(new Vector2(panel.rect.center.x,panel.rect.yMax-PanelFrameInset(panel)));
            }
        }
        internal float PanelFrameInset(RectTransform panel)=>PanelFrameInset(m_View,panel);
        private const float PanelLeftInsetRatio=75f/80f;
        internal const float DropdownFramePixelsPerUnitMultiplier=12f;

        private static float PanelFrameInset(CrownBoardView view,RectTransform panel)
        {
            var image=panel.GetComponent<UnityEngine.UI.Image>();
            return view.PanelVisibleBottomPadding/(image.pixelsPerUnit*image.pixelsPerUnitMultiplier);
        }
        private static float VisibleDropdownLeft(CrownBoardView view,RectTransform panel)
        {
            var image=panel.GetComponent<UnityEngine.UI.Image>();
            return DropdownLeftMargin+view.PanelVisibleBottomPadding*PanelLeftInsetRatio/
                (image.pixelsPerUnit*DropdownFramePixelsPerUnitMultiplier);
        }
        internal float DropdownPanelLeft(RectTransform panel,float scale)=>
            VisibleDropdownLeft(m_View,panel)-PanelFrameInset(panel)*PanelLeftInsetRatio*scale;

        public static Vector2 UnitInfoPosition(CrownBoardView view,float scale=1)
        {
            var panel=(RectTransform)view.UnitPanel.transform;
            float inset=PanelFrameInset(view,panel);
            return new Vector2(VisibleDropdownLeft(view,panel)+(panel.rect.width*.5f-inset*PanelLeftInsetRatio)*scale,
                UnitInfoBottomMargin+(panel.rect.height*.5f-inset)*scale);
        }
        private ListenableItemListener unitChanged,changed,resourcePreviewChanged,resourceChanged,resourceObserverChanged,recruitmentCommitted,presentationCompleting,captureFlagLanded;
        private CrownArmyState resourceArmy;
        private readonly Dictionary<int,CrownUnitController> unitDrawings=new();
        private readonly List<CrownUnitController> activeStatusBars=new();
        internal void SetStatusBarsActive(CrownUnitController drawing,bool active)
        {
            if(active)activeStatusBars.Add(drawing);
            else activeStatusBars.Remove(drawing);
        }
        private readonly Dictionary<int,CrownUnitState> drawnUnits=new();
        private readonly HashSet<int> wantedUnits=new();
        private bool staticDepthDirty=true,settlementPresentationDirty=true;
        private bool pointerPreviewDirty=true;
        private UiHoverDelay<CrownCell> pointerHoverDelay;
        private Vector3 pointerPreviewPosition;
        private Matrix4x4 pointerPreviewMatrix;
        private bool pointerPreviewNavigate,pointerPreviewPressed;
        private int pointerPreviewWidth,pointerPreviewHeight;
        private int hintCount;
        private readonly CrownRangeSpriteLayer rangeSprites=new();
        private CrownUnitController UnitDrawing(int id)=>unitDrawings.TryGetValue(id,out var drawing)?drawing:null;
        private CrownUnitController UnitDrawingAt(CrownCell cell)
        {
            var map=CrownBoardRules.Map(component.State);
            if(!map.InBounds(cell) || cellOccupants==null)return null;
            var unit=cellOccupants[cell.Y*map.Width+cell.X];return unit==null?null:UnitDrawing(unit.Id);
        }
        private CrownUnitState[] cellOccupants;
        private (CrownBattleState state,CrownMapDefinition map,int revision,int change,int units,int observer) displayedWorld;
        private int unitChangeVersion;
        private readonly List<int> occupiedIndices=new(),hintIndices=new();
        private bool[] hintScheduled;
        private readonly HashSet<CrownCell> selectionFootprint=new();
        private readonly Dictionary<int,int> directTargetStyles=new();
        private static readonly Unity.Profiling.ProfilerMarker refreshMarker=new("HighLevelWar.Board.Refresh");
        private readonly List<VillageDrawing> villageDrawings=new();
        private struct VillageDrawing { public CrownVillageController Controller;public int DrawOrder,BuildingIndex;public string TemplateId; }
        private readonly FrameAnimationViewResources animationImages=new();
        private readonly CrownUnitPortrait.Detail detailPortrait=new();
        private Dictionary<CrownCell,int> reachable=new();
        private int selected=-1,revision=-1,cameraObserver=-1;
        private int selectionPlayer=-1,selectionTurn=-1;
        private CrownCell destination,inspected;
        private CrownAction? pending;
        private bool resultShown;
        private int threatMode;
        private readonly HashSet<CrownCell> threats=new();
        private int animatedActor=-1,animatedTarget=-1;
        private readonly HashSet<int> animatedTargets=new();
        private CrownSpriteVisual CombatProjectile=>activeCombatEffects!=null?activeCombatEffects.Effects.Projectile:m_View.Projectile;
        private CrownSpriteVisual CombatMapImpact=>activeCombatEffects!=null?activeCombatEffects.Effects.MapImpact:m_View.MapImpact;
        private TMPro.TextMeshProUGUI CombatMapFeedback=>activeCombatEffects!=null?activeCombatEffects.Effects.MapFeedback:m_View.MapFeedback;
        private CrownSpriteVisual[] CombatScatterProjectiles=>activeCombatEffects!=null?activeCombatEffects.Effects.ScatterProjectiles:m_View.ScatterProjectiles;
        private CrownSpriteVisual[] CombatScatterImpacts=>activeCombatEffects!=null?activeCombatEffects.Effects.ScatterImpacts:m_View.ScatterImpacts;
        private CrownCombatEffectsController activeCombatEffects;
        private readonly CrownCombatEffectsController.Cursor defaultCombatCursor=new();
        private CrownCombatEffectsController.Cursor CombatCursor=>activeCombatEffects?.Playback??defaultCombatCursor;
        private int[] scatterReactionFrames=>CombatCursor.ScatterReactionFrames;
        private bool[] scatterImpactPlayed=>CombatCursor.ScatterImpactPlayed;
        private List<AudioHandle> reactionSounds=>CombatCursor.ReactionSounds;
        private CrownBattleComponent projectileEventSource;
        private int soundedRevision {get=>CombatCursor.SoundedRevision;set=>CombatCursor.SoundedRevision=value;}
        private int soundedEvent {get=>CombatCursor.SoundedEvent;set=>CombatCursor.SoundedEvent=value;}
        private int reactionRevision {get=>CombatCursor.ReactionRevision;set=>CombatCursor.ReactionRevision=value;}
        private int reactionEvent {get=>CombatCursor.ReactionEvent;set=>CombatCursor.ReactionEvent=value;}
        private int reactionFrame {get=>CombatCursor.ReactionFrame;set=>CombatCursor.ReactionFrame=value;}
        private int actionSoundFrame {get=>CombatCursor.ActionSoundFrame;set=>CombatCursor.ActionSoundFrame=value;}
        private int impactSoundFrame {get=>CombatCursor.ImpactSoundFrame;set=>CombatCursor.ImpactSoundFrame=value;}
        private int overlaySoundFrame {get=>CombatCursor.OverlaySoundFrame;set=>CombatCursor.OverlaySoundFrame=value;}
        private int actionPoseStrike {get=>CombatCursor.ActionPoseStrike;set=>CombatCursor.ActionPoseStrike=value;}
        private sealed class ScopedAudioOutput : IFrameAnimationAudioOptionsOutput
        {
            private readonly List<AudioHandle> handles=new(4);
            public void PlayAnimationAudio(string key,float volume)
            {var options=AudioPlayOptions.Default;options.Volume=volume;PlayAnimationAudio(key,options);}
            public AudioHandle PlayAnimationAudio(string key,AudioPlayOptions options)
            {
                Prune(false);
                var handle=CrownAudio.PlayAnimationSound(key,options);
                if(handle.IsValid)handles.Add(handle);
                return handle;
            }
            public void StopAnimationAudio(AudioHandle handle){AudioApi.Stop(handle);handles.Remove(handle);}
            public void Prune(bool stop)
            {
                for(int i=handles.Count-1;i>=0;i--)
                    if(stop || !AudioApi.IsPlaying(handles[i]))
                    {if(stop)AudioApi.Stop(handles[i]);handles.RemoveAt(i);}
            }
        }
        private readonly ScopedAudioOutput constructionAudio=new(),impactAudio=new();
        private sealed class ConstructionEventCursor
        {
            public CrownAnimationData Animation;
            public int Frame=-1;
            public void Reset(){Animation=null;Frame=-1;}
        }
        private readonly ConstructionEventCursor headquartersEvents=new(),smokeEvents=new(),malletEvents=new(),fireworksEvents=new();
        private int constructionRevision=-1,constructionEvent=-1;
        private int[] shieldReadyTurns=new int[2];
        private int focusedRevision {get=>CombatCursor.FocusedRevision;set=>CombatCursor.FocusedRevision=value;}
        private int focusedEvent {get=>CombatCursor.FocusedEvent;set=>CombatCursor.FocusedEvent=value;}
        private float focusStartTime {get=>CombatCursor.FocusStartTime;set=>CombatCursor.FocusStartTime=value;}
        private float hudScale=-1,hudWidth=-1,hudHeight=-1;
        private readonly Vector3[] framingCorners=new Vector3[4];
        private List<Rect> framingRegions=new(64),framingScratch=new(64);
        private bool reframeSelection;
        private CrownCell? hovered;
        private int hoverTarget=-1;
        private readonly HashSet<CrownCell> attackCells=new();
        private readonly HashSet<CrownCell> healCells=new();
        private readonly Dictionary<CrownCell,CrownAttackCsvData> attackHints=new();
        private readonly List<RaycastResult> pointerHits=new();
        private PointerEventData pointerData;
        private int draggedFrame=-10;
        private bool pointerSuppressed;
        private string villageActionId;
        private int villageActionFrame;

        public string SelectedBuilding {get;private set;}
        private CrownCell? infoCell;
        public CrownCell InspectedCell=>inspected;
        protected override void InitListeners()
        {
            unitChanged=ModelWrapper.CreateVariableDirtyListener<CrownUnitChange>(EControllerLifeCycle.Show,OnUnitChanged);
            changed=ModelWrapper.CreateVariableDirtyListener<int>(EControllerLifeCycle.Show,_=>Refresh());
            resourcePreviewChanged=ModelWrapper.CreateVariableDirtyListener<CrownResourceChange>(EControllerLifeCycle.Show,_=>RefreshResources());
            resourceChanged=ModelWrapper.CreateVariableDirtyListener<CrownResourceTotals>(EControllerLifeCycle.Show,_=>RefreshResources());
            resourceObserverChanged=ModelWrapper.CreateVariableDirtyListener<int>(EControllerLifeCycle.Show,BindResourcePlayer);
            recruitmentCommitted=ModelWrapper.CreateVariableDirtyListener<CrownBattleEvent>(EControllerLifeCycle.Show,PostRecruitmentMessage);
            presentationCompleting=ModelWrapper.CreateVariableDirtyListener<CrownBattleEvent>(EControllerLifeCycle.Show,
                e=>CompleteProjectileEvent(projectileEventSource,e));
            captureFlagLanded=ModelWrapper.CreateVariableDirtyListener<CrownBattleEvent>(EControllerLifeCycle.Show,OnCaptureFlagLanded);
            skillFailure=ModelWrapper.CreateVariableDirtyListener<(string Message,string Key)>(EControllerLifeCycle.Show,PostSkillFailure);
        }
        private Material m_UnitPlayerNameMaterial;

        protected override void OnCrownInit()
        {
            battleMessageHome=BattleMessageRoot.anchoredPosition;
            playerNoticeHome=((RectTransform)m_View.PlayerNoticeCanvas.transform).anchoredPosition;
            InitSelectionHudColors();
            var playerName=m_View.UnitPlayerName;
            m_UnitPlayerNameMaterial=new Material(playerName.fontSharedMaterial);
            m_UnitPlayerNameMaterial.SetColor("_OutlineColor",Color.black);
            m_UnitPlayerNameMaterial.SetFloat("_OutlineWidth",.14f);
            m_UnitPlayerNameMaterial.EnableKeyword("OUTLINE_ON");
            playerName.fontSharedMaterial=m_UnitPlayerNameMaterial;
            playerName.UpdateMeshPadding();
            for(int i=0;i<m_View.ResourceHover.Length;i++)
            {
                int index=i;
                m_View.ResourceHover[i].AddCallback(EUiEvent.Hover,_=>UiApi.GetUiController<CrownAttributeTooltipController>().Open(
                    m_View.ResourceGroups[index],null,()=>ResourceDescription(index)));
                m_View.ResourceHover[i].AddCallback(EUiEvent.PointerExit,_=>UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseFor(m_View.ResourceGroups[index]));
            }
            spriteViewport=m_View.GetComponent<CrownBattleSpriteViewport>();
            InitHeroRecruitment();
            terrainSurface=new Material(m_View.TerrainSurfaceMaterial);
            terrainSurface.SetFloat("_ForestOpacity",0);
            terrainSurface.SetFloat("_RockOpacity",0);
            terrainSurface.SetMatrix("_WorldToMap",Matrix4x4.identity);
            m_View.MapTerrain.material=terrainSurface;
            var click=new EventTrigger.Entry{eventID=EventTriggerType.PointerClick};
            click.callback.AddListener(data=>ClickMap((PointerEventData)data));m_View.MapInput.triggers.Add(click);
            var drag=new EventTrigger.Entry{eventID=EventTriggerType.Drag};
            drag.callback.AddListener(data=>DragMap((PointerEventData)data));m_View.MapInput.triggers.Add(drag);
            var down=new EventTrigger.Entry{eventID=EventTriggerType.PointerDown};down.callback.AddListener(data=>PointerDown((PointerEventData)data));m_View.MapInput.triggers.Add(down);
            var up=new EventTrigger.Entry{eventID=EventTriggerType.PointerUp};up.callback.AddListener(data=>PointerUp((PointerEventData)data));m_View.MapInput.triggers.Add(up);
            var scroll=new EventTrigger.Entry{eventID=EventTriggerType.Scroll};
            scroll.callback.AddListener(data=>ScrollMap((PointerEventData)data));m_View.MapInput.triggers.Add(scroll);
            m_View.Tools.onClick.AddListener(()=>
            {
                if(!CanNavigate())return;
                ToggleToolDropdown();
                if(m_View.ToolPanel.activeSelf)m_View.ToolPanel.transform.SetSiblingIndex(m_View.ConfirmPanel.transform.GetSiblingIndex()-1);
            });
            m_View.Cancel.onClick.AddListener(Cancel);
            m_View.Confirm.onClick.AddListener(Confirm);
            m_View.EndTurn.onClick.AddListener(()=>
            {
                if(component?.State?.Phase==CrownPhase.Finished)
                {
                    if(component.UiBlockers==0)UiApi.GetUiController<CrownResultController>().Show();
                    return;
                }
                Prepare(CrownActionKind.EndTurn);
            });
            m_UnitAttributeHover=ShowUnitAttribute;
            for(int i=0;i<m_View.UnitVitalHover.Length;i++)
            {
                var hover=m_View.UnitVitalHover[i];
                int group=i==0?0:i==1?8:1;
                hover.AddCallback(EUiEvent.Hover,_=>ShowUnitAttribute(group,(RectTransform)hover.transform));
                hover.AddCallback(EUiEvent.PointerExit,_=>UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseFor((RectTransform)hover.transform));
            }
            m_View.UnitTagHover.AddCallback(EUiEvent.Hover,_=>ShowUnitAttribute(7,(RectTransform)m_View.UnitTagHover.transform));
            m_View.UnitTagHover.AddCallback(EUiEvent.PointerExit,_=>UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseFor((RectTransform)m_View.UnitTagHover.transform));
            m_View.HeroExperienceHover.AddCallback(EUiEvent.Hover,_=>ShowHeroExperienceTooltip());
            m_View.ToggleInfo.onClick.AddListener(()=>
            {
                if(selected<0)return;
                bool show=!m_View.UnitPanel.activeSelf;SetUnitPanelVisible(show);
                if(show)RefreshUnitIconSurface();
            });
            m_View.Threat.onClick.AddListener(()=>{if(component?.State==null || component.State.Phase==CrownPhase.Presenting)return;threatMode=(threatMode+1)%3;Refresh();});
            m_View.FullMap.onClick.AddListener(()=>
            {
                if(!CanNavigate())return;
                var map=CrownBoardRules.Map(component.State);var viewport=m_View.MapViewport;
                float availableHeight=viewport.rect.height;
                float scale=Mathf.Min(viewport.rect.width/(map.Width*48+48),availableHeight/(map.Height*48+48));
                spriteViewport.Zoom=CrownMapZoom.Clamp(scale);spriteViewport.Pan=Vector2.zero;SetUnitPanelVisible(false);CloseToolDropdown();
            });
            m_View.Objective.onClick.AddListener(()=>UiApi.GetUiController<CrownPauseController>().Show());
            m_View.VillageProduction.onClick.AddListener(OpenVillageProduction);
            m_View.Technology.onClick.AddListener(()=>OpenHeadquarters(false));
            m_View.MythicRitual.onClick.AddListener(OpenMythicRitual);
            m_View.MythicRitualHover.AddCallback(EUiEvent.Hover,_=>UiApi.GetUiController<CrownAttributeTooltipController>().Open(
                (RectTransform)m_View.MythicRitual.transform,LocApi.GetLocText("CROWN_RITUAL_TITLE"),RitualDescription));
            m_View.UnitOverview.onClick.AddListener(OpenUnitOverview);
            m_View.UnitOverviewHover.AddCallback(EUiEvent.Hover,_=>OpenUnitOverview());
            m_View.TechnologyHover.AddCallback(EUiEvent.Hover,_=>OpenHeadquarters(false));
            m_View.Headquarters.onClick.AddListener(()=>OpenHeadquarters(true));
            m_View.HeadquartersHover.AddCallback(EUiEvent.Hover,_=>OpenHeadquarters(true));
            m_View.HeadquartersUpgradeAction.onClick.AddListener(SubmitHeadquartersUpgrade);
            var headquartersAction=(RectTransform)m_View.HeadquartersUpgradeAction.transform;
            m_View.HeadquartersUpgradeHover.AddCallback(EUiEvent.Hover,_=>
            {
                if(!string.IsNullOrEmpty(headquartersUpgradeProblem) && m_View.HeadquartersCost.gameObject.activeSelf)
                    UiApi.GetUiController<CrownAttributeTooltipController>()?.Open(headquartersAction,null,()=>headquartersUpgradeProblem);
            });
            m_View.HeadquartersUpgradeHover.AddCallback(EUiEvent.PointerExit,_=>UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseFor(headquartersAction));
            m_View.Pause.onClick.AddListener(()=>{pending=null;m_View.ConfirmPanel.SetActive(false);reachable.Clear();UiApi.GetUiController<CrownPauseController>().Show();});
            m_View.Log.onClick.AddListener(()=>{if(component?.State!=null && component.UiBlockers==0 && !m_View.ConfirmPanel.activeSelf)UiApi.GetUiController<CrownLogController>().Show();});
        }
        protected override void OnTypographyChanged()
        {
            float scale=1f,extra=scale-1;
            // Preserve clearance inside the primary action's thicker sliced frame.
            ((RectTransform)m_View.EndTurn.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,144+112*extra);
            for(int i=0;i<m_View.ResourceGroups.Length;i++)
            {
                m_View.ResourceValues[i].rectTransform.sizeDelta=new Vector2(232*scale,48*scale);
                m_View.ResourceValues[i].rectTransform.anchoredPosition=new Vector2(56+116*extra,11*scale);
                m_View.ResourceFlows[i].rectTransform.sizeDelta=new Vector2(216*scale,26*scale);
                m_View.ResourceFlows[i].rectTransform.anchoredPosition=new Vector2(48+108*extra,-19*scale);
            }
            hudScale=-1;
        }
        protected override void OnCrownShow(){SetSkillHotkeys(true);ResetInteraction();BindProjectileEvents(EcsApi.GetSingletonRawComponent<CrownBattleComponent>());infoCell=null;CloseCellTooltip();CloseVillageActions();RestoreFinalMap();hovered=null;hoverTarget=-1;attackCells.Clear();hudScale=-1;reframeSelection=false;component=null;selectionPlayer=selectionTurn=-1;selected=-1;revision=-1;cameraObserver=-1;inspected=default;destination=default;SelectedBuilding=null;threatMode=0;threats.Clear();pending=null;resultShown=false;m_View.ConfirmPanel.SetActive(false);SetUnitPanelVisible(false);
            ConfigureBattleMessageSorting();
            m_View.UnitAttributes.ModifyCount<CrownUnitAttributeController>(UnitAttributeGroups.Length);
            CloseToolDropdown();if(HighLevelWarGameEngine.Instance!=null && HighLevelWarGameEngine.Instance.StageGroupReady)BindBattle();}
        // Called by the battle Stage LoadItem, before the loading overlay is released.
        public void PrepareForStageLoad()
        {
            BindBattle();
            if(component?.State==null || component.Terrain==null)
                throw new System.InvalidOperationException("Battle terrain is not ready for rendering");
            LayoutHud();SortDrawings();
            terrainSurface.SetMatrix("_WorldToMap",Matrix4x4.identity);
            Canvas.ForceUpdateCanvases();
            using(var batch=new CrownBoardRenderPreparation.Batch())
            {batch.Render(m_View.Board);batch.Render(spriteViewport.ForegroundWorld,false);}
        }
        private void BindBattle()
        {
            var current=EcsApi.GetSingletonRawComponent<CrownBattleComponent>();
            if(current?.Terrain==null)current=null;
            if(current!=component)
            {
                displayedWorld=default;globalSkill=null;
                ClearRecruitPlacement();
                CloseVillageActions();
                ClearBattleMessages();
                UpdateMoonAudio(true);
                ClearAreaCompanions();
                focusedRevision=focusedEvent=-1;
                ResetConstructionAudio();
                if(component!=null)CrownPresentation.SetResourcesEnabled(component,false);
                component=current;unitChanged.RebindTarget(component?.State?.UnitChanges);if(component!=null)CrownPresentation.SetResourcesEnabled(component,true);BindProjectileEvents(component);changed.RebindTarget(component?.Changed);resourcePreviewChanged.RebindTarget(component?.ViewedResourceChange);
                resourceObserverChanged.RebindTarget(component?.State?.ResourceObserver);
                if(component?.State!=null)
                {
                    if(shieldReadyTurns.Length!=component.State.Armies.Length)shieldReadyTurns=new int[component.State.Armies.Length];
                    for(int p=0;p<shieldReadyTurns.Length;p++)shieldReadyTurns[p]=component.State.Armies[p].Info.OwnTurn;
                    // Resource binding can relayout the HUD and refresh the board immediately.
                    // Finish board construction before exposing it to that refresh path.
                    try { BuildBoard();BindResourcePlayer(component.State.ResourceObserver.Value);Refresh(); }
                    catch { component=null;throw; }
                }
                else BindResourcePlayer(-1);
            }
        }
        protected override void OnCrownUpdate(float deltaTime)
        {
            using var profile=boardUpdateMarker.Auto();
            if(!IsShown())return;
            UpdateGridVisibility();
            UpdateBattleMessages(Time.unscaledDeltaTime);
            UpdatePlayerNotices(Time.unscaledDeltaTime);
            impactAudio.Prune(false);
            UpdateHeroMenu(deltaTime);UpdateToolDropdown(deltaTime);
            UpdateBattleMessagePosition(Time.unscaledDeltaTime);
            if(component?.Terrain==null)return;
            if(component.State!=null && m_View.GlobalSkills.ItemWrapper.Count>0 && globalReady!=CanCastGlobal())RefreshGlobalSkills(component.State);
            if(HighLevelWarGameEngine.Instance!=null && !HighLevelWarGameEngine.Instance.StageGroupReady)return;
            UpdateHeroUpgradeAccess();
            UpdateHeroFeedback(deltaTime);
            if(component?.State!=null && component.State.Phase==CrownPhase.Finished && !resultShown)
            {
                var result=UiApi.GetUiController<CrownResultController>();if(result!=null){resultShown=true;result.Show();}
            }
            var villagePopup=villageFromToolbar?m_View.HeadquartersMenu:m_View.VillageActions;
            if(villagePopup.gameObject.activeSelf)
            {
                if(villageOptionsRevision!=component.State.Revision || villageOptionsLanguage!=LocApi.GetCurrentLanguage() || villageOptionsQueued!=(component.Commands.Count>0))
                {int optionIndex=CrownBoardRules.Map(component.State).Buildings.FindIndex(b=>b.Id==villageActionId);if(optionIndex<0)CloseVillageActions();else RefreshVillageOptions(optionIndex);}
                var canvas=m_View.GetComponentInParent<Canvas>();
                var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
                if(!villageFromToolbar && villagePopup.gameObject.activeSelf)
                {
                    PositionVillageMenu();
                    if(m_View.ConstructionInfo.gameObject.activeSelf)PositionConstructionInfo();
                }
                UpdateConstructionInfo(camera);
                bool outsideClick=Time.frameCount>villageActionFrame && Input.GetMouseButtonDown(0) &&
                    !RectTransformUtility.RectangleContainsScreenPoint(villagePopup,Input.mousePosition,camera) &&
                    !(m_View.ConstructionInfo.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(m_View.ConstructionInfo,Input.mousePosition,camera));
                if(!villageFromToolbar && !CanAct())CloseVillageActions();
                else if(villageFromToolbar && villagePopup.gameObject.activeSelf)
                {
                    if(outsideClick)Dismiss();
                    if(headquartersDropdown.Update(deltaTime))CloseVillageActions();
                    else PositionHeadquartersDropdown();
                }
                else if(outsideClick)
                    CloseVillageActions();
            }
            m_View.EndTurn.gameObject.SetActive(component.State.Phase!=CrownPhase.Presenting);
            LayoutHud();
            if(reframeSelection && CanNavigate())FrameSelection(false);
            UpdateInteraction(deltaTime);
            UpdatePointerPreview();
            if(skillHoverChanged)RefreshBoard(selectionOnly:true);
            RefreshCombatHover();UpdateCombatPulse(deltaTime);
            AnimateBattle();
            bool wasLocked=component.UnitOrdersLocked;
            if(component.UiBlockers<=component.NonPausingUiBlockers+component.TurnBannerUiBlockers &&
                component.Terrain.Factions.TickTransition(deltaTime,component.PresentationWasSkipped))
            {
                RefreshForestDrawings(CrownBoardRules.Map(component.State));
                component.Terrain.PrepareSurface(terrainSurface);
                component.Terrain.BindRocks(rockSurface,terrainSurface);
            }
            TickSettlementWaves();
            if(wasLocked && !component.UnitOrdersLocked)Refresh();
            AnimateBreathing(deltaTime);
            AnimateConcurrentMovement();
            UpdateMoonAudio(component.PresentationWasSkipped);
            RenderDelayedAreas();
            UpdateShieldReady();
            SortDrawings();
            UpdateMapOutside();
        }
        private void UpdateShieldReady()
        {
            var s=component?.State;
            if(s==null || s.Phase!=CrownPhase.Ready || component.UiBlockers!=0)return;
            int player=s.CurrentPlayer,turn=s.Armies[player].Info.OwnTurn;
            if(shieldReadyTurns[player]==turn)return;
            shieldReadyTurns[player]=turn;
            int observer=CrownObserver.Player(s);
            foreach(var unit in s.Units)
            {
                if(unit.Owner!=player || unit.Hp<=0 || unit.Shield<=0)continue;
                UnitDrawing(unit.Id)?.ShowShieldPulse(false);
            }
        }
        private void LayoutTools()
        {
            bool explain=threatMode!=0;
            m_View.ThreatLegend.gameObject.SetActive(explain);
            float textHeight=explain?m_View.ThreatLegend.GetPreferredValues(m_View.ThreatLegend.text,300,0).y:0;
            float extra=explain?textHeight+24:0;
            var panel=(RectTransform)m_View.ToolPanel.transform;
            float height=512+extra;
            if(!Mathf.Approximately(panel.rect.height,height)){panel.sizeDelta=new Vector2(380,height);hudScale=-1;}
            float top=height*.5f;
            SetToolPosition(m_View.FullMap,top-62);
            SetToolPosition(m_View.Objective,top-126);
            SetToolPosition(m_View.Threat,top-190);
            SetToolPosition(m_View.Log,top-254-extra);
            SetToolPosition(m_View.ToggleInfo,top-318-extra);
            SetToolPosition(m_View.Pause,top-382-extra);
            SetToolPosition(m_View.MythicRitual,top-446-extra);
            m_View.ThreatLegend.rectTransform.sizeDelta=new Vector2(300,textHeight);
            m_View.ThreatLegend.rectTransform.anchoredPosition=new Vector2(0,top-230-textHeight*.5f);
        }
        private static void SetToolPosition(UnityEngine.UI.Button button,float y)
        {((RectTransform)button.transform).anchoredPosition=new Vector2(0,y);}
        private int m_HudResourceCount=-1;
        private void LayoutHud()
        {
            using var profile=hudLayoutMarker.Auto();
            float scale=1f;
            float width=((RectTransform)transform).rect.width;
            float height=((RectTransform)transform).rect.height;
            bool tribute=resourceArmy!=null && CrownFactionCsvData.Get(resourceArmy.Info.Faction).UsesTribute;
            int resourceCount=tribute?4:3;
            if(m_HudResourceCount==resourceCount && Mathf.Approximately(hudScale,scale) && Mathf.Approximately(hudWidth,width) && Mathf.Approximately(hudHeight,height))return;
            m_HudResourceCount=resourceCount;m_View.ResourceGroups[3].gameObject.SetActive(tribute);
            if(hudScale>=0 && selected>=0)reframeSelection=true;
            hudScale=scale;hudWidth=width;hudHeight=height;
            float resourceHeight=88;
            var infoRect=(RectTransform)m_View.UnitPanel.transform;
            ScaleHudPart(infoRect,scale,UnitInfoPosition(m_View,scale));
            var endRect=(RectTransform)m_View.EndTurn.transform;
            ScaleHudPart(endRect,scale,new Vector2(-24-80*scale,24+endRect.rect.height*.5f*scale));
            // Keep the dropdown below the header and within the viewport.
            var toolRect=(RectTransform)m_View.ToolPanel.transform;
            float toolHalf=toolRect.rect.height*.5f*scale;
            float toolCenter=resourceHeight+12+toolHalf;
            toolCenter=Mathf.Clamp(toolCenter,toolHalf+24,Mathf.Max(toolHalf+24,height-toolHalf-24));
            ScaleHudPart(toolRect,scale,new Vector2(-24-toolRect.rect.width*.5f,-toolCenter));
            m_View.ResourcePanel.sizeDelta=new Vector2(0,resourceHeight);
            m_View.ResourcePanel.anchoredPosition=new Vector2(0,-resourceHeight*.5f);
            m_View.MapViewport.offsetMax=new Vector2(0,-resourceHeight);
            m_View.CellInfo.localScale=Vector3.one*scale;
            PositionCellInfo();
            LayoutHeader(width,tribute);
            if(component?.State!=null)Refresh();
        }

        private void LayoutHeader(float width,bool tribute)
        {
            int resourceCount=tribute?4:3;
            float headerScale=Mathf.Min(1f,Mathf.Max(1,width-32)/(400+resourceCount*296));
            float left=-width*.5f+16;
            ScaleHudPart((RectTransform)m_View.Headquarters.transform,headerScale,new Vector2(left+40*headerScale,0));
            ScaleHudPart((RectTransform)m_View.Hero.transform,headerScale,new Vector2(left+120*headerScale,0));
            ScaleHudPart((RectTransform)m_View.Technology.transform,headerScale,new Vector2(left+200*headerScale,0));
            ScaleHudPart((RectTransform)m_View.UnitOverview.transform,headerScale,new Vector2(left+280*headerScale,0));
            LayoutGlobalSkills(width);
            float resourceLeft=left+320*headerScale;
            float resourceRight=width*.5f-16-80*headerScale;
            float space=(resourceRight-resourceLeft)/resourceCount;
            for(int i=0;i<resourceCount;i++)
            {
                int group=tribute?(i==2?3:i==3?2:i):i;
                // The icon and text span [-116,172], so their visual center is +28.
                float x=resourceLeft+space*(i+.5f)-28*headerScale;
                m_View.ResourceGroups[group].sizeDelta=new Vector2(288,68);
                ScaleHudPart(m_View.ResourceGroups[group],headerScale,new Vector2(x,0));
            }
            ScaleHudPart((RectTransform)m_View.Tools.transform,headerScale,new Vector2(width*.5f-16-40*headerScale,0));
        }
        private void OpenHeadquarters(bool upgrade)
        {
            CloseHeroMenu();
            UiApi.GetUiController<CrownUnitOverviewController>().Hide();
            var state=component?.State;
            if(state==null || CrownObserver.IsSpectating(state) || state.Phase!=CrownPhase.Ready || component.UiBlockers>component.NonPausingUiBlockers)return;
            int player=CrownObserver.PanelPlayer(state);
            if(!upgrade && !CrownTechnologyRules.HasCatalog(state.Armies[player].Info.Faction))return;
            var home=CrownTechnologyRules.Headquarters(state,player);
            if(upgrade){if(home!=null)ShowVillageActions(home.Id,true);}
            else {UiApi.GetUiController<CrownTechnologyController>().Open((RectTransform)m_View.Technology.transform,component);}
        }
        private static void ScaleHudPart(RectTransform rect,float scale,Vector2 position)
        {rect.localScale=Vector3.one*scale;rect.anchoredPosition=position;}
        private void SortDrawings(){EnsureDrawingMap();if(staticDepthDirty)ArrangeStaticDepth();}
        private void AnimateBreathing(float deltaTime)
        {
            if(component?.State==null)return;
            bool paused=component.UiBlockers!=0;
            if(paused && !component.UnitOrdersLocked)return;
            // Finishing a unit's last transition removes it from this list.
            for(int i=activeStatusBars.Count-1;!paused && i>=0;i--)
                activeStatusBars[i].UpdateStatusBars(deltaTime,component.PresentationWasSkipped);
            foreach(var entry in unitDrawings)
            {
                drawnUnits.TryGetValue(entry.Key,out var actor);
                var drawing=entry.Value;
                if(drawing.HoldReturnPose(paused?0:deltaTime,actor,this))continue;
                if(drawing.FormDue)
                {
                    if(!drawing.Morphing)
                    {
                        drawing.CaptureForm();
                        PaintBattleUnit(drawing,actor,CrownObserver.Player(component.State));
                        drawing.Breathe(0,false,actor);
                        drawing.BindTargetForm();
                        var wave=component.Terrain.Factions.Wave(actor.Owner);
                        if(wave?.Active==true && !component.PresentationWasSkipped &&
                            (wave.Returning?wave.From:wave.To)=="FullMoon")
                            PlayMoonFur(drawing.DrawnUnitId,wave.Returning);
                    }
                    drawing.SampleForm();
                    continue;
                }
                if(paused)continue;
                var move=component.MovementFor(entry.Key);
                bool left=move?.FacingLeft??actor?.FacingLeft??false;
                entry.Value.Face(left);

                bool busy=entry.Key==animatedActor || entry.Key==animatedTarget || animatedTargets.Contains(entry.Key) || move!=null;
                if(actor?.Channel!=null && (!busy || actor.Channel.Policy.InterruptOnAction && move==null))
                {
                    entry.Value.Breathe(0,true,actor);
                    if(component.ChannelAnimations.TryGetValue(actor.Id,out var channel) && channel.Frame>=0)
                        entry.Value.Pose(channel.Runtime.SpriteAt(channel.Frame),channel.Runtime.Sequence.Frames[channel.Frame],left);
                    continue;
                }
                entry.Value.Breathe(deltaTime,busy,actor,this);
            }
        }
        private readonly Dictionary<int,CrownUnitState> actualUnits=new();
        private readonly HashSet<int> heroDrawings=new();
        private void OnUnitChanged(CrownUnitChange change)
        {
            var state=component?.State;if(state==null)return;
            unitChangeVersion++;
            int id=change.UnitId;
            if((change.Kind&CrownUnitChangeKind.Spawned)!=0)
            {var unit=state.Units.Find(x=>x.Id==id);if(unit!=null)actualUnits[id]=unit;}
            if((change.Kind&CrownUnitChangeKind.Removed)!=0)actualUnits.Remove(id);
            if((change.Kind&CrownUnitChangeKind.MovementStarted)!=0)SetUnitForegroundReason(id,UnitForegroundReason.Movement,true);
            if((change.Kind&CrownUnitChangeKind.MovementEnded)!=0)SetUnitForegroundReason(id,UnitForegroundReason.Movement,false);
            UpdateHeroHaloEligibility(id);
        }
        private void UpdateHeroHaloEligibility(int id)
        {
            if(!heroDrawings.Contains(id))return;
#if UNITY_EDITOR
            HaloEligibilityChecks++;
#endif
            actualUnits.TryGetValue(id,out var actual);
            UnitDrawing(id)?.SetHeroHaloEligibility(actual!=null && actual.Hp>0);
        }
        private void PaintBattleUnit(CrownUnitController drawing,CrownUnitState unit,int observer)
        {
            drawing.Paint(Sprite(CrownUnitPortrait.Key(CrownBoardRules.UnitData(unit))),CrownPlayerColors.ForPlayer(component.State,unit.Owner));
            bool unavailableThisTurn=unit.Owner==observer && unit.Owner==component.State.CurrentPlayer &&
                unit.Summon?.Completed!=false && (unit.Acted || CrownChannelRules.BlocksActions(unit));
            drawing.UnitStatus(unit,CrownBuffRules.CannotAttack(component.State,unit),unavailableThisTurn);
            drawing.Face(component.MovementFor(unit.Id)?.FacingLeft??unit.FacingLeft);
        }

        private void RefreshUnitDrawings(CrownMapDefinition map,bool presenting,int observer)
        {
            using var profile=unitDrawingsMarker.Auto();
            wantedUnits.Clear();drawnUnits.Clear();actualUnits.Clear();heroDrawings.Clear();
            foreach(var actual in component.State.Units)actualUnits[actual.Id]=actual;
            foreach(var unit in presenting?component.VisualUnits:component.State.Units)
            {
                if(!presenting && unit.Hp<=0)continue;
                wantedUnits.Add(unit.Id);drawnUnits[unit.Id]=unit;
                if(!unitDrawings.TryGetValue(unit.Id,out var drawing))
                {drawing=m_View.Units.AddItem<CrownUnitController>();drawing.Bind(this);drawing.DepthChanged=OnUnitDepthChanged;drawing.VisualChanged=RefreshLocalOcclusion;unitDrawings.Add(unit.Id,drawing);}
                drawing.AttachLayers(m_View.UnitLayer,m_View.OverlayLayer,UnitPoint(unit,map),m_View.OccludedUnits,m_View.ForegroundStatus);
                if(!drawing.ScheduleForm(component.Terrain.Factions.Wave(unit.Owner),unit))
                    PaintBattleUnit(drawing,unit,observer);

                if(drawing.HasHeroDrawing){heroDrawings.Add(unit.Id);UpdateHeroHaloEligibility(unit.Id);}
                unitForeground.TryGetValue(unit.Id,out var reasons);
                drawing.SetForeground(m_View.UnitLayer,m_View.OverlayLayer,m_View.ForegroundStatus,reasons!=0,ForegroundPriority(reasons,combatForeground));
            }
            for(int i=m_View.Units.ItemWrapper.Count-1;i>=0;i--)
            {
                var drawing=m_View.Units.GetItem<CrownUnitController>(i);
                if(wantedUnits.Contains(drawing.DrawnUnitId))continue;
                ForgetUnitDrawing(drawing);unitForeground.Remove(drawing.DrawnUnitId);foregroundPriorities.Remove(drawing.DrawnUnitId);unitDrawings.Remove(drawing.DrawnUnitId);m_View.Units.RemoveItem(i);
            }
            settlementPresentationDirty=true;pointerPreviewDirty=true;
        }
        private void ClickMap(PointerEventData data)
        {
            if(data.button!=PointerEventData.InputButton.Left || Time.frameCount<=draggedFrame+1 || component?.State==null)return;
            if(!spriteViewport.ScreenToMap(data.position,data.pressEventCamera,out var point))return;
            var map=CrownBoardRules.Map(component.State);
            if(recruitUnit!=null){ClickRecruitPlacement(point,map);return;}
            var cell=MapPointerCell(point,map);
            if(!map.InBounds(cell))return;
            if(globalSkill!=null)CastGlobalSkill(cell);
            else if(selectedSkill!=null)IssueOrder(cell);
            else ClickCell(cell);
        }
        private void DrawScatterImpact(CrownBattleEvent e,CrownUnitState actor,CrownMapDefinition map,float seconds,float impact,float duration,CrownPresentationData art,CrownSpriteVisual mapImpact=null)
        {
            if(seconds<impact)return;
            mapImpact??=CombatMapImpact;
            var center=MapPoint(e.Cell,map);
            if(art==null)return;
            var direction=actor==null?Vector2.right:center-UnitPoint(actor,map);
            float t=Mathf.Clamp01((seconds-impact)/Mathf.Max(.001f,duration-impact));
            animationImages.Bind(mapImpact,Sprite(art.Smash));mapImpact.enabled=mapImpact.sprite!=null;
            mapImpact.rectTransform.anchoredPosition=center;mapImpact.rectTransform.localScale=Vector3.one*Mathf.Lerp(.85f,1.15f,t);
            mapImpact.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
            mapImpact.color=new Color(1,1,1,(1-t)*Mathf.Lerp(.3f,1,CrownPreferences.Current.Flash));
        }
        private void AnimateConcurrentMovement()
        {
            if(component?.State==null)return;var map=CrownBoardRules.Map(component.State);
            for(int i=0;i<component.Movements.Count;i++)
            {
                var move=component.Movements[i];var unit=component.State.Units.Find(u=>u.Id==move.Action.Unit);
                var tile=unit==null?null:UnitDrawing(unit.Id);if(tile==null || !tile.HasDrawnUnit)continue;
                float distance=move.Distance;int step=Mathf.Min(move.Path.Count-1,Mathf.FloorToInt(distance));
                var from=step==0?move.Origin:move.Path[step-1];var to=move.Path[step];
                move.Animation??=CrownAnimationRules.Movement(unit);
                float progress=distance-step;
                if(move.Animation.EaseMovementEndpoints)
                    progress=CrownPresentation.MovementProgress(progress,step==0,step==move.Path.Count-1);
                var position=Vector2.Lerp(UnitPoint(unit,map,from),UnitPoint(unit,map,to),progress);
                tile.AttachLayers(m_View.UnitLayer,m_View.OverlayLayer,position,m_View.OccludedUnits,m_View.ForegroundStatus);
                var poses=CrownUnitModelRules.MovementPoses(unit);
                move.AnimationResources??=new FrameAnimationResourceScope();
                if(!move.AnimationResources.Request(move.Animation))continue;
                var frames=move.Animation.Frames;
                int soundFrame=CrownAnimationRules.MovementFrameAt(move.Animation,move.Time);
                var frame=frames[soundFrame%frames.Length];

                tile.Face(CrownPresentation.FacesLeft(component,unit.Id));
                tile.Animate(Vector2.zero,1,"",0);tile.SetPoseLayout(poses);tile.Pose(Sprite(frame.SpriteKey),frame,CrownPresentation.FacesLeft(component,unit.Id));
                RunAnimationEvents(move.Animation,move.SoundFrame,soundFrame,true,unit,null);move.SoundFrame=soundFrame;
            }
        }
        private void AnimateBattle()
        {
            try{AnimateBattleSample();}
            finally{RefreshCombatForeground();RefreshForegroundCamera();}
        }
        private void AnimateBattleSample()
        {
            using var profile=battleAnimationMarker.Auto();
            UnitDrawing(animatedActor)?.Animate(Vector2.zero,1,"",0);
            UnitDrawing(animatedTarget)?.Animate(Vector2.zero,1,"",0);
            foreach(int id in animatedTargets)UnitDrawing(id)?.Animate(Vector2.zero,1,"",0);
            animatedTargets.Clear();animatedActor=animatedTarget=-1;combatForeground=false;
            if(component==null)return;
            // Legacy single-action images remain available to rules-only/editor callers.
            m_View.Projectile.enabled=m_View.MapImpact.enabled=m_View.MapFeedback.enabled=false;
            foreach(var image in m_View.ScatterProjectiles)image.enabled=false;
            foreach(var image in m_View.ScatterImpacts)image.enabled=false;
            var selectedTrack=component.CurrentPresentation;
            int count=component.Presentations.Count;
            if(count==0)
            {
                while(m_View.CombatEffects.ItemWrapper.Count>0)RemoveCombatEffects(m_View.CombatEffects.ItemWrapper.Count-1);
                activeCombatEffects=null;AnimateBattleCurrent();DrawContinuingPose();return;
            }
            for(int i=m_View.CombatEffects.ItemWrapper.Count-1;i>=0;i--)
            {
                var item=m_View.CombatEffects.GetItem<CrownCombatEffectsController>(i);
                if(!component.Presentations.Contains(item.Track) || item.TrackRevision!=item.Track.Revision)RemoveCombatEffects(i);
            }
            try
            {
                for(int i=0;i<count;i++)
                {
                    component.CurrentPresentation=component.Presentations[i];
                    activeCombatEffects=FindCombatEffects(component.CurrentPresentation)??m_View.CombatEffects.AddItem<CrownCombatEffectsController>();
                    activeCombatEffects.Bind(component.CurrentPresentation);
                    activeCombatEffects.ClearImages();
                    if(!CrownActionScheduling.CanPresent(component,component.CurrentPresentation))continue;
                    AnimateBattleCurrent(i==0);
                    DrawContinuingPose();
                    if(animatedActor>=0)animatedTargets.Add(animatedActor);
                    if(animatedTarget>=0)animatedTargets.Add(animatedTarget);
                }
            }
            finally{component.CurrentPresentation=selectedTrack;activeCombatEffects=null;}
        }
        private void AnimateBattleCurrent(bool drawScene=true)
        {
            if(component?.TurnBannerPending==true || component?.Animations.IsLoading==true)return;
            bool presenting=component?.State?.Phase==CrownPhase.Presenting;
            // Changed can refresh the UI before the presentation clock requests this event.
            // Prepare before settlement bodies, unit poses, effects or audio consume its frames.
            if(presenting && component.PresentationIndex<component.PresentationEvents.Count &&
                !component.Animations.PrepareCurrent(component,component.PresentationEvents[component.PresentationIndex]))return;
            if(drawScene)
            {
                foreach(var drawing in villageDrawings)drawing.Controller.ResetCaptureDrop();
                if(presenting || settlementPresentationDirty){DrawSettlementParts();settlementPresentationDirty=presenting;}
                UpdateSettlementAudio();UpdateConstructionAudio();
                m_View.HeadquartersUpgrade.enabled=false;
                m_View.UpgradeMallet.enabled=m_View.UpgradeSmoke.enabled=m_View.UpgradeFireworks.enabled=false;
                foreach(var drawing in villageDrawings)drawing.Controller.ShowModel(true);
            }
            CombatMapImpact.enabled=CombatMapFeedback.enabled=false;
            CombatProjectile.enabled=false;
            foreach(var stone in CombatScatterProjectiles)stone.enabled=false;
            foreach(var effect in CombatScatterImpacts)effect.enabled=false;
            var s=component?.State;if(s==null || s.Phase!=CrownPhase.Presenting || component.PresentationIndex>=component.PresentationEvents.Count){ResetReaction();return;}
            BeginReaction(component);
            var e=component.PresentationEvents[component.PresentationIndex];var map=CrownBoardRules.Map(s);int observer=CrownObserver.Player(s);
            if(e.SpellEventCount>0){DrawSpellBeats(e,map,observer);return;}
            if(e.AreaFlightSeconds>0){DrawTossBatch(e,map,observer);return;}
            if(e.Kind==CrownEventKind.Death)return;
            if(e.Kind is CrownEventKind.CaptureProgress or CrownEventKind.Captured)
            {
                float lead=e.Kind==CrownEventKind.Captured?Mathf.Max(0,component.EventCameraPanSeconds):0;
                float dropAt=CrownPresentation.CaptureDropAt(component);
                if(e.Kind==CrownEventKind.Captured)
                {
                    var definition=map.Buildings.Find(b=>b.Id==e.SubjectId);
                    var center=definition?.Centroid??new Vector2(e.Cell.X,e.Cell.Y);
                    PanToEvent(new Vector2((center.x-(map.Width-1)*.5f)*48,((map.Height-1)*.5f-center.y)*48));
                }
                foreach(var drawing in villageDrawings)
                {
                    if(map.Buildings[drawing.BuildingIndex].Id!=e.SubjectId)continue;
                    int color=CrownPlayerColors.ForPlayer(s,e.Player);
                    if(e.Kind==CrownEventKind.Captured && component.PresentationTime>=dropAt)
                        drawing.Controller.ShowCaptureDrop(color,component.PresentationTime-dropAt);
                    else
                    {
                        int captureTarget=e.Kind==CrownEventKind.Captured?3:e.HpAfter;
                        int previous=0;
                        if(component.PresentationIndex<component.Frames.Count)
                        {
                            var previousBuilding=component.Frames[component.PresentationIndex].State.Buildings[drawing.BuildingIndex];
                            if(previousBuilding.CaptureOwner==e.Player)previous=previousBuilding.CapturePoints;
                        }
                        drawing.Controller.ShowCapture(color,previous,0,false,true,map.Buildings[drawing.BuildingIndex].Headquarters);
                        float progress=Mathf.Lerp(previous,captureTarget,Mathf.Clamp01((component.PresentationTime-lead)/CrownPresentation.CaptureProgressSeconds));
                        drawing.Controller.ShowCaptureTint(progress/3f);
                    }
                }
            }
            combatForeground|=CrownProjectileSystem.IsAttack(e);
            if(CrownSettlementPresentation.IsAnimated(e))
            {
                if(e.Kind!=CrownSettlementPresentation.CompletedKind && CrownBattleLog.CanRead(e,observer))PanToEvent(MapPoint(e.Cell,map));
                return;
            }
            if(e.Kind==CrownEventKind.AreaBurst && e.Area!=null)
            {
                PanToEvent(MapPoint(e.Cell,map));
                float impactTime=CrownPresentation.ImpactAt(component,e);
                DrawSharedDamageBatch(component.PresentationIndex+1,CrownPresentation.AreaBatchEnd(component,e),
                    impactTime,observer,map,includeSource:false);
                return;
            }
            if(e.Kind==CrownEventKind.Festival)
            {
                var building=map.Buildings.Find(b=>b.Id==e.SubjectId);
                var centroid=building?.Centroid??new Vector2(e.Cell.X,e.Cell.Y);
                var center=new Vector2((centroid.x-(map.Width-1)*.5f)*48,((map.Height-1)*.5f-centroid.y)*48);
                PanToEvent(center);
                float time=component.PresentationTime;
                var fireworks=CrownAnimationRules.Presentation("Upgrade-Fireworks");
                ShowUpgradeOverlay(m_View.UpgradeFireworks,fireworks,time,false,center+new Vector2(0,56),Mathf.Clamp01((fireworks.Duration-time)/.3f));
                return;
            }
            if(e.Kind==CrownEventKind.CapitalUpgrade)
            {
                var modular=map.Buildings.Find(b=>b.Anchor.Equals(e.Cell));
                if(modular!=null && CrownSettlementLayoutCsvData.Find(map.Id,modular.TemplateId)!=null)
                {
                    var clip=CrownWholeSettlementRules.HeadquartersClip(s,e);
                    if(clip==null)return;
                    var effectCenter=MapPoint(modular.Anchor,map)+new Vector2(24,-24);
                    if(component.PresentationTime<clip.Duration)
                    {
                        ShowUpgradeOverlay(m_View.UpgradeSmoke,CrownAnimationRules.Presentation("Upgrade-Smoke"),component.PresentationTime,true,effectCenter+new Vector2(0,-8),.65f);
                        ShowUpgradeOverlay(m_View.UpgradeMallet,CrownAnimationRules.Presentation("Upgrade-Mallet"),component.PresentationTime,true,effectCenter+new Vector2(58,8),1);
                    }
                    else
                    {
                        var wholeFireworks=CrownAnimationRules.Presentation("Upgrade-Fireworks");float wholeFireworkTime=component.PresentationTime-clip.Duration;
                        ShowUpgradeOverlay(m_View.UpgradeFireworks,wholeFireworks,wholeFireworkTime,false,effectCenter+new Vector2(0,56),Mathf.Clamp01((wholeFireworks.Duration-wholeFireworkTime)/.3f));
                    }
                    return;
                }
                var data=DataApi.GetData<CrownPresentationData>();var building=CrownBoardRules.BuildingAt(s,e.Cell);
                if(building==null)return;
                var center=MapPoint(building.Anchor,map)+new Vector2(24,-24);
                int owner=s.Buildings.Find(b=>b.Id==building.Id).Owner;
                if(owner<0)return;
                var faction=s.Armies[owner].Info.Faction;
                var animation=CrownHeadquartersCsvData.Get(faction,e.HpAfter-1).UpgradeAnimation;
                var pose=animation.Frames[animation.FrameAt(component.PresentationTime)];
                var atlasSprite=Sprite(pose.SpriteKey);var atlas=atlasSprite?.texture;if(atlas==null)return;
                var template=DataApi.GetData<CrownMapCatalogData>().HeadquartersTemplate(faction,e.HpAfter);
                var effect=m_View.HeadquartersUpgrade;effect.enabled=true;animationImages.Bind(effect,atlasSprite);
                var baseMaterial=EcsApi.GetSingletonRawComponent<CrownFrontEndComponent>().DyeMaterial("Crown_HQ_Upgrade",CrownPlayerColors.ForPlayer(s,owner));
                if(headquartersRoadMaterial==null)headquartersRoadMaterial=new Material(baseMaterial);
                headquartersRoadMaterial.CopyPropertiesFromMaterial(baseMaterial);
                var roadModel=component.PresentationTime<animation.Duration*.5f?DataApi.GetData<CrownMapCatalogData>().HeadquartersTemplate(faction,e.HpAfter-1):template;
                CrownBuildingRoadProfile.BindArchitecture(headquartersRoadMaterial,roadModel);
                // Authored source cells need not be square. Preserve their pixel aspect,
                // including endpoint frames that reference the stationary building sprite.
                var frameSize=new Vector2(template.ModelSize.x,
                    template.ModelSize.x*atlas.height*pose.SourceUv.height/(atlas.width*pose.SourceUv.width));
                headquartersRoadMaterial.SetVector("_ArchitectureUvRect",new Vector4(pose.SourceUv.x,pose.SourceUv.y,pose.SourceUv.width,pose.SourceUv.height));
                headquartersRoadMaterial.SetVector("_ArchitecturePose",new Vector4(
                    pose.Offset.x*frameSize.x/roadModel.ModelSize.x,pose.Offset.y*frameSize.y/roadModel.ModelSize.y,
                    pose.Scale*frameSize.x/roadModel.ModelSize.x,pose.Scale*frameSize.y/roadModel.ModelSize.y));
                CrownPlayerColors.ConfigureSource(headquartersRoadMaterial,pose.SpriteKey);
                effect.material=headquartersRoadMaterial;
                effect.Renderer.sortingOrder=CrownVillageDrawRules.SortOrder(building,map.Width);
                float buildTime=animation.Duration;
                effect.uvRect=pose.SourceUv;
                effect.rectTransform.anchoredPosition=MapPoint(building.Anchor,map)+new Vector2(template.ModelOffset.x,-template.ModelOffset.y)*48+Vector2.Scale(pose.Offset,frameSize)*48;
                effect.rectTransform.sizeDelta=frameSize*(48*pose.Scale);
                foreach(var drawing in villageDrawings)if(map.Buildings[drawing.BuildingIndex].Id==building.Id)drawing.Controller.ShowModel(false);
                if(component.PresentationTime<buildTime)
                {
                    ShowUpgradeOverlay(m_View.UpgradeSmoke,CrownAnimationRules.Presentation("Upgrade-Smoke"),component.PresentationTime,true,center+new Vector2(0,-8),.65f);
                    ShowUpgradeOverlay(m_View.UpgradeMallet,CrownAnimationRules.Presentation("Upgrade-Mallet"),component.PresentationTime,true,center+new Vector2(58,8),1);
                }
                else
                {
                    float celebration=component.PresentationTime-buildTime;
                    var fireworks=CrownAnimationRules.Presentation("Upgrade-Fireworks");
                    ShowUpgradeOverlay(m_View.UpgradeFireworks,fireworks,celebration,false,center+new Vector2(0,56),Mathf.Clamp01((fireworks.Duration-celebration)/.3f));
                }
                return;
            }
            var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);var target=component.VisualUnits.Find(u=>u.Id==e.Target);
            float t=Mathf.Clamp01(component.PresentationTime/CrownPresentation.Duration(component,e));
            float seconds=component.PresentationTime,impact=CrownPresentation.ImpactAt(component,e);
            var art=DataApi.GetData<CrownPresentationData>();
            if(e.Kind==CrownEventKind.TerritoryDamage)
            {
                DrawSharedDamageBatch(component.PresentationIndex,CrownPresentation.TerritoryBatchEnd(component),0,observer,map,includeSource:false);
                return;
            }
            int areaEnd=CrownPresentation.AreaBatchEnd(component,e);
            if(areaEnd>component.PresentationIndex && (e.Kind==CrownEventKind.AreaDamage || !string.IsNullOrEmpty(e.DewHealingStyleId)))
            {
                DrawSharedDamageBatch(component.PresentationIndex,areaEnd,impact,observer,map,includeSource:true);
                return;
            }
            CrownAnimationPresentationStyle skillStyle=default;
            bool hasActor=actor!=null,hasTarget=target!=null;
            if(e.Kind==CrownPresentation.UnitOverlayEventKind)
            {
                if(hasActor)
                {
                    animatedActor=actor.Id;
                    if(e.Spawn!=null)
                    {
                        var idle=component.Animations.Event(component,CrownAnimationRules.IdleGroup(actor),CrownBoardRules.UnitData(actor).VisualId,e);
                        var first=idle.Frames[0];
                        UnitDrawing(actor.Id).Pose(Sprite(first.SpriteKey),first,CrownPresentation.FacesLeft(component,actor.Id));
                    }
                    var clip=CrownAnimationRules.UnitOverlay(e.SubjectId);
                    // Standalone effects dispatch their frame events through DrawActorOverlay.
                    if(clip.Kind!=CrownAnimationKind.Impact)
                    {
                        RunAnimationEvents(clip,actionSoundFrame,0,false,actor,actor,e);
                        if(!component.PresentationBlocked)actionSoundFrame=0;
                    }
                    DrawActorOverlay(UnitDrawing(animatedActor),CrownPresentation.Style(component,clip,e,actor,actor),seconds,actor,actor,e);
                }
                return;
            }
            var entrance=CrownAnimationRules.SummonEntrance(component,e,actor);
            if(entrance!=null)
            {
                if(hasActor)
                {
                    animatedActor=actor.Id;
                    DrawSummonEntrance(UnitDrawing(actor.Id),entrance,e,actor,seconds);
                }
                return;
            }
            if(hasActor)
            {
                var poses=art?.Find(CrownBoardRules.UnitData(actor).VisualId);
                animatedActor=actor.Id;
                var travel=new Vector2(e.Cell.X-actor.Cell.X,actor.Cell.Y-e.Cell.Y);
                bool charging=e.Kind==CrownEventKind.Move && e.SubjectId==CrownPresentation.ChargeRunGroup;
                if(e.Kind==CrownEventKind.Move)
                {
                    poses=CrownPresentation.MovementPoses(component,e);
                    var clip=component.Animations.Event(component,charging?e.SubjectId:"Move",CrownBoardRules.UnitData(actor).VisualId,e);
                    float progress=charging?CrownPresentation.ChargeProgress(e,seconds):t;
                    if(!charging && clip.EaseMovementEndpoints)
                    {
                        int index=component.PresentationIndex;
                        progress=CrownPresentation.MovementProgress(t,
                            !CrownPresentation.IsOrdinaryMoveBy(component,index-1,e.Actor),
                            !CrownPresentation.IsOrdinaryMoveBy(component,index+1,e.Actor));
                    }
                    UnitDrawing(animatedActor).Animate(travel*(48*progress),1,"",0);
                    float completedSeconds=charging?(float)e.PresentationValue:component.CompletedMoveSeconds;
                    int soundFrame=CrownAnimationRules.MovementFrameAt(clip,completedSeconds+component.PresentationTime);
                    var frame=clip.Frames[soundFrame%clip.Frames.Length];
                    if(actionSoundFrame<0)actionSoundFrame=completedSeconds<=0?-1:CrownAnimationRules.MovementFrameAt(clip,completedSeconds);
                    RunAnimationEvents(clip,actionSoundFrame,soundFrame,true,actor,null,e);actionSoundFrame=soundFrame;
                    var movingSprite=Sprite(frame.SpriteKey);
                    if(movingSprite==null)throw new System.InvalidOperationException("Missing movement sprite: "+frame.SpriteKey);
                    UnitDrawing(animatedActor).SetPoseLayout(poses);
                    UnitDrawing(animatedActor).PoseMovement(movingSprite,frame,charging && travel.x!=0?travel.x<0:CrownPresentation.FacesLeft(component,actor.Id),
                        clip,completedSeconds+component.PresentationTime);
                    if(charging && travel!=Vector2.zero)
                    {
                        int index=component.PresentationIndex;
                        bool Continues(int i)=>i>=0 && i<component.PresentationEvents.Count &&
                            component.PresentationEvents[i].Actor==e.Actor && component.PresentationEvents[i].SubjectId==CrownPresentation.ChargeRunGroup &&
                            component.PresentationEvents[i].Kind==CrownEventKind.Move;
                        // Fade only at a real start or stop, never at an uninterrupted cell boundary.
                        float fadeIn=Continues(index-1)?1:Mathf.Clamp01(seconds/.10f);
                        float fadeOut=Continues(index+1)?1:Mathf.Clamp01((e.ActionDuration-seconds)/.14f);
                        UnitDrawing(animatedActor).ShowTravelSurface(clip,soundFrame%clip.Frames.Length,travel.normalized,completedSeconds+seconds,fadeIn*fadeOut);
                    }
                }
                else UnitDrawing(animatedActor).Animate(Vector2.zero,1,"",0);
                if(e.Kind==CrownPresentation.ChargeContactKind)
                {
                    var clip=component.Animations.Event(component,CrownPresentation.ChargeRunGroup,CrownBoardRules.UnitData(actor).VisualId,e);
                    var frame=clip.Frames[CrownAnimationRules.MovementFrameAt(clip,(float)e.PresentationValue)%clip.Frames.Length];
                    UnitDrawing(animatedActor).Pose(Sprite(frame.SpriteKey),frame,travel.x!=0?travel.x<0:CrownPresentation.FacesLeft(component,actor.Id));
                }
                if(CrownDeliveryEffects.IsPotion(e.Delivery) && seconds>=impact)
                {
                    var idle=component.Animations.Event(component,CrownAnimationRules.IdleGroup(actor),CrownBoardRules.UnitData(actor).VisualId,e);
                    var frame=idle.Frames[0];
                    UnitDrawing(animatedActor).Pose(Sprite(frame.SpriteKey),frame,e.ActorFacingLeft);
                }
                else if(e.Kind==CrownEventKind.SkillAnimation && !string.IsNullOrEmpty(e.SubjectId))
                {
                    var clip=component.Animations.Event(component,e.SubjectId,CrownBoardRules.UnitData(actor).VisualId,e);
                    int frame=CrownPresentation.SkillAnimationFrame(clip,seconds);
                    RunAnimationEvents(clip,actionSoundFrame,frame,false,actor,null,e);actionSoundFrame=frame;
                    UnitDrawing(animatedActor).Pose(Sprite(clip.Frames[frame].SpriteKey),clip.Frames[frame],CrownPresentation.FacesLeft(component,actor.Id));
                    var style=CrownPresentation.Style(component,clip,e,actor,target);
                    style.Overlay.BindOrigin(clip.ActionSettings,frame);
                    var displacement=Vector2.zero;
                    if(style.Displacement.Enabled && e.Target==e.Actor)
                    {
                        var skillTravel=style.Displacement.Travel(e,seconds);
                        var correction=new Vector2(e.DisplacementOrigin.X-actor.Cell.X,actor.Cell.Y-e.DisplacementOrigin.Y)*48;
                        displacement=skillTravel+correction;
                    }
                    UnitDrawing(animatedActor).Present(style,seconds,actor,target,displacement:displacement);
                    if(style.Echo.FollowDisplacement)
                        UnitDrawing(animatedActor).ShowPoseEcho(style.Echo,seconds,style.Displacement.Travel(e,seconds));
                    DrawActorOverlay(UnitDrawing(animatedActor),style,seconds,actor,target,e);
                    skillStyle=style;
                }
                if(e.Kind is CrownEventKind.Summon or CrownEventKind.SummonCompleted or CrownEventKind.Depart)
                {
                    var clip=CrownAnimationRules.OptionalEvent(component,e.Kind==CrownEventKind.Depart?"Departure":"Spawn",actor,e);
                    if(clip!=null)UnitDrawing(animatedActor).Pose(Sprite(clip.Frames[clip.FrameAt(seconds)].SpriteKey),clip.Frames[clip.FrameAt(seconds)],CrownPresentation.FacesLeft(component,actor.Id));
                }
                if(CrownProjectileSystem.IsAttack(e) && art!=null && e.ChainIndex<=1)
                {
                    ApplyActionPose(UnitDrawing(animatedActor),actor,e,seconds);
                }
                if(art!=null && (hasTarget || e.Kind==CrownEventKind.ScatterMiss))
                    CrownProjectileSystem.RunAnimationEvents(component,e,actor,target,this);
                if(art!=null && (hasTarget || e.Kind==CrownEventKind.ScatterMiss) && component.Projectile.Visible && component.ScatterEventIndices.Count<2)
                {
                    if(component.Projectile.PelletCount==0)DrawProjectile(CombatProjectile,component.Projectile,seconds,map);
                    for(int i=0;i<component.Projectile.PelletCount;i++)
                        DrawProjectile(CombatScatterProjectiles[i],component.ScatterProjectiles[i],seconds,map);
                    DrawProjectileTether(component.Projectile,seconds,map);
                }
            }
            if(e.IsBuildingAttack && hasTarget && component.Projectile.Visible)
                DrawProjectile(CombatProjectile,component.Projectile,seconds,map);
            if(hasActor && (e.HitPresentation&CrownHitPresentationOptions.DewBlessing)!=0)
                BlessingSound(1u<<23,"Crown_Musa_DewChimes",.53f);
            if(hasActor && (e.HitPresentation&CrownHitPresentationOptions.Foresight)!=0)
                BlessingSound(1u<<23,"Crown_Musa_Rewind",.64f);
            var cueAttack=CrownAttackCsvData.Find(e.AttackId);
            if(hasActor && hasTarget && cueAttack?.ReleaseSound.Key!=null)
            {
                bool chain=component.ScatterEventIndices.Count>1;
                var first=chain?component.ScatterProjectiles[0]:component.Projectile;
                if(first.HasProjectile && seconds>=first.ReleaseTime)
                    BlessingSound(cueAttack.BounceSound.Key==null?1u:1u<<23,cueAttack.ReleaseSound.Key,cueAttack.ReleaseSound.Volume);
                if(chain && cueAttack.BounceSound.Key!=null && seconds>=component.ScatterProjectiles[1].ReleaseTime)
                    BlessingSound(1u<<27,cueAttack.BounceSound.Key,cueAttack.BounceSound.Volume);
            }
            // The first visible flight frame and the impact use independent per-event audio guards.
            if(hasActor && (CrownDeliveryEffects.IsPotion(e.Delivery) || (hasTarget && e.Delivery is CrownDelivery.Apple or CrownDelivery.Banana)) &&
                seconds<impact && !component.PresentationBlocked && (CombatCursor.SpellReleaseCues&1)==0)
            {
                CombatCursor.SpellReleaseCues|=1;
                PlayAnimationAudio("Crown_Sfx_BombRelease",.65f);
            }
            if(component.ScatterEventIndices.Count<2 && (hasActor || hasTarget || e.Kind==CrownEventKind.ScatterMiss) && seconds>=impact && (soundedRevision!=component.PresentationRevision || soundedEvent!=component.PresentationIndex))
            {
                soundedRevision=component.PresentationRevision;soundedEvent=component.PresentationIndex;
                if(hasTarget && e.ShieldLoss>0 && e.ShieldAfter==0)
                    UnitDrawing(target.Id)?.ShowShieldPulse(true);
                bool customHealAudio=e.Kind==CrownEventKind.Heal && actor!=null && CrownProjectileSystem.IsAttack(e) &&
                    !string.IsNullOrEmpty(CrownAnimationRules.AttackDefinition(e,CrownBoardRules.UnitData(actor)).ReactionAudioKey);
                if(e.Delivery==CrownDelivery.Stall)PlayAnimationAudio("Crown_Market_StallDrop",.92f);
                else if(CrownDeliveryEffects.IsPotion(e.Delivery))PlayAnimationAudio("Crown_Market_Glass",.88f);
                else if(e.Delivery==CrownDelivery.Apple)PlayAnimationAudio("Crown_Market_AppleHit",.82f);
                else if(e.Delivery==CrownDelivery.Banana)PlayAnimationAudio("Crown_Market_BananaHit",.82f);
                else if(cueAttack?.ContactSound.Key==null && !e.ChainBlast && !customHealAudio && (actor==null || !CrownProjectileSystem.IsAttack(e) || CrownAnimationRules.Action(component,e,actor).Events.Length==0))
                    CrownAudio.PlayBattleEvent(e.Kind,this);
            }
            if(e.Kind==CrownEventKind.ScatterMiss && component.ScatterEventIndices.Count<2)DrawScatterImpact(e,actor,map,seconds,impact,CrownPresentation.Duration(component,e),art);
            if(component.ScatterEventIndices.Count>1)
            {
                int sweepIndex=-1;
                for(int i=0;i<component.ScatterEventIndices.Count;i++)
                {
                    var entry=component.PresentationEvents[component.ScatterEventIndices[i]];
                    float stoneImpact=CrownPresentation.ScatterImpactAt(component,i);
                    var victim=component.VisualUnits.Find(u=>u.Id==entry.Target);
                    if(seconds>=stoneImpact && !scatterImpactPlayed[i])
                    {
                        scatterImpactPlayed[i]=true;
                        if(victim!=null && entry.ShieldLoss>0 && entry.ShieldAfter==0)
                            UnitDrawing(victim.Id)?.ShowShieldPulse(true);
                        if(entry.Kind==CrownEventKind.ScatterMiss && (actor==null || CrownAnimationRules.Action(component,entry,actor).Events.Length==0))
                            CrownAudio.PlayBattleEvent(entry.Kind,this);
                    }
                    if(victim!=null &&
                        CrownPresentation.IsLatestImpact(component,i,stoneImpact,seconds))
                    {animatedTargets.Add(victim.Id);DrawEventTarget(entry,actor,victim,seconds,stoneImpact,t,art,map,ref scatterReactionFrames[i]);}
                    if(hasActor)
                    {
                        var flight=component.ScatterProjectiles[i];
                        if(flight.SurfaceDefinition?.SweepsGround==true)
                        {
                            if(flight.Visible && (sweepIndex<0 || flight.Length>component.ScatterProjectiles[sweepIndex].Length))sweepIndex=i;
                        }
                        else DrawProjectile(CombatScatterProjectiles[i],flight,seconds,map);
                    }
                    if(entry.Kind==CrownEventKind.ScatterMiss)
                        DrawScatterImpact(entry,actor,map,seconds,stoneImpact,CrownPresentation.ScatterDuration(component,i),art,CombatScatterImpacts[i]);
                }
                if(sweepIndex>=0)
                    DrawProjectile(CombatScatterProjectiles[sweepIndex],component.ScatterProjectiles[sweepIndex],seconds,map);
            }
            // A self-targeted skill animation already owns this drawing as its actor.
            // Empty target feedback would reset that authored pose to idle.
            else if(hasTarget && e.Kind!=CrownEventKind.Move && e.Kind!=CrownPresentation.ChargeContactKind && (target!=actor || e.Kind!=CrownEventKind.SkillAnimation))
            {
                animatedTarget=target.Id;int cursor=reactionFrame;
                var displacementImpact=CrownPresentation.DisplacementImpact(component,e);
                DrawEventTarget(displacementImpact??e,actor,target,seconds,displacementImpact.HasValue?0:impact,t,art,map,ref cursor,
                    displacementImpact.HasValue?e:(CrownBattleEvent?)null);
                reactionFrame=cursor;
                if((skillStyle.InteractionOverlay.Animation!=null || skillStyle.InteractionBackdrop.Animation!=null) &&
                    target!=null && target!=actor && UnitDrawing(target.Id) is {} receiver)
                {
                    var layer=skillStyle.InteractionBackdrop;
                    if(layer.Sample(seconds,out float local))
                    {
                        var effect=layer.Animation;
                        int index=effect.FrameAt(layer.VisualTime(local,false));
                        receiver.AnimationBackdrop(Sprite(effect.Frames[index].SpriteKey),layer,local,layer.OpacityAt(seconds));
                        RunAnimationEvents(effect,CombatCursor.BackdropFrame,index,false,target,actor,e);
                        CombatCursor.BackdropFrame=index;
                    }
                    else receiver.ClearAnimationBackdrop();
                    if(skillStyle.InteractionOverlay.Animation!=null)
                        DrawOverlayLayer(receiver,skillStyle.InteractionOverlay,skillStyle,seconds,actor,target,e,false);
                }
            }
            if(areaEnd>component.PresentationIndex)
                DrawSharedDamageBatch(component.PresentationIndex+1,areaEnd,impact+(e.ChainBlast?CrownChainBlast.HitDelay:0),observer,map,includeSource:true);
        }
        private void DrawSharedDamageBatch(int first,int end,float impact,int observer,CrownMapDefinition map,bool includeSource)
        {
            float seconds=component.PresentationTime;
            if(seconds<impact)return;
            var art=DataApi.GetData<CrownPresentationData>();
            float progress=Mathf.Clamp01((seconds-impact)/CrownPresentation.FeedbackSeconds);
            // Simultaneous hits share an impact time. The newest journal entry owns each unit's pose and effects.
            for(int i=end-1;i>=first;i--)
            {
                var result=component.PresentationEvents[i];
                if(!CrownPresentation.IsDamage(result) && result.Kind!=CrownEventKind.AreaHeal && result.Kind!=CrownEventKind.Heal)continue;
                var victim=component.VisualUnits.Find(u=>u.Id==result.Target);
                if(victim==null || !animatedTargets.Add(victim.Id))continue;
                var source=includeSource?component.VisualUnits.Find(u=>u.Id==result.Actor):null;
                bool started=CombatCursor.AreaReactionFrames.TryGetValue(victim.Id,out int cursor);
                if(!started)
                {
                    cursor=-1;
                    if(result.ShieldLoss>0 && result.ShieldAfter==0)UnitDrawing(victim.Id)?.ShowShieldPulse(true);
                }
                if(component.ImpactShown && result.Kind==CrownEventKind.Heal)UnitDrawing(victim.Id)?.ShowImmediateHealth(victim);
                DrawEventTarget(result,source,victim,seconds,impact,progress,art,map,ref cursor);
                CombatCursor.AreaReactionFrames[victim.Id]=cursor;
            }
        }

        private CrownCombatEffectsController FindCombatEffects(CrownPresentationTrack track)
        {
            using var profile=combatEffectsMarker.Auto();
            if(track==null)return null;
            for(int i=0;i<m_View.CombatEffects.ItemWrapper.Count;i++)
            {
                var item=m_View.CombatEffects.GetItem<CrownCombatEffectsController>(i);
                if(item.Track==track && item.TrackRevision==track.Revision)return item;
            }
            return null;
        }
        private static string SpRecoveryFeedback(CrownBattleEvent e)
            =>"<color=#55AFFF>"+(string.IsNullOrEmpty(e.SpFeedbackLocKey)?"+"+e.SpChange+" SP":LocApi.GetLocText(e.SpFeedbackLocKey,e.SpChange))+"</color>";

        private void DrawEventTarget(CrownBattleEvent e,CrownUnitState actor,CrownUnitState target,float seconds,float impact,float t,CrownPresentationData art,CrownMapDefinition map,ref int targetReactionFrame,CrownBattleEvent? displacement=null)
        {

                int animatedTarget=target.Id;if(UnitDrawing(animatedTarget)==null)return;
                if(CrownPresentation.IsFoodRecovery(e))
                {
                    var drawing=UnitDrawing(animatedTarget);
                    drawing.SetFeedbackRegion(spriteViewport,NavigationRect());
                    drawing.ShowFeedback("<sprite name=\"Food\">+"+e.SpChange,t,false,riseFromBody:true);
                    return;
                }
                if(!string.IsNullOrEmpty(e.ImpactTask) && seconds>=impact &&
                    !component.PresentationBlocked && CombatCursor.ImpactTaskTargets.Add((animatedTarget,e.StrikeIndex,e.ImpactTask)))
                {
                    var context=TaskApi.CreateContext<TaskContextCrownAnimationEvent>();
                    try
                    {
                        context.Actor=actor;context.Interaction=target;context.CombatEvent=e;context.AudioOutput=impactAudio;
                        if(TaskApi.RunImmediate(e.ImpactTask,context)!=ETaskRunState.Succeeded)
                            throw new System.InvalidOperationException("Impact presentation failed: "+e.ImpactTask);
                        if(context.ShaderPresentation!=null)
                            UnitDrawing(animatedTarget).StartImpactOverlay(component,context.ShaderPresentation);
                    }
                    finally { context.CollectToPool(); }
                }
                var dewStyle=CrownPresentation.DewHealingStyle(e);
                var impactAttack=dewStyle??(actor!=null && (CrownProjectileSystem.IsAttack(e) || e.Kind==CrownEventKind.AreaDamage && !string.IsNullOrEmpty(e.AttackId))
                    ?CrownAnimationRules.AttackDefinition(e,CrownBoardRules.UnitData(actor)):null);
                float feedbackAge=seconds-impact-(dewStyle!=null?CrownPresentation.DewFeedbackDelay:0);
                UnitDrawing(animatedTarget).SetFeedbackRegion(spriteViewport,NavigationRect());
                string feedback="";
                if(feedbackAge>=0)
                {
                    if(e.Kind==CrownEventKind.KillFood)feedback=BbxCommon.LocApi.GetLocText("CROWN_WOLF_FOOD_LOG",e.FoodDelta);
                    if(e.Kind==CrownEventKind.Alchemy)feedback=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0542")+e.GoldDelta;
                    else if(e.Kind==CrownEventKind.Heal || e.Kind==CrownEventKind.AreaHeal)
                    {
                        feedback="+"+(-e.HpLoss);
                        for(int i=component.PresentationIndex+1,end=CrownPresentation.AreaBatchEnd(component,e);i<end;i++)
                        {
                            var result=component.PresentationEvents[i];
                            if(result.Kind==CrownEventKind.SpRestore && result.Target==e.Target)feedback+="\n"+SpRecoveryFeedback(result);
                        }
                    }
                    else if(e.Kind==CrownEventKind.SpRestore)feedback=SpRecoveryFeedback(e);
                    else if(e.Kind==CrownEventKind.TerritoryDamage)feedback=LocApi.GetLocText(e.SubjectId)+" −"+e.HpLoss;
                    else if(CrownEventKind.IsCombatDamage(e.Kind))feedback=(e.Kind==CrownEventKind.Counter?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0543"):"")+((e.ShieldLoss+e.TemporaryShieldLoss)>0?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0544")+(e.ShieldLoss+e.TemporaryShieldLoss)+" ":"")+(e.HpLoss>0?"−"+e.HpLoss:(e.ShieldLoss+e.TemporaryShieldLoss)==0?"0":"");
                }
                CrownAnimationData landing=null;
                if(component.PresentationIndex>=0 && component.PresentationIndex<component.PresentationEvents.Count)
                {
                    var current=component.PresentationEvents[component.PresentationIndex];
                    if(current.AreaFlightSeconds>0 && !CrownPresentation.IsFatalImpact(e))
                        landing=LandingDuringHit(current,target);
                    if(current.Kind==CrownPresentation.ChargeContactKind && current.Actor==target.Id && !CrownPresentation.IsFatalImpact(e))
                    {
                        // The contact actor already drew the frozen stride. Keep damage feedback independent of body pose.
                        UnitDrawing(animatedTarget).ShowFeedback(feedback,t,e.EmpoweredDamage && e.HpLoss+e.ShieldLoss+e.TemporaryShieldLoss>0);
                        return;
                    }
                }
                float alpha=e.Kind==CrownEventKind.Depart?1-t:e.Kind is CrownEventKind.Summon or CrownEventKind.SummonCompleted?t:1;
                bool damaging=CrownPresentation.IsDamage(e);
                bool muteEventHit=(e.HitPresentation&CrownHitPresentationOptions.MuteSound)!=0;
                bool muteAllHit=muteEventHit || impactAttack?.MuteHitSound==true;
                if(!muteAllHit && seconds>=impact)
                {
                    PlayBlessingImpact(e.HitPresentation);
                    var soundAttack=CrownAttackCsvData.Find(e.AttackId);
                    if(soundAttack?.ContactSound.Key!=null)
                    {
                        bool bounce=e.ChainIndex>1 && soundAttack.BounceContactSound.Key!=null;
                        var sound=bounce?soundAttack.BounceContactSound:soundAttack.ContactSound;
                        BlessingSound(1u<<(bounce?28:26),sound.Key,sound.Volume);
                    }
                }
                bool muteHit=muteAllHit || (e.HitPresentation&CrownHitPresentationOptions.MuteDefaultSound)!=0;
                bool replaceImpact=(e.HitPresentation&CrownHitPresentationOptions.ReplaceImpactEffect)!=0;
                var reaction=art==null?default:CrownPresentation.ResolveHitReaction(component,e,target,actor);
                bool reacting=reaction.Enabled;
                float reactionTime=seconds-impact;
                if(reacting && reactionTime>=0)alpha*=reaction.OpacityAt(reactionTime);
                var reactionShader=CrownPresentation.ReactionShader(e,actor);
                bool burningTick=CrownPresentation.IsBurningTick(e);
                bool elemental=(reacting || burningTick) && (reactionShader!=null || CrownPresentation.ElementalReactionSeconds(e.HitType)>0) &&
                    e.HpLoss+e.ShieldLoss+e.TemporaryShieldLoss>0;
                bool healing=e.Kind is CrownEventKind.Heal or CrownEventKind.AreaHeal;
                bool sharedHealing=healing && (string.IsNullOrEmpty(impactAttack?.ImpactAnimationGroupId) ||
                    impactAttack.ImpactAnimationGroupId=="Shared_Effects_HealingImpact");
                bool healingLayer=sharedHealing || healing && reactionShader!=null;
                bool centeredFireblast=CrownPresentation.IsCenteredFireblast(e);
                float effectSpanSeconds=centeredFireblast?CrownPresentation.FireblastEffectSeconds:
                    reactionShader is { Duration: >0 }?reactionShader.Duration:
                    sharedHealing?CrownPresentation.FeedbackSeconds:CrownPresentation.ElementalEffectSeconds(e.HitType);
                bool showElement=!burningTick && !replaceImpact && (elemental || healingLayer) && reactionTime>=0 && reactionTime<effectSpanSeconds;
                var dewAudioKey=dewStyle!=null?e.DewHealingAudioKey:null;
                var audioKey=string.IsNullOrEmpty(dewAudioKey)?impactAttack?.ReactionAudioKey:dewAudioKey;
                bool customAudio=!string.IsNullOrEmpty(audioKey);
                bool useElementalSound=customAudio || elemental && reactionShader?.UseImpactAudio!=true;
                var strikeMotion=Vector2.zero;
                var movement=displacement??e;
                if(reacting && reaction.InFlight)strikeMotion=reaction.FlightAt(reactionTime);
                else if(movement.HasDisplacement)
                {
                    var style=default(CrownAnimationPresentationStyle);
                    if(movement.Kind==CrownEventKind.SkillAnimation && actor!=null && !string.IsNullOrEmpty(movement.SubjectId))
                        style=CrownPresentation.Style(component,component.Animations.Event(component,movement.SubjectId,CrownBoardRules.UnitData(actor).VisualId,movement),movement,actor,target);
                    if(style.Displacement.Enabled)
                        strikeMotion=new Vector2(movement.DisplacementOrigin.X-target.Cell.X,target.Cell.Y-movement.DisplacementOrigin.Y)*48+style.Displacement.Travel(movement,seconds);
                    else
                    {
                        float flight=Mathf.Clamp01(seconds/CrownPresentation.Duration(component,movement));
                        strikeMotion=DisplacementPosition(movement,flight)-new Vector2(target.Cell.X,-target.Cell.Y)*48;
                    }
                }
                bool flash=!elemental && !reaction.DedicatedDeath && (reacting || e.Kind==CrownEventKind.TerritoryDamage) &&
                    seconds>=impact && seconds<impact+CrownAttackTimeline.FlashSeconds;
                if(e.Kind==CrownEventKind.Summon && e.Spawn?.IsCompanionRelease==true)
                {
                    DrawReleasedWolf(UnitDrawing(animatedTarget),e,map,seconds);
                    return;
                }
                UnitDrawing(animatedTarget).Animate(strikeMotion,alpha,feedback,Mathf.Clamp01(feedbackAge/CrownPresentation.FeedbackSeconds),flash,empowered:e.EmpoweredDamage && damaging && (e.HpLoss+e.ShieldLoss+e.TemporaryShieldLoss)>0,blueFlash:e.Kind==CrownEventKind.TerritoryDamage,holdIdle:burningTick || reaction.KeepIdle,elemental:showElement,shake:(e.HitPresentation&CrownHitPresentationOptions.KeepPosition)==0);
                if(landing!=null)DrawLandingPose(animatedTarget,landing,reactionTime);
                if(target==actor && CrownProjectileSystem.IsAttack(e) && art!=null && e.ChainIndex<=1 &&
                    (e.HitPresentation&CrownHitPresentationOptions.Simultaneous)==0)
                    ApplyActionPose(UnitDrawing(animatedTarget),actor,e,seconds);
                if(art!=null)
                {
                    var stats=CrownBoardRules.UnitData(target);var poses=art.Find(stats.VisualId);
                    if(reacting && reactionTime>=0 && reaction.KeepIdle && !component.PresentationBlocked)
                        CrownPresentation.PlayDeathAudio(reaction,target.Id,reactionTime,CombatCursor.DeathSoundUnits,impactAudio);
                    if(reacting && reactionTime>=0 && !reaction.KeepIdle && (!elemental || reaction.Fatal || reactionTime<reaction.Duration))
                    {
                        var reactionClip=reaction.Animation;
                        // A landing replaces recoil, preserving the hit sound, flash and damage number.
                        if(landing==null)
                        {
                            var frame=!reaction.Fatal && reactionTime>=reaction.Duration
                                ?component.Animations.Event(component,CrownAnimationRules.IdleGroup(target),poses.UnitId,e).Frames[0]:reactionClip.Frames[reaction.DedicatedDeath || centeredFireblast?reactionClip.FrameAt(reactionTime):0];
                            UnitDrawing(animatedTarget).Pose(Sprite(frame.SpriteKey),frame,CrownPresentation.FacesLeft(component,target.Id));
                            float motionTime=reactionTime;
                            if(!elemental && CrownPresentation.IsMultiStrike(e))
                            {
                                CrownPresentation.ReactionWindow(component,e,out float firstImpact,out _);
                                motionTime=seconds-firstImpact;
                            }
                            UnitDrawing(animatedTarget).Present(reaction.Style,reactionTime,target,actor,motionTime,strikeMotion,reaction.EchoOnly);
                        }
                        if(!component.PresentationBlocked)
                            CrownPresentation.PlayDeathAudio(reaction,target.Id,reactionTime,CombatCursor.DeathSoundUnits,impactAudio);
                        int soundFrame=reaction.DedicatedDeath?reactionClip.FrameAt(reactionTime):0;
                        if((!elemental || reaction.DedicatedDeath) && !reaction.EchoOnly && soundFrame>=0 && !component.PresentationBlocked && e.Kind!=CrownEventKind.TerritoryDamage)
                        {
                            RunAnimationEvents(reactionClip,targetReactionFrame,soundFrame,false,target,actor,e,muteAudio:muteHit && !reaction.DedicatedDeath);
                            targetReactionFrame=soundFrame;
                        }
                    }
                }
                if(showElement)
                    UnitDrawing(animatedTarget).ShowElementalHit(healingLayer?CrownHitType.HealingLight:e.HitType,
                        reactionTime,effectSpanSeconds,alpha,reactionShader,
                        centeredFireBurst:centeredFireblast);
                // All drops in a shared recovery land on one beat, with a single contact sound.
                int soundTarget=dewStyle==null ? target.Id : -1;
                if((showElement || (customAudio || burningTick) && reactionTime>=0) && useElementalSound && !muteAllHit && (!muteHit || customAudio || !string.IsNullOrEmpty(impactAttack?.ReactionAudioTask)) &&
                    !component.PresentationBlocked && CombatCursor.ElementalSoundHits.Add((soundTarget,e.StrikeIndex)))
                {
                    var audioTask=string.IsNullOrEmpty(dewAudioKey)?impactAttack?.ReactionAudioTask:null;
                    if(!string.IsNullOrEmpty(audioTask))CrownAudio.PlayTask(audioTask,this);
                    else
                    {
                        var options=AudioPlayOptions.Default;
                        options.GroupKey="Combat";
                        if(customAudio)
                        {
                            options.Volume=impactAttack.ReactionAudioVolume;
                            PlayAnimationAudio(audioKey,options,defaultCombatCursor.ReactionSounds);
                        }
                        else PlayElementalImpact(e.HitType,options);
                    }
                }
                string impactGroup=impactAttack?.ImpactAnimationGroupId;
                bool centerImpact=impactAttack?.ImpactAtTargetCenter==true;
                if(!replaceImpact && art!=null && (!elemental || centerImpact) && seconds>=impact && !string.IsNullOrEmpty(impactGroup))
                {
                    var effectClip=component.Animations.Event(component,impactGroup,CrownBoardRules.UnitData(actor).VisualId,e);
                    float effectSeconds=seconds-impact;
                    int frame=effectClip.FrameAt(effectSeconds);
                    var effectStyle=string.IsNullOrEmpty(effectClip.PresentationTaskKey)?default:
                        component.Animations.Style(component,effectClip,e,target,actor,false,false);
                    var ground=effectStyle.GroundImpact;
                    if(!component.PresentationBlocked)
                    {
                        RunAnimationEvents(effectClip,impactSoundFrame,frame,false,target,actor,e,
                            muteAudio:muteEventHit || !ground.HasValue && (muteHit || useElementalSound));
                        impactSoundFrame=frame;
                    }
                    Vector2? groundMapPoint=ground.HasValue
                        ?MapPoint(ground.Value.Cell,map)+ground.Value.OffsetInCells*48
                        :null;
                    bool showImpact=!sharedHealing && reactionShader?.ReplaceFrames!=true && effectSeconds<effectClip.ImpactDuration;
                    UnitDrawing(animatedTarget).AnimationEffect(showImpact?Sprite(effectClip.Frames[frame].SpriteKey):null,
                        effectClip,effectSeconds,healing:e.Kind==CrownEventKind.Heal || e.Kind==CrownEventKind.AreaHeal,
                        fadeLastFrame:!ground.HasValue,groundPoint:groundMapPoint-UnitPoint(target,map),mirror:ground?.Mirror??false,
                        sizeMultiplier:effectStyle.ImpactSizeMultiplier,alignToFeet:effectStyle.AlignImpactToFeet,
                        alignToTargetCenter:centerImpact,unitFrame:ground.HasValue?-1:frame);
                    if(showImpact && groundMapPoint.HasValue && !string.IsNullOrEmpty(effectClip.GroundTetherSpriteKey) &&
                        activeCombatEffects!=null && UnitDrawing(actor.Id)!=null)
                    {
                        var placement=ground.Value;
                        var pose=CrownPresentation.SampleActionPose(component,e,actor,seconds);
                        if(pose.Clip.ActionSettings.OverrideTetherOrigin)
                        {
                            var model=art.Find(CrownBoardRules.UnitData(actor).VisualId);
                            var delta=pose.Clip.EffectOffset(impactAttack?.AttackEffectBlackboard);
                            var hand=model.EffectPoint(pose.Clip.ActionSettings.EffectOrigin(pose.Frame,delta,true),placement.Mirror);
                            var origin=UnitPoint(actor,map)+hand+pose.Style.Motion.At(pose.MotionTime,placement.Mirror,actor,target)*48;
                            var attachment=effectClip.GroundTetherAttachment-effectClip.GroundAnchor;
                            if(placement.Mirror)attachment.x=-attachment.x;
                            var end=groundMapPoint.Value+attachment*(effectClip.EffectSize*effectClip.Frames[frame].Scale);
                            activeCombatEffects.DrawTether(origin,end,Sprite(effectClip.GroundTetherSpriteKey),effectClip.GroundTetherLinkSize);
                        }
                    }
                }
                if(!replaceImpact && art!=null && !elemental && !e.SuppressHitReaction && seconds>=impact && string.IsNullOrEmpty(impactGroup) && !CrownPresentation.PoseAttack(component,e) && (damaging || e.Kind==CrownEventKind.ScatterMiss || e.Kind==CrownEventKind.Command))
                {
                    var direction=actor==null?Vector2.right:MapPoint(e.Cell,map)-UnitPoint(actor,map);
                    string effect=e.Kind==CrownEventKind.ScatterMiss?art.Smash:e.Kind==CrownEventKind.Heal || e.Kind==CrownEventKind.Command?art.Spell:
                        CrownPresentation.FlightForStrike(component,e).SpriteKey==art.Arrow?art.Arrow:art.Impact(actor);
                    var tint=e.Kind==CrownEventKind.Heal?new Color(.5f,1,.75f):(e.ShieldLoss+e.TemporaryShieldLoss)>0?new Color(.45f,.8f,1):Color.white;
                    float effectSpan=e.Kind==CrownEventKind.Scatter?CrownPresentation.FeedbackSeconds:Mathf.Max(.001f,CrownPresentation.Duration(component,e)-impact);
                    float effectTime=Mathf.Clamp01((seconds-impact)/effectSpan);
                    UnitDrawing(animatedTarget).Impact(Sprite(effect),effectTime,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg,tint);
                }
                    }
        private void PlayElementalImpact(CrownHitType type,AudioPlayOptions options)
        {
            PlayAnimationAudio("Crown_ElementalHit_"+type,options);
            if(type is not (CrownHitType.FireLight or CrownHitType.FireHeavy))return;
            bool heavy=type==CrownHitType.FireHeavy;
            options.Volume=heavy?.2795f:.208f;
            PlayAnimationAudio(heavy?"Crown_Hit_Heavy":"Crown_Hit_Light",options);
        }
        private void DrawProjectile(CrownSpriteVisual image,CrownProjectileFlight flight,float seconds,CrownMapDefinition map)
        {
            if(!flight.Visible)return;
            if(flight.SurfaceDefinition!=null)
            {
                DrawProjectileSurface(image,flight,seconds,map);
                return;
            }
            BindProjectileSprite(image,CrownProjectileSystem.SpriteKey(flight,seconds));
            if(flight.Beam)
            {
                var delta=(flight.Position-flight.Start)*48;
                image.preserveAspect=false;
                image.rectTransform.sizeDelta=new Vector2(Mathf.Max(1,delta.magnitude),flight.Size);
                image.rectTransform.anchoredPosition=MapPoint(new CrownCell(0,0),map)+(flight.Start+flight.Position)*24;
                image.rectTransform.localScale=Vector3.one;
                image.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
                float fade=flight.Arrived&&flight.BeamHoldSeconds>0?
                    1-Mathf.Clamp01((seconds-flight.ReleaseTime-flight.FlightSeconds)/flight.BeamHoldSeconds):1;
                image.color=new Color(1,1,1,fade*Mathf.Lerp(.3f,1,CrownPreferences.Current.Flash));
                return;
            }
            PlaceFlyingSprite(image,flight.Size,MapPoint(default,map)+flight.Position*48,
                flight.MirrorSprite,flight.RotationAt(seconds),new Color(1,1,1,Mathf.Lerp(.3f,1,CrownPreferences.Current.Flash)));
        }
        private void BindProjectileSprite(CrownSpriteVisual image,string key)
        {
            if(image.material!=null){image.material=null;image.sprite=null;}
            animationImages.Bind(image,Sprite(key));
            if(image.sprite==null)throw new System.InvalidOperationException("Missing projectile sprite: "+key);
            image.enabled=true;
        }
        private static void PlaceFlyingSprite(CrownSpriteVisual image,float size,Vector2 position,bool mirror,float angle,Color tint)
        {
            image.preserveAspect=true;
            image.rectTransform.sizeDelta=Vector2.one*size;
            image.rectTransform.anchoredPosition=position;
            image.rectTransform.localScale=new Vector3(mirror?-1:1,1,1);
            image.rectTransform.localRotation=Quaternion.Euler(0,0,angle);
            image.color=tint;
        }
        private MaterialPropertyBlock projectileProperties;
        private static readonly int projectilePlayback=Shader.PropertyToID("_Playback"), projectileImpact=Shader.PropertyToID("_Impact");
        private static readonly int projectileBeamSpan=Shader.PropertyToID("_BeamSpan");
        private static readonly int projectileImpactAge=Shader.PropertyToID("_ImpactAge");
        private void DrawProjectileSurface(CrownSpriteVisual image,CrownProjectileFlight flight,float seconds,CrownMapDefinition map)
        {
            var row=flight.SurfaceDefinition;
            float age=seconds-flight.ReleaseTime;
            float progress=Mathf.InverseLerp(flight.TravelStart,flight.ReleaseTime+flight.FlightSeconds,seconds);
            float opacity=Mathf.Lerp(.3f,1,CrownPreferences.Current.Flash);
            float sinceHit=age-flight.FlightSeconds;
            if(flight.Beam && sinceHit>0 && flight.BeamHoldSeconds>0)opacity*=1-Mathf.Clamp01(sinceHit/flight.BeamHoldSeconds);
            var shader=row.Shader;
            var size=Vector2.Scale(new Vector2(flight.Size,row.SurfaceHeight>0?row.SurfaceHeight:flight.Size),shader?.Size??Vector2.one);
            var center=flight.Position*48;
            float angle=flight.RotationAt(seconds);
            float phase=progress;
            if(age<0 && row.SurfaceCharge>0)phase=Mathf.Clamp01(1+age/row.SurfaceCharge);
            if(row.TrailOffset!=0)center-=flight.Tangent.normalized*(size.x*row.TrailOffset);
            if(row.HasDescent)
            {
                angle=0;
                // The sky surface's contact anchor is at the bottom of its quad.
                center+=Vector2.up*(size.y*.5f);
                phase=Mathf.Clamp01(age/row.DescentSeconds);
            }
            else if(flight.Beam)
            {
                center=(flight.Start+flight.End)*24;
                size.x=Mathf.Max(1,(flight.End-flight.Start).magnitude*48);
                if(row.VisualMode==CrownProjectileVisualMode.Fan)
                {
                    // Leave half a quad-height beyond the endpoint for the contact flame.
                    center+=flight.Tangent.normalized*(size.y*.25f);
                    size.x+=size.y*.5f;
                }
            }
            if(image.material!=row.Surface)
            {
                animationImages.Bind(image,null);
                image.material=row.Surface;
                image.texture=Texture2D.whiteTexture;
            }
            image.enabled=true;image.preserveAspect=false;
            image.rectTransform.sizeDelta=size;
            image.rectTransform.anchoredPosition=MapPoint(new CrownCell(0,0),map)+center;
            image.rectTransform.localScale=Vector3.one;
            image.rectTransform.localRotation=Quaternion.Euler(0,0,angle);
            image.color=Color.white;
            projectileProperties??=new MaterialPropertyBlock();
            projectileProperties.Clear();
            shader?.Apply(projectileProperties);
            if(row.MistTail>0)projectileProperties.SetFloat("_MistTail",Mathf.Min(row.MistTail,(flight.Position-flight.Start).magnitude*48/size.x));
            if(flight.Beam)projectileProperties.SetFloat(projectileBeamSpan,2*size.x/size.y);
            projectileProperties.SetVector(projectilePlayback,new Vector4(age,phase,opacity*(shader?.Opacity??1),flight.Revision%31));
            projectileProperties.SetFloat(projectileImpact,sinceHit>=0 && row.SurfaceAfterglow>0?Mathf.Clamp01(sinceHit/row.SurfaceAfterglow):-1);
            projectileProperties.SetFloat(projectileImpactAge,sinceHit);
            image.Renderer.SetPropertyBlock(projectileProperties);
        }

        private void DrawProjectileTether(CrownProjectileFlight flight,float seconds,CrownMapDefinition map)
        {
            if(activeCombatEffects!=null && flight.Visible && !string.IsNullOrEmpty(flight.TetherKey))
                activeCombatEffects.DrawTether(flight,seconds,MapPoint(new CrownCell(0,0),map),Sprite(flight.TetherKey));
        }
        private static Vector2 UnitPoint(CrownUnitState unit,CrownMapDefinition map,CrownCell? anchor=null)
        {var footprint=CrownBoardRules.Footprint(unit,anchor??unit.Cell);var center=footprint.Center;return MapPoint(footprint.Anchor,map)+new Vector2((center.x-footprint.Anchor.X)*48,(footprint.Anchor.Y-center.y)*48);}
        internal static Vector2 MapPoint(CrownCell cell,CrownMapDefinition map)=>new Vector2((cell.X-(map.Width-1)*.5f)*48,((map.Height-1)*.5f-cell.Y)*48);
        private void ApplyActionPose(CrownUnitController tile,CrownUnitState actor,CrownBattleEvent e,float seconds)
        {
            using var profile=attackPoseMarker.Auto();
            var sample=CrownPresentation.SampleActionPose(component,e,actor,seconds);
            var target=component.VisualUnits.Find(u=>u.Id==sample.Event.Target);
            int identity=sample.Recovery?int.MaxValue:sample.Event.StrikeIndex;
            bool sequence=sample.Clip.ActionSettings.PlaySkillFrameSequence;
            bool newStrike=actionPoseStrike!=identity || actionSoundFrame<0;
            if(!sample.Recovery && (newStrike || sequence && sample.Frame>actionSoundFrame))
            {
                int previous=sequence?(newStrike?-1:actionSoundFrame):sample.Frame-1;
                RunAnimationEvents(sample.Clip,previous,sample.Frame,false,actor,target,sample.Event,
                    muteAudio:sample.Event.ChainBlast && !component.Projectile.HasProjectile);
                actionPoseStrike=identity;actionSoundFrame=sample.Frame;
            }
            var frame=sample.Clip.Frames[sample.Frame];
            bool attackFacing=sample.Clip.Kind==CrownAnimationKind.Action && !string.IsNullOrEmpty(sample.Event.AttackPoseGroup)
                ?sample.Event.AttackPoseMirror:CrownPresentation.FacesLeft(component,actor.Id);
            tile.PresentAction(Sprite(frame.SpriteKey),frame,attackFacing,sample,actor,target);
            DrawActorOverlay(tile,sample.Style,sample.Seconds,actor,target,sample.Event);
        }
        private void DrawContinuingPose()
        {
            var sample=component.ContinuingPose;
            if(sample.Clip==null)return;
            var e=sample.Event;
            int observer=CrownObserver.Player(component.State);
            if(UnitDrawing(e.Actor)==null)return;
            if(component.PresentationIndex<component.PresentationEvents.Count)
            {
                var next=component.PresentationEvents[component.PresentationIndex];
                if(next.Target==e.Actor && CrownPresentation.IsDamage(next) ||
                    next.Actor==e.Actor && (next.Kind is CrownEventKind.SkillAnimation or CrownEventKind.Move || CrownProjectileSystem.IsAttack(next)))return;
            }
            var actor=component.VisualUnits.Find(u=>u.Id==e.Actor);
            var tile=UnitDrawing(e.Actor);
            if(tile==null || actor==null || actor.Hp<=0)return;
            var target=component.VisualUnits.Find(u=>u.Id==e.Target);
            var frame=sample.Clip.Frames[sample.Frame];
            bool attackFacing=sample.Clip.Kind==CrownAnimationKind.Action && !string.IsNullOrEmpty(sample.Event.AttackPoseGroup)
                ?sample.Event.AttackPoseMirror:CrownPresentation.FacesLeft(component,actor.Id);
            tile.PresentAction(Sprite(frame.SpriteKey),frame,attackFacing,sample,actor,target);
            DrawActorOverlay(tile,sample.Style,sample.Seconds,actor,target,e,true);
            animatedTargets.Add(actor.Id);
        }
        private void DrawSummonEntrance(CrownUnitController tile,CrownAnimationData clip,CrownBattleEvent e,
            CrownUnitState actor,float seconds)
        {
            if(tile==null)return;
            var reveal=clip.ActionSettings.SpawnReveal;
            float alpha=reveal==Vector2.zero?1:Mathf.SmoothStep(0,1,Mathf.InverseLerp(reveal.x,reveal.y,seconds));
            tile.Animate(Vector2.zero,alpha,"",0);
            int index=clip.FrameAt(seconds);
            var frame=clip.Frames[index];
            bool smoke=clip.ImpactSurface!=null;
            var pose=frame;
            if(smoke || seconds>=clip.Duration)
            {
                var unit=CrownBoardRules.UnitData(actor);
                pose=component.Animations.Event(component,CrownAnimationRules.IdleGroup(actor),unit.VisualId,e).Frames[0];
            }
            tile.Pose(Sprite(pose.SpriteKey),pose,CrownPresentation.FacesLeft(component,actor.Id));
            if(!component.PresentationBlocked)
            {
                RunAnimationEvents(clip,actionSoundFrame,index,false,actor,actor,e);
                actionSoundFrame=index;
            }
            if(smoke)
                tile.AnimationEffect(Sprite(frame.SpriteKey),clip,seconds,actorSurface:true,unitFrame:index);
            else
                DrawActorOverlay(tile,CrownPresentation.Style(component,clip,e,actor,actor),seconds,actor,actor,e);
        }

        private void DrawActorOverlay(CrownUnitController tile,CrownAnimationPresentationStyle style,float seconds,
            CrownUnitState actor,CrownUnitState target,CrownBattleEvent e,bool continuing=false)
            =>DrawOverlayLayer(tile,style.Overlay,style,seconds,actor,target,e,continuing);

        private void DrawOverlayLayer(CrownUnitController tile,CrownAnimationOverlay overlay,CrownAnimationPresentationStyle style,float seconds,
            CrownUnitState actor,CrownUnitState target,CrownBattleEvent e,bool continuing)
        {
            if(!overlay.Sample(seconds,out float localTime)){tile.ClearAnimationEffect();return;}
            var effect=overlay.Animation;int frame=effect.FrameAt(localTime);
            var delta=new Vector2(e.AimCell.X-e.AimOrigin.x,e.AimOrigin.y-e.AimCell.Y);
            bool reverse=overlay.ReverseForAim(delta,CrownPresentation.FacesLeft(component,actor.Id));
            float visualTime=overlay.VisualTime(localTime,reverse);
            int visualFrame=effect.FrameAt(visualTime);
            bool areaOverlay=overlay.Placement==ECrownOverlayPlacement.ActorToCapturedArea;
            bool actorSurface=overlay.Shader!=null || effect.ImpactSurface!=null || effect.ImpactShader!=null;
            tile.AnimationEffect(Sprite(effect.Frames[visualFrame].SpriteKey),effect,actorSurface && areaOverlay?localTime:visualTime,overlay.OpacityAt(seconds),
                fadeSeconds:localTime,fadeLastFrame:overlay.FadeOutSeconds<=0,
                sizeMultiplier:style.ImpactSizeMultiplier,alignToFeet:style.AlignImpactToFeet,actorSurface:actorSurface,surfaceOverride:overlay.Shader);
            bool followMotion=actorSurface || overlay.UseFrameOrigin || overlay.OriginOffset!=Vector2.zero;
            if(areaOverlay)
            {
                if(e.AimArea.width<=0 || e.AimArea.height<=0)throw new System.InvalidOperationException("Area overlays require a captured cell rectangle");
                var areaCenter=new Vector2(e.AimArea.x+(e.AimArea.width-1)*.5f,e.AimArea.y+(e.AimArea.height-1)*.5f);
                var origin=CrownBoardRules.Footprint(actor).Center;
                var center=new Vector2(areaCenter.x-origin.x,origin.y-areaCenter.y)*48;
                var size=new Vector2(e.AimArea.width,e.AimArea.height)*48;
                tile.PlaceAnimationEffectToArea(overlay.OriginOffset,center,size,effect.GroundAnchor-effect.Frames[visualFrame].Offset/46,effect.Frames[visualFrame].Scale,overlay.AimMode==ECrownOverlayAimMode.HorizontalToCell &&
                    overlay.FacesLeftForAim(delta,CrownPresentation.FacesLeft(component,actor.Id)));
            }
            else if(overlay.AimMode!=ECrownOverlayAimMode.None)
            {
                if(!e.HasAimCell)throw new System.InvalidOperationException("Aimed overlays require a captured action aim");
                if(delta.sqrMagnitude<.0001f)throw new System.InvalidOperationException("Aimed overlay has no direction");
                if(overlay.AimMode==ECrownOverlayAimMode.CardinalToCell)delta=Mathf.Abs(delta.x)>Mathf.Abs(delta.y)?new Vector2(Mathf.Sign(delta.x),0):new Vector2(0,Mathf.Sign(delta.y));
                tile.PlaceAnimationEffect(overlay.OriginOffset,
                    overlay.AimMode==ECrownOverlayAimMode.HorizontalSweepToCell || overlay.AimMode==ECrownOverlayAimMode.HorizontalToCell?0:Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,reverse,followMotion:followMotion);
            }
            else if(followMotion)
                tile.PlaceAnimationEffect(overlay.OriginOffset,0,followMotion:true,mirrorWithPose:overlay.UseFrameOrigin && !actorSurface);
            bool interaction=overlay.Placement==ECrownOverlayPlacement.InteractionOrigin;
            int prior=interaction?CombatCursor.InteractionOverlayFrame:continuing?component.Playback.ContinuingOverlayFrame:overlaySoundFrame;
            RunAnimationEvents(effect,prior,frame,false,actor,target,e);
            if(interaction)CombatCursor.InteractionOverlayFrame=frame;
            else if(continuing)component.Playback.ContinuingOverlayFrame=frame;
            else overlaySoundFrame=frame;
        }
        private void RunAnimationEvents(CrownAnimationData clip,int previous,int current,bool loop,CrownUnitState actor,CrownUnitState interaction,CrownBattleEvent? combatEvent=null,bool muteAudio=false)
        {
            using var profile=frameEventsMarker.Auto();
            if(component.PresentationBlocked)return;
            foreach(var entry in clip.Events)
                if(CrownAnimationEvents.Crossed(entry.Frame,previous,current,clip.Frames.Length,loop))
                    CrownAnimationEvents.Trigger(clip,entry,actor,interaction,combatEvent,muteAudio?CrownAudio.MutedAnimationOutput:this);
        }
        public void PlayAnimationAudio(string key,float volume)
        {var options=AudioPlayOptions.Default;options.Volume=volume;PlayAnimationAudio(key,options);}
        public AudioHandle PlayAnimationAudio(string key,AudioPlayOptions options)
            =>PlayAnimationAudio(key,options,reactionSounds);
        // Direct one-shot impact sounds keep their tails when a combat track is recycled.
        private static AudioHandle PlayAnimationAudio(string key,AudioPlayOptions options,List<AudioHandle> sounds)
        {
            for(int i=sounds.Count-1;i>=0;i--)if(!AudioApi.IsPlaying(sounds[i]))sounds.RemoveAt(i);
            var handle=CrownAudio.PlayAnimationSound(key,options);
            if(handle.IsValid)sounds.Add(handle);
            return handle;
        }
        public void StopAnimationAudio(AudioHandle handle){AudioApi.Stop(handle);reactionSounds.Remove(handle);}
        private void ShowUpgradeOverlay(CrownSpriteVisual image,CrownAnimationData clip,float seconds,bool loop,Vector2 position,float alpha)
        {
            int index=loop?clip.PlaybackSequence.LoopFrameAt(seconds/clip.Duration)%clip.Frames.Length:clip.FrameAt(seconds);
            var frame=clip.Frames[index];var sprite=Sprite(frame.SpriteKey);var texture=sprite?.texture;
            animationImages.Bind(image,sprite);image.enabled=texture!=null;image.uvRect=frame.SourceUv;
            image.rectTransform.anchoredPosition=position+frame.Offset*clip.EffectSize;image.rectTransform.sizeDelta=Vector2.one*(clip.EffectSize*frame.Scale);
            image.color=new Color(1,1,1,alpha);
        }
        private void PanToEvent(Vector2 center)
        {
            if(component.PresentationBlocked)return;
            if(focusedRevision!=component.PresentationRevision || focusedEvent!=component.PresentationIndex)
            {
                focusedRevision=component.PresentationRevision;focusedEvent=component.PresentationIndex;
                focusStartTime=component.PresentationEvents[component.PresentationIndex].Kind is CrownEventKind.Captured or CrownEventKind.AreaBurst?0:component.PresentationTime;focusStart=spriteViewport.Pan;focusEnd=-center*spriteViewport.Zoom;
            }
            float phase=Mathf.Clamp01((component.PresentationTime-focusStartTime)/Mathf.Max(.001f,m_View.CameraPanDuration));
            spriteViewport.Pan=Vector2.LerpUnclamped(focusStart,focusEnd,m_View.CameraPanCurve.Evaluate(phase));
        }
        // Called after the framework InputSystem, so all consumers see this frame's hotkeys.
        public void HandleInput(float deltaTime)
        {
            if(EcsApi.GetSingletonRawComponent<CrownFrontEndComponent>()?.UiInputConsumedFrame==Time.frameCount)return;
            var s=component?.State;if(s==null)return;
            if(IsEditingText())return;
            if(Application.isFocused && !component.MapNavigationBlocked && Input.GetKeyDown(KeyCode.Tab))
                CrownPreferences.CycleBattleDisplayMode();
            if(recruitUnit!=null)
            {
                if(Input.GetMouseButtonDown(1) || CrownPreferences.Pressed(CrownHotkey.Cancel)){CancelRecruitPlacement();return;}
                if(CrownPreferences.Pressed(CrownHotkey.EndTurn))CancelRecruitPlacement();
                else{NavigateMapFromKeyboard(deltaTime);return;}
            }
            if(component.UiBlockers>0 || component.TurnBannerPending){NavigateMapFromKeyboard(deltaTime);return;}
            bool cancel=CrownPreferences.Pressed(CrownHotkey.Cancel);
            if(s.Phase==CrownPhase.Presenting && !CanAct()){if(cancel && CrownPresentation.Skip(component))StopConstructionAudio();NavigateMapFromKeyboard(deltaTime);return;}
            if(cancel)
            {
                if(m_View.ToolPanel.activeSelf){toolDropdown.Dismiss();return;}
                if(CancelHeroMenu())return;
                if((villageFromToolbar?m_View.HeadquartersMenu:m_View.VillageActions).gameObject.activeSelf)
                {
                    if(villageFromToolbar)Dismiss();else CloseVillageActions();
                    return;
                }
                if(CancelSkillSelection())return;
                var selectedUnit=s.Units.Find(u=>u.Id==selected);
                if(pending.HasValue || hovered.HasValue || selectedUnit!=null && !destination.Equals(selectedUnit.Cell)){Cancel();return;}
                if(selected>=0){ClearSelection();RefreshBoard(selectionOnly:true);return;}
                UiApi.GetUiController<CrownPauseController>().Show();return;
            }
            if(component.UnitOrdersLocked){NavigateMapFromKeyboard(deltaTime);return;}
            if(pending.HasValue)return;
            if(HandleSkillHotkey())return;
            if(CrownPreferences.Pressed(CrownHotkey.EndTurn))Prepare(CrownActionKind.EndTurn);
            if(CrownPreferences.Pressed(CrownHotkey.NextUnit))
            {
                var available=s.Units.FindAll(u=>u.Owner==s.CurrentPlayer && !u.Acted);available.Sort((a,b)=>a.Id.CompareTo(b.Id));
                if(available.Count>0 && CrownObserver.CanControl(s))
                {
                    int index=available.FindIndex(u=>u.Id==selected),step=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift)?-1:1;
                    index=index<0?(step>0?0:available.Count-1):(index+step+available.Count)%available.Count;ClickCell(available[index].Cell);FocusSelection();
                }
            }
            NavigateMapFromKeyboard(deltaTime);
        }
        private void UpdateGridVisibility()
        {
            bool visible=CrownPreferences.Current.BattleDisplayMode!=CrownBattleDisplayMode.HideUnitUiAndGrid ||
                CrownPreferences.BattleDetailsHeld;
            if(m_View.MapGrid.enabled!=visible)m_View.MapGrid.enabled=visible;
        }
        private void NavigateMapFromKeyboard(float deltaTime)
        {
            if(!CanNavigate())return;
            if(CrownPreferences.Pressed(CrownHotkey.Focus))FocusSelection();
            var p=CrownPreferences.Current;
            Vector2 direction=new Vector2((CrownPreferences.Held(CrownHotkey.PanLeft)?1:0)-(CrownPreferences.Held(CrownHotkey.PanRight)?1:0),(CrownPreferences.Held(CrownHotkey.PanDown)?1:0)-(CrownPreferences.Held(CrownHotkey.PanUp)?1:0));
            if(direction!=Vector2.zero){spriteViewport.Pan+=direction*p.PanSpeed*deltaTime;ClampMap();}
        }
        private static bool IsEditingText()
        {
            var focus=EventSystem.current?.currentSelectedGameObject;
            return focus!=null && (focus.GetComponent<TMPro.TMP_InputField>()!=null || focus.GetComponent<UnityEngine.UI.InputField>()!=null);
        }
        private bool CanNavigate()=>component?.State!=null && !component.MapNavigationBlocked && !pending.HasValue &&
            (component.State.Phase==CrownPhase.Ready || component.State.Phase==CrownPhase.Presenting || component.State.Phase==CrownPhase.Finished) &&
            !IsEditingText() && EcsApi.GetSingletonRawComponent<CrownFrontEndComponent>()?.UiInputConsumedFrame!=Time.frameCount;
        private void DragMap(PointerEventData data)
        {
            if(data.button!=PointerEventData.InputButton.Middle)return;
            int threshold=EventSystem.current==null?5:EventSystem.current.pixelDragThreshold;
            if((data.position-data.pressPosition).sqrMagnitude<threshold*threshold)return;
            data.eligibleForClick=false;draggedFrame=Time.frameCount;
            if(!CanNavigate())return;
            var viewport=(RectTransform)m_View.MapInput.transform;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport,data.position,data.pressEventCamera,out var point) ||
               !RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport,data.position-data.delta,data.pressEventCamera,out var previous))return;
            spriteViewport.Pan+=point-previous;
            ClampMap();
        }
        private void ScrollMap(PointerEventData data)
        {
            if(!CanNavigate() || Mathf.Abs(data.scrollDelta.y)<.01f)return;
            var viewport=(RectTransform)m_View.MapInput.transform;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport,data.position,data.enterEventCamera,out var point))return;
            float before=spriteViewport.Zoom;var origin=spriteViewport.Pan;
            SetZoom(CrownMapZoom.Scroll(before,data.scrollDelta.y,CrownPreferences.Current.ZoomSpeed));
            spriteViewport.Pan=CrownMapZoom.AnchorPosition(origin,point,before,spriteViewport.Zoom);
            ClampMap();
        }
        private Rect NavigationRect()
        {
            var viewport=m_View.MapViewport;var rect=viewport.rect;
            var safe=Rect.MinMaxRect(rect.xMin+24,rect.yMin+24,rect.xMax-24,rect.yMax-24);
            // Prefer one contiguous area; each cut keeps the largest remaining rectangle.
            ExcludeHud(ref safe,(RectTransform)m_View.GlobalSkills.transform);
            ExcludeHud(ref safe,(RectTransform)m_View.UnitPanel.transform);
            ExcludeHud(ref safe,(RectTransform)m_View.ToolPanel.transform);
            ExcludeHud(ref safe,(RectTransform)m_View.Tools.transform);
            ExcludeHud(ref safe,(RectTransform)m_View.EndTurn.transform);
            ExcludeHud(ref safe,m_View.ConfirmationCard);
            var productionPanel=UiApi.GetUiController<CrownProductionController>().VisiblePanel;
            if(productionPanel!=null)ExcludeHud(ref safe,productionPanel);
            return safe;
        }
        private void ExcludeHud(ref Rect safe,RectTransform panel)
        {
            if(!panel.gameObject.activeInHierarchy)return;
            panel.GetWorldCorners(framingCorners);
            var min=(Vector2)m_View.MapViewport.InverseTransformPoint(framingCorners[0])-Vector2.one*24;
            var max=(Vector2)m_View.MapViewport.InverseTransformPoint(framingCorners[2])+Vector2.one*24;
            var obstacle=Rect.MinMaxRect(min.x,min.y,max.x,max.y);if(!safe.Overlaps(obstacle))return;
            var best=new Rect(safe.center,Vector2.zero);float area=0;
            KeepLarger(Rect.MinMaxRect(safe.xMin,safe.yMin,Mathf.Min(safe.xMax,min.x),safe.yMax),ref best,ref area);
            KeepLarger(Rect.MinMaxRect(Mathf.Max(safe.xMin,max.x),safe.yMin,safe.xMax,safe.yMax),ref best,ref area);
            KeepLarger(Rect.MinMaxRect(safe.xMin,safe.yMin,safe.xMax,Mathf.Min(safe.yMax,min.y)),ref best,ref area);
            KeepLarger(Rect.MinMaxRect(safe.xMin,Mathf.Max(safe.yMin,max.y),safe.xMax,safe.yMax),ref best,ref area);
            if(area>0)safe=best;
        }
        private static void KeepLarger(Rect candidate,ref Rect best,ref float area)
        {
            if(candidate.width<=0 || candidate.height<=0 || candidate.width*candidate.height<=area)return;
            best=candidate;area=candidate.width*candidate.height;
        }
        private void ClampMap()
        {
            var position=spriteViewport.Pan;
            var map=CrownBoardRules.Map(component.State);float scale=spriteViewport.Zoom;
            var viewport=m_View.MapViewport.rect;
            var half=(new Vector2(map.Width,map.Height)*24+Vector2.one*8)*scale;
            float margin=((RectTransform)transform).rect.height*.4f;
            // Limit exposed space beyond the gold edge; undersized maps stay centered if necessary.
            float rangeX=Mathf.Max(0,half.x-viewport.width*.5f+margin);
            float rangeY=Mathf.Max(0,half.y-viewport.height*.5f+margin);
            position.x=Mathf.Clamp(position.x,viewport.center.x-rangeX,viewport.center.x+rangeX);
            position.y=Mathf.Clamp(position.y,viewport.center.y-rangeY,viewport.center.y+rangeY);
            spriteViewport.Pan=position;
            UpdateMapOutside();
        }
        private void UpdateMapOutside()
        {
            if(component?.State==null)return;
            var outside=m_View.MapOutside;var rect=outside.rectTransform;
            var min=spriteViewport.ViewportToMap(m_View.MapViewport.InverseTransformPoint(rect.TransformPoint(rect.rect.min)));
            var max=spriteViewport.ViewportToMap(m_View.MapViewport.InverseTransformPoint(rect.TransformPoint(rect.rect.max)));
            var map=CrownBoardRules.Map(component.State);
            var edge=new Vector2(map.Width,map.Height)*24+Vector2.one*8;
            // A 627-unit repeat preserves the authored 1254px texture's previous 2px/unit scale.
            // UV zero is the lower-left gold edge, independent of viewport position and zoom.
            outside.uvRect=new Rect((min+edge)/627f,(max-min)/627f);
        }
        private void FocusSelection()=>FrameSelection(true);
        private void FrameSelection(bool zoomIn)
        {
            var s=component?.State;var unit=s?.Units.Find(u=>u.Id==selected);if(unit==null){reframeSelection=false;return;}var map=CrownBoardRules.Map(s);
            if(!CanNavigate())return;
            reframeSelection=false;
            if(zoomIn)spriteViewport.Zoom=Mathf.Max(spriteViewport.Zoom,2.4f);
            Canvas.ForceUpdateCanvases();
            var center=UnitPoint(unit,map);
            var min=(Vector2)spriteViewport.MapToViewport(center-Vector2.one*24);
            var max=(Vector2)spriteViewport.MapToViewport(center+Vector2.one*24);
            var tile=UnitDrawing(unit.Id);
            if(tile!=null && tile.HasDrawnUnit)
            {
                tile.DrawBounds.GetWorldCorners(framingCorners);
                for(int i=0;i<4;i++)
                {
                    var point=(Vector2)m_View.MapViewport.InverseTransformPoint(spriteViewport.WorldToUi(framingCorners[i]));
                    min=Vector2.Min(min,point);max=Vector2.Max(max,point);
                }
            }
            var bounds=Rect.MinMaxRect(min.x-8,min.y-8,max.x+8,max.y+8);
            var viewport=m_View.MapViewport.rect;
            bool obscured=!viewport.Contains(bounds.min) || !viewport.Contains(bounds.max) ||
                OverlapsHud(bounds,(RectTransform)m_View.GlobalSkills.transform) ||
                OverlapsHud(bounds,(RectTransform)m_View.UnitPanel.transform) ||
                OverlapsHud(bounds,(RectTransform)m_View.ToolPanel.transform) || OverlapsHud(bounds,(RectTransform)m_View.Tools.transform) ||
                OverlapsHud(bounds,(RectTransform)m_View.EndTurn.transform);
            if(!zoomIn && !obscured)return;
            spriteViewport.Pan+=zoomIn?NavigationRect().center-bounds.center:SelectionShift(bounds,map);
            ClampMap();
        }
        private Vector2 SelectionShift(Rect bounds,CrownMapDefinition map)
        {
            var viewport=m_View.MapViewport.rect;
            framingRegions.Clear();
            framingRegions.Add(Rect.MinMaxRect(viewport.xMin+24,viewport.yMin+24,viewport.xMax-24,viewport.yMax-24));
            CutFramingRegion((RectTransform)m_View.GlobalSkills.transform);
            CutFramingRegion((RectTransform)m_View.UnitPanel.transform);
            CutFramingRegion((RectTransform)m_View.ToolPanel.transform);
            CutFramingRegion((RectTransform)m_View.Tools.transform);
            CutFramingRegion((RectTransform)m_View.EndTurn.transform);
            CutFramingRegion(m_View.ConfirmationCard);
            var best=NavigationRect().center-bounds.center;float cost=float.PositiveInfinity;
            var half=new Vector2(map.Width,map.Height)*(24*spriteViewport.Zoom);
            foreach(var region in framingRegions)
            {
                if(region.width<bounds.width || region.height<bounds.height)continue;
                var shift=new Vector2(Mathf.Clamp(0,region.xMin-bounds.xMin,region.xMax-bounds.xMax),
                    Mathf.Clamp(0,region.yMin-bounds.yMin,region.yMax-bounds.yMax));
                // If this same clear region permits full map coverage, remove
                // existing edge slack as well as avoiding new off-map space.
                var origin=spriteViewport.Pan;
                float coveredMin=Mathf.Max(region.xMin-bounds.xMin,viewport.xMax-half.x-origin.x);
                float coveredMax=Mathf.Min(region.xMax-bounds.xMax,viewport.xMin+half.x-origin.x);
                if(coveredMin<=coveredMax)shift.x=Mathf.Clamp(0,coveredMin,coveredMax);
                coveredMin=Mathf.Max(region.yMin-bounds.yMin,viewport.yMax-half.y-origin.y);
                coveredMax=Mathf.Min(region.yMax-bounds.yMax,viewport.yMin+half.y-origin.y);
                if(coveredMin<=coveredMax)shift.y=Mathf.Clamp(0,coveredMin,coveredMax);
                var position=spriteViewport.Pan+shift;
                float blankX=Mathf.Max(0,position.x-half.x-viewport.xMin)+Mathf.Max(0,viewport.xMax-position.x-half.x);
                float blankY=Mathf.Max(0,position.y-half.y-viewport.yMin)+Mathf.Max(0,viewport.yMax-position.y-half.y);
                float candidate=shift.sqrMagnitude+4*(blankX*blankX+blankY*blankY);
                if(candidate<cost){cost=candidate;best=shift;}
            }
            return best;
        }
        private void CutFramingRegion(RectTransform panel)
        {
            if(!panel.gameObject.activeInHierarchy)return;
            panel.GetWorldCorners(framingCorners);
            var min=(Vector2)m_View.MapViewport.InverseTransformPoint(framingCorners[0])-Vector2.one*12;
            var max=(Vector2)m_View.MapViewport.InverseTransformPoint(framingCorners[2])+Vector2.one*12;
            var obstacle=Rect.MinMaxRect(min.x,min.y,max.x,max.y);framingScratch.Clear();
            foreach(var region in framingRegions)
            {
                if(!region.Overlaps(obstacle)){AddFramingRegion(region);continue;}
                float left=Mathf.Max(region.xMin,min.x),right=Mathf.Min(region.xMax,max.x);
                float bottom=Mathf.Max(region.yMin,min.y),top=Mathf.Min(region.yMax,max.y);
                AddFramingRegion(Rect.MinMaxRect(region.xMin,region.yMin,region.xMax,bottom));
                AddFramingRegion(Rect.MinMaxRect(region.xMin,top,region.xMax,region.yMax));
                // Keep overlapping maximal spaces: disjoint strips can make a
                // clear area appear too short after cutting a small corner HUD.
                AddFramingRegion(Rect.MinMaxRect(region.xMin,region.yMin,left,region.yMax));
                AddFramingRegion(Rect.MinMaxRect(right,region.yMin,region.xMax,region.yMax));
            }
            var swap=framingRegions;framingRegions=framingScratch;framingScratch=swap;
        }
        private void AddFramingRegion(Rect region)
        {
            if(region.width<=0 || region.height<=0)return;
            for(int i=framingScratch.Count-1;i>=0;i--)
            {
                var other=framingScratch[i];
                if(other.xMin<=region.xMin && other.yMin<=region.yMin && other.xMax>=region.xMax && other.yMax>=region.yMax)return;
                if(region.xMin<=other.xMin && region.yMin<=other.yMin && region.xMax>=other.xMax && region.yMax>=other.yMax)framingScratch.RemoveAt(i);
            }
            framingScratch.Add(region);
        }
        private bool OverlapsHud(Rect bounds,RectTransform panel)
        {
            if(!panel.gameObject.activeInHierarchy)return false;
            panel.GetWorldCorners(framingCorners);
            var min=(Vector2)m_View.MapViewport.InverseTransformPoint(framingCorners[0]);
            var max=(Vector2)m_View.MapViewport.InverseTransformPoint(framingCorners[2]);
            return bounds.Overlaps(Rect.MinMaxRect(min.x,min.y,max.x,max.y));
        }
        public void ShowFinalMap(RectTransform viewport)
        {
            if(viewport==null || component?.State?.Phase!=CrownPhase.Finished)return;
            RestoreFinalMap();finalMapBorrowed=true;finalMapPosition=spriteViewport.Pan;finalMapZoom=spriteViewport.Zoom;
            var map=CrownBoardRules.Map(component.State);spriteViewport.UseViewport(viewport);
            spriteViewport.Pan=Vector2.zero;spriteViewport.Zoom=Mathf.Min(viewport.rect.width/((map.Width+2)*48),viewport.rect.height/((map.Height+2)*48));
        }
        public void RestoreFinalMap()
        {
            if(!finalMapBorrowed)return;finalMapBorrowed=false;
            if(m_Destroying)return;
            spriteViewport.UseViewport(m_View.MapViewport);spriteViewport.Pan=finalMapPosition;spriteViewport.Zoom=finalMapZoom;
        }
        protected override void OnUiHide(){ClearUnitStatuses();detailPortrait.Clear(m_View.Portrait);CloseCellTooltip();displayedWorld=default;SetSkillHotkeys(false);ClearAreaCompanions();foreach(var group in m_View.ResourceGroups)UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseFor(group);CloseToolDropdown();ResetTerritoryPresentation();changed.RebindTarget(null);resourcePreviewChanged.RebindTarget(null);unitChanged.RebindTarget(null);UiApi.GetUiController<CrownUnitOverviewController>()?.Hide();resourceChanged.RebindTarget(null);resourceObserverChanged.RebindTarget(null);resourceArmy=null;CloseHeroMenu();ResetInteraction();BindProjectileEvents(null);focusedRevision=focusedEvent=-1;ResetAllReactions();StopConstructionAudio();CloseVillageActions();RestoreFinalMap();}
        private void BuildBoard()
        {
            ClearUnitForeground();actualUnits.Clear();heroDrawings.Clear();
            ReleaseDrawingMap();staticDepthDirty=true;
            m_View.Villages.ClearItems();m_View.Tiles.ClearItems();m_View.Units.ClearItems();m_View.CellHints.ClearItems();unitDrawings.Clear();drawnUnits.Clear();villageDrawings.Clear();var map=CrownBoardRules.Map(component.State);
            component.Terrain.Bind(terrainSurface);
            m_View.MapBorder.rectTransform.sizeDelta=new Vector2(map.Width*48+16,map.Height*48+16);
            m_View.MapGrid.rectTransform.sizeDelta=new Vector2(map.Width*48,map.Height*48);
            m_View.MapGrid.uvRect=new Rect(0,0,map.Width,map.Height);
            UpdateGridVisibility();
            var size=new Vector2(map.Width*48,map.Height*48);
            m_View.MapTerrain.rectTransform.sizeDelta=size;
            m_View.MapForest.rectTransform.sizeDelta=size;
            m_View.GroundEffects.sizeDelta=size;
            if(component.Terrain.HasAuthoredDecoration)
            {
                for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
                {
                    var cell=new CrownCell(x,y);var terrain=component.Terrain.At(cell);
                    var tile=m_View.Tiles.AddItem<CrownTileController>();
                    tile.Bind(MapPoint(cell,map),Sprite(terrain.SpriteKey),terrain.QuarterTurns,terrainSurface);
                }
            }
            m_View.MapTerrain.enabled=!component.Terrain.HasAuthoredDecoration;
            if(rockSurface==null)rockSurface=new Material(terrainSurface);
            component.Terrain.BindRocks(rockSurface,terrainSurface);
            foreach(var terrain in map.Terrain)
                if(terrain.Terrain==CrownTerrain.Hill || terrain.Terrain==CrownTerrain.Mountain)
                    m_View.Tiles.AddItem<CrownTileController>().BindRock(terrain.Cell,map,rockSurface);
            terrainTileCount=m_View.Tiles.ItemWrapper.Count;forestBake=-1;
            m_View.MapForest.enabled=false;
            RefreshForestDrawings(map);
            var catalog=DataApi.GetData<CrownMapCatalogData>();
            for(int index=0;index<map.Buildings.Count;index++)
            {
                var building=map.Buildings[index];
                if(string.IsNullOrEmpty(building.TemplateId))continue;
                catalog.ValidateTemplateInstance(building);var template=building.Headquarters?catalog.HeadquartersTemplate(component.State.Armies[Mathf.Max(0,CrownBoardRules.Building(component.State,building.Id).Owner)].Info.Faction,building.Tier):catalog.Template(building.TemplateId);
                var village=m_View.Villages.AddItem<CrownVillageController>();
                village.Bind(template,ResourceApi.LoadSprite(CrownHeadquartersCsvData.ModelSprite(template)),MapPoint(building.Anchor,map),m_View.UnitLayer);
                village.AdaptRoad(template,terrainSurface,building.Anchor,map);
                var centroid=building.Centroid;
                village.PlaceFlag(new Vector2((centroid.x-(map.Width-1)*.5f)*48,((map.Height-1)*.5f-centroid.y)*48),m_View.SettlementOverlay,hideBehindUnits:true);
                villageDrawings.Add(new VillageDrawing{Controller=village,BuildingIndex=index,DrawOrder=CrownVillageDrawRules.SortOrder(building,map.Width),TemplateId=template.Id});
            }
            spriteViewport.Zoom=2.4f;
            BuildSettlementParts(map);
            EnsureDrawingMap();
            FocusObserverHeadquarters();
        }
        private void FocusObserverHeadquarters()
        {
            var state=component.State;var map=CrownBoardRules.Map(state);
            cameraObserver=CrownObserver.Player(state);
            var headquarters=map.Buildings.Find(b=>b.Headquarters && CrownBoardRules.Building(state,b.Id).Owner==cameraObserver);
            spriteViewport.Pan=headquarters==null?Vector2.zero:-MapPoint(headquarters.Anchor,map)*spriteViewport.Zoom;
            ClampMap();
        }
        private void CloseVillageActions()
        {
            if(villageFromToolbar)
                UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseFor((RectTransform)m_View.HeadquartersUpgradeAction.transform);
            HideConstructionInfo();
            villageActionId=null;villageFromToolbar=false;headquartersUpgradeProblem=null;
            headquartersDropdown.Reset();m_View.HeadquartersMenu.gameObject.SetActive(false);
            m_View.VillageActions.gameObject.SetActive(false);m_View.ConstructionOptions.ModifyCount<CrownConstructionCardController>(0);
        }
        private void OpenVillageProduction()
        {
            string id=villageActionId;var s=component?.State;
            if(id==null || !CanAct())return;
            var map=CrownBoardRules.Map(s);int index=map.Buildings.FindIndex(b=>b.Id==id);
            if(index<0)return;
            if(!CrownEconomyRules.RecruitmentEnabled(map.Buildings[index]))return;
            CrownBuildingController.DescribeBuilding(s,index,CrownObserver.Player(s),out bool manageable);
            if(!manageable)return;
            CloseVillageActions();
            UiApi.GetUiController<CrownProductionController>().OpenBuilding(id);
        }
        public void ShowVillageActions(string id,bool fromToolbar=false)
        {
            var s=component.State;var map=CrownBoardRules.Map(s);int index=map.Buildings.FindIndex(b=>b.Id==id);
            if(index<0 || (!fromToolbar && !CanAct()))return;
            if(villageFromToolbar!=fromToolbar)CloseVillageActions();
            var popup=fromToolbar?m_View.HeadquartersMenu:m_View.VillageActions;
            if(fromToolbar)headquartersDropdown.Open(!popup.gameObject.activeSelf);
            villageFromToolbar=fromToolbar;
            HideConstructionInfo();villageActionId=id;villageActionFrame=Time.frameCount;
            RefreshVillageOptions(index);
            if(villageActionId==null)return;
            popup.SetAsLastSibling();popup.gameObject.SetActive(true);
            if(fromToolbar){PositionHeadquartersDropdown();return;}
            m_View.ConstructionScroll.StopMovement();m_View.ConstructionScroll.verticalNormalizedPosition=1;
            var root=(RectTransform)transform;
            var canvas=m_View.GetComponentInParent<Canvas>();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root,Input.mousePosition,canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,out villagePointer);
            PositionVillageMenu();
        }
        private Sprite Sprite(string key)
        {
            if(string.IsNullOrEmpty(key))return null;
            if(ResourceApi.IsAnimationSprite(key))return ResourceApi.TryGetPreparedAnimationSprite(key,out var sprite)?sprite:null;
            return ResourceApi.LoadSprite(key);
        }
        public void ClickCell(CrownCell cell)
        {
            var s=component?.State;if(s==null || component.UnitOrdersLocked || component.UiBlockers>0 || pending.HasValue || Time.frameCount<=draggedFrame+1)return;
            ClearSelection();inspected=cell;pointerSuppressed=false;
            var target=CrownBoardRules.UnitAt(s,cell);
            var building=CrownBoardRules.BuildingAt(s,cell);
            if(target!=null)
            {
                selected=target.Id;selectedUnits.Add(target.Id);destination=target.Cell;CrownAudio.Play("Select");
            }
            else{destination=cell;SelectedBuilding=building?.Id;}
            RefreshBoard(selectionOnly:true);if(target==null && building!=null)ShowVillageActions(building.Id);
        }
        private void TraceInput(string operation,CrownCell cell)
        {
            var state=component?.State;if(state==null)return;
            var unit=state.Units.Find(u=>u.Id==selected);
            Debug.Log("[CrownFlow] "+operation+" revision="+state.Revision+" player="+state.CurrentPlayer+" selected="+selected+" cell="+cell+" destination="+destination+" queued="+component.Commands.Count+" acted="+(unit!=null && unit.Acted));
        }
        private void UpdatePointerPreview()
        {
            if(combatWanted && combatExpanded && RectTransformUtility.RectangleContainsScreenPoint(m_View.CombatPanel,Input.mousePosition,InputCamera))return;
            bool navigate=CanNavigate(),pressed=Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2);
            bool scrolling=Input.mouseScrollDelta!=Vector2.zero;
            var pointer=Input.mousePosition;var matrix=m_View.MapViewport.localToWorldMatrix*Matrix4x4.TRS(spriteViewport.Pan,Quaternion.identity,Vector3.one*spriteViewport.Zoom);
            if(!pointerPreviewDirty && !pointerHoverDelay.IsWaiting && !scrolling && pointerPreviewPosition==pointer && pointerPreviewMatrix==matrix && pointerPreviewNavigate==navigate && pointerPreviewPressed==pressed && pointerPreviewWidth==Screen.width && pointerPreviewHeight==Screen.height)return;
            bool boardMoved=pointerPreviewMatrix!=matrix;
            pointerPreviewDirty=false;pointerPreviewPosition=pointer;pointerPreviewMatrix=matrix;pointerPreviewNavigate=navigate;pointerPreviewPressed=pressed;pointerPreviewWidth=Screen.width;pointerPreviewHeight=Screen.height;
            // Map motion must not create a new hover target beneath a stationary pointer.
            if(boardMoved || scrolling){ClearHover();pointerSuppressed=true;return;}
            if(!navigate || EventSystem.current==null || pressed)
            {ClearHover();return;}
            if(Input.GetAxisRaw("Mouse X")!=0 || Input.GetAxisRaw("Mouse Y")!=0)pointerSuppressed=false;
            if(pointerSuppressed)return;
            pointerData??=new PointerEventData(EventSystem.current);pointerData.position=Input.mousePosition;
            pointerHits.Clear();EventSystem.current.RaycastAll(pointerData,pointerHits);
            if(pointerHits.Count==0 || !pointerHits[0].gameObject.transform.IsChildOf(m_View.MapViewport))
            {ClearHover();pointerSuppressed=true;return;}
            if(!spriteViewport.ScreenToMap(Input.mousePosition,InputCamera,out var point))
            {ClearHover();return;}
            var map=CrownBoardRules.Map(component.State);
            if(recruitUnit!=null)
            {
                CrownCell? next=CanAct() && map.InBounds(MapPointerCell(point,map))?RecruitAnchor(point,map):null;
                if(!System.Nullable.Equals(next,recruitHover)){recruitHover=next;RefreshBoard(selectionOnly:true);}
                return;
            }
            var cell=MapPointerCell(point,map);
            if(!map.InBounds(cell)){ClearHover();return;}
            var goal=PointerGoal(Input.mousePosition,cell);
            bool sameCell=hovered.HasValue && hovered.Value.Equals(cell);
            bool moved=pointerMoveGoal!=goal;
            HoverCell(cell,goal);
            if(sameCell && moved && selectedSkill==null && selectedUnits.Exists(id=>
                {var unit=component.State.Units.Find(u=>u.Id==id);return unit!=null && CrownBoardRules.Footprint(unit).IsMultiCell;}))RefreshBoard(selectionOnly:true);
        }
        private void ClearHover()=>ResetHover(immediate:true);
        private bool ResetHover(bool immediate)
        {
            if(recruitUnit!=null)
            {
                if(recruitHover.HasValue){recruitHover=null;RefreshBoard(selectionOnly:true);}
                return false;
            }
            pointerHoverDelay.Reset();pointerMoveGoal=null;
            bool areaInspected=infoCell.HasValue && component?.State!=null && CrownDelayedAreaRules.At(component.State,infoCell.Value)!=null;
            infoCell=null;CloseCellTooltip();RefreshUnitForeground();
            var previous=hovered;
            if(previous.HasValue)
            {
                hovered=null;hoverTarget=-1;
                var unit=component?.State.Units.Find(u=>u.Id==selected);if(unit!=null)destination=unit.Cell;
            }
            bool changed=previous.HasValue || areaInspected;
            if(immediate && changed)RefreshBoard(selectionOnly:true);
            if(previous.HasValue)TraceInput("hover-clear",previous.Value);
            return changed && !immediate;
        }
        private Vector2? pointerMoveGoal;
        public void HoverCell(CrownCell cell,Vector2? goalCenter=null)
        {
            if(!CanNavigate() || !CrownBoardRules.Map(component.State).InBounds(cell))return;
            var s=component.State;
            bool needsRefresh=false;
            if(!pointerHoverDelay.IsTarget(cell))
            {
                // On a stable single selection the old path and its replacement are painted in the same frame.
                bool replacePath=s.Phase==CrownPhase.Ready && revision==s.Revision && selectionPlayer==s.CurrentPlayer &&
                    selectionTurn==s.Armies[s.CurrentPlayer].Info.OwnTurn && selectedUnits.Count==1 && selectedUnits[0]==selected &&
                    selectedSkill==null && recruitUnit==null && !component.PresentationBlocked &&
                    component.Commands.Count==0 && component.Movements.Count==0;
                needsRefresh=ResetHover(immediate:!replacePath);
            }
            pointerMoveGoal=goalCenter;
            bool showInfo=pointerHoverDelay.IsReady(cell,Time.unscaledTimeAsDouble);
            if(showInfo && (!infoCell.HasValue || !infoCell.Value.Equals(cell))){bool areaChanged=CrownDelayedAreaRules.At(component.State,cell)!=null || infoCell.HasValue && CrownDelayedAreaRules.At(component.State,infoCell.Value)!=null;infoCell=cell;RefreshCellInfo();RefreshUnitForeground();if(areaChanged)RefreshBoard(selectionOnly:true);}
            bool changed=SetHoverDestination(s,cell);
            bool trace=changed && selectedSkill==null && selectedUnits.Count<=1;
            if(changed || needsRefresh)RefreshBoard(selectionOnly:true);
            if(trace)TraceInput("hover",cell);
        }
        private bool SetHoverDestination(CrownBattleState s,CrownCell cell)
        {
            if(!CanAct() || pending.HasValue || hovered.HasValue && hovered.Value.Equals(cell))return false;
            if(globalSkill!=null){hovered=cell;return true;}
            var unit=s.Units.Find(u=>u.Id==selected);
            if(unit==null || unit.Owner!=s.CurrentPlayer || unit.Acted && selectedSkill==null && selectedUnits.Count<2)return false;
            hovered=cell;hoverTarget=-1;destination=unit.Cell;
            if(selectedSkill!=null || selectedUnits.Count>1)return true;
            var target=CrownBoardRules.UnitAt(s,cell);
            if(target!=null && CrownTeamRules.SameTeam(s,target.Owner,unit.Owner) && CrownBoardRules.AttackPosition(s,unit,target,out var healOrigin,null,healing:true))
            {destination=healOrigin;hoverTarget=target.Id;}
            else if(target!=null && CrownTeamRules.IsEnemy(s,target.Owner,unit.Owner) && CrownBoardRules.AttackPosition(s,unit,target,out var origin,null))
            {destination=origin;hoverTarget=target.Id;}
            return true;
        }
        private void CloseCellTooltip()
            =>UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseFor(m_View.CellInfo);

        private void ReadCellTooltipCards(List<CrownMapHoverCard> cards, bool altHeld)
        {
            if(infoCell is CrownCell cell && component?.State is CrownBattleState state &&
                component.UiBlockers==0 && state.Phase is CrownPhase.Ready or CrownPhase.Finished)
                CrownMapHoverContent.AppendCards(cards,state,cell,CrownObserver.Player(state),altHeld);
        }

        private void RefreshCellInfo()
        {
            using var profile=cellInfoMarker.Auto();
            var state=component?.State;
            if(infoCell is not CrownCell cell || state==null || component.UiBlockers>0 ||
                state.Phase is not (CrownPhase.Ready or CrownPhase.Finished))
            {
                CloseCellTooltip();
                return;
            }
            PositionCellInfo();
            UiApi.GetUiController<CrownAttributeTooltipController>()?.OpenMapPreview(m_View.CellInfo,ReadCellTooltipCards,CrownTooltipFrame.Dropdown);
        }
        private bool CanAct()=>CrownActionScheduling.CanSchedule(component) && CrownObserver.CanControl(component.State) && component.UiBlockers==0 && !component.TurnBannerPending;
        private void Prepare(CrownActionKind kind,int target=-1,CrownCell area=default)
        {
            if(!CanAct())return;var s=component.State;var u=s.Units.Find(x=>x.Id==selected);
            if(kind==CrownActionKind.EndTurn){CancelRecruitPlacement();CancelSkillSelection();}
            var action=new CrownAction{Kind=kind,AttackId=null,Player=s.CurrentPlayer,Revision=s.Revision,Unit=selected,Target=target,Destination=destination,Building=SelectedBuilding};
            string text;
            if(kind==CrownActionKind.EndTurn)
            {
                if(s.Phase!=CrownPhase.Ready || component.Commands.Count>0 || component.Movements.Count>0)return;
                if(!s.Units.Exists(unit=>unit.Owner==s.CurrentPlayer && unit.Hp>0 && !unit.Acted))
                {component.Commands.Enqueue(action);ClearSelection();Refresh();CrownAudio.Play("Confirm");return;}
                text=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0586");
            }
            else
            {
                if(u==null || u.Owner!=s.CurrentPlayer || u.Acted || component.UnitQueued(u.Id))return;
                action.Path=CrownBoardRules.Path(s,u,destination);if(action.Path==null){TraceInput("reject-path",destination);return;}
                text="";
                if(kind==CrownActionKind.Attack)
                {
                    var t=s.Units.Find(x=>x.Id==target);var preview=CrownCombatRules.Preview(s,u,destination,t,action.Path,null);
                    if(preview.Error!=null){TraceInput("reject-attack",area);return;}
                    action.AttackId=CrownAttackRules.Available(s,u,CrownBoardRules.Distance(u,destination,t),requestedId:null,scatter:false).Value.Definition.Id;
                }
                if(kind==CrownActionKind.Heal)
                {
                    var t=s.Units.Find(x=>x.Id==target);
                    string healError=CrownActionRules.HealError(s,u,destination,t,null);
                    if(healError!=null)
                    {TraceInput("reject-heal",area);return;}
                    action.AttackId=CrownAttackRules.Available(s,u,CrownBoardRules.Distance(u,destination,t),healing:true,requestedId:null).Value.Definition.Id;
                }
                if(kind==CrownActionKind.Scatter)
                {
                    string error=CrownCombatRules.ScatterError(s,u,destination,area,null);
                    if(error!=null){TraceInput("reject-scatter",area);return;}
                    action.Target=area.Y*CrownBoardRules.Map(s).Width+area.X;
                    action.AttackId=CrownAttackRules.Available(s,u,CrownBoardRules.Footprint(u,destination).DistanceTo(area),requestedId:null,scatter:true).Value.Definition.Id;
                }
            }
            if(kind==CrownActionKind.Wait || kind==CrownActionKind.Attack || kind==CrownActionKind.Heal || kind==CrownActionKind.Scatter)
            {
                component.QueueUnitIntent(action);hovered=null;hoverTarget=-1;reachable.Clear();
                TraceInput("submit-"+kind,area);Refresh();CrownAudio.Play("Confirm");return;
            }
            pending=action;Refresh();ShowConfirmation(text,destination.X<CrownBoardRules.Map(s).Width*.5f?450:-450);
        }
        private void ShowConfirmation(string text,float horizontal)
        {
            m_View.Confirm.interactable=true;
            float bodyHeight=Mathf.Clamp(m_View.Preview.GetPreferredValues(text,750,Mathf.Infinity).y+16,110,610);
            float height=bodyHeight+180;
            m_View.ConfirmationCard.sizeDelta=new Vector2(860,height);
            m_View.ConfirmationCard.anchoredPosition=new Vector2(height<400?0:horizontal,0);
            m_View.Preview.rectTransform.sizeDelta=new Vector2(750,bodyHeight);
            ((RectTransform)m_View.Confirm.transform).anchoredPosition=new Vector2(170,-height*.5f+60);
            ((RectTransform)m_View.Cancel.transform).anchoredPosition=new Vector2(-170,-height*.5f+60);
            m_View.Preview.text=text;m_View.ConfirmPanel.SetActive(true);
            FrameConfirmation();
        }
        private void FrameConfirmation()
        {
            if(!pending.HasValue)return;
            var action=pending.Value;
            if(action.Kind!=CrownActionKind.Attack && action.Kind!=CrownActionKind.Scatter && action.Kind!=CrownActionKind.Heal)return;
            var state=component.State;var map=CrownBoardRules.Map(state);
            var unit=state.Units.Find(x=>x.Id==action.Unit);if(unit==null)return;
            Canvas.ForceUpdateCanvases();
            var min=new Vector2(float.PositiveInfinity,float.PositiveInfinity);
            var max=new Vector2(float.NegativeInfinity,float.NegativeInfinity);
            IncludeConfirmationCell(unit.Cell,ref min,ref max);
            IncludeConfirmationCell(action.Destination,ref min,ref max);
            if(action.Kind==CrownActionKind.Scatter)
            {
                var center=new CrownCell(action.Target%map.Width,action.Target/map.Width);
                foreach(var cell in CrownCombatRules.ScatterArea(state,center))IncludeConfirmationCell(cell,ref min,ref max);
            }
            else
            {
                var target=state.Units.Find(x=>x.Id==action.Target);
                if(target!=null)IncludeConfirmationCell(target.Cell,ref min,ref max);
            }
            var bounds=Rect.MinMaxRect(min.x-8,min.y-8,max.x+8,max.y+8);
            spriteViewport.Pan+=SelectionShift(bounds,map);
            ClampMap();
        }
        private void IncludeConfirmationCell(CrownCell cell,ref Vector2 min,ref Vector2 max)
        {
            var map=CrownBoardRules.Map(component.State);if(!map.InBounds(cell))return;
            var center=MapPoint(cell,map);
            min=Vector2.Min(min,spriteViewport.MapToViewport(center-Vector2.one*24));
            max=Vector2.Max(max,spriteViewport.MapToViewport(center+Vector2.one*24));
            var tile=UnitDrawingAt(cell);if(tile==null || !tile.HasDrawnUnit)return;
            tile.DrawBounds.GetWorldCorners(framingCorners);
            for(int i=0;i<4;i++)
            {
                var point=(Vector2)m_View.MapViewport.InverseTransformPoint(spriteViewport.WorldToUi(framingCorners[i]));
                min=Vector2.Min(min,point);max=Vector2.Max(max,point);
            }
        }
        public void Cancel()
        {
            if(IsTossSelection)selectedSkill=null;
            tossSide=-1;
            TraceInput("cancel",hovered??inspected);hovered=null;hoverTarget=-1;pointerSuppressed=true;
            if(pending.HasValue){pending=null;m_View.ConfirmPanel.SetActive(false);Refresh();return;}
            m_View.ConfirmPanel.SetActive(false);reachable.Clear();
            var s=component?.State;var unit=s?.Units.Find(u=>u.Id==selected);
            if(unit!=null)destination=unit.Cell;
            Refresh();
        }
        private void Confirm()
        {
            if(!pending.HasValue || !CanAct())return;
            bool ending=pending.Value.Kind==CrownActionKind.EndTurn;
            TraceInput("confirm-"+pending.Value.Kind,destination);component.Commands.Enqueue(pending.Value);pending=null;m_View.ConfirmPanel.SetActive(false);
            if(ending){ClearSelection();Refresh();}
            CrownAudio.Play("Confirm");
        }
        private void ClearSelection()
        {
            tossSide=-1;
            selectedUnits.Clear();selectedSkill=null;globalSkill=null;CrownGroupOrderRules.Clear(orderPlans);combatWanted=false;
            groupReachable.Clear();groupMoveCells.Clear();
            selected=-1;SelectedBuilding=null;inspected=default;destination=default;
            pending=null;hovered=null;hoverTarget=-1;infoCell=null;
            reachable.Clear();attackCells.Clear();healCells.Clear();reframeSelection=false;pointerSuppressed=true;
            m_View.ConfirmPanel.SetActive(false);CloseCellTooltip();CloseVillageActions();
        }
        private void SetZoom(float scale){if(!CanNavigate())return;spriteViewport.Zoom=CrownMapZoom.Clamp(scale);ClampMap();}
        private static string ResourceDeduction(int value)=>value>0?" <color=#FF5555>-"+value+"</color>":string.Empty;
        private void BindResourcePlayer(int player)
        {
            var s=component?.State;
            resourceArmy=s!=null && player>=0 && player<s.Armies.Length?s.Armies[player]:null;
            resourceChanged.RebindTarget(resourceArmy?.Economy.Resources);
            if(s!=null)foreach(int hero in heroDrawings)UpdateHeroHaloEligibility(hero);
            RefreshResources();
        }
        private void RefreshResources()
        {
            var s=component?.State;if(s==null || resourceArmy==null)return;
            int player=s.ResourceObserver.Value;var resources=resourceArmy.Economy.Resources.Value;
            var preview=component.ViewedResourceChange.Value;
            if(preview.Source==null || preview.Player!=player || preview.Revision!=s.Revision || !CrownObserver.CanControl(s) || s.Phase!=CrownPhase.Ready)preview=default;
            m_View.ResourceValues[0].text=LocApi.GetLocText("CROWN_TEXT_0589",resources.Food)+ResourceDeduction(preview.Food);
            m_View.ResourceValues[1].text=LocApi.GetLocText("CROWN_TEXT_0590",resources.Gold)+ResourceDeduction(preview.Gold);
            int food=resources.NetFood;
            int gold=resources.NetGold;
            m_View.ResourceFlows[0].text=LocApi.GetLocText("CROWN_RESOURCE_NET",food.ToString("+0;-0;0"));
            m_View.ResourceFlows[1].text=LocApi.GetLocText("CROWN_RESOURCE_NET",gold.ToString("+0;-0;0"));
            m_View.ResourceValues[3].text=LocApi.GetLocText("CROWN_TRIBUTE_STOCK",resources.Tribute)+ResourceDeduction(preview.Tribute);
            m_View.ResourceFlows[3].text=LocApi.GetLocText("CROWN_RESOURCE_NET",resources.NetTribute.ToString("+0;-0;0"));
            int used=resources.SupplyUsed,capacity=resources.SupplyCapacity;
            m_View.ResourceValues[2].text=CrownEconomyRules.SupplyText(used)+" / "+CrownEconomyRules.SupplyText(capacity);
            m_View.ResourceValues[2].color=used>capacity?new Color(1,.33f,.33f):Color.white;
            m_View.ResourceFlows[2].text=preview.Supply>0?"<color=#FF5555>+"+CrownEconomyRules.SupplyText(preview.Supply)+"</color>":LocApi.GetLocText("CROWN_SUPPLY");
            LayoutHud();
        }
        private string ResourceDescription(int index)
        {
            var state=component?.State;if(state==null || resourceArmy==null)return null;
            var totals=resourceArmy.Economy.Resources.Value;
            if(index==1)return LocApi.GetLocText("CROWN_GOLD_UPKEEP_FLOW",totals.Forecast.IncomeGold,totals.Forecast.UpkeepGold,
                totals.Forecast.RepairGold,totals.NetGold)+(totals.Forecast.PaidUpkeepGold<totals.Forecast.UpkeepGold?"\n"+LocApi.GetLocText("CROWN_UPKEEP_WARNING"):string.Empty);
            if(index!=3)return index==0?LocApi.GetLocText("CROWN_RESOURCE_NET",totals.NetFood.ToString("+0;-0;0")):LocApi.GetLocText("CROWN_SUPPLY");
            var text=new System.Text.StringBuilder(LocApi.GetLocText("CROWN_TRIBUTE_BREAKDOWN"));
            int player=state.ResourceObserver.Value;
            foreach(var building in CrownBoardRules.Map(state).Buildings)
            {
                int row=CrownBoardRules.Map(state).Buildings.IndexOf(building);
                if(CrownActionRules.NextHolding(state,building,player).Owner!=player)continue;
                text.Append('\n').Append(LocApi.GetLocText(building.Name)).Append(": +").Append(CrownEconomyRules.NextTurnBuildingIncome(state,player,building).Tribute);
            }
            return text.ToString();
        }
        public void Refresh()=>RefreshBoard(selectionOnly:false);

        private void RefreshBoard(bool selectionOnly)
        {
            using var profile=refreshMarker.Auto();
            skillHoverChanged=false;
            var s=component?.State;if(s==null)return;
            var map=CrownBoardRules.Map(s);
            int observer=CrownObserver.Player(s),ownTurn=s.Armies[s.CurrentPlayer].Info.OwnTurn;
            bool turnChanged=selectionPlayer!=s.CurrentPlayer || selectionTurn!=ownTurn;
            bool stable=s.Phase==CrownPhase.Ready && !component.PresentationBlocked && component.Commands.Count==0 && component.Movements.Count==0;
            var world=(s,map,s.Revision,component.Changed.Value,unitChangeVersion,observer);
            bool worldChanged=displayedWorld!=world;
            bool refreshWorld=!selectionOnly || !stable || turnChanged || worldChanged;
            if(worldChanged){reachable.Clear();groupReachable.Clear();}
            bool presenting=s.Phase==CrownPhase.Presenting && component.VisualSnapshot;
            var shown=presenting && component.VisualFrame!=null?component.VisualFrame.State:s;

            if(refreshWorld)
            {
                displayedWorld=default;
                var factions=component.Terrain.Factions;
                // BattleFrame stores the territory snapshot, while units are drawn from VisualUnits.
                factions.Update(shown,!component.PresentationWasSkipped,presenting?component.VisualUnits:s.Units);
                for(int p=0;factions.StartedWaves!=0 && p<shown.Armies.Length;p++)
                {
                    if((factions.StartedWaves & (1<<p))==0 ||
                        factions.Wave(p) is not {Returning:true,From:"FullMoon"})continue;
                    var options=AudioPlayOptions.Default;
                    options.GroupKey="CrownEffects";options.Volume=.82f;
                    moonAudio.PlayAnimationAudio("Crown_MoonFall",options);
                    break;
                }
                RefreshWorldUnits(map,shown,presenting,observer);
            }
            pointerPreviewDirty=true;
            selectedUnits.RemoveAll(id=>!actualUnits.TryGetValue(id,out var unit) || unit.Hp<=0);
            if(selectedUnits.Count>0 && !selectedUnits.Contains(selected))
            {selected=selectedUnits[0];selectedSkill=null;}
            if(globalSkill!=null && (revision!=s.Revision || s.Phase!=CrownPhase.Ready || !CrownObserver.CanControl(s)))globalSkill=null;
            if(turnChanged || component.UnitOrdersLocked && (selected>=0 || pending.HasValue || recruitUnit!=null))
            {ClearRecruitPlacement();ClearSelection();selectionPlayer=s.CurrentPlayer;selectionTurn=ownTurn;}
            RefreshCellInfo();
            if(revision!=s.Revision){tossSide=-1;revision=s.Revision;pending=null;m_View.ConfirmPanel.SetActive(false);hovered=null;hoverTarget=-1;}
            if(refreshWorld)RefreshWorldControls(s,observer);
            if(refreshWorld || displayedGlobalSkill!=globalSkill)RefreshGlobalSkills(s);

            var selectedDrawing=RefreshSelectionHints(map,shown,presenting,observer);
            if(refreshWorld)RefreshSettlementsAndTerrain(map,shown,observer);
            RefreshSelectedUnitHud(s,observer,selectedDrawing);

            if(refreshWorld)
            {
                // A world repaint can replace a moving slot's pose after the regular UI tick.
                using(refreshAnimationMarker.Auto())AnimateBattle();
                AnimateBreathing(0);
                AnimateConcurrentMovement();
            }
            RefreshUnitForeground();
            if(refreshWorld)
            {
                SortDrawings();
                if(stable)displayedWorld=world;
            }
        }

        private void RefreshWorldUnits(CrownMapDefinition map,CrownBattleState shown,bool presenting,int observer)
        {
            var s=component.State;
            int cellCount=map.Width*map.Height;
            if(cellOccupants==null || cellOccupants.Length!=cellCount)
            {
                cellOccupants=new CrownUnitState[cellCount];
                hintScheduled=new bool[cellCount];hintIndices.Clear();
            }
            occupiedIndices.Clear();
            System.Array.Clear(cellOccupants,0,cellCount);
            foreach(var drawn in presenting?component.VisualUnits:s.Units)
            {
                if(!presenting && drawn.Hp<=0)continue;
                var footprint=CrownBoardRules.Footprint(drawn);
                for(int j=0;j<footprint.Width*footprint.Height;j++)
                {
                    var point=footprint.CellAt(j);if(!map.InBounds(point))continue;
                    int index=point.Y*map.Width+point.X;if(cellOccupants[index]!=null)continue;
                    cellOccupants[index]=drawn;occupiedIndices.Add(index);
                }
            }
            RefreshUnitDrawings(map,presenting,observer);
        }

        private void RefreshWorldControls(CrownBattleState s,int observer)
        {
            int player=CrownObserver.PanelPlayer(s);
            bool canViewHeadquarters=CrownObserver.IsLocal(s,player) && s.Phase==CrownPhase.Ready;
            m_View.Technology.interactable=canViewHeadquarters && CrownTechnologyRules.HasCatalog(s.Armies[player].Info.Faction);
            m_View.Headquarters.interactable=canViewHeadquarters && CrownTechnologyRules.Headquarters(s,player)!=null;
            m_View.MythicRitual.interactable=s.Phase==CrownPhase.Ready && CrownObserver.CanOrderFromPanel(s) &&
                CrownMythicRitualRules.Enabled(s.Armies[player].Info.Faction) && CrownTechnologyRules.Headquarters(s,player)!=null;
            RefreshHeroRecruitment();
            if(threatMode>0 && s.Phase!=CrownPhase.Presenting)CrownThreatRules.Fill(s,observer,threatMode==2,threats);else threats.Clear();
            m_View.Threat.GetComponentInChildren<TMPro.TextMeshProUGUI>().text=threatMode==0?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0602"):threatMode==1?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0603"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0604");
            m_View.ThreatLegend.text=threatMode==0?"":BbxCommon.LocApi.GetLocText("CROWN_TEXT_0605");
            LayoutTools();
            m_View.EndLabel.text=s.Phase==CrownPhase.Finished?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0617"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0618");
            m_View.EndTurn.interactable=s.Phase==CrownPhase.Finished || (!component.UnitOrdersLocked && CrownObserver.CanControl(s) && s.Phase==CrownPhase.Ready);
            m_View.EndTurn.gameObject.SetActive(component.State.Phase!=CrownPhase.Presenting);
        }

        private void CollectSelectedFootprint(CrownBattleState shown,bool presenting,CrownUnitState selectedDrawing)
        {
            selectionFootprint.Clear();
            if(selected<0)return;
            Add(selectedDrawing);
            foreach(int id in selectedUnits)
            {
                if(!presenting && selectedDrawing?.Id==id)continue;
                CrownUnitState unit;
                if(presenting)unit=shown.Units.Find(u=>u.Id==id);
                else actualUnits.TryGetValue(id,out unit);
                if(!ReferenceEquals(unit,selectedDrawing))Add(unit);
            }

            void Add(CrownUnitState unit)
            {
                if(unit==null)return;
                var footprint=CrownBoardRules.Footprint(unit);
                for(int i=0;i<footprint.Width*footprint.Height;i++)selectionFootprint.Add(footprint.CellAt(i));
            }
        }

        private void CollectHintIndices(CrownMapDefinition map,CrownBuildingDefinition building,CrownUnitState unit,List<CrownCell> path)
        {
            foreach(int index in hintIndices)hintScheduled[index]=false;
            hintIndices.Clear();
            foreach(var cell in selectionFootprint)AddCell(cell);
            foreach(var cell in movePreviewCells)AddCell(cell);
            foreach(var cell in groupMoveCells)AddCell(cell);
            foreach(var cell in attackHints.Keys)AddCell(cell);
            foreach(var cell in threats)AddCell(cell);
            // A legal target colours its entire footprint, even its tiles outside the attack grid.
            if(unit!=null)foreach(int index in occupiedIndices)AddIndex(index);
            if(building!=null){AddCell(building.Anchor);foreach(var member in building.Members)AddCell(member);}
            if(path!=null && path.Count!=0)
            {
                AddCell(unit.Cell);AddCell(destination);
                foreach(var step in path)AddCell(step);
            }
            // Detail hints are pooled in board order; preserve their sibling order where they overlap.
            hintIndices.Sort();

            void AddCell(CrownCell cell){if(map.InBounds(cell))AddIndex(cell.Y*map.Width+cell.X);}
            void AddIndex(int index)
            {
                if(hintScheduled[index])return;
                hintScheduled[index]=true;hintIndices.Add(index);
            }
        }

        internal void RefreshRitualFootprint()
        {
            var state=component?.State;
            if(state!=null && state.Phase==CrownPhase.Ready && cellOccupants!=null)
                RefreshSelectionHints(CrownBoardRules.Map(state),state,false,CrownObserver.Player(state));
        }
        private CrownUnitState RefreshSelectionHints(CrownMapDefinition map,CrownBattleState shown,bool presenting,int observer)
        {
            var s=component.State;
            actualUnits.TryGetValue(selected,out var previewUnit);
            var selectedDrawing=previewUnit;
            if(presenting)drawnUnits.TryGetValue(selected,out selectedDrawing);
            bool previewActive=CanAct() && !pending.HasValue && CrownObserver.CanControl(s) && previewUnit!=null && selectedUnits.Count==1 && selectedSkill==null && previewUnit.Owner==s.CurrentPlayer && !previewUnit.Acted && !component.UnitQueued(previewUnit.Id);
            movePreviewCells.Clear();attackCells.Clear();healCells.Clear();attackHints.Clear();
            if(previewActive)
            {
                reachable=BuildUnitPreview(s,previewUnit,reachable,movePreviewCells,attackHints);
                foreach(var hint in attackHints)(hint.Value.IsHealing?healCells:attackCells).Add(hint.Key);
                if(!hovered.HasValue)destination=previewUnit.Cell;
            }
            if(hovered.HasValue && selectedSkill==null && globalSkill==null)CrownGroupOrderRules.Build(component,selectedUnits,hovered.Value,orderPlans,null,pointerMoveGoal??new Vector2(hovered.Value.X,hovered.Value.Y));else CrownGroupOrderRules.Clear(orderPlans);
            var previewPath=previewActive && hovered.HasValue && selectedUnits.Count==1 && selectedSkill==null && orderPlans.Count>0?orderPlans[0].Path:null;
            bool ghostLeft=false;
            if(previewPath!=null)
            {
                destination=orderPlans[0].Destination;
                ghostLeft=previewUnit.FacingLeft;
                var previous=previewUnit.Cell;
                foreach(var step in previewPath)
                {
                    ghostLeft=CrownBoardRules.HorizontalFacing(ghostLeft,step.X-previous.X);
                    previous=step;
                }
            }
            BuildGroupPreviewCells();
            CollectSelectedFootprint(shown,presenting,selectedDrawing);
            int buildingIndex=SelectedBuilding==null?-1:map.Buildings.FindIndex(b=>b.Id==SelectedBuilding);
            var b=buildingIndex>=0?map.Buildings[buildingIndex]:null;
            var mapInfo=b!=null?CrownNavigationCache.For(s).MapInfo:null;
            int owner=b==null?-2:shown.Buildings[buildingIndex].Owner;
            Color faction=owner>=0?CrownPlayerColors.Color(CrownPlayerColors.ForPlayer(s,owner)):new Color(.75f,.69f,.48f,.7f);
            if(owner>=0)faction.a=.75f;
            CollectHintIndices(map,b,previewActive?previewUnit:null,previewPath);
            directTargetStyles.Clear();
            bool healer=previewActive && CrownBoardRules.UnitData(previewUnit).Healer;
            hintCount=0;
            rangeSprites.Begin(m_View.RangeCellTemplate,map);
            foreach(int i in hintIndices)
            {
                var cell=new CrownCell(i%map.Width,i/map.Width);
                int edges=0;
                if(b!=null && mapInfo.Cells[i].SettlementIndex==buildingIndex)
                {
                    if(!b.Contains(new CrownCell(cell.X-1,cell.Y)))edges|=1;if(!b.Contains(new CrownCell(cell.X+1,cell.Y)))edges|=2;
                    if(!b.Contains(new CrownCell(cell.X,cell.Y-1)))edges|=4;if(!b.Contains(new CrownCell(cell.X,cell.Y+1)))edges|=8;
                }
                bool blue=groupMoveCells.Contains(cell) || movePreviewCells.Contains(cell);
                int targetPreview=healCells.Contains(cell)?7:attackCells.Contains(cell)?1:threats.Contains(cell)?threatMode+2:0;
                var occupant=cellOccupants[i];
                if(!blue && previewActive && occupant!=null)
                {
                    if(!directTargetStyles.TryGetValue(occupant.Id,out int direct))
                    {
                        if(occupant.Id==hoverTarget)direct=6;
                        else if(healer && CrownActionRules.HealError(s,previewUnit,destination,occupant,null)==null)direct=2;
                        else if(CrownTeamRules.IsEnemy(s,occupant.Owner,previewUnit.Owner) && CrownCombatRules.AttackError(s,previewUnit,destination,occupant,null)==null)direct=1;
                        directTargetStyles.Add(occupant.Id,direct);
                    }
                    if(direct!=0)targetPreview=direct;
                }
                bool ghost=previewPath!=null && previewPath.Count>0 && cell.Equals(destination);
                if(blue)targetPreview=0;
                int pathIndex=previewPath==null?-1:previewPath.IndexOf(cell);
                bool pathStart=previewPath!=null && previewPath.Count>0 && previewUnit.Cell.Equals(cell);
                bool selectedCell=selectionFootprint.Contains(cell);
                Color? hintColor=attackHints.TryGetValue(cell,out var hint)?hint.GridColor:(Color?)null;
                if(selectedCell || blue || edges!=0 || targetPreview!=0)
                    rangeSprites.Add(i,CrownRangePaint.Cell(selectedCell,blue,edges,faction,targetPreview,hintColor));
                if(ghost || pathStart || pathIndex>=0 || CrownCellHintController.HasTargetMark(targetPreview))
                {
                    var prior=pathIndex<=0?previewUnit?.Cell??cell:previewPath[pathIndex-1];
                    var next=pathStart?previewPath[0]:pathIndex>=0 && pathIndex+1<previewPath.Count?previewPath[pathIndex+1]:cell;
                    var cellHint=ExtraHint(map,cell);
                    cellHint.PathGeometry(pathStart || pathIndex>=0,pathStart?Vector2.zero:new Vector2(prior.X-cell.X,cell.Y-prior.Y),new Vector2(next.X-cell.X,cell.Y-next.Y),pathIndex>=0 && pathIndex==previewPath.Count-1,previewUnit==null?Vector2.zero:UnitPoint(previewUnit,map)-MapPoint(previewUnit.Cell,map));
                    cellHint.Preview(ghost?Sprite(CrownUnitPortrait.Key(CrownBoardRules.UnitData(previewUnit))):null,targetPreview,ghost?CrownPlayerColors.ForPlayer(s,previewUnit.Owner):0,ghost?previewUnit.UnitId:null,ghost?CrownBoardRules.UnitData(previewUnit).VisualId:null,hintColor,ghost && ghostLeft);
                }
            }
            RenderGroupAndSkillHints(map);
            rangeSprites.Apply();
            while(m_View.CellHints.ItemWrapper.Count>hintCount)m_View.CellHints.RemoveItem(m_View.CellHints.ItemWrapper.Count-1);
            return selectedDrawing;
        }

        private void RefreshSettlementsAndTerrain(CrownMapDefinition map,CrownBattleState shown,int observer)
        {
            var catalog=DataApi.GetData<CrownMapCatalogData>();
            for(int drawingIndex=0;drawingIndex<villageDrawings.Count;drawingIndex++)
            {
                var village=villageDrawings[drawingIndex];
                var buildingState=shown.Buildings[village.BuildingIndex];int owner=buildingState.Owner;
                var definition=map.Buildings[village.BuildingIndex];
                if(definition.Headquarters && owner>=0)
                {
                    var model=catalog.HeadquartersTemplate(shown.Armies[owner].Info.Faction,buildingState.Tier);
                    if(model.Id!=village.TemplateId)
                    {
                        component.Terrain.BuildingRoads.SetModel(village.BuildingIndex,model);
                        village.Controller.Bind(model,ResourceApi.LoadSprite(CrownHeadquartersCsvData.ModelSprite(model)),MapPoint(definition.Anchor,map),m_View.UnitLayer);
                        village.Controller.AdaptRoad(model,terrainSurface,definition.Anchor,map);village.TemplateId=model.Id;villageDrawings[drawingIndex]=village;
                    }
                }
                string order=buildingState.Owner==observer && buildingState.Order!=CrownOrderKind.None
                    ?(buildingState.Remaining==0?LocApi.GetLocText("CROWN_TEXT_0607"):" "+buildingState.Remaining+LocApi.GetLocText("CROWN_TEXT_0608")):"";
                int bottom=definition.Anchor.Y;foreach(var member in definition.Members)bottom=Mathf.Max(bottom,member.Y);
                village.Controller.ShowOrder(order,MapPoint(definition.Anchor,map)+new Vector2((definition.Centroid.x-definition.Anchor.X)*48,(definition.Anchor.Y-bottom)*48-42),m_View.SettlementOverlay);
                village.Controller.ShowOwnership(owner>=0?Sprite(CrownFactionCsvData.Get(shown.Armies[owner].Info.Faction).EmblemKey):null,owner>=0?CrownPlayerColors.ForPlayer(shown,owner):0,owner>=0);
                int capture=buildingState.CapturePoints,capturer=buildingState.CaptureOwner;
                int flagPlayer=owner>=0?owner:capturer;
                int prosperity=buildingState.Prosperity;
                bool headquartersCapture=definition.Headquarters && (capturer>=0 && capture>0 || owner>=0 && CrownTeamRules.IsEnemy(shown,owner,observer) &&
                    shown.Units.Exists(u=>u.Owner==observer && u.Hp>0 && definition.Contains(u.Cell)));
                village.Controller.ShowCapture(CrownPlayerColors.ForPlayer(shown,definition.Headquarters?(capturer>=0?capturer:observer):flagPlayer),capture,prosperity,owner>=0,!definition.Headquarters || headquartersCapture,definition.Headquarters);
                bool busyVisible=owner>=0;
                village.Controller.ShowBusy(shown.Buildings[village.BuildingIndex].Order,busyVisible,definition.Headquarters,CrownEconomyRules.RecruitmentLimitReached(shown,shown.Buildings[village.BuildingIndex]));
            }
            component.Terrain.BuildingRoads.UpdateOwners(shown);
            component.Terrain.BuildingRoads.Apply();
            component.Terrain.Forests.Prepare(terrainSurface);
            component.Terrain.PrepareSurface(terrainSurface);
            component.Terrain.BindRocks(rockSurface,terrainSurface);
            RefreshForestDrawings(map);
            m_View.MapTerrain.texture=component.Terrain.Surface;
        }

        private void RefreshSelectedUnitHud(CrownBattleState s,int observer,CrownUnitState selectedUnit)
        {
            bool show=selectedUnit!=null;
            RefreshSelectionHudColors(s,observer,show?selectedUnit.Owner:-2);
            if(!show){ClearUnitStatuses();detailPortrait.Clear(m_View.Portrait);}
            m_View.InfoPortraitFrame.gameObject.SetActive(show);
            m_View.InfoFactionFlag.gameObject.SetActive(show && selectedUnit.Owner>=0);
            m_View.UnitSummary.SetActive(show);
            SetUnitPanelVisible(show && !IsTossSelection);
            if(show)
            {
                var d=CrownBoardRules.UnitData(selectedUnit);
                var backdrop=Sprite(CrownUnitPortrait.BackdropKey(s,selectedUnit.Owner));
                m_View.InfoPortraitBackdrop.texture=backdrop==null?null:backdrop.texture;
                m_View.InfoPortraitBackdrop.uvRect=new Rect(0,.1f,1,.8f);
                int playerColor=CrownPlayerColors.ForPlayer(s,selectedUnit.Owner);
                detailPortrait.Bind(m_View.Portrait,d.VisualId,playerColor);
                if(selectedUnit.Owner>=0)
                {
                    m_View.InfoFactionFlag.sprite=Sprite(CrownFactionCsvData.Get(s.Armies[selectedUnit.Owner].Info.Faction).HeaderFlagKey);
                    CrownPlayerColors.Apply(m_View.InfoFactionFlag,playerColor);
                }
                var hero=CrownHeroRules.Definition(selectedUnit.UnitId);
                m_View.UnitTitle.text=hero?.DisplayName??d.DisplayName;
                var nameRect=m_View.UnitTitle.rectTransform;
                nameRect.offsetMin=new Vector2(hero!=null && selectedUnits.Count==1?HeroUnitTitleLeft:UnitTitleLeft,nameRect.offsetMin.y);
                m_View.UnitPlayerName.text=CrownTeamRules.IsParticipant(s,selectedUnit.Owner)
                    ?s.Armies[selectedUnit.Owner].Info.Identity?.Name??string.Empty
                    :string.Empty;
                m_View.UnitPlayerName.color=CrownPlayerColors.Color(playerColor);
                RefreshUnitAttributes(s,selectedUnit);
            }
            RefreshSkills(selectedUnit);
        }
        private void BindProjectileEvents(CrownBattleComponent source)
        {
            if(source!=null)source.EventCameraPanSeconds=Mathf.Max(0,m_View.CameraPanDuration);
            if(projectileEventSource==source)return;
            projectileEventSource=source;
            recruitmentCommitted.RebindTarget(source?.RecruitmentCommitted);
            presentationCompleting.RebindTarget(source?.PresentationEventCompleting);
            captureFlagLanded.RebindTarget(source?.CaptureFlagLanded);
            skillFailure.RebindTarget(source?.SkillFailure);
        }
        private readonly ScopedAudioOutput moonAudio=new();
        private readonly List<(int Unit,AudioHandle Handle)> moonFur=new();
        private const float MoonFurVolume=.42f;

        private void PlayMoonFur(int unit,bool returning)
        {
            var options=AudioPlayOptions.Default;
            options.GroupKey="CrownEffects";options.Priority=192;
            options.Volume=MoonFurVolume;
            options.Pitch=1f+(unit%9-4)*.009f;
            var handle=CrownAudio.PlayAnimationSound(returning?"Crown_MoonShed":"Crown_MoonFur",options);
            if(handle.IsValid)moonFur.Add((unit,handle));
        }

        // Keep following the unit after its shorter visual transition has ended.
        private void UpdateMoonAudio(bool stop)
        {
            moonAudio.Prune(stop);
            if(moonFur.Count==0)return;
            for(int i=moonFur.Count-1;i>=0;i--)
            {
                var (unit,handle)=moonFur[i];
                if(!stop && unitDrawings.ContainsKey(unit) && AudioApi.IsPlaying(handle))continue;
                AudioApi.Stop(handle);moonFur.RemoveAt(i);
            }
            if(moonFur.Count==0)return;
            var rect=m_View.MapViewport.rect;
            float gain=MoonFurVolume*CrownPreferences.Current.Effects;
            foreach(var (unit,handle) in moonFur)
            {
                var offset=spriteViewport.MapToViewport(unitDrawings[unit].DrawPosition)-rect.center;
                float x=offset.x/Mathf.Max(1,rect.width*.5f),y=offset.y/Mathf.Max(1,rect.height*.5f);
                AudioApi.SetPanStereo(handle,Mathf.Clamp(x,-1,1)*.75f);
                AudioApi.SetVolume(handle,gain/Mathf.Max(1,Mathf.Max(Mathf.Abs(x),Mathf.Abs(y))));
            }
        }

        private void ResetTerritoryPresentation()
        {
            UpdateMoonAudio(true);
            component?.Terrain?.Factions.TickTransition(0,true);
            settlementWaves.Clear();
            foreach(var drawing in villageDrawings)drawing.Controller.ResetCaptureDrop();
        }
        private void OnCaptureFlagLanded(CrownBattleEvent e)
        {
            var source=projectileEventSource;if(source?.State==null)return;
            int observer=CrownObserver.Player(source.State);
            CrownAudio.PlayTask(DataApi.GetData<CrownPresentationData>()?.CaptureFlagLandSoundTask,settlementAudio);
        }
        private void CompleteProjectileEvent(CrownBattleComponent source,CrownBattleEvent e)
        {
            if(source?.State==null || source!=projectileEventSource)return;
            PostVitalMessage(source,e);
            PostTurnCompletionMessage(source.State,e);
            if(source.PresentationWasSkipped){blastAudio.Prune(true);return;}
            if(e.ChannelStateCaptured && e.ChannelAfter!=null && !source.PresentationBlocked)
            {
                int observer=CrownObserver.Player(source.State);
                if(source.VisualUnits.Exists(unit=>unit.Id==e.Actor))
                {
                    var skill=DataApi.GetData<CrownSkillCsvData>(e.ChannelAfter.SkillId);
                    if(!string.IsNullOrEmpty(skill?.ChannelStartAudioKey))
                        PlayAnimationAudio(skill.ChannelStartAudioKey,skill.ChannelStartAudioVolume);
                }
            }
            BeginCellWave(e);
            var prior=activeCombatEffects;
            if(m_View.CombatEffects!=null)
                activeCombatEffects=FindCombatEffects(source.CurrentPresentation)??prior;
            try
            {
                CompleteProjectileEvents(source,e,this);
                // A long frame can pass the cue and remove the visual victim before the next draw.
                if(!source.PresentationBlocked && CrownPresentation.IsFatalImpact(e))
                {
                    var target=source.VisualUnits.Find(u=>u.Id==e.Target);
                    int observer=CrownObserver.Player(source.State);
                    if(target!=null)
                    {
                        BeginReaction(source);
                        var actor=source.VisualUnits.Find(u=>u.Id==e.Actor);
                        var reaction=CrownPresentation.ResolveHitReaction(source,e,target,actor);
                        CrownPresentation.PlayDeathAudio(reaction,target.Id,reaction.Duration,CombatCursor.DeathSoundUnits,impactAudio);
                    }
                }
            }
            finally{activeCombatEffects=prior;}
            AdvanceSettlementAudio(source,e,source.PresentationTime,settlementAudio);
        }
        private static bool CompleteProjectileEvents(CrownBattleComponent source,CrownBattleEvent e,IFrameAnimationAudioOutput audio)
        {
            var state=source.State;
            if(state==null || source.PresentationBlocked || source.Projectile.Animation==null)return false;
            int observer=CrownObserver.Player(state);
            var actor=source.VisualUnits.Find(u=>u.Id==e.Actor);var target=source.VisualUnits.Find(u=>u.Id==e.Target);
            bool hasActor=actor!=null;
            bool hasTarget=target!=null;
            if(!hasActor || !(hasTarget || e.Kind==CrownEventKind.ScatterMiss) || DataApi.GetData<CrownPresentationData>()==null)return false;
            int previous=source.Projectile.AnimationEventFrame;
            CrownProjectileSystem.RunAnimationEvents(source,e,actor,target,audio);
            return source.Projectile.AnimationEventFrame>previous;
        }
        private void ResetAllReactions()
        {
            activeCombatEffects=null;defaultCombatCursor.Clear();
            if(m_View.CombatEffects!=null)
                while(m_View.CombatEffects.ItemWrapper.Count>0)RemoveCombatEffects(m_View.CombatEffects.ItemWrapper.Count-1);
            ResetReaction(true);
        }
        private void RemoveCombatEffects(int index)
        {
            var view=m_View.CombatEffects.GetItem<CrownCombatEffectsController>(index).Effects;
            animationImages.Bind(view.Projectile,null);animationImages.Bind(view.MapImpact,null);
            foreach(var image in view.ScatterProjectiles)animationImages.Bind(image,null);
            foreach(var image in view.ScatterImpacts)animationImages.Bind(image,null);
            m_View.CombatEffects.RemoveItem(index);
        }
        private void BeginReaction(CrownBattleComponent source)
        {
            using var profile=reactionBeginMarker.Auto();
            if(reactionRevision==source.PresentationRevision && reactionEvent==source.PresentationIndex)return;
            ResetReaction(false);reactionRevision=source.PresentationRevision;reactionEvent=source.PresentationIndex;actionSoundFrame=-1;
            for(int i=0;i<scatterReactionFrames.Length;i++){scatterReactionFrames[i]=-1;scatterImpactPlayed[i]=false;}
        }
        private void ResetReaction(bool stop=false)
        {
            CombatCursor.AreaReactionFrames.Clear();
            CombatCursor.DeathSoundUnits.Clear();CombatCursor.ElementalSoundHits.Clear();CombatCursor.ImpactTaskTargets.Clear();
            CombatCursor.SpellReleaseCues=0;CombatCursor.FrostGround=null;
            actionPoseStrike=-1;
            foreach(var drawing in unitDrawings)
                if(component?.CurrentPresentation==null || component.PresentationEvents.Exists(e=>e.Actor==drawing.Key || e.Target==drawing.Key))
                {drawing.Value.ClearPoseEcho();drawing.Value.ClearAnimationEffect();drawing.Value.ClearAnimationBackdrop();}
            for(int i=reactionSounds.Count-1;i>=0;i--)
                if(stop || !AudioApi.IsPlaying(reactionSounds[i]))
                {if(stop)AudioApi.Stop(reactionSounds[i]);reactionSounds.RemoveAt(i);}
            reactionRevision=reactionEvent=reactionFrame=impactSoundFrame=overlaySoundFrame=CombatCursor.InteractionOverlayFrame=CombatCursor.BackdropFrame=-1;
        }
        private void StopConstructionAudio()
        {
            constructionAudio.Prune(true);
            PauseSettlementAudio();
            impactAudio.Prune(true);
        }
        private void ResetConstructionAudio(bool stop=false)
        {
            constructionAudio.Prune(stop);constructionRevision=constructionEvent=-1;
            impactAudio.Prune(stop);
            headquartersEvents.Reset();smokeEvents.Reset();malletEvents.Reset();fireworksEvents.Reset();
        }
        private static void RunConstructionEvents(CrownAnimationData clip,float seconds,bool loop,ConstructionEventCursor cursor,CrownBattleEvent e,IFrameAnimationAudioOutput audio)
        {
            if(!ReferenceEquals(cursor.Animation,clip)){cursor.Reset();cursor.Animation=clip;}
            int frame=loop?clip.PlaybackSequence.LoopFrameAt(seconds/clip.Duration):clip.FrameAt(seconds);
            // A null output primes a newly reopened view without replaying elapsed cues.
            if(audio!=null)foreach(var entry in clip.Events)
                if(CrownAnimationEvents.Crossed(entry.Frame,cursor.Frame,frame,clip.Frames.Length,loop))
                    CrownAnimationEvents.Trigger(clip,entry,null,null,e,audio);
            cursor.Frame=frame;
        }
        private void UpdateConstructionAudio()
        {
            var s=component?.State;
            if(s==null || s.Phase!=CrownPhase.Presenting || component.PresentationIndex>=component.PresentationEvents.Count)
            {ResetConstructionAudio();return;}
            var e=component.PresentationEvents[component.PresentationIndex];int observer=CrownObserver.Player(s);
            if(e.Kind!=CrownEventKind.CapitalUpgrade && e.Kind!=CrownEventKind.Festival)
            {ResetConstructionAudio();return;}
            if(constructionRevision!=s.Revision || constructionEvent!=component.PresentationIndex)
            {
                ResetConstructionAudio();constructionRevision=s.Revision;constructionEvent=component.PresentationIndex;
            }
            // Keep event cursors while the shared presentation clock is paused.
            if(component.PresentationBlocked){constructionAudio.Prune(true);return;}
            constructionAudio.Prune(false);
            if(e.Kind==CrownEventKind.CapitalUpgrade&&CrownPresentation.HasWholeHeadquarters(s,e))
            {
                var clip=CrownWholeSettlementRules.HeadquartersClip(s,e);
                if(clip!=null)AdvanceConstructionEvents(e,clip,component.PresentationTime,constructionAudio);
                return;
            }
            var headquarters=e.Kind==CrownEventKind.CapitalUpgrade?CrownPresentation.UpgradeConfiguration(s,e).UpgradeAnimation:null;
            AdvanceConstructionEvents(e,headquarters,Mathf.Max(0,component.PresentationTime),constructionAudio);
        }
        private void AdvanceConstructionEvents(CrownBattleEvent e,CrownAnimationData headquarters,float time,IFrameAnimationAudioOutput audio)
        {
            float buildTime=headquarters==null?0:headquarters.Duration;
            // Crossing into celebration ends event sampling, not already-started one-shot audio.
            if(headquarters!=null)
            {
                RunConstructionEvents(headquarters,Mathf.Min(time,buildTime),false,headquartersEvents,e,audio);
                // Finish crossed construction frames once even when a tick enters celebration.
                // The next loop's frame zero at the exclusive construction end must not fire.
                float constructionTime=Mathf.Min(time,Mathf.Max(0,buildTime-.00001f));
                RunConstructionEvents(CrownAnimationRules.Presentation("Upgrade-Smoke"),constructionTime,true,smokeEvents,e,audio);
                RunConstructionEvents(CrownAnimationRules.Presentation("Upgrade-Mallet"),constructionTime,true,malletEvents,e,audio);
            }
            if(time>=buildTime)
            {
                RunConstructionEvents(CrownAnimationRules.Presentation("Upgrade-Fireworks"),time-buildTime,false,fireworksEvents,e,audio);
            }
        }
        private static void ReleaseDrawingResource(UnityEngine.Object resource)
        {if(Application.isPlaying)UnityEngine.Object.Destroy(resource);else UnityEngine.Object.DestroyImmediate(resource);}
        protected override void OnUiClose(){UpdateMoonAudio(true);activeStatusBars.Clear();displayedWorld=default;occupiedIndices.Clear();hintIndices.Clear();hintScheduled=null;selectionFootprint.Clear();directTargetStyles.Clear();rangeSprites.Release();ReleaseUnitIconSurfaces();SetSkillHotkeys(false);ClearAreaCompanions();ResetInteraction();ReleaseDrawingMap();ReleaseSettlementParts();if(headquartersRoadMaterial!=null)ReleaseDrawingResource(headquartersRoadMaterial);headquartersRoadMaterial=null;BindProjectileEvents(null);ResetAllReactions();ResetConstructionAudio(true);infoCell=null;CloseCellTooltip();if(component!=null)CrownPresentation.SetResourcesEnabled(component,false);component=null;cellOccupants=null;unitDrawings.Clear();drawnUnits.Clear();wantedUnits.Clear();villageDrawings.Clear();animationImages.Dispose();reachable.Clear();attackCells.Clear();healCells.Clear();hovered=null;pointerData=null;selected=-1;SelectedBuilding=null;}
        protected override void OnCrownDestroy(){UpdateMoonAudio(true);activeStatusBars.Clear();rangeSprites.Release();ReleaseUnitIconSurfaces();SetSkillHotkeys(false);ClearAreaCompanions();ClearUnitForeground();ReleaseDrawingMap();ReleaseSelectionHudColors();if(m_UnitPlayerNameMaterial!=null)ReleaseDrawingResource(m_UnitPlayerNameMaterial);m_UnitPlayerNameMaterial=null;if(headquartersRoadMaterial!=null)ReleaseDrawingResource(headquartersRoadMaterial);headquartersRoadMaterial=null;BindProjectileEvents(null);ResetAllReactions();ResetConstructionAudio(true);RestoreFinalMap();if(terrainSurface!=null)ReleaseDrawingResource(terrainSurface);terrainSurface=null;if(rockSurface!=null)ReleaseDrawingResource(rockSurface);rockSurface=null;}
    }
}
