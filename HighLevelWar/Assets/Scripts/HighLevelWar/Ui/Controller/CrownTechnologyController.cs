using System.Collections.Generic;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownTechnologyController : CrownUiControllerBase<CrownTechnologyView>
    {
        private CrownBattleComponent component;
        private ListenableItemListener changed;
        private RectTransform trigger,toolbar;
        private float slide,outsideTime;
        private float panelHeight=850;
        private bool closing,dismissing;
        private string hoveredTechnology;
        public void Dismiss(){if(IsShown()){dismissing=true;closing=true;}}
        private readonly List<CrownTechnologyCsvData> catalog=new();
        public CrownBattleComponent BattleData=>component;
        public RectTransform Panel=>m_View.Panel;
        public float PanelScale=>m_View.SlideClip.localScale.x;
        public static string[] Buildings(CrownFaction faction)=>faction==CrownFaction.Empire?new[]{BbxCommon.LocApi.GetLocText("CROWN_TEXT_0779"),BbxCommon.LocApi.GetLocText("CROWN_TEXT_0780"),BbxCommon.LocApi.GetLocText("CROWN_TEXT_0781"),BbxCommon.LocApi.GetLocText("CROWN_TECH_BUILDING_TRAINING_GROUND")}:
            faction==CrownFaction.Republic?new[]{BbxCommon.LocApi.GetLocText("CROWN_TEXT_0783"),BbxCommon.LocApi.GetLocText("CROWN_TEXT_0784"),BbxCommon.LocApi.GetLocText("CROWN_TECH_BUILDING_BARRACKS"),BbxCommon.LocApi.GetLocText("CROWN_TEXT_0786")}:System.Array.Empty<string>();
        public static string TierName(CrownFaction faction,int tier)=>CrownUiText.BaseName(faction,tier);
        public void Open(RectTransform icon,RectTransform bar,CrownBattleComponent data=null)
        {
            var battle=data??EcsApi.GetSingletonRawComponent<CrownBattleComponent>();var state=battle?.State;
            if(state==null || !CrownTechnologyRules.HasCatalog(state.Armies[state.CurrentPlayer].Info.Faction))
            {if(IsShown())Hide();return;}
            trigger=icon;toolbar=bar;outsideTime=0;closing=false;dismissing=false;if(!IsShown()){component=battle;Show();}
        }
        protected override void InitListeners()=>changed=ModelWrapper.CreateVariableDirtyListener<int>(EControllerLifeCycle.Show,_=>Refresh());
        protected override void OnCrownShow()
        {
            transform.SetAsLastSibling();component??=EcsApi.GetSingletonRawComponent<CrownBattleComponent>();
            changed.RebindTarget(component?.Changed);if(component!=null){component.UiBlockers++;component.NonPausingUiBlockers++;}
            m_View.Technologies.ClearItems();catalog.Clear();slide=0;outsideTime=0;closing=false;dismissing=false;
            var s=component?.State;if(s==null){Hide();return;}
            var buildings=Buildings(s.Armies[s.CurrentPlayer].Info.Faction);catalog.AddRange(CrownTechnologyRules.Catalog(s.Armies[s.CurrentPlayer].Info.Faction));
            if(buildings.Length!=m_View.BuildingLabels.Length || catalog.Count==0){Hide();return;}
            float[] tops=new float[5];tops[0]=94;
            for(int row=0;row<4;row++)
            {
                int maximum=0;
                for(int tier=1;tier<=3;tier++)
                {int count=0;foreach(var d in catalog)if(d.Building==buildings[row] && d.Tier==tier)count++;maximum=Mathf.Max(maximum,count);}
                tops[row+1]=tops[row]+Mathf.Max(row<2?212:156,Mathf.CeilToInt(maximum/3f)*104+4);
            }
            panelHeight=tops[4]+20;
            m_View.Panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,panelHeight);
            m_View.SlideClip.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,panelHeight);
            m_View.Paper.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,panelHeight-24);
            ((RectTransform)m_View.Technologies.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,panelHeight);
            for(int i=0;i<3;i++)
            {
                m_View.TierPanels[i].rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,panelHeight-24);
                var header=m_View.TierHeaders[i].rectTransform;header.anchoredPosition=new Vector2(header.anchoredPosition.x,panelHeight*.5f-53);
                var label=m_View.TierLabels[i].rectTransform;label.anchoredPosition=new Vector2(label.anchoredPosition.x,panelHeight*.5f-53);
                var column=m_View.ColumnLines[i];column.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,panelHeight-106);
                m_View.RowLines[i].anchoredPosition=new Vector2(0,panelHeight*.5f-tops[i+1]);
            }
            for(int row=0;row<4;row++)
            {
                m_View.BuildingLabels[row].text=buildings[row];
                var label=m_View.BuildingLabels[row].rectTransform;
                label.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,tops[row+1]-tops[row]);
                label.anchoredPosition=new Vector2(label.anchoredPosition.x,panelHeight*.5f-(tops[row]+tops[row+1])*.5f);
                for(int tier=1;tier<=3;tier++)
                {
                    int count=0;foreach(var d in catalog)if(d.Building==buildings[row] && d.Tier==tier)count++;
                    int index=0,lines=Mathf.CeilToInt(count/3f);
                    foreach(var d in catalog)
                    {
                        if(d.Building!=buildings[row] || d.Tier!=tier)continue;
                        int inLine=Mathf.Min(3,count-index/3*3);
                        float x=-335+(tier-1)*400+(index%3-(inLine-1)*.5f)*124;
                        float y=-(tops[row]+tops[row+1])*.5f-(index/3-(lines-1)*.5f)*104;
                        var card=m_View.Technologies.AddItem<CrownTechnologyCardController>();card.Bind(d,Select,HoverTechnology);card.SetPosition(new Vector2(x,y));index++;
                    }
                }
            }
            Refresh();Layout();
        }
        private void HoverTechnology(string id,bool entered)
        {
            if(entered)hoveredTechnology=id;else if(hoveredTechnology==id)hoveredTechnology=null;
            RefreshResourcePreview();
        }
        private void RefreshResourcePreview()
        {
            var s=component?.State;if(s==null)return;
            var d=hoveredTechnology==null?null:DataApi.GetData<CrownTechnologyCsvData>(hoveredTechnology);
            if(d==null || d.Placeholder || component.Commands.Count>0 || component.PresentationBlocked || !CrownObserver.CanControl(s) || s.Phase!=CrownPhase.Ready ||
                CrownTechnologyRules.Completed(s.Armies[s.CurrentPlayer],d.Id) || s.Armies[s.CurrentPlayer].Progression.Research.TechnologyId==d.Id)
            {if(ReferenceEquals(component.ViewedResourceChange.Value.Source,this))component.ViewedResourceChange.SetValue(default);return;}
            component.ViewedResourceChange.SetValue(new CrownResourceChange{Source=this,Player=s.CurrentPlayer,Revision=s.Revision,Food=d.Food,Gold=d.Gold});
        }
        private void Select(string id)
        {
            var s=component?.State;if(s==null || component.Commands.Count>0 || s.Phase!=CrownPhase.Ready)return;
            var home=CrownTechnologyRules.Headquarters(s,s.CurrentPlayer);if(home==null)return;
            bool cancel=s.Armies[s.CurrentPlayer].Progression.Research.TechnologyId==id;
            if(!cancel && CrownTechnologyRules.Problems(s,s.CurrentPlayer,DataApi.GetData<CrownTechnologyCsvData>(id)).Count>0)return;
            component.Commands.Enqueue(new CrownAction{Kind=cancel?CrownActionKind.CancelOrder:CrownActionKind.Research,
                Player=s.CurrentPlayer,Revision=s.Revision,Building=home.Id,TechnologyId=id});
            RefreshResourcePreview();
        }
        private void Refresh()
        {
            var s=component?.State;
            if(s==null || !CrownObserver.CanControl(s) || s.Winner!=-2){Hide();return;}
            var faction=s.Armies[s.CurrentPlayer].Info.Faction;var home=CrownTechnologyRules.Headquarters(s,s.CurrentPlayer);
            if(!CrownTechnologyRules.HasCatalog(faction)){Hide();return;}
            for(int i=0;i<3;i++)
            {
                bool locked=home==null || home.Tier<i+1;
                m_View.TierLabels[i].text=TierName(faction,i+1);
                m_View.TierPanels[i].color=locked?new Color(0,0,0,.78f):Color.clear;
                m_View.TierHeaders[i].color=new Color(.035f,.105f,.19f);
                m_View.TierLabels[i].color=CrownUiColors.Text;
            }
            string researching=s.Armies[s.CurrentPlayer].Progression.Research.TechnologyId;
            for(int i=0;i<m_View.Technologies.ItemWrapper.Count;i++)m_View.Technologies.GetItem<CrownTechnologyCardController>(i).Refresh(s,researching);
            RefreshResourcePreview();
        }
        private void Layout()
        {
            var canvas=(RectTransform)transform.GetComponentInParent<Canvas>().transform;
            // Overlap the shared frame sprite's transparent rim so the visible borders touch.
            float top=toolbar==null?60:canvas.rect.yMax-canvas.InverseTransformPoint(toolbar.TransformPoint(new Vector3(0,toolbar.rect.yMin,0))).y-12;
            float scale=Mathf.Min(1,(canvas.rect.width-36)/1862f,(canvas.rect.height-top-16)/panelHeight);
            m_View.SlideClip.localScale=Vector3.one*Mathf.Max(.1f,scale);m_View.SlideClip.anchoredPosition=new Vector2(12,-top);
            m_View.Panel.anchoredPosition=new Vector2(695,-panelHeight*.5f+(1-Mathf.SmoothStep(0,1,slide))*panelHeight);
        }
        public bool ContainsPointer()
        {
            var canvas=transform.GetComponentInParent<Canvas>();var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            return IsShown() && RectTransformUtility.RectangleContainsScreenPoint(m_View.SlideClip,Input.mousePosition,camera) && RectTransformUtility.RectangleContainsScreenPoint(m_View.Panel,Input.mousePosition,camera);
        }
        protected override void OnCrownUpdate(float deltaTime)
        {
            if(!IsShown() || component==null)return;
            
            var canvas=transform.GetComponentInParent<Canvas>();var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            bool inside=ContainsPointer() || trigger!=null && RectTransformUtility.RectangleContainsScreenPoint(trigger,Input.mousePosition,camera) ||
                UiApi.GetUiController<CrownTechnologyTooltipController>().ContainsPointer();
            outsideTime=inside?0:outsideTime+deltaTime;
            if(inside && !dismissing)closing=false;
            if(component.UiBlockers>component.NonPausingUiBlockers || Input.GetKeyDown(KeyCode.Escape))dismissing=true;
            if(outsideTime>.3f || dismissing)closing=true;
            slide=Mathf.MoveTowards(slide,closing?0:1,deltaTime/.18f);Layout();
            if(closing && slide<=0)Hide();
        }
        protected override void OnUiHide()
        {
            hoveredTechnology=null;if(component!=null && ReferenceEquals(component.ViewedResourceChange.Value.Source,this))component.ViewedResourceChange.SetValue(default);
            UiApi.GetUiController<CrownTechnologyTooltipController>().Hide();m_View.Technologies.ClearItems();catalog.Clear();trigger=toolbar=null;
            if(component!=null){component.UiBlockers=System.Math.Max(0,component.UiBlockers-1);component.NonPausingUiBlockers=System.Math.Max(0,component.NonPausingUiBlockers-1);}component=null;
        }
    }
}
