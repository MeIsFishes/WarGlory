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
        private CrownBuildingDefinition m_Definition;
        private CrownBuildingState m_Known;
        private CrownSettlementRouteDefinition m_Route;
        private bool m_Locked;
        public CrownSettlementRouteDefinition PreviewRoute {get;private set;}
        public string EffectText {get;private set;}
        public int FoodCost {get;private set;}
        public int GoldCost {get;private set;}
        public double FoodIncome {get;private set;}
        public double GoldIncome {get;private set;}
        public string ReasonText {get;private set;}
        public string DetailTitle {get;private set;}
        public UnityEngine.Sprite ModelSprite=>m_View.Model.sprite;
        public void BindHover(Action<CrownConstructionCardController> hover)=>m_Hover=hover;
        public void SetLockPreview(CrownSettlementRouteDefinition proposed)
        {
            bool locked=m_Locked || proposed!=null && m_Route!=null && m_Known!=null &&
                CrownSettlementConstructionRules.RouteConflict(m_Definition,m_Known.CompletedConstruction,m_Route,proposed)!=null;
            m_View.LockMask.enabled=m_View.LockIcon.enabled=locked;
        }
        protected override void OnCrownInit()
        {
            m_TitleColor=m_View.Title.color;
            m_View.Action.onClick.AddListener(()=>m_Submit?.Invoke(m_Kind,m_Stage));
            m_View.Hover.AddCallback(BbxCommon.Ui.EUiEvent.Hover,_=>m_Hover?.Invoke(this));
        }
        public float BindConstruction(CrownBattleState state,CrownBuildingDefinition definition,
            CrownSettlementRouteDefinition route,CrownBuildingState known,bool control,bool queued,
            float top,Action<CrownActionKind,string> submit)
        {
            var built=known?.CompletedConstruction.Find(x=>x.RouteId==route.Id);
            var current=route.Stages.Find(x=>x.Id==built?.StageId);
            var pending=route.Stages.Find(x=>x.Id==known?.ConstructionStageId);
            var next=pending??(current==null?route.Stages[0]:route.Stages.Find(x=>x.Id==current.NextStageId));
            m_Definition=definition;m_Known=known;m_Route=route;
            m_Locked=known!=null && CrownSettlementConstructionRules.RouteConflict(definition,known.CompletedConstruction,route)!=null;
            FoodIncome=GoldIncome=0;
            m_Stage=next?.Id;m_Kind=pending==null?CrownActionKind.Construction:CrownActionKind.CancelOrder;m_Submit=submit;
            var model=current??next;
            var text=SimplePool<StringBuilder>.Alloc();
            try
            {
                if(current!=null){text.AppendLine(LocApi.GetLocText("CROWN_BUILD_OPTION_CurrentEffects"));AppendEffects(text,current,next==null);}
                if(next!=null)
                {
                    if(route.Stages.Count>1)text.AppendLine(LocApi.GetLocText("CROWN_BUILD_OPTION_TargetLevel",next.Level));
                    text.AppendLine(next.DescriptionText);
                    if(current!=null)text.AppendLine(LocApi.GetLocText(pending!=null?"CROWN_BUILD_OPTION_BuildingTarget":"CROWN_BUILD_OPTION_UpgradeTarget",next.DisplayName));
                    AppendEffects(text,next,true);
                }
                EffectText=text.ToString().TrimEnd();
            }
            finally{text.CollectToPool();}
            var cost=pending==null && next!=null?CrownSettlementConstructionRules.Cost(state,control?state.CurrentPlayer:-1,next):default;
            BindCosts(cost.Food,cost.Gold);
            string problem=!control?BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_ReadOnly"):queued?BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_Queued"):null;
            bool resourcesMissing=false;
            if(problem==null && next!=null && pending==null)
                problem=string.Join("\n",CrownSettlementConstructionRules.Problems(state,CrownBoardRules.Building(state,definition.Id),next.Id,out resourcesMissing));
            if(next==null)problem=BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_FinalStage");
            ReasonText=m_Locked?"":problem??"";
            DetailTitle=next?.DisplayName??model?.DisplayName;
            m_View.Title.text=next==null?model?.DisplayName:BbxCommon.LocApi.GetLocText(pending!=null?"CROWN_BUILD_OPTION_CancelOption":current!=null?"CROWN_BUILD_OPTION_UpgradeOption":"CROWN_BUILD_OPTION_BuildOption",next.DisplayName);
            if(next!=null && route.Stages.Count>1)m_View.Title.text+=" · "+LocApi.GetLocText("CROWN_BUILD_OPTION_Level",next.Level);
            m_View.Action.interactable=!m_Locked && next!=null && (string.IsNullOrEmpty(problem) || resourcesMissing);
            PreviewRoute=m_View.Action.interactable && current==null && pending==null?route:null;
            SetLockPreview(null);
            SetModel(state,definition,known,next);
            m_View.Status.text=LocApi.GetLocText(m_Locked?"CROWN_BUILD_OPTION_Locked":pending!=null?"CROWN_BUILD_OPTION_Pending":!control?"CROWN_BUILD_OPTION_ReadOnlyStatus":next==null?"CROWN_BUILD_OPTION_Completed":!string.IsNullOrEmpty(problem)?"CROWN_BUILD_OPTION_Unavailable":current!=null?"CROWN_BUILD_OPTION_UpgradeReady":"CROWN_BUILD_OPTION_Candidate");return Layout(top);
        }
        public float BindHeadquarters(CrownBattleState state,CrownBuildingDefinition definition,int observer,
            bool control,bool queued,float top,Action<CrownActionKind,string> submit)
        {
            m_Definition=null;m_Known=null;m_Route=PreviewRoute=null;m_Locked=false;
            SetLockPreview(null);
            FoodIncome=GoldIncome=0;
            int index=CrownBoardRules.Map(state).Buildings.FindIndex(x=>x.Id==definition.Id);
            var site=state.Buildings[index];int owner=site.Owner,tier=Mathf.Clamp(site.Tier,1,3);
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
                FoodIncome=CrownEconomyRules.FoodIncome(definition,targetTier)-(next?CrownEconomyRules.FoodIncome(definition,tier):0);
                GoldIncome=CrownEconomyRules.GoldIncome(definition,targetTier)-(next?CrownEconomyRules.GoldIncome(definition,tier):0);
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
            BindCosts(next && !pending?rules.UpgradeFood[tier-1]:0,next && !pending?rules.UpgradeGold[tier-1]:0);
            bool resourcesMissing=false;
            string problem=!control?BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_ReadOnly"):queued?BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_Queued"):!next?BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_FinalStage"):
                pending?null:CrownEconomyRules.UpgradeProblem(state,live,out resourcesMissing);
            ReasonText=problem??"";DetailTitle=owner>=0?CrownUiText.BaseName(state.Armies[owner].Info.Faction,next?tier+1:tier):m_View.Title.text;
            m_View.Title.text=next?BbxCommon.LocApi.GetLocText(pending?"CROWN_BUILD_OPTION_CancelOption":"CROWN_BUILD_OPTION_UpgradeOption",CrownUiText.BaseName(state.Armies[owner].Info.Faction,tier+1)):owner>=0?CrownUiText.BaseName(state.Armies[owner].Info.Faction,tier):BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_Missing");
            if(owner>=0)m_View.Title.text+=" · "+BbxCommon.LocApi.GetLocText("CROWN_BUILD_OPTION_Level",next?tier+1:tier);
            m_View.Action.interactable=(next || pending) && (string.IsNullOrEmpty(problem) || resourcesMissing);
            var template=owner<0?null:DataApi.GetData<CrownMapCatalogData>().HeadquartersTemplate(state.Armies[owner].Info.Faction,next?tier+1:tier);
            m_View.Model.material=null;
            m_View.Model.sprite=template==null?null:(m_Preview??=CrownMapPreview.ForSettlement()).RenderBuilding(CrownBoardRules.Map(state).Id,
                template,state.Armies[owner].Info.Faction,CrownPlayerColors.ForPlayer(state,owner),true,null,next?tier+1:tier,CrownFactionAbilityRules.TerrainState(state.Armies[owner]));
            m_View.Model.enabled=m_View.Model.sprite!=null;
            m_View.Status.text=next && !pending && control && string.IsNullOrEmpty(problem)?string.Empty:
                LocApi.GetLocText(pending?"CROWN_BUILD_OPTION_Pending":!control?"CROWN_BUILD_OPTION_ReadOnlyStatus":!next?"CROWN_BUILD_OPTION_Completed":"CROWN_BUILD_OPTION_Unavailable");
            return Layout(top);
        }
        private void AppendEffects(StringBuilder text,CrownSettlementStageDefinition stage,bool showIncomeAsIcons)
        {
            if(stage.Effects.Count==0)text.AppendLine(LocApi.GetLocText("CROWN_BUILD_OPTION_NoEffects"));
            foreach(var effect in stage.Effects)
            {
                if(showIncomeAsIcons && effect.Kind==ECrownSettlementEffectKind.Resource)
                {
                    if(effect.Resource==ECrownSettlementResource.Food)FoodIncome+=effect.Amount;
                    else GoldIncome+=effect.Amount;
                }
                else text.AppendLine(CrownSettlementEffectText.Description(effect));
            }
        }
        private void BindCosts(int food,int gold)
        {
            FoodCost=food;GoldCost=gold;
            m_View.FoodCost.transform.parent.gameObject.SetActive(food>0);
            m_View.GoldCost.transform.parent.gameObject.SetActive(gold>0);
            m_View.FoodCost.text=food.ToString();m_View.GoldCost.text=gold.ToString();
            var foodRow=(RectTransform)m_View.FoodCost.transform.parent;
            var goldRow=(RectTransform)m_View.GoldCost.transform.parent;
            foodRow.anchoredPosition=new Vector2(foodRow.anchoredPosition.x,gold>0?16:0);
            goldRow.anchoredPosition=new Vector2(goldRow.anchoredPosition.x,food>0?-16:0);
        }
        private void SetModel(CrownBattleState battle,CrownBuildingDefinition definition,CrownBuildingState known,CrownSettlementStageDefinition next)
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
                            if(known?.CompletedConstruction!=null)selection.CompletedConstruction.AddRange(known.CompletedConstruction);
                            CrownSettlementConstructionRules.Stage(definition,next.Id,out var route);
                            if(CrownSettlementConstructionRules.Eligibility(definition,selection,next,route)!=null)next=null;
                        }
                        finally{selection.CompletedConstruction.Clear();selection.UsedBuilds=0;SimplePool<CrownBuildingState>.Collect(selection);}
                    }
                    CrownSettlementRouteDefinition nextRoute=null;
                    if(next!=null)CrownSettlementConstructionRules.Stage(definition,next.Id,out nextRoute);
                    if(known?.CompletedConstruction!=null)foreach(var built in known.CompletedConstruction)
                    {
                        var stage=CrownSettlementConstructionRules.Stage(definition,built.StageId,out var route);
                        if(stage!=null&&(next==null||route.Id!=nextRoute?.Id))visuals.Add(stage.VisualId);
                    }
                    if(next!=null)visuals.Add(next.VisualId);
                    int index=map.Buildings.FindIndex(x=>x.Id==definition.Id),observer=CrownObserver.Player(battle);
                    int owner=battle.Buildings[index].Owner;
                    m_View.Model.material=null;
                    m_View.Model.sprite=(m_Preview??=CrownMapPreview.ForSettlement()).RenderBuilding(map.Id,
                        DataApi.GetData<CrownMapCatalogData>().Template(definition.TemplateId),owner>=0?battle.Armies[owner].Info.Faction:CrownFaction.Empire,
                        CrownPlayerColors.ForPlayer(battle,owner),owner>=0,visuals,terrainState:owner>=0?CrownFactionAbilityRules.TerrainState(battle.Armies[owner]):null);
                    m_View.Model.enabled=true;return;
                }
                finally{visuals.CollectToPool();}
            }
            var completed=known?.CompletedConstruction;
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
            const float width=280, leftInset=60, textGap=4, verticalPadding=8;
            bool hasStatus=!string.IsNullOrEmpty(m_View.Status.text);
            m_View.Status.enabled=hasStatus;

            float rightInset=FoodCost>0 || GoldCost>0?90:8;
            float textWidth=width-leftInset-rightInset;
            float titleHeight=Mathf.Ceil(m_View.Title.GetPreferredValues(m_View.Title.text,textWidth,0).y);
            float statusHeight=hasStatus?Mathf.Ceil(m_View.Status.GetPreferredValues(m_View.Status.text,textWidth,0).y):0;
            float textHeight=titleHeight+(hasStatus?textGap+statusHeight:0);
            float minimumHeight=FoodCost>0 && GoldCost>0?72:64;
            float height=Mathf.Max(minimumHeight,textHeight+2*verticalPadding);

            var rect=(RectTransform)transform;
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,1);
            rect.anchoredPosition=new Vector2(0,-top);
            rect.sizeDelta=new Vector2(width,height);
            var viewRect=(RectTransform)m_View.transform;
            viewRect.anchorMin=Vector2.zero;
            viewRect.anchorMax=Vector2.one;
            viewRect.sizeDelta=Vector2.zero;
            viewRect.anchoredPosition=Vector2.zero;

            float textTop=textHeight*.5f;
            var title=m_View.Title.rectTransform;
            title.offsetMin=new Vector2(leftInset,textTop-titleHeight);
            title.offsetMax=new Vector2(-rightInset,textTop);
            var status=m_View.Status.rectTransform;
            float statusTop=textTop-titleHeight-textGap;
            status.offsetMin=new Vector2(leftInset,statusTop-statusHeight);
            status.offsetMax=new Vector2(-rightInset,statusTop);
            return height;
        }
        protected override void OnUiClose(){m_Stage=null;m_Submit=null;m_Hover=null;m_Definition=null;m_Known=null;m_Route=PreviewRoute=null;m_Locked=false;m_View.Model.sprite=null;m_Preview?.Dispose();m_Preview=null;EffectText=ReasonText=DetailTitle=null;}
    }
}
