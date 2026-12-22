using System;
using System.Collections.Generic;
using BbxCommon;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownSettlementMenuController : CrownUiControllerBase<CrownSettlementMenuView>
    {
        private CrownMapEditorComponent m_Session;
        private ListenableItemListener m_Changed;
        private string m_Target, m_FieldStage, m_Problem, m_Language;
        private bool m_Dirty, m_Refreshing;
        private Vector2 m_Size;
        private readonly List<CrownSettlementVisualCsvData> m_Rows=new();
        private CrownMapPreview m_Architecture;
        private CrownSettlementRouteDefinition Route=>m_Session?.EditingMenu?.Routes?.Find(r=>r?.Id==m_Session.SelectedConstructionRouteId);
        private CrownSettlementStageDefinition Stage=>Route?.Stages?.Find(s=>s?.Id==m_Session.SelectedConstructionStageId);
        protected override void InitListeners()=>m_Changed=ModelWrapper.CreateVariableDirtyListener<int>(EControllerLifeCycle.Show,_=>Refresh());
        protected override void OnCrownInit()
        {
            foreach(var field in new[]{m_View.MaxRoutes,m_View.StageName,m_View.Description,m_View.Food,m_View.Gold,m_View.Mutex})
                field.onValueChanged.AddListener(_=>{if(!m_Refreshing)m_Dirty=true;});
            m_View.DeleteStage.onClick.AddListener(()=>ConfirmDelete(false,Route?.Id,Stage?.Id));
            m_View.Simulate.onClick.AddListener(()=>Run(()=>
            {
                var result=CrownSettlementMenuRules.TryPreviewStage(m_Session,Stage.Id);m_Problem=result.Problem;
            }));
            m_View.ResetSimulation.onClick.AddListener(()=>Run(()=>CrownSettlementMenuRules.ResetPreview(m_Session)));
            m_View.Apply.onClick.AddListener(()=>Run(()=>
            {
                CrownSettlementMenuRules.Apply(m_Session);
                Debug.Log("[CrownEditor] construction menu applied target="+m_Target);
                Hide();
            }));
            m_View.Back.onClick.AddListener(Hide);
            m_View.EditEffects.onClick.AddListener(()=>Run(()=>UiApi.GetUiController<CrownSettlementEffectsController>().EditEffects(m_Session,Route.Id,Stage.Id)));
        }
        public void EditSettlement(CrownMapEditorComponent session,string target)
        {
            if(IsShown())Hide();
            CrownSettlementMenuRules.Open(session,target);
            m_Session=session;m_Target=target;m_FieldStage=m_Problem=null;m_Dirty=false;
            var route=session.EditingMenu.Routes?.Find(r=>r?.Stages?.Count>0);
            if(route!=null)CrownSettlementMenuRules.Select(session,route.Id,route.Stages[0].Id);
            m_Changed.RebindTarget(session.Changed);Show();
        }
        protected override void OnCrownShow(){transform.SetAsLastSibling();Layout();Refresh();}
        protected override void OnCrownUpdate(float deltaTime)
        {
            if(m_Size!=((RectTransform)m_View.transform).rect.size)Layout();
            if(m_Language!=LocApi.GetCurrentLanguage())Refresh();
        }
        private void Layout()
        {
            m_Size=((RectTransform)m_View.transform).rect.size;
            float scale=Mathf.Min(1,(m_Size.x-40)/1440,(m_Size.y-40)/970);
            scale=Mathf.Max(.1f,scale);m_View.Panel.localScale=Vector3.one*scale;
            m_View.Panel.anchoredPosition=new Vector2(Mathf.Min(140,m_Size.x*.5f-720*scale-20),0);
        }
        private bool Valid()=>m_Session?.EditingMenu!=null && m_Session.EditingSettlementId==m_Target &&
            m_Session.ConstructionEditingRevision==m_Session.MapRevision && m_Session.Draft?.Buildings.Find(b=>b.Id==m_Target)!=null;
        private void Run(Action operation)
        {
            if(!Valid()){Hide();return;}
            if(m_Session.EditingEffects!=null)return;
            try{if(!Flush())return;m_Problem=null;operation();}
            catch(Exception error){m_Problem=error.Message;}
            finally{if(IsShown())Refresh();}
        }
        private bool Flush()
        {
            if(!m_Dirty)return true;
            var stage=Stage;var route=Route;
            if(!int.TryParse(m_View.MaxRoutes.text,out int max) || (stage!=null &&
                (!int.TryParse(m_View.Food.text,out _) || !int.TryParse(m_View.Gold.text,out _))))
            {m_Problem=BbxCommon.LocApi.GetLocText("CROWN_MENU_InvalidInteger");return false;}
            int food=stage==null?0:int.Parse(m_View.Food.text),gold=stage==null?0:int.Parse(m_View.Gold.text);
            string name=m_View.StageName.text,description=m_View.Description.text;
            string routeId=route?.Id,stageId=stage?.Id;
            CrownSettlementMenuRules.Edit(m_Session,menu=>
            {
                menu.MaxRoutes=max;
                if(stageId==null)return;
                var changedRoute=menu.Routes.Find(r=>r.Id==routeId);var changed=changedRoute.Stages.Find(s=>s.Id==stageId);
                if(name!=changed.DisplayName)changed.Name=name;
                if(description!=changed.DescriptionText)changed.Description=description;
                changed.Food=food;changed.Gold=gold;
            });
            m_Dirty=false;return true;
        }
        private void Select(string route,string stage)=>Run(()=>CrownSettlementMenuRules.Select(m_Session,route,stage));
        private void EnableNode(string visual,bool enabled)
        {
            if(enabled){Run(()=>CrownSettlementMenuRules.SetNodeEnabled(m_Session,visual,true));return;}
            foreach(var route in m_Session.EditingMenu.Routes)
            {
                var stage=route.Stages.Find(s=>s.VisualId==visual);
                if(stage==null)continue;
                // Restore the check until the user confirms closing this node and its dependants.
                Refresh();ConfirmDelete(false,route.Id,stage.Id);return;
            }
        }
        private void ConfirmDelete(bool route,string routeId,string stageId)
        {
            if(routeId==null || !Valid())return;
            // Finish the current form before presenting a destructive action, including row shortcuts.
            try{if(!Flush()){Refresh();return;}}catch(Exception error){m_Problem=error.Message;Refresh();return;}
            var session=m_Session;string target=m_Target;
            UiApi.GetUiController<CrownConfirmationController>().AskConfirmation(BbxCommon.LocApi.GetLocText(route?"CROWN_MENU_DeleteRouteConfirm":"CROWN_MENU_DeleteStageConfirm"),()=>
            {
                if(m_Session!=session || m_Target!=target || !IsShown() || !Valid())return;
                Run(()=>{if(route)CrownSettlementMenuRules.RemoveRoute(m_Session,routeId);else CrownSettlementMenuRules.RemoveStage(m_Session,routeId,stageId);});
            });
        }
        private void Refresh()
        {
            if(m_Refreshing)return;
            if(!Valid()){if(IsShown())Hide();return;}
            m_Refreshing=true;
            try
            {
                m_Language=LocApi.GetCurrentLanguage();
                bool child=m_Session.EditingEffects!=null;
                m_View.Visibility.alpha=child?0:1;m_View.Visibility.interactable=!child;m_View.Visibility.blocksRaycasts=!child;
                var target=CrownSettlementMenuRules.EditingTarget(m_Session);var template=CrownSettlementConstructionRules.Template(target);
                m_View.Title.text=BbxCommon.LocApi.GetLocText("CROWN_MENU_Title",target.Name);m_View.Capacity.text=BbxCommon.LocApi.GetLocText("CROWN_MENU_Capacity",template?.BuildLimit??0);
                var selected=Stage;m_Rows.Clear();
                if(template?.ConstructionVisualIds!=null)foreach(string id in template.ConstructionVisualIds)
                {var node=DataApi.GetData<CrownSettlementVisualCsvData>(id);if(node!=null)m_Rows.Add(node);}
                m_Rows.Sort((a,b)=>{int route=string.CompareOrdinal(a.RouteId,b.RouteId);return route!=0?route:a.Level.CompareTo(b.Level);});
                m_View.Stages.ModifyCount<CrownSettlementStageRowController>(m_Rows.Count);
                m_View.StageScroll.content.sizeDelta=new Vector2(0,Math.Max(1,m_Rows.Count*100));
                int routeNumber=0;string previousRoute=null;
                for(int i=0;i<m_Rows.Count;i++)
                {
                    var node=m_Rows[i];if(node.RouteId!=previousRoute){routeNumber++;previousRoute=node.RouteId;}
                    CrownSettlementRouteDefinition openedRoute=null;CrownSettlementStageDefinition openedStage=null;bool prerequisite=string.IsNullOrEmpty(node.UpgradeFromVisualId);
                    foreach(var route in m_Session.EditingMenu.Routes)foreach(var stage in route.Stages)
                    {
                        if(stage.VisualId==node.Id){openedRoute=route;openedStage=stage;}
                        if(stage.VisualId==node.UpgradeFromVisualId)prerequisite=true;
                    }
                    m_View.Stages.GetItem<CrownSettlementStageRowController>(i).Bind(node,openedRoute,openedStage,i,routeNumber,
                        openedStage!=null && selected?.Id==openedStage.Id,prerequisite,Select,EnableNode);
                }
                m_View.Empty.gameObject.SetActive(m_Rows.Count==0);m_View.StageFields.SetActive(selected!=null);
                m_View.DeleteStage.interactable=m_View.Simulate.interactable=selected!=null;
                m_View.Mutex.readOnly=true;
                if(!m_Dirty || m_FieldStage!=selected?.Id)
                {
                    m_View.MaxRoutes.SetTextWithoutNotify(m_Session.EditingMenu.MaxRoutes.ToString());
                    m_View.StageName.SetTextWithoutNotify(selected?.DisplayName??"");m_View.Description.SetTextWithoutNotify(selected?.DescriptionText??"");
                    m_View.Food.SetTextWithoutNotify(selected?.Food.ToString()??"");m_View.Gold.SetTextWithoutNotify(selected?.Gold.ToString()??"");
                    m_View.Mutex.SetTextWithoutNotify(Route?.MutexGroup??"");m_FieldStage=selected?.Id;m_Dirty=false;
                }
                var preview=CrownSettlementMenuRules.Preview(m_Session);
                string modelProblem=null;
                m_View.Model.sprite=null;m_View.Model.enabled=false;m_View.VisualName.text="";
                if(selected!=null)
                {
                    var visual=DataApi.GetData<CrownSettlementVisualCsvData>(selected.VisualId);
                    m_View.VisualName.text=visual==null?BbxCommon.LocApi.GetLocText("CROWN_MENU_MissingVisual",selected.VisualId):LocApi.GetLocText(visual.DisplayName);
                    m_View.Links.text=BbxCommon.LocApi.GetLocText("CROWN_MENU_Links",StageName(selected.PreviousStageId),StageName(selected.NextStageId));
                    m_View.Effects.text=BbxCommon.LocApi.GetLocText("CROWN_MENU_EffectCount",selected.Effects?.Count??0);
                }
                try
                {
                    if(CrownSettlementLayoutCsvData.Find(m_Session.Draft.Id,target.TemplateId)!=null)
                    {
                        var visuals=SimplePool<HashSet<string>>.Alloc();
                        try
                        {
                            if(m_Session.ConstructionPreviewStages.Count>0)
                                foreach(string id in preview.FinalStages)foreach(var route in m_Session.EditingMenu.Routes)
                                {var stage=route.Stages.Find(x=>x.Id==id);if(stage!=null)visuals.Add(stage.VisualId);}
                            else if(selected!=null)visuals.Add(selected.VisualId);
                            m_View.Model.material=null;
                            m_View.Model.sprite=(m_Architecture??=CrownMapPreview.ForSettlement()).RenderBuilding(m_Session.Draft.Id,
                                DataApi.GetData<CrownMapCatalogData>().Template(target.TemplateId),CrownFaction.Empire,CrownPlayerColors.Neutral,false,visuals);
                            m_View.Model.enabled=true;
                        }
                        finally{visuals.CollectToPool();}
                    }
                    else
                    {
                    var model=m_Session.ConstructionPreviewStages.Count>0
                        ?CrownSettlementModels.Selection(target.SettlementTemplateId,m_Session.EditingMenu,preview.FinalStages)
                        :CrownSettlementModels.Require(target.SettlementTemplateId,selected==null?Array.Empty<string>():new[]{selected.VisualId});
                    modelProblem=model.Problem();
                    if(modelProblem==null)
                    {m_View.Model.sprite=ResourceApi.LoadSprite(model.ModelSpriteKey);m_View.Model.enabled=m_View.Model.sprite!=null;}
                    }
                    if(m_Session.ConstructionPreviewStages.Count>0)m_View.VisualName.text=BbxCommon.LocApi.GetLocText("CROWN_MENU_SimulationModel");
                }
                catch(ArgumentException error){modelProblem=error.Message;}
                string problem=m_Problem??modelProblem;
                if(string.IsNullOrEmpty(problem))
                {
                    try
                    {
                        var copy=JsonUtility.FromJson<CrownBuildingDefinition>(JsonUtility.ToJson(target));copy.SettlementMenu=m_Session.EditingMenu;
                        CrownSettlementMenuRules.ValidateMenu(copy,DataApi.GetData<CrownMapCatalogData>());
                    }
                    catch(ArgumentException error){problem=error.Message;}
                }
                m_View.Problem.text=problem??BbxCommon.LocApi.GetLocText("CROWN_MENU_DraftHelp");
                m_View.Problem.color=string.IsNullOrEmpty(problem)?new Color(.17f,.14f,.10f):new Color(.60f,.14f,.08f);
                var final=SimplePool<List<string>>.Alloc();
                try
                {
                    foreach(string id in preview.FinalStages)final.Add(StageName(id));
                    m_View.Simulation.text=BbxCommon.LocApi.GetLocText("CROWN_MENU_Simulation",preview.UsedBuilds,template?.BuildLimit??0,preview.SelectedRoutes,
                        preview.Food,preview.Gold,final.Count==0?BbxCommon.LocApi.GetLocText("CROWN_MENU_None"):string.Join(" / ",final));
                    var descriptions=SimplePool<List<string>>.Alloc();
                    try
                    {
                        foreach(string id in preview.FinalStages)foreach(var route in m_Session.EditingMenu.Routes)
                        {
                            var stage=route.Stages.Find(s=>s.Id==id);if(stage?.Effects==null)continue;
                            int rate=CrownPortRules.Rate(stage);
                            if(rate>0)descriptions.Add(LocApi.GetLocText("CROWN_PORT_RATE",rate));
                            foreach(var effect in stage.Effects)descriptions.Add(CrownSettlementEffectText.Description(effect));
                        }
                        m_View.Simulation.text+="\n"+BbxCommon.LocApi.GetLocText("CROWN_MENU_FinalEffects",descriptions.Count==0?BbxCommon.LocApi.GetLocText("CROWN_MENU_None"):string.Join("\n",descriptions));
                        float height=Mathf.Max(106,m_View.Simulation.GetPreferredValues(m_View.Simulation.rectTransform.rect.width,0).y+12);
                        m_View.Simulation.rectTransform.sizeDelta=new Vector2(630,height);
                        m_View.Simulation.rectTransform.anchoredPosition=new Vector2(0,-height*.5f);
                        m_View.SimulationScroll.content.sizeDelta=new Vector2(0,height);
                    }
                    finally{descriptions.CollectToPool();}
                }
                finally{final.CollectToPool();}
            }
            finally{m_Refreshing=false;}
        }
        private string StageName(string id)
        {
            if(!string.IsNullOrEmpty(id))foreach(var route in m_Session.EditingMenu.Routes)
            {var stage=route?.Stages?.Find(s=>s?.Id==id);if(stage!=null)return stage.DisplayName;}
            return BbxCommon.LocApi.GetLocText("CROWN_MENU_None");
        }
        protected override void OnUiHide()=>Release();
        protected override void OnUiClose()=>Release();
        private void Release()
        {
            var effects=UiApi.GetUiController<CrownSettlementEffectsController>();
            if(effects?.IsShown()==true)effects.Hide();
            if(m_Session!=null && m_Session.EditingSettlementId==m_Target)CrownSettlementMenuRules.Close(m_Session);
            m_Session=null;m_Target=m_FieldStage=m_Problem=null;m_Dirty=false;m_Rows.Clear();
            m_View.Stages.ModifyCount<CrownSettlementStageRowController>(0);m_View.Model.sprite=null;
            m_Architecture?.Dispose();m_Architecture=null;
        }
    }
}
