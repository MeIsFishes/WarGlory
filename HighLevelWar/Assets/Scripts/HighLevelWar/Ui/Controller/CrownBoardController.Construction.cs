using System;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private CrownConstructionCardController hoveredConstructionRow;
        private CrownSettlementRouteDefinition constructionPreviewRoute;
        private Vector2 villagePointer;
        private bool villageDetailOnRight;
        private const float VillageDetailWidth=420, VillageDetailGap=-22, VillageScreenMargin=12;
        private float villageInfoGrace;
        private int villageOptionsRevision;
        private string villageOptionsLanguage;
        private bool villageOptionsQueued;
        private readonly CrownSettlementKnowledge emptyConstructionKnowledge=new();
        private void RefreshVillageOptions(int index)
        {
            RefreshLocalizedLabels();
            HideConstructionInfo();
            var state=component.State;
            var shown=state.Phase==CrownPhase.Presenting && component.VisualSnapshot && component.VisualKnowledge!=null?component.VisualKnowledge.State:state;
            var definition=CrownBoardRules.Map(shown).Buildings[index];int observer=CrownObserver.Player(shown);
            var intel=shown.Intel[observer];int owner=intel.BuildingOwners[index];
            CrownBuildingController.DescribeBuilding(shown,index,observer,out bool manageable);
            bool queued=component.Commands.Count>0;
            villageOptionsRevision=state.Revision;villageOptionsLanguage=LocApi.GetCurrentLanguage();villageOptionsQueued=queued;
            if(villageFromToolbar)
            {
                var home=CrownTechnologyRules.Headquarters(state,CrownObserver.PanelPlayer(state));
                if(home==null || home.Id!=definition.Id){CloseVillageActions();return;}
                RefreshHeadquartersOptions(state,home,CrownObserver.CanOrderFromPanel(state),queued);
                return;
            }
            bool control=manageable && owner==state.CurrentPlayer && CanAct() && state.Phase==CrownPhase.Ready;
            m_View.VillageTitle.text=definition.Headquarters && owner>=0
                ? CrownUiText.BaseName(shown.Armies[owner].Info.Faction,intel.HeadquartersTiers[index])
                : LocApi.GetLocText(definition.Name);
            m_View.VillageProduction.interactable=control && !queued;
            bool recruitment=CrownEconomyRules.RecruitmentEnabled(definition);
            m_View.VillageProduction.gameObject.SetActive(recruitment);
            bool heroRecruitment=definition.Headquarters && owner==state.CurrentPlayer && manageable;
            m_View.VillageHeroRecruit.gameObject.SetActive(heroRecruitment);
            m_View.VillageHeroRecruit.interactable=control && !queued;
            float top=75;
            if(recruitment)
            {
                ((RectTransform)m_View.VillageProduction.transform).anchoredPosition=new Vector2(0,-top);
                top+=64;
            }
            if(heroRecruitment)
            {
                ((RectTransform)m_View.VillageHeroRecruit.transform).anchoredPosition=new Vector2(0,-top);
                top+=64;
            }
            ((RectTransform)m_View.ConstructionScroll.transform).offsetMax=new Vector2(-40,-top);
            var known=index<intel.Settlements.Count?intel.Settlements[index]:emptyConstructionKnowledge;
            int count=owner< -1?0:definition.Headquarters?1:definition.SettlementMenu?.Routes.Count??0;
            m_View.ConstructionOptions.ModifyCount<CrownConstructionCardController>(count);float height=0;
            if(definition.Headquarters && count>0)
                height=m_View.ConstructionOptions.GetItem<CrownConstructionCardController>(0).BindHeadquarters(shown,definition,observer,control,queued,height,SubmitVillageConstruction);
            else for(int i=0;i<count;i++)
                height+=m_View.ConstructionOptions.GetItem<CrownConstructionCardController>(i).BindConstruction(shown,definition,definition.SettlementMenu.Routes[i],known,control,queued,height,SubmitVillageConstruction);
            for(int i=0;i<count;i++)m_View.ConstructionOptions.GetItem<CrownConstructionCardController>(i).BindHover(ShowConstructionInfo);
            m_View.ConstructionScroll.gameObject.SetActive(count>0);
            m_View.ConstructionScroll.content.sizeDelta=new Vector2(0,Mathf.Max(1,height));
            bool empty=count==0 && !recruitment && !heroRecruitment;
            m_View.VillageHint.gameObject.SetActive(empty);
            m_View.VillageHint.text=empty?LocApi.GetLocText(owner< -1?"CROWN_BUILD_OPTION_ReadOnly":"CROWN_BUILD_OPTION_NoActions"):"";
            m_View.VillageActions.sizeDelta=new Vector2(360,Mathf.Min(top+40+(empty?44:height),690));
        }

        private void SetConstructionPreview(CrownSettlementRouteDefinition route)
        {
            if(constructionPreviewRoute==route)return;
            constructionPreviewRoute=route;
            for(int i=0;i<m_View.ConstructionOptions.ItemWrapper.Count;i++)
                m_View.ConstructionOptions.GetItem<CrownConstructionCardController>(i).SetLockPreview(route);
        }

        private void HideConstructionInfo()
        {
            SetConstructionPreview(null);
            hoveredConstructionRow=null;m_View.ConstructionInfo.gameObject.SetActive(false);m_View.ConstructionInfoModel.sprite=null;
        }
        private void ShowConstructionInfo(CrownConstructionCardController row)
        {
            if(!m_View.VillageActions.gameObject.activeSelf || !row.IsOpened())return;
            hoveredConstructionRow=row;villageInfoGrace=Time.unscaledTime+.30f;
            SetConstructionPreview(row.PreviewRoute);
            PaintConstructionInfo(row);
        }

        private void PaintConstructionInfo(CrownConstructionCardController row)
        {
            m_View.ConstructionInfoTitle.text=row.DetailTitle;
            m_View.ConstructionInfoModel.sprite=row.ModelSprite;
            m_View.ConstructionInfoModel.enabled=row.ModelSprite!=null;
            m_View.ConstructionInfoEffects.text=row.EffectText;
            m_View.ConstructionInfoReason.text=row.ReasonText;
            float height=PlaceConstructionInfo(m_View.ConstructionInfoEffects,0,20);
            height=PlaceConstructionIncome(m_View.ConstructionInfoFoodIncome,row.FoodIncome,height);
            height=PlaceConstructionIncome(m_View.ConstructionInfoGoldIncome,row.GoldIncome,height);
            bool food=row.FoodCost>0,gold=row.GoldCost>0;
            m_View.ConstructionInfoCosts.gameObject.SetActive(food || gold);
            if(food || gold)
            {
                var foodGroup=(RectTransform)m_View.ConstructionInfoFoodCost.transform.parent;
                var goldGroup=(RectTransform)m_View.ConstructionInfoGoldCost.transform.parent;
                foodGroup.gameObject.SetActive(food);goldGroup.gameObject.SetActive(gold);
                m_View.ConstructionInfoFoodCost.text=row.FoodCost.ToString();
                m_View.ConstructionInfoGoldCost.text=row.GoldCost.ToString();
                goldGroup.anchoredPosition=new Vector2(food?-43:-130,-3);
                m_View.ConstructionInfoCosts.anchorMin=m_View.ConstructionInfoCosts.anchorMax=new Vector2(.5f,1);
                m_View.ConstructionInfoCosts.anchoredPosition=new Vector2(0,-height-22);
                height+=44;
            }
            height=PlaceConstructionInfo(m_View.ConstructionInfoReason,height,18);
            m_View.ConstructionInfoScroll.content.sizeDelta=new Vector2(0,Mathf.Max(1,height));
            m_View.ConstructionInfo.SetAsLastSibling();m_View.ConstructionInfo.gameObject.SetActive(true);
            PositionConstructionInfo();
            m_View.ConstructionInfoScroll.StopMovement();m_View.ConstructionInfoScroll.verticalNormalizedPosition=1;
        }

        private void PositionVillageMenu()
        {
            var popup=m_View.VillageActions;var bounds=((RectTransform)transform).rect;
            float pairWidth=popup.rect.width+VillageDetailGap+VillageDetailWidth;
            float scale=Mathf.Clamp(Mathf.Min((bounds.width-2*VillageScreenMargin)/pairWidth,
                (bounds.height-2*VillageScreenMargin)/popup.rect.height),.01f,1);
            popup.localScale=Vector3.one*scale;
            float min=bounds.xMin+VillageScreenMargin,max=bounds.xMax-VillageScreenMargin;
            float width=popup.rect.width*scale,side=(VillageDetailWidth+VillageDetailGap)*scale, gap=18*scale;
            float left=villagePointer.x+gap;
            if(left+width>max)left=villagePointer.x-gap-width;
            left=Mathf.Clamp(left,min,max-width);
            villageDetailOnRight=left+width+side<=max;
            if(!villageDetailOnRight && left-side<min){left=min;villageDetailOnRight=true;}
            float halfHeight=popup.rect.height*scale*.5f;
            popup.anchoredPosition=new Vector2(left+width*.5f,Mathf.Clamp(villagePointer.y-halfHeight,
                bounds.yMin+VillageScreenMargin+halfHeight,bounds.yMax-VillageScreenMargin-halfHeight));
        }

        private void PositionConstructionInfo()
        {
            var popup=m_View.VillageActions;var info=m_View.ConstructionInfo;var bounds=((RectTransform)transform).rect;
            float scale=popup.localScale.x;info.localScale=Vector3.one*scale;
            float maxHeight=Mathf.Min(650,(bounds.height-2*VillageScreenMargin)/scale);
            info.sizeDelta=new Vector2(VillageDetailWidth,Mathf.Clamp(m_View.ConstructionInfoScroll.content.sizeDelta.y+148,Mathf.Min(190,maxHeight),maxHeight));
            float half=info.sizeDelta.x*scale*.5f,menuHalf=popup.sizeDelta.x*scale*.5f;
            float x=popup.anchoredPosition.x+(villageDetailOnRight?1:-1)*(menuHalf+VillageDetailGap*scale+half);
            float halfHeight=info.sizeDelta.y*scale*.5f;
            float y=popup.anchoredPosition.y+popup.rect.yMax*popup.localScale.y-halfHeight;
            info.anchoredPosition=new Vector2(x,Mathf.Clamp(y,bounds.yMin+halfHeight+VillageScreenMargin,bounds.yMax-halfHeight-VillageScreenMargin));
        }
        private static float PlaceConstructionIncome(TMPro.TextMeshProUGUI amount,double value,float top)
        {
            var line=(RectTransform)amount.transform.parent.parent;
            line.gameObject.SetActive(value!=0);
            if(value==0)return top;
            amount.text=value.ToString("+0.##;-0.##;0",System.Globalization.CultureInfo.InvariantCulture);
            line.anchorMin=line.anchorMax=new Vector2(.5f,1);
            line.anchoredPosition=new Vector2(0,-top-14);
            return top+32;
        }
        private static float PlaceConstructionInfo(TMPro.TextMeshProUGUI label,float top,int size)
        {
            label.fontSize=size;label.enableAutoSizing=false;label.alignment=TMPro.TextAlignmentOptions.TopLeft;
            float height=string.IsNullOrEmpty(label.text)?0:Mathf.Max(size+8,label.GetPreferredValues(label.text,340,0).y+8);
            var rect=label.rectTransform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,1);rect.sizeDelta=new Vector2(340,height);rect.anchoredPosition=new Vector2(0,-top);
            return top+height;
        }
        private void UpdateConstructionInfo(Camera camera)
        {
            if(!m_View.ConstructionInfo.gameObject.activeSelf)return;
            var row=hoveredConstructionRow==null?null:(RectTransform)hoveredConstructionRow.transform;
            bool insideRow=row!=null && RectTransformUtility.RectangleContainsScreenPoint(row,Input.mousePosition,camera) &&
                RectTransformUtility.RectangleContainsScreenPoint(m_View.ConstructionScroll.viewport,Input.mousePosition,camera);
            if(!insideRow)SetConstructionPreview(null);
            else if(hoveredConstructionRow!=null)SetConstructionPreview(hoveredConstructionRow.PreviewRoute);
            bool inside=insideRow || RectTransformUtility.RectangleContainsScreenPoint(m_View.ConstructionInfo,Input.mousePosition,camera);
            if(inside)villageInfoGrace=Time.unscaledTime+.30f;
            else if(Time.unscaledTime>villageInfoGrace)HideConstructionInfo();
        }
        private void SubmitVillageConstruction(CrownActionKind kind,string stageId)
        {
            string target=villageActionId;int submittedRevision=villageOptionsRevision;
            if(!VillageCommandAllowed(target,submittedRevision,kind,stageId,out bool resourcesMissing))
            {
                if(resourcesMissing)ShowResourceShortage();
                return;
            }
            if(kind==CrownActionKind.Construction && CrownUnitBonusRules.RequiresConstructionSelection(component.State,CrownBoardRules.Building(component.State,target),stageId))
            {
                CloseVillageActions();
                UiApi.GetUiController<CrownUnitBonusAssignmentController>().OpenConstruction(component,target,stageId);
                return;
            }
            if(kind==CrownActionKind.CancelOrder)
            {
                CloseVillageActions();
                UiApi.GetUiController<CrownConfirmationController>().AskConfirmation(BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_CancelConfirm"),()=>QueueVillageConstruction(target,submittedRevision,kind,stageId));
            }
            else{QueueVillageConstruction(target,submittedRevision,kind,stageId);CloseVillageActions();}
        }
        private bool VillageCommandAllowed(string target,int submittedRevision,CrownActionKind kind,string stageId,out bool resourcesMissing)
        {
            resourcesMissing=false;
            var state=component?.State;
            if(state==null || target==null || submittedRevision!=state.Revision || !CrownObserver.CanControl(state) ||
                state.Phase!=CrownPhase.Ready || state.Winner!=-2 || component.UiBlockers!=0 || component.Commands.Count!=0)return false;
            var building=CrownBoardRules.Building(state,target);var definition=CrownBoardRules.Map(state).Buildings.Find(x=>x.Id==target);
            if(building==null || definition==null || building.Owner!=state.CurrentPlayer)return false;
            CrownBuildingController.DescribeBuilding(state,CrownBoardRules.Map(state).Buildings.IndexOf(definition),CrownObserver.Player(state),out bool manageable);
            if(!manageable)return false;
            if(kind==CrownActionKind.CancelOrder)return building.Order==CrownOrderKind.Construction || building.Order==CrownOrderKind.Upgrade;
            if(kind==CrownActionKind.Upgrade)return CrownEconomyRules.UpgradeProblem(state,building,out resourcesMissing)==null;
            return kind==CrownActionKind.Construction && CrownSettlementConstructionRules.Problems(state,building,stageId,out resourcesMissing).Count==0;
        }
        private void QueueVillageConstruction(string target,int submittedRevision,CrownActionKind kind,string stageId)
        {
            if(!VillageCommandAllowed(target,submittedRevision,kind,stageId,out _))return;
            var state=component.State;
            component.Commands.Enqueue(new CrownAction{Kind=kind,Building=target,ConstructionStageId=stageId,Player=state.CurrentPlayer,Revision=state.Revision});
        }
    }
}
