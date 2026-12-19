using System.Collections.Generic;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed partial class CrownProductionController : CrownRecruitDetailController<CrownProductionView>
    {
        private CrownBattleComponent component;private string buildingId,unitId;private ListenableItemListener changed;
        private bool awaitingRecruit;
        private enum EProductionMode { Normal,Hero,Mythic }
        private EProductionMode m_Mode;
        private bool heroMode=>m_Mode==EProductionMode.Hero;
        private bool mythicMode=>m_Mode==EProductionMode.Mythic;
        private string requestedHero;
        private string hoveredUnit;
        private Material buildingSurface;
        private Material buildingDye;
        public RectTransform VisiblePanel=>IsShown() && component!=null?m_View.Panel:null;
        public bool TryRitualFootprint(out CrownUnitFootprint footprint)
        {
            footprint=default;var state=component?.State;
            if(!IsShown() || !mythicMode || state==null || state.Phase!=CrownPhase.Ready || !CrownObserver.CanControl(state))return false;
            var home=CrownBoardRules.Building(state,buildingId);
            if(home==null || home.Owner!=state.CurrentPlayer || home!=CrownTechnologyRules.Headquarters(state,state.CurrentPlayer))return false;
            string id=home.Order==CrownOrderKind.Ritual?home.UnitId:hoveredUnit??unitId;
            if(CrownMythicRitualRules.Candidate(id)==null)return false;
            var data=CrownAttributeRules.ForPlayer(state,home.Owner,id);
            if(!CrownEconomyRules.LocalDeploymentCell(state,home,data,out var cell))return false;
            footprint=new CrownUnitFootprint(cell,data);return true;
        }
        protected override void OnTypographyChanged(){if(component?.State!=null)Refresh();}
        private void LayoutRoster()
        {
            var list=(RectTransform)m_View.Units.transform;
            list.sizeDelta=new Vector2(390,32+(heroMode?1:3)*48+m_View.Units.ItemWrapper.Count*80);
            float rosterY=16;
            var faction=component.State.Armies[component.State.CurrentPlayer].Info.Faction;
            for(int i=0;i<3;i++)
            {
                m_View.TierLabels[i].gameObject.SetActive(!heroMode || i==0);
                if(heroMode && i>0)continue;
                m_View.TierLabels[i].text=heroMode?LocApi.GetLocText("CROWN_HERO_ROSTER"):CrownUiText.BaseName(faction,i+1);
                m_View.TierLabels[i].rectTransform.sizeDelta=new Vector2(370,38);
                m_View.TierLabels[i].rectTransform.anchoredPosition=new Vector2(0,-rosterY-19);
                rosterY+=48;
                for(int j=0;j<m_View.Units.ItemWrapper.Count;j++)
                {
                    var card=m_View.Units.GetItem<CrownUnitCardController>(j);
                    if(card.Tier!=i+1)continue;
                    card.SetPosition(new Vector2(0,-rosterY-40));rosterY+=80;
                }
            }
        }
        protected override void OnCrownUpdate(float deltaTime)=>LayoutPanel();
        private void LayoutPanel()
        {
            var viewport=UiCanvasViewport.GetContentRoot(transform.GetComponentInParent<Canvas>().gameObject);
            float top=viewport.rect.height*.5f-UiApi.GetUiController<CrownBoardController>().ResourceBarHeight-16;
            float bottom=-viewport.rect.height*.5f+24;
            float height=Mathf.Min(952,top-bottom);
            m_View.Panel.sizeDelta=new Vector2(1268,height);
            m_View.Panel.anchoredPosition=new Vector2(viewport.rect.width*.5f-658,bottom+height*.5f);
        }
        protected override void InitListeners()=>changed=ModelWrapper.CreateVariableDirtyListener<int>(EControllerLifeCycle.Show,_=>Refresh());
        protected override void OnCrownInit()
        {
            base.OnCrownInit();
            buildingSurface=m_View.BuildingPortrait.material;
            m_View.Back.onClick.AddListener(Hide);
            m_View.Start.onClick.AddListener(()=>Send(CrownActionKind.Recruit));
            m_View.CancelOrder.onClick.AddListener(()=>UiApi.GetUiController<CrownConfirmationController>().Ask(LocApi.GetLocText(mythicMode?"CROWN_RITUAL_CANCEL_CONFIRM":"CROWN_TEXT_0690"),new CrownAction{Kind=CrownActionKind.CancelOrder,Building=buildingId}));
        }
        public void OpenBuilding(string id)
        {
            var state=EcsApi.GetSingletonRawComponent<CrownBattleComponent>()?.State;
            if(state==null || !CrownEconomyRules.RecruitmentEnabled(CrownBoardRules.Map(state).Buildings.Find(b=>b.Id==id)))return;
            m_Mode=EProductionMode.Normal;requestedHero=null;buildingId=id;if(IsShown())PopulateRoster();else Show();
        }
        public void OpenHeroes(string id,string selectedUnit=null)
        {
            var state=EcsApi.GetSingletonRawComponent<CrownBattleComponent>()?.State;
            if(state==null || !CrownObserver.CanControl(state) || state.Phase!=CrownPhase.Ready)return;
            var building=CrownBoardRules.Building(state,id);
            var definition=CrownBoardRules.Map(state).Buildings.Find(row=>row.Id==id);
            if(building?.Owner!=state.CurrentPlayer || definition?.Headquarters!=true)return;
            m_Mode=EProductionMode.Hero;requestedHero=selectedUnit;buildingId=id;
            if(IsShown())PopulateRoster();else Show();
        }
        public void OpenRitual(string id)
        {
            var state=EcsApi.GetSingletonRawComponent<CrownBattleComponent>()?.State;
            if(state==null || !CrownObserver.CanControl(state) || state.Phase!=CrownPhase.Ready ||
                !CrownMythicRitualRules.Enabled(state.Armies[state.CurrentPlayer].Info.Faction) || CrownTechnologyRules.Headquarters(state,state.CurrentPlayer)?.Id!=id)return;
            m_Mode=EProductionMode.Mythic;requestedHero=null;buildingId=id;
            if(IsShown())PopulateRoster();else Show();
        }
        protected override void OnCrownShow()
        {transform.SetAsLastSibling();
            component=EcsApi.GetSingletonRawComponent<CrownBattleComponent>();changed.RebindTarget(component?.Changed);
            if(component!=null)component.UiBlockers++;
            PopulateRoster();
            LayoutPanel();
        }
        private void PopulateRoster()
        {
            CloseDetailHover();
            hoveredUnit=null;m_View.Units.ClearItems();unitId=null;
            if(component?.State==null)return;var s=component.State;
            var faction=s.Armies[s.CurrentPlayer].Info.Faction;
            var roster=heroMode?CrownHeroRules.Roster(faction).ConvertAll(hero=>DataApi.GetData<CrownUnitCsvData>(hero.UnitId)):
                CrownFactionCsvData.Get(faction).Roster();
            if(mythicMode)
            {
                roster=new List<CrownUnitCsvData>();
                foreach(var id in CrownFactionCsvData.Get(faction).RitualIds)
                    roster.Add(DataApi.GetData<CrownUnitCsvData>(CrownMythicRitualRules.Definition(id).UnitId));
            }
            // Group stably by required tier, preserving configured order inside each group.
            var grouped=new List<CrownUnitCsvData>(roster.Count);
            for(int tier=1;tier<=3;tier++)foreach(var row in roster)if(row.Tier==tier)grouped.Add(row);
            roster=grouped;
            if(heroMode && requestedHero!=null && roster.Exists(row=>row.Id==requestedHero))unitId=requestedHero;
            requestedHero=null;
            // Reopening an active order should show the troop being built or deployed.
            var order=CrownBoardRules.Building(s,buildingId);
            int playerColor=CrownPlayerColors.ForPlayer(s,order?.Owner??s.CurrentPlayer);
            if((order?.HasPendingRecruitment==true || mythicMode && order?.Order==CrownOrderKind.Ritual) && roster.Exists(d=>d.Id==order.UnitId))unitId=order.UnitId;
            int index=0;foreach(var d in roster)
            {
                if(unitId==null)unitId=d.Id;
                var home=CrownBoardRules.Building(s,buildingId);
                bool locked=heroMode?CrownEconomyRules.RecruitProblems(s,home,CrownAttributeRules.ForPlayer(s,s.CurrentPlayer,d.Id),choosePlacement:true).Count>0:
                    d.Tier>CrownEconomyRules.HeadquartersTier(s,s.CurrentPlayer);
                if(mythicMode)locked=CrownMythicRitualRules.Problem(s,home,d.Id)!=null;
                var card=m_View.Units.AddItem<CrownUnitCardController>();card.Bind(d,index,locked,Select,playerColor,HoverUnit,heroMode?null:RecruitUnit);
                card.SetPosition(new Vector2(0,-68-index*80-(d.Tier-1)*32));index++;
            }
            Refresh();
            m_View.DetailScroll.StopMovement();
            m_View.DetailScroll.verticalNormalizedPosition=1;
            m_View.RosterScroll.StopMovement();
            m_View.RosterScroll.verticalNormalizedPosition=1;
        }
        private void Select(string id){CloseDetailHover();unitId=id;Refresh();m_View.DetailScroll.StopMovement();m_View.DetailScroll.verticalNormalizedPosition=1;}
        private void HoverUnit(string id,bool entered)
        {
            if(!entered && hoveredUnit!=id)return;
            string next=entered?id:null;
            if(hoveredUnit==next)return;
            hoveredUnit=next;
            if(mythicMode)UiApi.GetUiController<CrownBoardController>()?.RefreshRitualFootprint();
            RefreshResourcePreview();
        }
        private void RecruitUnit(string id){Select(id);Send(CrownActionKind.Recruit);}
        private void RefreshResourcePreview()
        {
            var s=component?.State;if(s==null)return;
            var b=CrownBoardRules.Building(s,buildingId);
            if(b==null || b.HasPendingRecruitment || mythicMode && b.Order==CrownOrderKind.Ritual || awaitingRecruit || !CrownObserver.CanControl(s) || s.Phase!=CrownPhase.Ready)
            {if(ReferenceEquals(component.ViewedResourceChange.Value.Source,this))component.ViewedResourceChange.SetValue(default);return;}
            var id=hoveredUnit??unitId;if(id==null)return;
            var d=CrownAttributeRules.ForPlayer(s,b.Owner,id);
            int count=d.ProductionCount;
            var cost=CrownEconomyRules.RecruitmentCost(s,b,d);
            component.ViewedResourceChange.SetValue(new CrownResourceChange{Source=this,Player=b.Owner,Revision=s.Revision,
                Food=cost.Food,Gold=cost.Gold,Tribute=CrownEconomyRules.RecruitTributeCost(s,b,id),Supply=checked(d.Supply*count)});
        }
        private void RefreshBoardAndResourcePreview()
        {
            UiApi.GetUiController<CrownBoardController>()?.Refresh();
            RefreshResourcePreview();
        }
        private bool CanBeginRitual(CrownBattleState state,CrownBuildingState home)
        {
            string reason=CrownMythicRitualRules.Problem(state,home,unitId,out bool clearHeadquarters);
            if(clearHeadquarters)
                UiApi.GetUiController<CrownBoardController>()?.ShowPlayerNotice(CrownMythicRitualRules.ClearHeadquartersKey);
            return reason==null;
        }

        private void Send(CrownActionKind kind)
        {
            var s=component?.State;if(s==null || s.Phase!=CrownPhase.Ready || component.Commands.Count>0)return;
            if(mythicMode && kind==CrownActionKind.Recruit)
            {
                var home=CrownBoardRules.Building(s,buildingId);
                if(!CrownObserver.CanControl(s) || !CanBeginRitual(s,home))return;
                var stats=CrownAttributeRules.ForPlayer(s,s.CurrentPlayer,unitId);
                var command=new CrownAction{Kind=CrownActionKind.BeginRitual,Player=s.CurrentPlayer,Revision=s.Revision,Building=buildingId,RecruitId=unitId};
                UiApi.GetUiController<CrownConfirmationController>().AskConfirmation(LocApi.GetLocText("CROWN_RITUAL_CONFIRM",stats.DisplayName,CrownEconomyRules.RecruitmentCost(s,home,stats).Food,stats.Supply,CrownMythicRitualRules.Candidate(unitId).Turns),()=>
                {
                    if(component?.State!=s || s.Phase!=CrownPhase.Ready || s.Revision!=command.Revision || s.CurrentPlayer!=command.Player ||
                        buildingId!=command.Building || unitId!=command.RecruitId || !mythicMode || component.Commands.Count>0 || !CrownObserver.CanControl(s))return;
                    if(!CanBeginRitual(s,CrownBoardRules.Building(s,buildingId))){Refresh();return;}
                    component.Commands.Enqueue(command);awaitingRecruit=true;m_View.Start.interactable=false;RefreshBoardAndResourcePreview();
                });
                return;
            }
            if(kind==CrownActionKind.Recruit)
            {
                if(unitId!=null)UiApi.GetUiController<CrownBoardController>()?.BeginRecruitPlacement(unitId,buildingId);
                return;
            }
            component.Commands.Enqueue(new CrownAction{Kind=kind,Player=s.CurrentPlayer,Revision=s.Revision,Building=buildingId,RecruitId=unitId});
            awaitingRecruit=true;m_View.Start.interactable=false;RefreshBoardAndResourcePreview();
        }
        private void Refresh()
        {
            var s=component?.State;var b=s==null?null:CrownBoardRules.Building(s,buildingId);
            if(b==null || !CrownObserver.CanControl(s) || b.Owner!=s.CurrentPlayer || s.Phase!=CrownPhase.Ready){Hide();return;}
            // Instant production clears its order before the UI refresh; the turn quota records success.
            if(awaitingRecruit && b.RecruitmentUsedThisTurn){awaitingRecruit=false;Hide();return;}
            if(component.Commands.Count==0)awaitingRecruit=false;
            var def=CrownBoardRules.Map(s).Buildings.Find(x=>x.Id==b.Id);var d=unitId==null?null:CrownAttributeRules.ForPlayer(s,b.Owner,unitId);var army=s.Armies[b.Owner];
            m_View.Title.text=mythicMode?LocApi.GetLocText("CROWN_RITUAL_TITLE"):heroMode?LocApi.GetLocText("CROWN_HERO_RECRUIT_TITLE"):
                def.Headquarters?CrownUiText.BaseName(army.Info.Faction,b.Tier):BbxCommon.LocApi.GetLocText(def.Name);
            m_View.Start.GetComponentInChildren<TMPro.TextMeshProUGUI>().text=LocApi.GetLocText(mythicMode?"CROWN_RITUAL_START":heroMode?"CROWN_HERO_RECRUIT":"CROWN_TEXT_0909");
            LayoutRoster();
            m_View.Summary.gameObject.SetActive(d!=null);
            m_View.CostFrame.gameObject.SetActive(d!=null);
            if(d==null)
            {
                m_View.PortraitBackdrop.sprite=ResourceApi.LoadSprite(CrownUnitPortrait.BackdropKey(s,b.Owner));
                ClearDetails();m_View.UnitName.text=LocApi.GetLocText("CROWN_HERO_EMPTY");
                m_View.Metadata.text=string.Empty;m_View.Description.text=string.Empty;
                foreach(var value in m_View.AttributeValues)value.text=string.Empty;
                foreach(var value in m_View.ResourceAmounts)value.text="0";
                m_View.Reasons.text=LocApi.GetLocText("CROWN_HERO_EMPTY");m_View.Reasons.gameObject.SetActive(true);
                m_View.Start.gameObject.SetActive(true);m_View.Start.interactable=false;m_View.CancelOrder.gameObject.SetActive(false);
                m_View.FactionFlag.gameObject.SetActive(false);
                m_View.BuildingPortrait.enabled=false;
                m_View.Description.text=LocApi.GetLocText("CROWN_HERO_EMPTY");
                LayoutDetails(null,null,null);RefreshBoardAndResourcePreview();return;
            }
            var catalog=DataApi.GetData<CrownMapCatalogData>();
            var template=def.Headquarters?catalog.HeadquartersTemplate(army.Info.Faction,b.Tier):catalog.Template(def.TemplateId);
            // Legacy authored maps may legally have no building model template.
            m_View.BuildingPortrait.enabled=template!=null;
            if(template!=null)
            {
                m_View.BuildingPortrait.sprite=ResourceApi.LoadSprite(CrownHeadquartersCsvData.ModelSprite(template));
                if(buildingDye==null)buildingDye=new Material(template.UseChromaMatte?m_View.MatteBuildingSurface:buildingSurface){name="CrownProductionVillage"};
                buildingDye.SetFloat("_ChromaMatte",template.UseChromaMatte?1:0);
                CrownPlayerColors.ConfigureVillage(buildingDye,template);CrownPlayerColors.ApplyVillage(buildingDye,CrownPlayerColors.ForPlayer(s,b.Owner),b.Owner>=0);
                m_View.BuildingPortrait.material=buildingDye;
            }
            BindDetails(s,b.Owner,b,d,heroMode?CrownHeroRules.Definition(unitId):null,mythicMode);
            for(int i=0;i<m_View.Units.ItemWrapper.Count;i++)
            {
                var card=m_View.Units.GetItem<CrownUnitCardController>(i);
                card.SetRecruitCost(s,b);
                card.SetSelected(unitId);
                if(heroMode)card.SetLocked(CrownEconomyRules.RecruitProblems(s,b,CrownAttributeRules.ForPlayer(s,b.Owner,card.UnitId),choosePlacement:true).Count>0);
                if(mythicMode)card.SetLocked(CrownMythicRitualRules.Problem(s,b,card.UnitId)!=null);
            }
            bool canStart;
            if(mythicMode)
            {
                string reason=CrownMythicRitualRules.Problem(s,b,unitId,out bool clearHeadquarters);
                m_View.Reasons.text=b.Order==CrownOrderKind.Ritual?CrownMythicRitualRules.OrderLabel(b):reason??string.Empty;
                canStart=reason==null || clearHeadquarters;
            }
            else
            {
                var problems=CrownEconomyRules.RecruitProblems(s,b,d,out var notice,choosePlacement:true);
                m_View.Reasons.text=!heroMode && CrownEconomyRules.RecruitmentLimitReached(s,b)
                    ?LocApi.GetLocText("CROWN_RECRUIT_TURN_LIMIT"):string.Join("\n",problems);
                canStart=problems.Count==0 || notice!=null;
            }
            m_View.Reasons.gameObject.SetActive(!string.IsNullOrEmpty(m_View.Reasons.text));
            m_View.Start.interactable=canStart && component.Commands.Count==0;
            bool ownOrder=b.Order==(mythicMode?CrownOrderKind.Ritual:CrownOrderKind.Recruit);
            m_View.Start.gameObject.SetActive(!ownOrder);
            m_View.CancelOrder.interactable=ownOrder;
            m_View.CancelOrder.gameObject.SetActive(ownOrder);
            RefreshBoardAndResourcePreview();
        }
        protected override void OnUiHide()
        {
            if(component!=null && ReferenceEquals(component.ViewedResourceChange.Value.Source,this))component.ViewedResourceChange.SetValue(default);
            changed.RebindTarget(null);
            ClearDetails();
            hoveredUnit=null;
            awaitingRecruit=true;m_View.Units.ClearItems();awaitingRecruit=false;
            if(component!=null)component.UiBlockers=System.Math.Max(0,component.UiBlockers-1);
            component=null;
            UiApi.GetUiController<CrownBoardController>()?.Refresh();
            m_View.BuildingPortrait.material=buildingSurface;
            if(buildingDye!=null){Object.Destroy(buildingDye);buildingDye=null;}
        }
    }
}
