using System.Collections.Generic;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownProductionController : CrownUiControllerBase<CrownProductionView>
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
            if(!CrownEconomyRules.LocalDeploymentCell(state,home,data,out var cell,true))return false;
            footprint=new CrownUnitFootprint(cell,data);return true;
        }
        protected override void OnTypographyChanged(){if(component?.State!=null)Refresh();}
        private void LayoutDetails()
        {
            const float scale=1f;
            m_View.DetailPaper.sizeDelta=new Vector2(740,-248);
            m_View.DetailPaper.anchoredPosition=new Vector2(204,0);
            m_View.DetailScroll.viewport.sizeDelta=new Vector2(720,-32);
            m_View.DetailScroll.viewport.anchoredPosition=Vector2.zero;
            m_View.RosterScroll.viewport.sizeDelta=new Vector2(390,-148);
            m_View.RosterScroll.viewport.anchoredPosition=new Vector2(-365,-50);
            var list=(RectTransform)m_View.Units.transform;
            list.sizeDelta=new Vector2(390,32+(heroMode?1:3)*48+m_View.Units.ItemWrapper.Count*80);
            float rosterY=16;
            var faction=component.State.Armies[component.State.CurrentPlayer].Info.Faction;
            for(int i=0;i<3;i++)
            {
                m_View.TierLabels[i].gameObject.SetActive(!heroMode || i==0);
                if(heroMode && i>0)continue;
                m_View.TierLabels[i].text=heroMode?LocApi.GetLocText("CROWN_HERO_ROSTER"):CrownUiText.BaseName(faction,i+1);
                m_View.TierLabels[i].rectTransform.sizeDelta=new Vector2(370,38*scale);
                m_View.TierLabels[i].rectTransform.anchoredPosition=new Vector2(0,-rosterY-19);
                rosterY+=48;
                for(int j=0;j<m_View.Units.ItemWrapper.Count;j++)
                {
                    var card=m_View.Units.GetItem<CrownUnitCardController>(j);
                    if(card.Tier!=i+1)continue;
                    card.SetPosition(new Vector2(0,-rosterY-40));rosterY+=80;
                }
            }
            m_View.UnitName.rectTransform.sizeDelta=new Vector2(360,56*scale);
            m_View.UnitName.rectTransform.anchoredPosition=new Vector2(130,-28*scale);
            m_View.Metadata.rectTransform.sizeDelta=new Vector2(360,40*scale);
            m_View.Metadata.rectTransform.anchoredPosition=new Vector2(130,-80*scale);
            float first=-124-80*(scale-1),step=34+40*(scale-1);
            for(int i=0;i<7;i++)
            {
                float y=first-i*step;
                m_View.AttributeIcons[i].rectTransform.anchoredPosition=new Vector2(-36,y);
                m_View.AttributeLabels[i].rectTransform.anchoredPosition=new Vector2(70,y);
                m_View.AttributeLabels[i].rectTransform.sizeDelta=new Vector2(146,34);
                m_View.AttributeValues[i].rectTransform.anchoredPosition=new Vector2(240,y);
                m_View.AttributeValues[i].rectTransform.sizeDelta=new Vector2(160,36);
            }
            m_View.AttributeIcons[7].gameObject.SetActive(false);
            m_View.AttributeLabels[7].rectTransform.anchoredPosition=new Vector2(-250,-392);
            m_View.AttributeLabels[7].rectTransform.sizeDelta=new Vector2(180,34);
            m_View.AttributeLabels[7].alignment=TMPro.TextAlignmentOptions.MidlineLeft;
            float tagHeight=Mathf.Max(36,m_View.AttributeValues[7].GetPreferredValues(m_View.AttributeValues[7].text,680,0).y+8);
            m_View.AttributeValues[7].alignment=TMPro.TextAlignmentOptions.TopLeft;
            m_View.AttributeValues[7].rectTransform.sizeDelta=new Vector2(680,tagHeight);
            m_View.AttributeValues[7].rectTransform.anchoredPosition=new Vector2(0,-418-tagHeight*.5f);
            float cost=-418-tagHeight-44;
            m_View.CostFrame.anchoredPosition=new Vector2(0,cost-28);
            m_View.Cost.rectTransform.anchoredPosition=new Vector2(-230,cost);
            m_View.Supply.rectTransform.anchoredPosition=new Vector2(-230,cost-56);
            m_View.Cost.rectTransform.sizeDelta=m_View.Supply.rectTransform.sizeDelta=new Vector2(190,38);
            for(int i=0;i<m_View.CostIcons.Length;i++)
            {
                float x=i%2==0?-76:146,y=cost-(i/2)*56;
                m_View.CostIcons[i].rectTransform.anchoredPosition=new Vector2(x,y);
                m_View.ResourceAmounts[i].rectTransform.anchoredPosition=new Vector2(x+100,y);
                m_View.ResourceAmounts[i].rectTransform.sizeDelta=new Vector2(150,40);
            }
            float top=cost-114;
            float descriptionHeight=Mathf.Max(32,m_View.Description.GetPreferredValues(m_View.Description.text,680,0).y);
            m_View.Description.rectTransform.anchoredPosition=new Vector2(0,top);
            m_View.Description.rectTransform.sizeDelta=new Vector2(680,descriptionHeight);
            m_View.DetailContent.sizeDelta=new Vector2(720,-top+24+descriptionHeight);
        }
        protected override void OnCrownUpdate(float deltaTime)=>LayoutPanel();
        private void LayoutPanel()
        {
            var viewport=UiCanvasViewport.GetContentRoot(transform.GetComponentInParent<Canvas>().gameObject);
            float top=viewport.rect.height*.5f-UiApi.GetUiController<CrownBoardController>().ResourceBarHeight-16;
            float bottom=-viewport.rect.height*.5f+24;
            float height=Mathf.Min(952,top-bottom);
            m_View.Panel.sizeDelta=new Vector2(1168,height);
            m_View.Panel.anchoredPosition=new Vector2(viewport.rect.width*.5f-608,bottom+height*.5f);
        }
        protected override void InitListeners()=>changed=ModelWrapper.CreateVariableDirtyListener<int>(EControllerLifeCycle.Show,_=>Refresh());
        protected override void OnCrownInit()
        {
            buildingSurface=m_View.BuildingPortrait.material;
            m_View.Back.onClick.AddListener(Hide);
            for(int i=0;i<m_View.AttributeHover.Length;i++)
            {
                int index=i;
                m_View.AttributeHover[i].AddCallback(EUiEvent.Hover,_=>
                {
                    if(component?.State==null)return;
                    var anchor=m_View.AttributeLabels[index].rectTransform;
                    if(index==2)
                    {
                        string target=unitId;
                        UiApi.GetUiController<CrownAttributeTooltipController>().OpenAttacks(anchor,()=>
                            component?.State==null || target!=unitId?null:CrownAttributeRules.ForPlayer(component.State,component.State.CurrentPlayer,target));
                        return;
                    }
                    UiApi.GetUiController<CrownAttributeTooltipController>().Open(anchor,null,()=>
                        CrownAttributeRules.DescribeGroup(CrownAttributeRules.ForPlayer(component.State,component.State.CurrentPlayer,unitId),index));
                });
            }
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
                state.Armies[state.CurrentPlayer].Info.Faction!=CrownFaction.Northern || CrownTechnologyRules.Headquarters(state,state.CurrentPlayer)?.Id!=id)return;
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
            hoveredUnit=null;m_View.Units.ClearItems();unitId=null;
            if(component?.State==null)return;var s=component.State;
            var faction=s.Armies[s.CurrentPlayer].Info.Faction;
            var roster=heroMode?CrownHeroRules.Roster(faction).ConvertAll(hero=>DataApi.GetData<CrownUnitCsvData>(hero.UnitId)):
                CrownFactionCsvData.Get(faction).Roster();
            if(mythicMode)
            {
                roster=new List<CrownUnitCsvData>();
                foreach(var ritual in DataApi.GetEnumerator<CrownMythicRitualCsvData>())roster.Add(DataApi.GetData<CrownUnitCsvData>(ritual.UnitId));
            }
            // Group stably by required tier, preserving configured order inside each group.
            var grouped=new List<CrownUnitCsvData>(roster.Count);
            for(int tier=1;tier<=3;tier++)foreach(var row in roster)if(row.Tier==tier)grouped.Add(row);
            roster=grouped;
            if(heroMode && requestedHero!=null && roster.Exists(row=>row.Id==requestedHero))unitId=requestedHero;
            requestedHero=null;
            // Reopening an active order should show the troop being built or deployed.
            var order=CrownBoardRules.Building(s,buildingId);
            if((order?.Order==CrownOrderKind.Recruit || mythicMode && order?.Order==CrownOrderKind.Ritual) && roster.Exists(d=>d.Id==order.UnitId))unitId=order.UnitId;
            int index=0;foreach(var d in roster)
            {
                if(unitId==null)unitId=d.Id;
                var home=CrownBoardRules.Building(s,buildingId);
                bool locked=heroMode?CrownEconomyRules.RecruitProblems(s,home,CrownAttributeRules.ForPlayer(s,s.CurrentPlayer,d.Id)).Count>0:
                    d.Tier>CrownEconomyRules.HeadquartersTier(s,s.CurrentPlayer);
                if(mythicMode)locked=CrownMythicRitualRules.Problem(s,home,d.Id)!=null;
                var card=m_View.Units.AddItem<CrownUnitCardController>();card.Bind(d,index,locked,Select,CrownPlayerColors.ForPlayer(s,s.CurrentPlayer),HoverUnit,heroMode?null:RecruitUnit);
                card.SetPosition(new Vector2(0,-68-index*80-(d.Tier-1)*32));index++;
            }
            m_View.DetailScroll.verticalNormalizedPosition=1;
            Refresh();
            m_View.RosterScroll.StopMovement();
            m_View.RosterScroll.verticalNormalizedPosition=1;
        }
        private void Select(string id){unitId=id;Refresh();m_View.DetailScroll.StopMovement();m_View.DetailScroll.verticalNormalizedPosition=1;}
        private void HoverUnit(string id,bool entered)
        {
            if(entered)hoveredUnit=id;else if(hoveredUnit==id)hoveredUnit=null;
            RefreshResourcePreview();
        }
        private void RecruitUnit(string id){Select(id);Send(CrownActionKind.Recruit);}
        private void RefreshResourcePreview()
        {
            UiApi.GetUiController<CrownBoardController>()?.Refresh();
            var s=component?.State;if(s==null)return;
            var b=CrownBoardRules.Building(s,buildingId);
            if(b==null || b.Order==CrownOrderKind.Recruit || mythicMode && b.Order==CrownOrderKind.Ritual || awaitingRecruit || !CrownObserver.CanControl(s) || s.Phase!=CrownPhase.Ready)
            {if(ReferenceEquals(component.ViewedResourceChange.Value.Source,this))component.ViewedResourceChange.SetValue(default);return;}
            var id=hoveredUnit??unitId;if(id==null)return;
            var d=CrownAttributeRules.ForPlayer(s,b.Owner,id);
            int count=d.ProductionCount;
            component.ViewedResourceChange.SetValue(new CrownResourceChange{Source=this,Player=b.Owner,Revision=s.Revision,
                Food=d.Food,Gold=d.Gold,Tribute=CrownEconomyRules.RecruitTributeCost(s,b,id),Supply=checked(d.Supply*count)});
        }
        private void Send(CrownActionKind kind)
        {
            var s=component?.State;if(s==null || s.Phase!=CrownPhase.Ready || component.Commands.Count>0)return;
            if(mythicMode && kind==CrownActionKind.Recruit)
            {
                var home=CrownBoardRules.Building(s,buildingId);
                if(!CrownObserver.CanControl(s) || CrownMythicRitualRules.Problem(s,home,unitId)!=null)return;
                var stats=CrownAttributeRules.ForPlayer(s,s.CurrentPlayer,unitId);
                var command=new CrownAction{Kind=CrownActionKind.BeginRitual,Player=s.CurrentPlayer,Revision=s.Revision,Building=buildingId,RecruitId=unitId};
                UiApi.GetUiController<CrownConfirmationController>().AskConfirmation(LocApi.GetLocText("CROWN_RITUAL_CONFIRM",stats.DisplayName,stats.Food,stats.Supply,CrownMythicRitualRules.Candidate(unitId).Turns),()=>
                {
                    if(component?.State!=s || s.Phase!=CrownPhase.Ready || s.Revision!=command.Revision || s.CurrentPlayer!=command.Player ||
                        buildingId!=command.Building || unitId!=command.RecruitId || !mythicMode || component.Commands.Count>0 || !CrownObserver.CanControl(s))return;
                    if(CrownMythicRitualRules.Problem(s,CrownBoardRules.Building(s,buildingId),unitId)!=null){Refresh();return;}
                    component.Commands.Enqueue(command);awaitingRecruit=true;m_View.Start.interactable=false;RefreshResourcePreview();
                });
                return;
            }
            if(kind==CrownActionKind.Recruit)
            {
                var b=CrownBoardRules.Building(s,buildingId);
                if(!CrownObserver.CanControl(s) || CrownEconomyRules.RecruitProblems(s,b,CrownAttributeRules.ForPlayer(s,s.CurrentPlayer,unitId)).Count>0)return;
                var stats=CrownAttributeRules.ForPlayer(s,b.Owner,unitId);
                var command=new CrownAction{Kind=kind,Player=s.CurrentPlayer,Revision=s.Revision,Building=buildingId,RecruitId=unitId};
                int tribute=CrownEconomyRules.RecruitTributeCost(s,b,unitId);
                bool threeResources=CrownFactionCsvData.Get(s.Armies[b.Owner].Info.Faction).UsesTribute;
                string message=threeResources?LocApi.GetLocText("CROWN_RECRUIT_CONFIRM_TRIBUTE",stats.DisplayName,stats.Food,stats.Gold,tribute):
                    LocApi.GetLocText("CROWN_RECRUIT_CONFIRM",stats.DisplayName,stats.Food,stats.Gold);
                if(tribute>DataApi.GetData<CrownUnitCsvData>(unitId).Tribute)message+="\n"+LocApi.GetLocText("CROWN_TRIBUTE_OUTSIDE");
                UiApi.GetUiController<CrownConfirmationController>().AskConfirmation(message,()=>
                {
                    if(component?.State!=s || s.Phase!=CrownPhase.Ready || s.CurrentPlayer!=command.Player || s.Revision!=command.Revision ||
                        buildingId!=command.Building || unitId!=command.RecruitId || component.Commands.Count>0 || !CrownObserver.CanControl(s))return;
                    var current=CrownBoardRules.Building(s,command.Building);
                    if(CrownEconomyRules.RecruitProblems(s,current,CrownAttributeRules.ForPlayer(s,s.CurrentPlayer,command.RecruitId)).Count>0){Refresh();return;}
                    component.Commands.Enqueue(command);awaitingRecruit=true;m_View.Start.interactable=false;RefreshResourcePreview();
                });
                return;
            }
            component.Commands.Enqueue(new CrownAction{Kind=kind,Player=s.CurrentPlayer,Revision=s.Revision,Building=buildingId,RecruitId=unitId});
            awaitingRecruit=true;m_View.Start.interactable=false;RefreshResourcePreview();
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
            if(d==null)
            {
                m_View.Portrait.enabled=false;m_View.UnitName.text=LocApi.GetLocText("CROWN_HERO_EMPTY");
                m_View.Metadata.text=string.Empty;m_View.Description.text=string.Empty;
                foreach(var value in m_View.AttributeValues)value.text=string.Empty;
                foreach(var value in m_View.ResourceAmounts)value.text="0";
                m_View.Reasons.text=LocApi.GetLocText("CROWN_HERO_EMPTY");m_View.Reasons.gameObject.SetActive(true);
                m_View.Start.gameObject.SetActive(true);m_View.Start.interactable=false;m_View.CancelOrder.gameObject.SetActive(false);
                LayoutDetails();RefreshResourcePreview();return;
            }
            m_View.Portrait.enabled=true;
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
            m_View.Portrait.sprite=ResourceApi.LoadSprite(CrownUnitPortrait.Key(d));CrownPlayerColors.Apply(m_View.Portrait,CrownPlayerColors.ForPlayer(s,b.Owner));
            // Current previews already fit their complete visible body and weapon.
            m_View.Portrait.rectTransform.localScale=Vector3.one;
            m_View.UnitName.text=d.DisplayName;
            int turns=CrownEconomyRules.RecruitTurns(d);
            if(mythicMode)turns=CrownMythicRitualRules.Candidate(unitId).Turns;
            m_View.Metadata.text=heroMode?LocApi.GetLocText("CROWN_HERO_INITIAL"):
                turns==0?LocApi.GetLocText("CROWN_RECRUIT_INSTANT"):LocApi.GetLocText("CROWN_RECRUIT_DURATION",turns);
            int count=d.ProductionCount;
            if(count>1)m_View.Metadata.text+=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0694")+count+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0428");
            m_View.AttributeValues[0].text=d.Hp.ToString();
            m_View.AttributeValues[1].text=d.Shield.ToString();
            m_View.AttributeValues[2].text=d.DamageMin+"~"+d.DamageMax;
            m_View.AttributeValues[3].text=d.Strikes.ToString();
            m_View.AttributeValues[4].text=d.Armor.ToString();
            m_View.AttributeValues[5].text=d.Move.ToString();
            m_View.AttributeValues[6].text=CrownUiText.Range(d);
            m_View.AttributeValues[7].text=CrownAttributeRules.Tags(d);
            m_View.ResourceAmounts[0].text=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0695")+d.Food;
            m_View.ResourceAmounts[1].text=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0696")+d.Gold;
            m_View.ResourceAmounts[2].text=CrownEconomyRules.SupplyText((long)d.Supply*count);
            int tribute=CrownEconomyRules.RecruitTributeCost(s,b,unitId);
            bool showTribute=CrownFactionCsvData.Get(army.Info.Faction).UsesTribute;
            m_View.CostIcons[3].gameObject.SetActive(showTribute);m_View.ResourceAmounts[3].gameObject.SetActive(showTribute);
            m_View.ResourceAmounts[3].text=tribute.ToString();
            if(tribute>DataApi.GetData<CrownUnitCsvData>(unitId).Tribute)m_View.Metadata.text+=" · "+LocApi.GetLocText("CROWN_TRIBUTE_OUTSIDE");
            m_View.Description.text=DataApi.GetData<CrownUnitCsvData>(unitId).Description+"\n\n"+CrownUiText.UnitAbility(d);
            if(mythicMode)m_View.Description.text+="\n\n"+LocApi.GetLocText("CROWN_RITUAL_RULES");
            if(heroMode)
            {
                var hero=CrownHeroRules.Definition(unitId);
                var description=new System.Text.StringBuilder(hero.Description).Append("\n\n").Append(LocApi.GetLocText("CROWN_HERO_CURRENT_ABILITIES")).Append("\n").Append(CrownUiText.UnitAbility(d)).Append("\n\n").Append(LocApi.GetLocText("CROWN_HERO_OPTIONS"));
                foreach(var id in hero.UpgradeIds)
                {
                    var option=DataApi.GetData<CrownHeroUpgradeCsvData>(id);
                    description.Append("\n\n").Append(option.DisplayName).Append("\n").Append(option.Description);
                }
                m_View.Description.text=description.ToString();
            }
            for(int i=0;i<m_View.Units.ItemWrapper.Count;i++)
            {
                var card=m_View.Units.GetItem<CrownUnitCardController>(i);
                card.SetRecruitCost(s,b);
                card.SetSelected(unitId);
                if(heroMode)card.SetLocked(CrownEconomyRules.RecruitProblems(s,b,CrownAttributeRules.ForPlayer(s,b.Owner,card.UnitId)).Count>0);
                if(mythicMode)card.SetLocked(CrownMythicRitualRules.Problem(s,b,card.UnitId)!=null);
            }
            var problems=CrownEconomyRules.RecruitProblems(s,b,d);
            if(mythicMode){problems.Clear();string reason=CrownMythicRitualRules.Problem(s,b,unitId);if(reason!=null)problems.Add(reason);}
            m_View.Reasons.text=!heroMode && b.RecruitmentUsedThisTurn?LocApi.GetLocText("CROWN_RECRUIT_TURN_LIMIT"):
                problems.Count==0?string.Empty:string.Join("\n",problems);
            m_View.Reasons.gameObject.SetActive(problems.Count>0);
            if(mythicMode && b.Order==CrownOrderKind.Ritual){m_View.Reasons.text=CrownMythicRitualRules.OrderLabel(b);m_View.Reasons.gameObject.SetActive(true);}
            m_View.Start.interactable=problems.Count==0 && component.Commands.Count==0;
            bool ownOrder=b.Order==(mythicMode?CrownOrderKind.Ritual:CrownOrderKind.Recruit);
            m_View.Start.gameObject.SetActive(!ownOrder);
            m_View.CancelOrder.interactable=ownOrder;
            m_View.CancelOrder.gameObject.SetActive(ownOrder);
            LayoutDetails();RefreshResourcePreview();
        }
        protected override void OnUiHide()
        {
            if(component!=null && ReferenceEquals(component.ViewedResourceChange.Value.Source,this))component.ViewedResourceChange.SetValue(default);
            hoveredUnit=null;
            foreach(var hover in m_View.AttributeLabels)UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseFor(hover.rectTransform);
            awaitingRecruit=true;m_View.Units.ClearItems();awaitingRecruit=false;
            if(component!=null)component.UiBlockers=System.Math.Max(0,component.UiBlockers-1);
            component=null;
            UiApi.GetUiController<CrownBoardController>()?.Refresh();
            m_View.BuildingPortrait.material=buildingSurface;
            if(buildingDye!=null){Object.Destroy(buildingDye);buildingDye=null;}
        }
    }
}
