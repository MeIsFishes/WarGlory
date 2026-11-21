using System;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private CrownConstructionCardController hoveredConstructionRow;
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
                var home=CrownTechnologyRules.Headquarters(state,state.CurrentPlayer);
                if(home==null || home.Id!=definition.Id){CloseVillageActions();return;}
                RefreshHeadquartersOptions(state,home,manageable,queued);
                return;
            }
            bool control=manageable && owner==state.CurrentPlayer && CanAct() && state.Phase==CrownPhase.Ready;
            m_View.VillageTitle.text=definition.Headquarters && owner>=0?CrownUiText.BaseName(shown.Armies[owner].Info.Faction,intel.HeadquartersTiers[index]):definition.Name;
            m_View.VillageProduction.interactable=control && !queued;
            bool recruitment=CrownEconomyRules.RecruitmentEnabled(definition);
            m_View.VillageProduction.gameObject.SetActive(recruitment);
            bool heroRecruitment=definition.Headquarters && owner==state.CurrentPlayer && manageable;
            m_View.VillageHeroRecruit.gameObject.SetActive(heroRecruitment);
            m_View.VillageHeroRecruit.interactable=control && !queued;
            m_View.VillageConstructionSection.rectTransform.anchoredPosition=new Vector2(0,heroRecruitment?-245:-175);
            ((RectTransform)m_View.ConstructionScroll.transform).offsetMax=new Vector2(-10,heroRecruitment?-258:-188);
            var known=index<intel.Settlements.Count?intel.Settlements[index]:emptyConstructionKnowledge;
            int count=owner< -1?0:definition.Headquarters?1:definition.SettlementMenu?.Routes.Count??0;
            m_View.ConstructionOptions.ModifyCount<CrownConstructionCardController>(count);float height=0;
            if(definition.Headquarters && count>0)
                height=m_View.ConstructionOptions.GetItem<CrownConstructionCardController>(0).BindHeadquarters(shown,definition,observer,control,queued,height,SubmitVillageConstruction);
            else for(int i=0;i<count;i++)
                height+=m_View.ConstructionOptions.GetItem<CrownConstructionCardController>(i).BindConstruction(shown,definition,definition.SettlementMenu.Routes[i],known,control,queued,height,SubmitVillageConstruction);
            for(int i=0;i<count;i++)m_View.ConstructionOptions.GetItem<CrownConstructionCardController>(i).BindHover(ShowConstructionInfo);
            m_View.ConstructionScroll.content.sizeDelta=new Vector2(0,Mathf.Max(1,height));
            m_View.VillageActions.sizeDelta=new Vector2(360,Mathf.Clamp(266+height+(heroRecruitment?70:0),330,690));
            var template=CrownSettlementConstructionRules.Template(definition);
            m_View.VillageHint.text=owner< -1?BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_ReadOnly"):definition.Headquarters?
                (!control?BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_ReadOnly"):count==0?BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_Empty"):""):
                BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_Limit",known.Completed.Count,definition.SettlementMenu?.MaxRoutes??0,known.UsedBuilds,string.IsNullOrEmpty(known.ConstructionStageId)?0:1,template?.BuildLimit??0);
            if(count==0 && owner>=-1)m_View.VillageHint.text+="\n"+BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_Empty");
            if(!recruitment && count==0)m_View.VillageHint.text="";
        }
        private void HideConstructionInfo()
        {
            hoveredConstructionRow=null;m_View.ConstructionInfo.gameObject.SetActive(false);m_View.ConstructionInfoModel.sprite=null;
        }
        private void ShowConstructionInfo(CrownConstructionCardController row)
        {
            if(!m_View.VillageActions.gameObject.activeSelf || !row.IsOpened())return;
            hoveredConstructionRow=row;villageInfoGrace=Time.unscaledTime+.15f;
            PaintConstructionInfo(row.DetailTitle,row.ModelSprite,row.EffectText,row.CostText,row.ReasonText);
        }
        private void PaintConstructionInfo(string title,Sprite model,string effects,string cost,string reason)
        {
            m_View.ConstructionInfoTitle.text=title;m_View.ConstructionInfoModel.sprite=model;m_View.ConstructionInfoModel.enabled=model!=null;
            m_View.ConstructionInfoEffects.text=effects;m_View.ConstructionInfoCost.text=cost;m_View.ConstructionInfoReason.text=reason;
            float height=PlaceConstructionInfo(m_View.ConstructionInfoEffects,0,20)+12;
            height=PlaceConstructionInfo(m_View.ConstructionInfoCost,height,18)+12;height=PlaceConstructionInfo(m_View.ConstructionInfoReason,height,18)+8;
            m_View.ConstructionInfoScroll.content.sizeDelta=new Vector2(0,height);
            var popup=m_View.VillageActions;var info=m_View.ConstructionInfo;var bounds=((RectTransform)transform).rect;
            float scale=popup.localScale.x;info.localScale=Vector3.one*scale;
            info.sizeDelta=new Vector2(420,Mathf.Clamp(height+112,190,Mathf.Min(650,(bounds.height-24)/scale)));
            float half=info.sizeDelta.x*scale*.5f,menuHalf=popup.sizeDelta.x*scale*.5f;
            float x=popup.anchoredPosition.x+menuHalf+12+half;
            if(x+half>bounds.xMax-12)x=popup.anchoredPosition.x-menuHalf-12-half;
            x=Mathf.Clamp(x,bounds.xMin+half+12,bounds.xMax-half-12);
            float halfHeight=info.sizeDelta.y*scale*.5f;
            float y=popup.anchoredPosition.y+popup.rect.yMax*popup.localScale.y-halfHeight;
            info.anchoredPosition=new Vector2(x,Mathf.Clamp(y,bounds.yMin+halfHeight+12,bounds.yMax-halfHeight-12));
            info.SetAsLastSibling();info.gameObject.SetActive(true);m_View.ConstructionInfoScroll.StopMovement();m_View.ConstructionInfoScroll.verticalNormalizedPosition=1;
        }
        private static float PlaceConstructionInfo(TMPro.TextMeshProUGUI label,float top,int size)
        {
            label.fontSize=size;label.enableAutoSizing=false;label.alignment=TMPro.TextAlignmentOptions.TopLeft;
            float height=string.IsNullOrEmpty(label.text)?0:Mathf.Max(size+8,label.GetPreferredValues(label.text,380,0).y+8);
            var rect=label.rectTransform;rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);rect.sizeDelta=new Vector2(380,height);rect.anchoredPosition=new Vector2(0,-top-height*.5f);
            return top+height;
        }
        private void UpdateConstructionInfo(Camera camera)
        {
            if(!m_View.ConstructionInfo.gameObject.activeSelf)return;
            var row=hoveredConstructionRow==null?null:(RectTransform)hoveredConstructionRow.transform;
            bool inside=row!=null && RectTransformUtility.RectangleContainsScreenPoint(row,Input.mousePosition,camera) || RectTransformUtility.RectangleContainsScreenPoint(m_View.ConstructionInfo,Input.mousePosition,camera);
            if(!inside && Time.unscaledTime>villageInfoGrace)HideConstructionInfo();
        }
        private void SubmitVillageConstruction(CrownActionKind kind,string stageId)
        {
            string target=villageActionId;int submittedRevision=villageOptionsRevision;
            if(!VillageCommandAllowed(target,submittedRevision,kind,stageId))return;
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
        private bool VillageCommandAllowed(string target,int submittedRevision,CrownActionKind kind,string stageId)
        {
            var state=component?.State;
            if(state==null || target==null || submittedRevision!=state.Revision || !CrownObserver.CanControl(state) ||
                state.Phase!=CrownPhase.Ready || state.Winner!=-2 || component.UiBlockers!=0 || component.Commands.Count!=0)return false;
            var building=CrownBoardRules.Building(state,target);var definition=CrownBoardRules.Map(state).Buildings.Find(x=>x.Id==target);
            if(building==null || definition==null || building.Owner!=state.CurrentPlayer)return false;
            CrownBuildingController.DescribeBuilding(state,CrownBoardRules.Map(state).Buildings.IndexOf(definition),CrownObserver.Player(state),out bool manageable);
            if(!manageable)return false;
            if(kind==CrownActionKind.CancelOrder)return building.Order==CrownOrderKind.Construction || building.Order==CrownOrderKind.Upgrade;
            if(kind==CrownActionKind.Upgrade)return CrownEconomyRules.UpgradeProblem(state,building)==null;
            return kind==CrownActionKind.Construction && CrownSettlementConstructionRules.Problems(state,building,stageId).Count==0;
        }
        private void QueueVillageConstruction(string target,int submittedRevision,CrownActionKind kind,string stageId)
        {
            if(!VillageCommandAllowed(target,submittedRevision,kind,stageId))return;
            var state=component.State;
            component.Commands.Enqueue(new CrownAction{Kind=kind,Building=target,ConstructionStageId=stageId,Player=state.CurrentPlayer,Revision=state.Revision});
        }
    }
}
