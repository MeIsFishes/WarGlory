using System;
using System.Text;
using BbxCommon;
using TMPro;
using UnityEngine;
namespace HighLevelWar
{
    // A reusable option inside the board's left-click list. It never mutates battle state.
    public sealed class CrownConstructionCardController : CrownUiControllerBase<CrownConstructionCardView>
    {
        private string m_Stage;
        private CrownActionKind m_Kind;
        private Action<CrownActionKind,string> m_Submit;
        private Action<CrownConstructionCardController> m_Hover;
        private Color m_TitleColor;
        private CrownMapPreview m_Preview;
        public string EffectText {get;private set;}
        public string CostText {get;private set;}
        public string ReasonText {get;private set;}
        public string DetailTitle {get;private set;}
        public UnityEngine.Sprite ModelSprite=>m_View.Model.sprite;
        public void BindHover(Action<CrownConstructionCardController> hover)=>m_Hover=hover;
        protected override void OnCrownInit()
        {
            m_TitleColor=m_View.Title.color;
            m_View.Action.onClick.AddListener(()=>m_Submit?.Invoke(m_Kind,m_Stage));
            m_View.Hover.AddCallback(BbxCommon.Ui.EUiEvent.Hover,_=>m_Hover?.Invoke(this));
        }
        public float BindConstruction(CrownBattleState state,CrownBuildingDefinition definition,
            CrownSettlementRouteDefinition route,CrownSettlementKnowledge known,bool control,bool queued,
            float top,Action<CrownActionKind,string> submit)
        {
            var built=known?.Completed.Find(x=>x.RouteId==route.Id);
            var current=route.Stages.Find(x=>x.Id==built?.StageId);
            var pending=route.Stages.Find(x=>x.Id==known?.ConstructionStageId);
            var next=pending??(current==null?route.Stages[0]:route.Stages.Find(x=>x.Id==current.NextStageId));
            m_Stage=next?.Id;m_Kind=pending==null?CrownActionKind.Construction:CrownActionKind.CancelOrder;m_Submit=submit;
            var model=current??next;
            m_View.Title.text=model?.DisplayName??BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_Missing");
            m_View.Status.text=BbxCommon.LocApi.GetLocText(pending!=null?"CROWN_BUILD_OPTION_Pending":current!=null?"CROWN_BUILD_OPTION_Completed":"CROWN_BUILD_OPTION_Candidate");
            var text=SimplePool<StringBuilder>.Alloc();
            try
            {
                if(current!=null){text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_CurrentEffects"));AppendEffects(text,current);}
                if(next!=null){text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_TargetLevel",next.Level));text.AppendLine(next.DescriptionText);if(current!=null)text.AppendLine(BbxCommon.LocApi.GetLocText(pending!=null?"CROWN_BUILD_OPTION_BuildingTarget":"CROWN_BUILD_OPTION_UpgradeTarget",next.DisplayName));AppendEffects(text,next);}
                EffectText=text.ToString().TrimEnd();
            }
            finally{text.CollectToPool();}
            CostText=next==null?"":BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_ImmediateCost",next.Food,next.Gold)+"\n"+BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_Allowance");
            string problem=!control?BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_ReadOnly"):queued?BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_Queued"):null;
            if(problem==null && next!=null && pending==null)
                problem=string.Join("\n",CrownSettlementConstructionRules.Problems(state,CrownBoardRules.Building(state,definition.Id),next.Id));
            if(next==null)problem=BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_FinalStage");
            ReasonText=problem??"";
            DetailTitle=next?.DisplayName??model?.DisplayName;
            m_View.Title.text=next==null?model?.DisplayName:BbxCommon.LocApi.GetLocText(pending!=null?"CROWN_BUILD_OPTION_CancelOption":current!=null?"CROWN_BUILD_OPTION_UpgradeOption":"CROWN_BUILD_OPTION_BuildOption",next.DisplayName);
            if(next!=null)m_View.Title.text+=" · "+BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_Level",next.Level);
            m_View.Action.interactable=next!=null && string.IsNullOrEmpty(problem);
            SetModel(state,definition,known,next);
            m_View.Status.text=BbxCommon.LocApi.GetLocText(pending!=null?"CROWN_BUILD_OPTION_Pending":!control?"CROWN_BUILD_OPTION_ReadOnlyStatus":next==null?"CROWN_BUILD_OPTION_Completed":!string.IsNullOrEmpty(problem)?"CROWN_BUILD_OPTION_Unavailable":current!=null?"CROWN_BUILD_OPTION_UpgradeReady":"CROWN_BUILD_OPTION_Candidate");return Layout(top);
        }
        public float BindHeadquarters(CrownBattleState state,CrownBuildingDefinition definition,int observer,
            bool control,bool queued,float top,Action<CrownActionKind,string> submit)
        {
            int index=CrownBoardRules.Map(state).Buildings.FindIndex(x=>x.Id==definition.Id);
            int owner=state.Intel[observer].BuildingOwners[index],tier=Mathf.Clamp(state.Intel[observer].HeadquartersTiers[index],1,3);
            var live=control?CrownBoardRules.Building(state,definition.Id):null;
            bool pending=live?.Order==CrownOrderKind.Upgrade;
            m_Kind=pending?CrownActionKind.CancelOrder:CrownActionKind.Upgrade;m_Stage=null;m_Submit=submit;
            bool next=owner>=0 && tier<3;
            m_View.Title.text=owner<0?BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_Missing"):BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_UpgradeTarget",CrownUiText.BaseName(state.Armies[owner].Info.Faction,next?tier+1:tier));
            m_View.Status.text=BbxCommon.LocApi.GetLocText(pending?"CROWN_BUILD_OPTION_Pending":next?"CROWN_BUILD_OPTION_Candidate":"CROWN_BUILD_OPTION_Completed");
            var details=SimplePool<StringBuilder>.Alloc();
            try
            {
                int targetTier=next?tier+1:tier;
                details.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_TargetLevel",targetTier));
                details.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_HeadquartersIncome",CrownEconomyRules.FoodIncome(definition,tier),CrownEconomyRules.FoodIncome(definition,targetTier),CrownEconomyRules.GoldIncome(definition,tier),CrownEconomyRules.GoldIncome(definition,targetTier)));
                if(owner>=0 && next)
                {
                    details.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_Unlocks"));
                    foreach(var unit in DataApi.GetEnumerator<CrownUnitCsvData>())
                        if(unit.SupportsFaction(state.Armies[owner].Info.Faction) && unit.Tier==targetTier)details.AppendLine(unit.DisplayName);
                }
                EffectText=details.ToString().TrimEnd();
            }
            finally{details.CollectToPool();}
            var rules=DataApi.GetData<CrownRulesData>();
            CostText=next?BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_Cost",rules.UpgradeFood[tier-1],rules.UpgradeGold[tier-1],rules.UpgradeTurns[tier-1]):"";
            string problem=!control?BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_ReadOnly"):queued?BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_Queued"):!next?BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_FinalStage"):
                pending?null:CrownEconomyRules.UpgradeProblem(state,live);
            ReasonText=problem??"";DetailTitle=m_View.Title.text;
            m_View.Title.text=next?BbxCommon.LocApi.GetLocText(pending?"CROWN_BUILD_OPTION_CancelOption":"CROWN_BUILD_OPTION_UpgradeOption",CrownUiText.BaseName(state.Armies[owner].Info.Faction,tier+1)):owner>=0?CrownUiText.BaseName(state.Armies[owner].Info.Faction,tier):BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_Missing");
            if(owner>=0)m_View.Title.text+=" · "+BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_Level",next?tier+1:tier);
            m_View.Action.interactable=(next || pending) && string.IsNullOrEmpty(problem);
            var template=owner<0?null:DataApi.GetData<CrownMapCatalogData>().HeadquartersTemplate(state.Armies[owner].Info.Faction,next?tier+1:tier);
            m_View.Model.material=null;
            m_View.Model.sprite=template==null?null:(m_Preview??=CrownMapPreview.ForSettlement()).RenderBuilding(CrownBoardRules.Map(state).Id,
                template,state.Armies[owner].Info.Faction,CrownPlayerColors.ForPlayer(state,owner),true,null,next?tier+1:tier);
            m_View.Model.enabled=m_View.Model.sprite!=null;
            m_View.Status.text=BbxCommon.LocApi.GetLocText(pending?"CROWN_BUILD_OPTION_Pending":!control?"CROWN_BUILD_OPTION_ReadOnlyStatus":!next?"CROWN_BUILD_OPTION_Completed":!string.IsNullOrEmpty(problem)?"CROWN_BUILD_OPTION_Unavailable":"CROWN_BUILD_OPTION_UpgradeReady");
            return Layout(top);
        }
        private static void AppendEffects(StringBuilder text,CrownSettlementStageDefinition stage)
        {
            if(stage.Effects.Count==0)text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_NoEffects"));
            foreach(var effect in stage.Effects)text.AppendLine(CrownSettlementEffectText.Description(effect));
        }
        private void SetModel(CrownBattleState battle,CrownBuildingDefinition definition,CrownSettlementKnowledge known,CrownSettlementStageDefinition next)
        {
            var map=CrownBoardRules.Map(battle);
            if(CrownSettlementLayoutCsvData.Find(map.Id,definition.TemplateId)!=null)
            {
                var visuals=SimplePool<System.Collections.Generic.HashSet<string>>.Alloc();
                try
                {
                    if(next!=null)
                    {
                        var selection=SimplePool<CrownBuildingState>.Alloc();
                        try
                        {
                            selection.CompletedConstruction.Clear();selection.UsedBuilds=known?.UsedBuilds??0;
                            if(known?.Completed!=null)selection.CompletedConstruction.AddRange(known.Completed);
                            CrownSettlementConstructionRules.Stage(definition,next.Id,out var route);
                            if(CrownSettlementConstructionRules.Eligibility(definition,selection,next,route)!=null)next=null;
                        }
                        finally{selection.CompletedConstruction.Clear();selection.UsedBuilds=0;SimplePool<CrownBuildingState>.Collect(selection);}
                    }
                    CrownSettlementRouteDefinition nextRoute=null;
                    if(next!=null)CrownSettlementConstructionRules.Stage(definition,next.Id,out nextRoute);
                    if(known?.Completed!=null)foreach(var built in known.Completed)
                    {
                        var stage=CrownSettlementConstructionRules.Stage(definition,built.StageId,out var route);
                        if(stage!=null&&(next==null||route.Id!=nextRoute?.Id))visuals.Add(stage.VisualId);
                    }
                    if(next!=null)visuals.Add(next.VisualId);
                    int index=map.Buildings.FindIndex(x=>x.Id==definition.Id),observer=CrownObserver.Player(battle);
                    int owner=battle.Intel[observer].BuildingOwners[index];
                    m_View.Model.material=null;
                    m_View.Model.sprite=(m_Preview??=CrownMapPreview.ForSettlement()).RenderBuilding(map.Id,
                        DataApi.GetData<CrownMapCatalogData>().Template(definition.TemplateId),owner>=0?battle.Armies[owner].Info.Faction:CrownFaction.Empire,
                        CrownPlayerColors.ForPlayer(battle,owner),owner>=0,visuals);
                    m_View.Model.enabled=true;return;
                }
                finally{visuals.CollectToPool();}
            }
            var completed=known?.Completed;
            var whole=CrownSettlementModels.Known(definition,completed!=null?completed:Array.Empty<CrownSettlementBuiltStage>());
            if(next!=null)
            {
                var state=SimplePool<CrownBuildingState>.Alloc();
                try
                {
                    state.CompletedConstruction.Clear();state.UsedBuilds=known?.UsedBuilds??0;
                    if(completed!=null)state.CompletedConstruction.AddRange(completed);
                    CrownSettlementConstructionRules.Stage(definition,next.Id,out var route);
                    if(CrownSettlementConstructionRules.Eligibility(definition,state,next,route)==null)
                        whole=DataApi.GetData<CrownSettlementModelCsvData>(CrownSettlementTransitionCsvData.Planned(whole,next.VisualId).ToModelId);
                }
                finally{state.CompletedConstruction.Clear();state.UsedBuilds=0;SimplePool<CrownBuildingState>.Collect(state);}
            }
            m_View.Model.sprite=ResourceApi.LoadSprite(whole.ModelSpriteKey);m_View.Model.enabled=m_View.Model.sprite!=null;
        }
        private float Layout(float top)
        {
            m_View.Title.color=m_View.Action.interactable?m_TitleColor:new Color(.43f,.42f,.36f);
            var rect=(RectTransform)transform;
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,1);rect.anchoredPosition=new Vector2(0,-top);rect.sizeDelta=new Vector2(340,64);
            var viewRect=(RectTransform)m_View.transform;
            viewRect.anchorMin=Vector2.zero;viewRect.anchorMax=Vector2.one;viewRect.sizeDelta=Vector2.zero;viewRect.anchoredPosition=Vector2.zero;
            return 64;
        }
        protected override void OnUiClose(){m_Stage=null;m_Submit=null;m_Hover=null;m_View.Model.sprite=null;m_Preview?.Dispose();m_Preview=null;EffectText=CostText=ReasonText=DetailTitle=null;}
    }
}
