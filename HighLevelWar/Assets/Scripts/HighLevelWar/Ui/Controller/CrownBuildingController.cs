using BbxCommon;
using BbxCommon.Ui;
using System.Text;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownBuildingController : CrownUiControllerBase<CrownBuildingView>
    {
        private string id;private CrownBattleComponent battle;
        private ListenableItemListener changed;
        private string language;
        private bool queued;
        private Vector2 screenSize;
        protected override void InitListeners()=>changed=ModelWrapper.CreateVariableDirtyListener<int>(EControllerLifeCycle.Show,_=>Refresh());
        protected override void OnTypographyChanged()=>LayoutDetails();
        private void LayoutDetails()=>m_View.Details.rectTransform.SetSizeWithCurrentAnchors(UnityEngine.RectTransform.Axis.Vertical,UnityEngine.Mathf.Max(570,m_View.Details.GetPreferredValues(m_View.Details.text,1030,0).y+24));
        protected override void OnCrownInit()
        {
            m_View.Back.onClick.AddListener(Hide);
            m_View.Production.onClick.AddListener(()=>{string selected=id;Hide();UiApi.GetUiController<CrownProductionController>().OpenBuilding(selected);});
            m_View.Upgrade.onClick.AddListener(()=>{string selected=id;Hide();UiApi.GetUiController<CrownBoardController>().ShowVillageActions(selected);});
        }
        public void OpenBuilding(string selected){id=selected;Show();}
        protected override void OnCrownShow()
        {transform.SetAsLastSibling();
            battle=EcsApi.GetSingletonRawComponent<CrownBattleComponent>();if(battle==null)return;battle.UiBlockers++;
            changed.RebindTarget(battle.Changed);Refresh();
            m_View.Scroll.StopMovement();m_View.Scroll.verticalNormalizedPosition=1;
        }
        protected override void OnCrownUpdate(float deltaTime)
        {
            if(battle==null)return;
            if(language!=LocApi.GetCurrentLanguage() || queued!=(battle.Commands.Count>0))Refresh();
            if(screenSize!=((RectTransform)transform).rect.size)LayoutPanel();
        }
        private void LayoutPanel()
        {
            screenSize=((RectTransform)transform).rect.size;
            m_View.Panel.localScale=Vector3.one*Mathf.Max(.1f,Mathf.Min(1,(screenSize.x-40)/1200,(screenSize.y-40)/850));
        }
        private void Refresh()
        {
            if(battle?.State==null)return;
            var live=battle.State;
            var s=live.Phase==CrownPhase.Presenting && battle.VisualSnapshot && battle.VisualKnowledge!=null?battle.VisualKnowledge.State:live;
            var map=CrownBoardRules.Map(s);int index=map.Buildings.FindIndex(x=>x.Id==id);if(index<0){Hide();return;}
            float scroll=m_View.Scroll.verticalNormalizedPosition;
            RefreshLocalizedLabels();language=LocApi.GetCurrentLanguage();
            queued=battle.Commands.Count>0;
            int observer=CrownObserver.Player(s),owner=s.Intel[observer].BuildingOwners[index];
            m_View.Details.text=DescribeBuilding(s,index,observer,out bool manageable);
            m_View.OwnershipFlag.gameObject.SetActive(owner>=0);
            m_View.OwnershipMark.gameObject.SetActive(owner<0);
            m_View.OwnershipMark.text=owner==-1?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0352"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0244");
            m_View.OwnershipFlag.sprite=owner>=0?ResourceApi.LoadSprite(CrownFactionCsvData.Get(s.Armies[owner].Info.Faction).EmblemKey):null;
            CrownPlayerColors.Apply(m_View.OwnershipFlag,owner>=0?CrownPlayerColors.ForPlayer(s,owner):0);
            m_View.Production.interactable=manageable && CrownObserver.CanControl(live) && live.Phase==CrownPhase.Ready && battle.Commands.Count==0;
            m_View.Production.gameObject.SetActive(CrownEconomyRules.RecruitmentEnabled(map.Buildings[index]));
            bool hasConstruction=map.Buildings[index].Headquarters || map.Buildings[index].SettlementMenu?.Routes.Count>0;
            m_View.Upgrade.interactable=m_View.Production.interactable && hasConstruction;
            m_View.Upgrade.gameObject.SetActive(hasConstruction);
            LayoutDetails();LayoutPanel();m_View.Scroll.verticalNormalizedPosition=scroll;
        }
        // Read-only page projection: stale intelligence must never expose live ownership or orders.
        public static string DescribeBuilding(CrownBattleState s,int index,int observer,out bool manageable)
        {
            var map=CrownBoardRules.Map(s);var def=map.Buildings[index];var intel=s.Intel[observer];
            bool visible=CrownBoardRules.CellVisible(s,observer,def.Anchor) || def.Members.Exists(c=>CrownBoardRules.CellVisible(s,observer,c));
            bool fullyVisible=CrownBoardRules.CellVisible(s,observer,def.Anchor) && def.Members.TrueForAll(c=>CrownBoardRules.CellVisible(s,observer,c));
            int owner=intel.BuildingOwners[index],tier=def.Headquarters?intel.HeadquartersTiers[index]:def.Tier;
            manageable=visible && owner==observer;
            int prosperity=index<intel.Prosperity.Count?intel.Prosperity[index]:0;
            var income=CrownEconomyRules.KnownBuildingIncome(s,observer,def);
            string text=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0978" ,BbxCommon.LocApi.GetLocText(def.Name),(def.Headquarters?BbxCommon.LocApi.GetLocText("CROWN_HEADQUARTERS"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0876")),LocApi.GetLocText(CrownEconomyRules.RecruitmentEnabled(def)?"CROWN_RECRUIT_ENABLED":"CROWN_RECRUIT_DISABLED"),def.Members.Count+1,CrownTeamRules.RelationLabel(s,observer,owner),income.Food,income.Gold,DataApi.GetData<CrownRulesData>().VillageArmor,DataApi.GetData<CrownRulesData>().VillageRegeneration);
            bool tribute=owner>=0 && CrownFactionCsvData.Get(s.Armies[owner].Info.Faction).UsesTribute;
            if(tribute)text+=LocApi.GetLocText("CROWN_TRIBUTE_BUILDING",prosperity,income.Tribute);
            else if(!def.Headquarters)text+=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0630")+prosperity+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0631")+(prosperity*DataApi.GetData<CrownRulesData>().ProsperityIncomePercent)+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0632");
            if(def.Headquarters)text+=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0633")+(owner>=0?CrownUiText.BaseName(s.Armies[owner].Info.Faction,tier):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0634"));
            int enemies=0,guards=0;
            foreach(var u in s.Units)
                if(u.Hp>0 && CrownTeamRules.IsEnemy(s,u.Owner,observer) && CrownBoardRules.Footprint(u).Intersects(def) && CrownBoardRules.UnitVisible(s,observer,u))
                {if(u.Owner<0)guards++;else enemies++;}
            text+=enemies+guards>0?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0635" ,enemies,guards):fullyVisible?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0636"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0637");
            text+="\n\n"+(visible?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0638"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0639"));
            if(owner>=0 && owner!=observer && CrownTeamRules.SameTeam(s,owner,observer))text+=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0640");
            if(intel.CaptureProgress[index]>0 && intel.CapturePlayers.Count>index && intel.CapturePlayers[index]>=0)
                text+=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0641")+(intel.CapturePlayers[index]+1)+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0642")+intel.CaptureProgress[index];
            if(manageable)
            {
                var b=s.Buildings[index];
                string order=CrownTechnologyRules.OrderLabel(b);
                int headquartersTier=0;
                for(int i=0;i<map.Buildings.Count;i++)if(map.Buildings[i].Headquarters && intel.BuildingOwners[i]==observer)headquartersTier=System.Math.Max(headquartersTier,intel.HeadquartersTiers[i]);
                text+=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0643")+(headquartersTier>0?headquartersTier.ToString():BbxCommon.LocApi.GetLocText("CROWN_TEXT_0244"))+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0646")+order;
            }
            return text+DescribeConstruction(def,intel,index,owner);
        }
        // Knowledge is the sole source of displayed stages; never query live orders or army sources here.
        private static string DescribeConstruction(CrownBuildingDefinition definition,CrownIntel intel,int index,int knownOwner)
        {
            if(definition.Headquarters || definition.SettlementMenu==null)return "";
            var result=SimplePool<StringBuilder>.Alloc();
            try
            {
                result.Append("\n\n").Append(LocApi.GetLocText("CROWN_BUILD_DETAILS_Title"));
                if(knownOwner< -1 || index>=intel.Settlements.Count || intel.Settlements[index]==null)
                    return result.Append('\n').Append(LocApi.GetLocText("CROWN_BUILD_DETAILS_Unknown")).ToString();
                var known=intel.Settlements[index];
                var template=string.IsNullOrEmpty(definition.SettlementTemplateId)?null:DataApi.GetData<CrownSettlementTemplateCsvData>(definition.SettlementTemplateId);
                result.Append('\n').Append(LocApi.GetLocText("CROWN_BUILD_OPTION_Limit",known.Completed.Count,
                    definition.SettlementMenu.MaxRoutes,known.UsedBuilds,string.IsNullOrEmpty(known.ConstructionStageId)?0:1,template?.BuildLimit??0));
                if(known.Completed.Count==0)result.Append('\n').Append(LocApi.GetLocText("CROWN_BUILD_DETAILS_Empty"));
                foreach(var built in known.Completed)
                {
                    var stage=CrownSettlementConstructionRules.Stage(definition,built.StageId,out var route);
                    if(stage==null || route.Id!=built.RouteId)continue;
                    result.Append("\n\n").Append(LocApi.GetLocText("CROWN_BUILD_DETAILS_Source",LocApi.GetLocText(definition.Name),stage.DisplayName,stage.Level));
                    if(stage.Effects.Count==0)result.Append('\n').Append(LocApi.GetLocText("CROWN_BUILD_OPTION_NoEffects"));
                    else foreach(var effect in stage.Effects)result.Append('\n').Append(CrownSettlementEffectText.Description(effect));
                }
                if(!string.IsNullOrEmpty(known.ConstructionStageId))
                {
                    var pending=CrownSettlementConstructionRules.Stage(definition,known.ConstructionStageId,out _);
                    if(pending!=null)result.Append("\n\n").Append(LocApi.GetLocText("CROWN_BUILD_DETAILS_Pending",pending.Name));
                }
                return result.ToString();
            }
            finally{result.CollectToPool();}
        }
        protected override void OnUiHide(){if(battle!=null)battle.UiBlockers=System.Math.Max(0,battle.UiBlockers-1);battle=null;}
    }
}
