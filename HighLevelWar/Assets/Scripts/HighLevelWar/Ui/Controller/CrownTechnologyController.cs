using System.Collections.Generic;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownTechnologyController : CrownDropdownControllerBase<CrownTechnologyView>
    {
        private static readonly Unity.Profiling.ProfilerMarker technologyRefreshMarker=new("HighLevelWar.UI.TechnologyRefresh");
        private CrownBattleComponent component;
        private ListenableItemListener changed;
        private RectTransform trigger;
        private const float MaximumPanelHeight=906;
        private float panelHeight=850;
        private readonly Dictionary<string,Vector2> positions=new();
        private string hoveredTechnology;
        private readonly List<CrownTechnologyCsvData> catalog=new();
        public CrownBattleComponent BattleData=>component;
        public static string[] Buildings(CrownFaction faction)=>faction==CrownFaction.Empire?new[]{BbxCommon.LocApi.GetLocText("CROWN_TEXT_0779"),BbxCommon.LocApi.GetLocText("CROWN_TEXT_0780"),BbxCommon.LocApi.GetLocText("CROWN_TEXT_0781"),BbxCommon.LocApi.GetLocText("CROWN_TECH_BUILDING_TRAINING_GROUND")}:
            faction==CrownFaction.Republic?new[]{BbxCommon.LocApi.GetLocText("CROWN_TEXT_0783"),BbxCommon.LocApi.GetLocText("CROWN_TEXT_0784"),BbxCommon.LocApi.GetLocText("CROWN_TECH_BUILDING_BARRACKS"),BbxCommon.LocApi.GetLocText("CROWN_TEXT_0786")}:
            faction==CrownFaction.Northern?new[]{LocApi.GetLocText("CROWN_TECH_BUILDING_NORTHERN_COURT"),LocApi.GetLocText("CROWN_TEXT_0780"),LocApi.GetLocText("CROWN_TECH_BUILDING_BARRACKS")}:
            faction==CrownFaction.Goblin?new[]{LocApi.GetLocText("CROWN_TECH_GOBLIN_ARMORY"),LocApi.GetLocText("CROWN_TECH_GOBLIN_PIT"),LocApi.GetLocText("CROWN_TECH_GOBLIN_SHAMAN_HUT")}:
            faction==CrownFaction.Werewolf?new[]{LocApi.GetLocText("CROWN_TEXT_0780"),LocApi.GetLocText("CROWN_TECH_BUILDING_BARRACKS"),LocApi.GetLocText("CROWN_WOLF_MARKET")}:
            faction==CrownFaction.DesertNomads?new[]{LocApi.GetLocText("CROWN_TEXT_0780"),LocApi.GetLocText("CROWN_TECH_BUILDING_BARRACKS"),LocApi.GetLocText("CROWN_TECH_DNM_OASIS")}:System.Array.Empty<string>();
        public static string TierName(CrownFaction faction,int tier)=>CrownUiText.BaseName(faction,tier);
        public void Open(RectTransform icon,CrownBattleComponent data=null)
        {
            var battle=data??EcsApi.GetSingletonRawComponent<CrownBattleComponent>();var state=battle?.State;
            if(state==null || !CrownTechnologyRules.HasCatalog(state.Armies[CrownObserver.PanelPlayer(state)].Info.Faction))
            {if(IsShown())Hide();return;}
            trigger=icon;Dropdown.Open();if(!IsShown()){component=battle;Show();}
        }
        protected override void InitListeners()=>changed=ModelWrapper.CreateVariableDirtyListener<int>(EControllerLifeCycle.Show,_=>Refresh());
        protected override void OnDropdownShow()
        {
            transform.SetAsLastSibling();component??=EcsApi.GetSingletonRawComponent<CrownBattleComponent>();
            changed.RebindTarget(component?.Changed);if(component!=null){component.UiBlockers++;component.NonPausingUiBlockers++;}
            m_View.Technologies.ClearItems();catalog.Clear();
            var s=component?.State;if(s==null){Hide();return;}
            var faction=s.Armies[CrownObserver.PanelPlayer(s)].Info.Faction;
            var buildings=Buildings(faction);catalog.AddRange(CrownTechnologyRules.Catalog(faction));
            if(buildings.Length>m_View.BuildingLabels.Length || catalog.Count==0){Hide();return;}
            CrownTechnologyRules.ValidateCatalog();
            positions.Clear();m_View.Connections.ClearItems();
            // Keep first/last rows clear of the viewport's soft clipping bands.
            float[] tops=new float[buildings.Length+1];tops[0]=118;
            for(int row=0;row<buildings.Length;row++)
            {
                var remaining=catalog.FindAll(d=>d.Building(faction)==buildings[row]);
                float cursor=tops[row]+20;
                for(int start=0;start<remaining.Count;)
                {
                    var seed=remaining[start];bool related=seed.Prerequisites.Length>0;
                    foreach(var other in remaining)if(System.Array.IndexOf(other.Prerequisites,seed.Id)>=0)related=true;
                    if(!related){start++;continue;}
                    var group=new List<CrownTechnologyCsvData>{seed};remaining.RemoveAt(start);
                    for(int g=0;g<group.Count;g++)
                        for(int n=remaining.Count-1;n>=0;n--)
                            if(System.Array.IndexOf(group[g].Prerequisites,remaining[n].Id)>=0 || System.Array.IndexOf(remaining[n].Prerequisites,group[g].Id)>=0)
                            {group.Add(remaining[n]);remaining.RemoveAt(n);}
                    int height=0;
                    for(int tier=1;tier<=3;tier++)
                    {
                        int count=0;
                        foreach(var data in catalog)if(data.Tier==tier && group.Contains(data))
                            positions[data.Id]=new Vector2(-335+(tier-1)*400,-cursor-52-count++*104);
                        height=Mathf.Max(height,count);
                    }
                    cursor+=height*104;
                }
                int looseRows=0;
                for(int tier=1;tier<=3;tier++)
                {
                    int count=remaining.FindAll(d=>d.Tier==tier).Count,index=0;
                    foreach(var data in remaining)
                    {
                        if(data.Tier!=tier)continue;
                        int inLine=Mathf.Min(3,count-index/3*3);
                        positions[data.Id]=new Vector2(-335+(tier-1)*400+(index%3-(inLine-1)*.5f)*124,-cursor-52-index/3*104);index++;
                    }
                    looseRows=Mathf.Max(looseRows,Mathf.CeilToInt(count/3f));
                }
                tops[row+1]=Mathf.Max(tops[row]+(row<2?236:180),cursor+looseRows*104+20);
            }
            // Outer frame and inset viewport together reserve 48 units outside Content.
            float contentHeight=tops[buildings.Length]+44;panelHeight=Mathf.Min(MaximumPanelHeight,contentHeight+48);
            m_View.Panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,panelHeight);
            m_View.SlideClip.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,panelHeight);
            m_View.Content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,contentHeight);
            var cards=(RectTransform)m_View.Technologies.transform;var links=(RectTransform)m_View.Connections.transform;
            cards.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,contentHeight);links.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,contentHeight);
            cards.anchoredPosition=links.anchoredPosition=new Vector2(0,-contentHeight*.5f);
            m_View.Scroll.StopMovement();m_View.Scroll.verticalNormalizedPosition=1;
            for(int i=0;i<3;i++)
            {
                var mask=m_View.TierPanels[i].rectTransform;mask.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,contentHeight);
                mask.anchoredPosition=new Vector2(mask.anchoredPosition.x,-contentHeight*.5f);
                var column=m_View.ColumnLines[i];column.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,contentHeight-106);
                column.anchoredPosition=new Vector2(column.anchoredPosition.x,-contentHeight*.5f-53);
                bool showLine=i+1<buildings.Length;
                m_View.RowLines[i].gameObject.SetActive(showLine);
                if(showLine)m_View.RowLines[i].anchoredPosition=new Vector2(0,-tops[i+1]);
            }
            for(int row=0;row<m_View.BuildingLabels.Length;row++)
            {
                bool showLabel=row<buildings.Length;
                m_View.BuildingLabels[row].gameObject.SetActive(showLabel);
                if(!showLabel)continue;
                m_View.BuildingLabels[row].text=buildings[row];var label=m_View.BuildingLabels[row].rectTransform;
                label.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,tops[row+1]-tops[row]);
                label.anchoredPosition=new Vector2(label.anchoredPosition.x,-(tops[row]+tops[row+1])*.5f);
            }
            foreach(var data in catalog)
            {
                var card=m_View.Technologies.AddItem<CrownTechnologyCardController>();card.Bind(data,Select,HoverTechnology);card.SetPosition(positions[data.Id]);
                foreach(var parent in data.Prerequisites)
                    m_View.Connections.AddItem<CrownTechnologyConnectionController>().Bind(positions[parent],positions[data.Id]);
            }
            Refresh();Layout();
        }
        private void HoverTechnology(string id,bool entered)
        {
            if(!entered && hoveredTechnology!=id)return;
            string next=entered?id:null;
            if(hoveredTechnology==next)return;
            hoveredTechnology=next;
            Refresh();
        }
        private void RefreshResourcePreview()
        {
            var s=component?.State;if(s==null)return;
            var d=hoveredTechnology==null?null:DataApi.GetData<CrownTechnologyCsvData>(hoveredTechnology);
            if(d==null || d.Placeholder || component.Commands.Count>0 || component.PresentationBlocked || !CrownObserver.CanOrderFromPanel(s) || s.Phase!=CrownPhase.Ready ||
                CrownTechnologyRules.Locked(s.Armies[s.CurrentPlayer],d) || !CrownTechnologyRules.PrerequisitesMet(s.Armies[s.CurrentPlayer],d) || CrownTechnologyRules.Completed(s.Armies[s.CurrentPlayer],d.Id) || s.Armies[s.CurrentPlayer].Progression.Research.TechnologyId==d.Id)
            {if(ReferenceEquals(component.ViewedResourceChange.Value.Source,this))component.ViewedResourceChange.SetValue(default);return;}
            component.ViewedResourceChange.SetValue(new CrownResourceChange{Source=this,Player=s.CurrentPlayer,Revision=s.Revision,Food=d.Food,Gold=d.Gold});
        }
        private void Select(string id)
        {
            var s=component?.State;if(s==null || !CrownObserver.CanOrderFromPanel(s) || component.Commands.Count>0 || s.Phase!=CrownPhase.Ready)return;
            var home=CrownTechnologyRules.Headquarters(s,s.CurrentPlayer);if(home==null)return;
            bool cancel=s.Armies[s.CurrentPlayer].Progression.Research.TechnologyId==id;
            if(!cancel && CrownTechnologyRules.Problems(s,s.CurrentPlayer,DataApi.GetData<CrownTechnologyCsvData>(id),out bool resourcesMissing).Count>0)
            {
                if(resourcesMissing && CrownObserver.CanControl(s))UiApi.GetUiController<CrownBoardController>()?.ShowResourceShortage();
                return;
            }
            component.Commands.Enqueue(new CrownAction{Kind=cancel?CrownActionKind.CancelOrder:CrownActionKind.Research,
                Player=s.CurrentPlayer,Revision=s.Revision,Building=home.Id,TechnologyId=id});
            RefreshResourcePreview();
        }
        private void Refresh()
        {
            using var profile=technologyRefreshMarker.Auto();
            var s=component?.State;
            if(s==null || CrownObserver.IsSpectating(s) || s.Winner!=-2){Hide();return;}
            int player=CrownObserver.PanelPlayer(s);
            var faction=s.Armies[player].Info.Faction;var home=CrownTechnologyRules.Headquarters(s,player);
            if(!CrownTechnologyRules.HasCatalog(faction)){Hide();return;}
            for(int i=0;i<3;i++)
            {
                bool locked=home==null || home.Tier<i+1;
                m_View.TierLabels[i].text=TierName(faction,i+1);
                m_View.TierPanels[i].color=locked?new Color(0,0,0,.78f):Color.clear;
                m_View.TierHeaders[i].color=new Color(.035f,.105f,.19f);
                m_View.TierLabels[i].color=CrownUiColors.Text;
            }
            for(int i=0;i<m_View.Technologies.ItemWrapper.Count;i++)m_View.Technologies.GetItem<CrownTechnologyCardController>(i).Refresh(s,hoveredTechnology);
            RefreshResourcePreview();
        }
        private void Layout()
        {
            var board=UiApi.GetUiController<CrownBoardController>();
            LayoutDropdown(Dropdown,m_View.Panel,board?.ResourceBar,m_View.SlideClip,
                above:board?.UnitInfoVisibleTop,bottomInset:board?.PanelFrameInset(m_View.Panel)??0,maxHeight:panelHeight);
            bool scroll=m_View.Content.rect.height>m_View.Scroll.viewport.rect.height;
            m_View.Scroll.vertical=scroll;
            if(m_View.Scroll.verticalScrollbar.gameObject.activeSelf!=scroll)
                m_View.Scroll.verticalScrollbar.gameObject.SetActive(scroll);
        }
        public bool ContainsPointer()
        {
            var canvas=transform.GetComponentInParent<Canvas>();var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            return IsShown() && (RectTransformUtility.RectangleContainsScreenPoint(m_View.SlideClip,Input.mousePosition,camera) &&
                RectTransformUtility.RectangleContainsScreenPoint(m_View.Panel,Input.mousePosition,camera) ||
                UiApi.GetUiController<CrownAttributeTooltipController>()?.ContainsPointerFor(m_View.Panel)==true);
        }
        protected override void OnCrownUpdate(float deltaTime)
        {
            if(!IsShown() || component==null)return;
            var canvas=transform.GetComponentInParent<Canvas>();var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            bool inside=ContainsPointer() || trigger!=null && RectTransformUtility.RectangleContainsScreenPoint(trigger,Input.mousePosition,camera);
            if(component.UiBlockers>component.NonPausingUiBlockers || CrownPreferences.Pressed(CrownHotkey.Cancel))Dismiss();
            Dropdown.TrackHover(deltaTime,inside);
            if(Dropdown.Update(deltaTime))Hide();else Layout();
        }
        protected override void OnDropdownHide()
        {
            hoveredTechnology=null;if(component!=null && ReferenceEquals(component.ViewedResourceChange.Value.Source,this))component.ViewedResourceChange.SetValue(default);
            m_View.Technologies.ClearItems();m_View.Connections.ClearItems();catalog.Clear();positions.Clear();trigger=null;
            if(component!=null){component.UiBlockers=System.Math.Max(0,component.UiBlockers-1);component.NonPausingUiBlockers=System.Math.Max(0,component.NonPausingUiBlockers-1);}component=null;
        }
    }
}
