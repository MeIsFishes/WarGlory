using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownSettlementEffectsController : CrownUiControllerBase<CrownSettlementEffectsView>
    {
        private static readonly string[] FilterModeKeys={"CROWN_EFFECT_FilterMode0","CROWN_EFFECT_FilterMode1","CROWN_EFFECT_FilterMode2","CROWN_EFFECT_FilterMode3","CROWN_EFFECT_FilterMode4"};
        private CrownMapEditorComponent m_Session;
        private ListenableItemListener m_Changed;
        private string m_Target,m_Route,m_Stage,m_FieldEffect,m_Problem,m_Language;
        private bool m_Dirty,m_Refreshing,m_CatalogNotice;
        private int m_FilterMode;
        private Vector2 m_Size;
        private readonly List<UiChoiceOption> m_Choices=new();
        private readonly List<CrownSettlementEffectDefinition> m_Effects=new();
        private readonly List<(string Id,string Name,bool Selected)> m_Filters=new();
        private readonly List<CrownUnitCsvData> m_Units=new();
        private readonly StringBuilder m_Text=new();
        private CrownSettlementEffectDefinition Selected=>m_Session?.EditingEffects?.Find(e=>e?.Id==m_Session.SelectedConstructionEffectId);
        protected override void InitListeners()=>m_Changed=ModelWrapper.CreateVariableDirtyListener<int>(EControllerLifeCycle.Show,_=>Refresh());
        protected override void OnCrownInit()
        {
            m_View.Amount.onValueChanged.AddListener(_=>{if(!m_Refreshing)m_Dirty=true;});
            m_View.Amount.onEndEdit.AddListener(_=>{if(m_View.gameObject.activeInHierarchy)Run(()=>{});});
            m_View.Add.onClick.AddListener(()=>Run(()=>CrownSettlementMenuRules.AddEffect(m_Session)));
            m_View.Copy.onClick.AddListener(()=>Run(()=>CrownSettlementMenuRules.AddEffect(m_Session,Selected.Id)));
            m_View.Delete.onClick.AddListener(()=>Delete(Selected?.Id));
            m_View.Apply.onClick.AddListener(()=>Run(()=>{CrownSettlementMenuRules.ApplyEffects(m_Session);Hide();}));
            m_View.Back.onClick.AddListener(Hide);
            m_View.ResetFilter.onClick.AddListener(()=>Run(()=>Edit(e=>e.Filter=new CrownSettlementUnitFilter())));
        }
        protected override void OnUiOpen()
        {Register(m_View.Kind,0);Register(m_View.Property,1);Register(m_View.Operation,2);Register(m_View.FilterMode,3);}
        private void Register(UiChoiceButton button,int kind)
        {button.Requested=_=>OpenChoice(button,kind);m_View.Popup.Register(button);}
        public void EditEffects(CrownMapEditorComponent session,string route,string stage)
        {
            if(IsShown())Hide();
            CrownSettlementMenuRules.OpenEffects(session,route,stage);
            m_Session=session;m_Target=session.EditingSettlementId;m_Route=route;m_Stage=stage;
            m_FieldEffect=m_Problem=null;m_Dirty=false;m_FilterMode=1;m_Units.Clear();
            foreach(var unit in DataApi.GetEnumerator<CrownUnitCsvData>())m_Units.Add(unit);
            m_Units.Sort((a,b)=>string.CompareOrdinal(a.Id,b.Id));
            m_Changed.RebindTarget(session.Changed);Show();
        }
        protected override void OnCrownShow(){transform.SetAsLastSibling();Layout();Refresh();}
        protected override void OnCrownUpdate(float deltaTime)
        {
            if(m_Size!=((RectTransform)m_View.transform).rect.size)Layout();
            if(m_Language!=LocApi.GetCurrentLanguage())
            {m_View.Popup.Cancel(false);RefreshLocalizedLabels();Refresh();}
        }
        private void Layout()
        {
            m_Size=((RectTransform)m_View.transform).rect.size;
            float scale=Mathf.Max(.1f,Mathf.Min(1,(m_Size.x-40)/980,(m_Size.y-110)/970));
            m_View.Panel.localScale=Vector3.one*scale;m_View.Panel.anchoredPosition=new Vector2(m_Size.x*.5f-490*scale-18,-35);
            m_View.Popup.Cancel(false);
        }
        private bool Valid()=>m_Session?.EditingEffects!=null && m_Session.EditingSettlementId==m_Target &&
            m_Session.EffectsRouteId==m_Route && m_Session.EffectsStageId==m_Stage &&
            m_Session.ConstructionEditingRevision==m_Session.MapRevision && m_Session.EffectsEditingRevision==m_Session.ConstructionBufferRevision;
        private void Run(Action action)
        {
            if(!Valid()){if(IsShown())Hide();return;}
            try{if(!Flush())return;m_Problem=null;action();}
            catch(Exception error){m_Problem=error.Message;}
            finally{if(IsShown())Refresh();}
        }
        private bool Flush()
        {
            if(!m_Dirty || Selected==null)return true;
            if(!double.TryParse(m_View.Amount.text,NumberStyles.Float,CultureInfo.InvariantCulture,out double amount) ||
                double.IsNaN(amount) || double.IsInfinity(amount))
            {m_Problem=BbxCommon.LocApi.GetLocText("CROWN_EFFECT_InvalidNumber");return false;}
            Edit(e=>e.Amount=amount);m_Dirty=false;return true;
        }
        private void Edit(Action<CrownSettlementEffectDefinition> action)=>CrownSettlementMenuRules.EditEffect(m_Session,Selected.Id,action);
        private void Select(string id)=>Run(()=>{CrownSettlementMenuRules.SelectEffect(m_Session,id);m_View.TagScroll.verticalNormalizedPosition=1;});
        private void Delete(string id)
        {
            if(id==null || !Valid())return;
            Run(()=>
            {
                var session=m_Session;string stage=m_Stage;
                UiApi.GetUiController<CrownConfirmationController>().AskConfirmation(BbxCommon.LocApi.GetLocText("CROWN_EFFECT_DeleteConfirm"),()=>
                {
                    if(m_Session==session && m_Stage==stage && IsShown() && Valid())
                        Run(()=>CrownSettlementMenuRules.RemoveEffect(m_Session,id));
                });
            });
        }
        private void OpenChoice(UiChoiceButton button,int kind)=>Run(()=>
        {
            if(Selected==null)return;m_Choices.Clear();int selected=0;
            m_CatalogNotice=kind==1 && Selected.Kind==ECrownSettlementEffectKind.Attribute;
            switch(kind)
            {
                case 0:
                    m_Choices.Add(new UiChoiceOption(BbxCommon.LocApi.GetLocText("CROWN_EFFECT_Resource")));m_Choices.Add(new UiChoiceOption(BbxCommon.LocApi.GetLocText("CROWN_EFFECT_Attribute")));selected=(int)Selected.Kind;break;
                case 1:
                    if(Selected.Kind==ECrownSettlementEffectKind.Resource)
                    {m_Choices.Add(new UiChoiceOption(BbxCommon.LocApi.GetLocText("CROWN_EFFECT_Food")));m_Choices.Add(new UiChoiceOption(BbxCommon.LocApi.GetLocText("CROWN_EFFECT_Gold")));selected=(int)Selected.Resource;}
                    else
                    {
                        foreach(var info in CrownSettlementAttributeInfo.Catalog)
                        {
                            if(info.Attribute==Selected.Attribute)selected=m_Choices.Count;
                            m_Choices.Add(new UiChoiceOption(info.Name){Enabled=info.Available,Reason=info.Available?null:BbxCommon.LocApi.GetLocText("CROWN_EFFECT_Unavailable")});
                        }
                    }
                    break;
                case 2:
                    m_Choices.Add(new UiChoiceOption(BbxCommon.LocApi.GetLocText(Selected.Kind==ECrownSettlementEffectKind.Resource?"CROWN_EFFECT_PerTurn":"CROWN_EFFECT_Flat")));
                    m_Choices.Add(new UiChoiceOption(BbxCommon.LocApi.GetLocText("CROWN_EFFECT_Percent")){Enabled=Selected.Kind==ECrownSettlementEffectKind.Attribute,Reason=Selected.Kind==ECrownSettlementEffectKind.Resource?BbxCommon.LocApi.GetLocText("CROWN_EFFECT_ResourceFlatOnly"):null});
                    selected=(int)Selected.Operation;break;
                case 3:for(int i=0;i<5;i++)m_Choices.Add(new UiChoiceOption(BbxCommon.LocApi.GetLocText(FilterModeKeys[i])));selected=m_FilterMode;break;
            }
            string effectId=Selected.Id;
            m_View.Popup.Open(button,m_Choices,selected,index=>Run(()=>
            {
                if(Selected?.Id!=effectId)return;
                switch(kind)
                {
                    case 0:Edit(e=>{e.Kind=(ECrownSettlementEffectKind)index;if(e.Kind==ECrownSettlementEffectKind.Resource)e.Operation=ECrownSettlementEffectOperation.Flat;});break;
                    case 1:Edit(e=>{if(e.Kind==ECrownSettlementEffectKind.Resource)e.Resource=(ECrownSettlementResource)index;
                        else if(CrownSettlementAttributeInfo.Catalog[index].Attribute.HasValue)e.Attribute=CrownSettlementAttributeInfo.Catalog[index].Attribute.Value;});break;
                    case 2:Edit(e=>e.Operation=(ECrownSettlementEffectOperation)index);break;
                    case 3:m_FilterMode=index;m_View.TagScroll.verticalNormalizedPosition=1;break;
                }
            }));
        });
        private void SetFilter(string id,bool selected)=>Run(()=>
        {
            if(m_FilterMode<3)CrownSettlementMenuRules.SetEffectTag(m_Session,Selected.Id,(ECrownSettlementTagSelection)m_FilterMode,
                (ECrownUnitTag)int.Parse(id,CultureInfo.InvariantCulture),selected);
            else CrownSettlementMenuRules.SetEffectUnit(m_Session,Selected.Id,id,m_FilterMode==4,selected);
        });
        private void Refresh()
        {
            if(m_Refreshing)return;if(!Valid()){if(IsShown())Hide();return;}m_Refreshing=true;
            try
            {
                m_Language=LocApi.GetCurrentLanguage();
                var stage=CrownSettlementMenuRules.Stage(CrownSettlementMenuRules.Route(m_Session.EditingMenu,m_Route),m_Stage);
                m_View.Title.text=BbxCommon.LocApi.GetLocText("CROWN_EFFECT_Title",stage.DisplayName);
                m_View.Model.sprite=null;m_View.Model.enabled=false;
                string modelProblem=null;
                try
                {
                    var target=CrownSettlementMenuRules.EditingTarget(m_Session);
                    var model=CrownSettlementModels.Require(target.SettlementTemplateId,new[]{stage.VisualId});
                    modelProblem=model.Problem();
                    if(modelProblem==null)
                    {m_View.Model.sprite=ResourceApi.LoadSprite(model.ModelSpriteKey);m_View.Model.enabled=m_View.Model.sprite!=null;}
                }
                catch(ArgumentException error){modelProblem=error.Message;}
                m_Effects.Clear();foreach(var e in m_Session.EditingEffects)if(e!=null)m_Effects.Add(e);
                m_View.Effects.ModifyCount<CrownSettlementEffectRowController>(m_Effects.Count);
                m_View.EffectScroll.content.sizeDelta=new Vector2(0,Math.Max(1,m_Effects.Count*112));
                for(int i=0;i<m_Effects.Count;i++)m_View.Effects.GetItem<CrownSettlementEffectRowController>(i).Bind(m_Effects[i],i,m_Effects[i].Id==Selected?.Id,Select,Delete);
                var effect=Selected;bool any=effect!=null;
                m_View.Empty.gameObject.SetActive(m_Effects.Count==0);m_View.Fields.SetActive(any);m_View.Copy.interactable=m_View.Delete.interactable=any;
                if(any)
                {
                    bool resource=effect.Kind==ECrownSettlementEffectKind.Resource;
                    m_View.Kind.Set(BbxCommon.LocApi.GetLocText(resource?"CROWN_EFFECT_Resource":"CROWN_EFFECT_Attribute"),null,Color.clear);
                    m_View.Property.Set(CrownSettlementEffectText.Property(effect),null,Color.clear);
                    m_View.Operation.Set(BbxCommon.LocApi.GetLocText(resource?"CROWN_EFFECT_PerTurn":effect.Operation==ECrownSettlementEffectOperation.Flat?"CROWN_EFFECT_Flat":"CROWN_EFFECT_Percent"),null,Color.clear);
                    m_View.FilterMode.Set(BbxCommon.LocApi.GetLocText(FilterModeKeys[m_FilterMode]),null,Color.clear);
                    if(!m_Dirty || m_FieldEffect!=effect.Id)
                    {m_View.Amount.SetTextWithoutNotify(effect.Amount.ToString("G",CultureInfo.InvariantCulture));m_FieldEffect=effect.Id;m_Dirty=false;}
                    var info=FindInfo(effect.Attribute);
                    m_View.AmountHelp.text=effect.Operation==ECrownSettlementEffectOperation.Percent?BbxCommon.LocApi.GetLocText("CROWN_EFFECT_PercentHelp"):
                        resource?BbxCommon.LocApi.GetLocText("CROWN_EFFECT_ResourceHelp"):BbxCommon.LocApi.GetLocText("CROWN_EFFECT_IntegerHelp",info?.Unit??BbxCommon.LocApi.GetLocText("CROWN_EFFECT_Missing"),info?.Minimum??0,info?.Maximum??int.MaxValue);
                    m_View.Filters.SetActive(!resource);RefreshFilters(effect);RefreshSummary(effect);
                    RefreshDescriptions();
                }
                else{m_View.Tags.ModifyCount<CrownSettlementFilterTagRowController>(0);m_FieldEffect=null;m_Dirty=false;}
                string problem=m_Problem??modelProblem;
                if(string.IsNullOrEmpty(problem))
                {
                    try{CrownSettlementEffectRules.ValidateStage(new CrownSettlementStageDefinition{Name=stage.Name,Effects=m_Session.EditingEffects},
                        bonusKind:m_Session.EditingMenu.BonusKind);}
                    catch(ArgumentException error){problem=error.Message;}catch(OverflowException){problem=BbxCommon.LocApi.GetLocText("CROWN_EFFECT_Overflow");}
                }
                m_View.Problem.text=problem??(m_View.Popup.IsOpen && m_CatalogNotice?LocApi.GetLocText("CROWN_CONSTRUCTION_ProbabilityUnavailable"):BbxCommon.LocApi.GetLocText("CROWN_EFFECT_Help"));
                m_View.Problem.color=string.IsNullOrEmpty(problem)?new Color(.17f,.14f,.10f):new Color(.6f,.14f,.08f);
            }
            finally{m_Refreshing=false;}
        }
        private static CrownSettlementAttributeInfo FindInfo(ECrownAttribute attribute)
        {foreach(var info in CrownSettlementAttributeInfo.Catalog)if(info.Attribute==attribute)return info;return null;}
        private void RefreshFilters(CrownSettlementEffectDefinition effect)
        {
            m_Filters.Clear();var filter=effect.Filter;
            if(effect.Kind==ECrownSettlementEffectKind.Attribute && filter!=null)
            {
                if(m_FilterMode<3)
                {
                    var mask=m_FilterMode==0?filter.AllTags:m_FilterMode==1?filter.AnyTags:filter.ExcludedTags;
                    foreach(ECrownUnitTag tag in Enum.GetValues(typeof(ECrownUnitTag)))if(tag!=0 && ((int)tag&((int)tag-1))==0)
                        m_Filters.Add((((int)tag).ToString(CultureInfo.InvariantCulture),CrownAttributeRules.Tags(tag),(mask&tag)!=0));
                }
                else
                {
                    var ids=m_FilterMode==3?filter.IncludedUnitIds:filter.ExcludedUnitIds;
                    foreach(var unit in m_Units)m_Filters.Add((unit.Id,unit.DisplayName,ids!=null && Array.IndexOf(ids,unit.Id)>=0));
                    if(ids!=null)foreach(string id in ids)
                        if(!string.IsNullOrEmpty(id) && !m_Filters.Exists(row=>row.Id==id))m_Filters.Add((id,BbxCommon.LocApi.GetLocText("CROWN_EFFECT_MissingUnit",id),true));
                }
            }
            m_View.Tags.ModifyCount<CrownSettlementFilterTagRowController>(m_Filters.Count);
            m_View.TagScroll.content.sizeDelta=new Vector2(0,Math.Max(1,m_Filters.Count*48));
            for(int i=0;i<m_Filters.Count;i++){var row=m_Filters[i];m_View.Tags.GetItem<CrownSettlementFilterTagRowController>(i).Bind(row.Id,row.Name,i,row.Selected,m_FilterMode==2 || m_FilterMode==4,SetFilter);}
        }
        private void RefreshSummary(CrownSettlementEffectDefinition effect)
        {
            m_Text.Clear();
            if(effect.Kind==ECrownSettlementEffectKind.Resource)m_Text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EFFECT_IncomeHelp"));
            else
            {
                m_Text.AppendLine(CrownSettlementEffectText.Filter(effect.Filter));m_Text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EFFECT_MatchHeading"));int count=0;
                var kind=m_Session.EditingMenu.BonusKind;
                CrownAttributeSource preview;
                try { preview=CrownSettlementEffectRules.BuildSource(effect,"preview:"+effect.Id,null,kind); }
                catch(ArgumentException error)
                {
                    SetScrollableText(m_View.Summary,m_View.SummaryScroll,BbxCommon.LocApi.GetLocText("CROWN_EFFECT_ProjectionUnavailable",error.Message));
                    return;
                }
                foreach(var unit in m_Units)
                {
                    if(!preview.Applies(unit))continue;count++;
                    string problem=CrownSettlementEffectRules.ApplicabilityProblem(effect.Attribute,unit);
                    m_Text.AppendLine(problem==null?"• "+unit.DisplayName:BbxCommon.LocApi.GetLocText("CROWN_EFFECT_Inapplicable",unit.DisplayName,problem));
                    try
                    {
                        CrownSettlementCombinationRules.VisitEffectPreviews(unit,m_Effects,(faction,technologies,before,after,conflict)=>
                        {
                            string profile=technologies.Count==0?BbxCommon.LocApi.GetLocText("CROWN_EFFECT_BaseProfile"):BbxCommon.LocApi.GetLocText("CROWN_EFFECT_TechnologyProfile",
                                string.Join(" / ",System.Linq.Enumerable.Select(technologies,source=>source.Description)));
                            m_Text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EFFECT_ProfileHeading",CrownFactionCsvData.Get(faction).DisplayName,profile));
                            m_Text.AppendLine(CrownSettlementEffectText.Projection(effect,before,after));
                            m_Text.AppendLine(conflict==null?BbxCommon.LocApi.GetLocText("CROWN_EFFECT_ProjectionLegal"):BbxCommon.LocApi.GetLocText("CROWN_EFFECT_ProjectionConflict",conflict));
                        },kind);
                    }
                    catch(ArgumentException error){m_Text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EFFECT_ProjectionUnavailable",error.Message));}
                    catch(InvalidOperationException error){m_Text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EFFECT_ProjectionUnavailable",error.Message));}
                }
                if(count==0)m_Text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EFFECT_NoMatches"));
                m_Text.AppendLine(BbxCommon.LocApi.GetLocText("CROWN_EFFECT_MatchLogic"));
            }
            string value=m_Text.ToString();m_View.Summary.text=value;
            SetScrollableText(m_View.Summary,m_View.SummaryScroll,value);
        }
        private void RefreshDescriptions()
        {
            m_Text.Clear();
            foreach(var effect in m_Effects)
            {
                if(m_Text.Length>0)m_Text.AppendLine().AppendLine();
                m_Text.Append(CrownSettlementEffectText.Description(effect));
            }
            SetScrollableText(m_View.Description,m_View.DescriptionScroll,m_Text.ToString());
        }
        private static void SetScrollableText(TMPro.TextMeshProUGUI label,UnityEngine.UI.ScrollRect scroll,string value)
        {
            float width=label.rectTransform.sizeDelta.x;
            float height=Math.Max(scroll.viewport.rect.height,label.GetPreferredValues(value,width,0).y+16);
            label.text=value;scroll.content.sizeDelta=new Vector2(0,height);
            label.rectTransform.sizeDelta=new Vector2(width,height);label.rectTransform.anchoredPosition=new Vector2(0,-height*.5f);
        }
        protected override void OnUiHide()=>Release();
        protected override void OnUiClose()=>Release();
        private void Release()
        {
            var session=m_Session;bool owns=session!=null && session.EffectsRouteId==m_Route && session.EffectsStageId==m_Stage;
            m_Session=null;m_Target=m_Route=m_Stage=m_FieldEffect=m_Problem=null;m_Dirty=m_CatalogNotice=false;m_FilterMode=1;
            m_View.Popup.Cancel(false);m_Effects.Clear();m_Filters.Clear();m_Units.Clear();m_Choices.Clear();m_Text.Clear();
            m_View.Effects.ModifyCount<CrownSettlementEffectRowController>(0);m_View.Tags.ModifyCount<CrownSettlementFilterTagRowController>(0);m_View.Model.sprite=null;
            if(owns)CrownSettlementMenuRules.CancelEffects(session);
        }
    }
}
