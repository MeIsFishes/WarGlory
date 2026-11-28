using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownHeroPreviewController : CrownUiControllerBase<CrownHeroPreviewView>
    {
        private CrownBattleComponent m_Battle;
        private ListenableItemListener m_Changed;
        private RectTransform m_Menu;
        private string m_UnitId;
        private int m_Player,m_Turn;
        protected override void InitListeners()=>m_Changed=ModelWrapper.CreateVariableDirtyListener<int>(EControllerLifeCycle.Show,_=>Refresh());
        public void Open(RectTransform menu,string unitId,int player)
        {
            var battle=EcsApi.GetSingletonRawComponent<CrownBattleComponent>();
            if(battle?.State==null || player!=CrownObserver.Player(battle.State) || !CrownObserver.IsLocal(battle.State,player))return;
            m_Menu=menu;m_UnitId=unitId;
            m_Player=player;m_Turn=battle.State.CurrentPlayer;
            if(IsShown())Refresh();else Show();
            m_View.AbilityTooltip.gameObject.SetActive(false);
            m_View.OptionScroll.horizontalNormalizedPosition=0;
            m_View.CurrentAbilityScroll.verticalNormalizedPosition=1;
        }
        protected override void OnCrownShow()
        {
            m_Battle=EcsApi.GetSingletonRawComponent<CrownBattleComponent>();
            m_Changed.RebindTarget(m_Battle?.Changed);transform.SetAsLastSibling();Refresh();
        }
        protected override void OnTypographyChanged(){if(m_Battle!=null)Refresh();}
        private void Refresh()
        {
            var state=m_Battle?.State;var hero=CrownHeroRules.Definition(m_UnitId);
            if(state==null || hero==null || state.CurrentPlayer!=m_Turn || CrownObserver.Player(state)!=m_Player){Hide();return;}
            var stats=CrownAttributeRules.ForPlayer(state,m_Player,m_UnitId);
            m_View.Title.text=hero.DisplayName;
            m_View.Metadata.text=LocApi.GetLocText("CROWN_HERO_PREVIEW_FACTION",CrownFactionCsvData.Get(hero.Faction).DisplayName);
            m_View.Portrait.sprite=ResourceApi.LoadSprite(hero.PortraitKey);
            m_View.Tags.text=CrownAttributeRules.Tags(stats);
            m_View.Cost.text=LocApi.GetLocText("CROWN_HERO_PREVIEW_COST",stats.Gold,CrownEconomyRules.SupplyText(stats.Supply));
            m_View.Points.text=LocApi.GetLocText("CROWN_HERO_PREVIEW_POINTS");
            m_View.AttributeValues[0].text=stats.Hp+" / "+stats.Hp;
            m_View.AttributeValues[1].text=stats.Shield.ToString();
            m_View.AttributeValues[2].text=stats.DamageMin+"~"+stats.DamageMax;
            m_View.AttributeValues[3].text=stats.Armor.ToString();
            m_View.AttributeValues[4].text=stats.Move.ToString();
            m_View.AttributeValues[5].text=CrownUiText.Range(stats);
            m_View.AttributeValues[6].text=stats.Vision.ToString();
            m_View.AttributeValues[7].text=stats.Strikes.ToString();
            m_View.AttributeLabels[7].gameObject.SetActive(stats.Strikes!=1);
            m_View.AttributeValues[7].gameObject.SetActive(stats.Strikes!=1);
            m_View.AttributeIcons[7].gameObject.SetActive(stats.Strikes!=1);
            var home=CrownTechnologyRules.Headquarters(state,m_Player);
            var problems=CrownEconomyRules.RecruitProblems(state,home,stats,choosePlacement:true);
            bool readOnly=!CrownObserver.CanControl(state) || state.Phase!=CrownPhase.Ready;
            m_View.Status.text=readOnly?LocApi.GetLocText("CROWN_HERO_READ_ONLY"):problems.Count==0?string.Empty:string.Join("\n",problems);
            m_View.CurrentAbility.text=LocApi.GetLocText("CROWN_HERO_CURRENT_ABILITIES")+"\n"+CrownUiText.UnitAbility(stats);
            float abilityWidth=m_View.CurrentAbilityScroll.viewport.rect.width;
            float abilityHeight=Mathf.Max(48,m_View.CurrentAbility.GetPreferredValues(m_View.CurrentAbility.text,abilityWidth,0).y+8);
            m_View.CurrentAbility.rectTransform.sizeDelta=new Vector2(abilityWidth,abilityHeight);
            if(m_View.Options.ItemWrapper.Count!=hero.UpgradeIds.Length)
                m_View.Options.ModifyCount<CrownHeroUpgradeCardController>(hero.UpgradeIds.Length);
            var size=CrownHeroUpgradeLayout.Size(hero.UpgradeIds);
            m_View.OptionScroll.content.sizeDelta=new Vector2(Mathf.Max(m_View.OptionScroll.viewport.rect.width,size.x*108),size.y*140);
            m_View.OptionScroll.vertical=size.y>1;
            if(size.y>1)m_View.OptionScroll.verticalNormalizedPosition=1;
            for(int i=0;i<hero.UpgradeIds.Length;i++)
            {
                var cell=CrownHeroUpgradeLayout.Cell(hero.UpgradeIds,i);
                m_View.Options.GetItem<CrownHeroUpgradeCardController>(i).Bind(DataApi.GetData<CrownHeroUpgradeCsvData>(hero.UpgradeIds[i]),cell.x,ShowAbility,()=>CancelAbility(),cell.y,size.y);
            }
            Position();
        }
        private void ShowAbility(CrownHeroUpgradeCsvData option,RectTransform anchor)
        {
            if(option==null)return;
            m_View.AbilityTitle.text=option.DisplayName;
            var text=option.Description;
            if(option.PrerequisiteIds.Length>0)
            {
                var names=new string[option.PrerequisiteIds.Length];
                for(int i=0;i<names.Length;i++)names[i]=DataApi.GetData<CrownHeroUpgradeCsvData>(option.PrerequisiteIds[i]).DisplayName;
                text+="\n"+LocApi.GetLocText("CROWN_HERO_PREREQUISITES",string.Join(" / ",names));
            }
            m_View.AbilityDescription.text=text;
            float width=m_View.AbilityScroll.viewport.rect.width;
            float height=Mathf.Max(180,m_View.AbilityDescription.GetPreferredValues(text,width,0).y+16);
            m_View.AbilityDescription.rectTransform.sizeDelta=m_View.AbilityScroll.content.sizeDelta=new Vector2(width,height);
            m_View.AbilityTooltip.gameObject.SetActive(true);m_View.AbilityScroll.verticalNormalizedPosition=1;Position();
        }
        public bool CancelAbility()
        {if(!IsShown() || !m_View.AbilityTooltip.gameObject.activeSelf)return false;m_View.AbilityTooltip.gameObject.SetActive(false);return true;}
        public bool ContainsPointer(Camera camera)
        {
            if(!IsShown())return false;
            var screenPoint=UiApi.PointerScreenPosition;
            return RectTransformUtility.RectangleContainsScreenPoint(m_View.Panel,screenPoint,camera) ||
                m_View.AbilityTooltip.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(m_View.AbilityTooltip,screenPoint,camera);
        }
        public RectTransform Panel=>m_View.Panel;
        internal RectTransform VisiblePanelFor(RectTransform menu)=>IsShown() && menu!=null && m_Menu==menu?m_View.Panel:null;
        public RectTransform ActiveAbilityTooltip=>IsShown() && m_View.AbilityTooltip.gameObject.activeSelf?m_View.AbilityTooltip:null;
        private void Position()
        {
            if(m_Menu==null)return;
            var parent=(RectTransform)m_View.Panel.parent;var bounds=parent.rect;float scale=m_Menu.lossyScale.x/parent.lossyScale.x;
            const float gap=CrownBoardController.BattleMessageDropdownGap;
            const float bottomSpace=CrownBoardController.BattleMessageBottomSpace;
            var board=UiApi.GetUiController<CrownBoardController>();
            var anchor=board?.BattleTooltipAnchor(m_Menu,parent);
            float width=anchor.HasValue?bounds.xMax-anchor.Value.x-gap:bounds.width-32;
            float top=anchor?.y ?? bounds.yMax-gap;
            scale=Mathf.Min(scale,Mathf.Min(width/m_View.Panel.rect.width,(top-bounds.yMin-bottomSpace)/m_View.Panel.rect.height));
            m_View.Panel.localScale=Vector3.one*scale;
            var point=parent.InverseTransformPoint(m_Menu.TransformPoint(new Vector3(m_Menu.rect.xMax,m_Menu.rect.yMax,0)));
            float halfWidth=m_View.Panel.rect.width*.5f*scale,halfHeight=m_View.Panel.rect.height*.5f*scale;
            float x=point.x+12*scale+halfWidth;
            if(x+halfWidth>bounds.xMax-12)x=point.x-m_Menu.rect.width*scale-12*scale-halfWidth;
            m_View.Panel.anchoredPosition=anchor.HasValue?anchor.Value+new Vector2(halfWidth,-halfHeight)-board.PanelTopLeftInset(m_View.Panel)*scale:
                new Vector2(Mathf.Clamp(x,bounds.xMin+gap+halfWidth,bounds.xMax-gap-halfWidth),
                    Mathf.Clamp(point.y-halfHeight,bounds.yMin+bottomSpace+halfHeight,bounds.yMax-gap-halfHeight));
            var tooltip=m_View.AbilityTooltip;
            tooltip.localScale=Vector3.one*scale;float tw=210*scale,th=160*scale;
            x=m_View.Panel.anchoredPosition.x+halfWidth+12*scale+tw;
            if(x+tw>bounds.xMax-12)x=m_View.Panel.anchoredPosition.x-halfWidth-12*scale-tw;
            float rightInset=Mathf.Max(tw,CrownBattleMessageView.CardWidth-tw);
            tooltip.anchoredPosition=new Vector2(Mathf.Clamp(x,bounds.xMin+gap+tw,bounds.xMax-gap-rightInset),
                anchor.HasValue?top-th-board.PanelTopLeftInset(tooltip).y*scale:
                    Mathf.Clamp(m_View.Panel.anchoredPosition.y-halfHeight+th,bounds.yMin+bottomSpace+th,bounds.yMax-gap-th));
        }
        protected override void OnCrownUpdate(float deltaTime){if(m_Menu==null || !m_Menu.gameObject.activeInHierarchy || m_Battle?.State==null || m_Battle.State.CurrentPlayer!=m_Turn || CrownObserver.Player(m_Battle.State)!=m_Player){Hide();return;}Position();}
        protected override void OnUiHide(){m_View.Options.ClearItems();m_View.AbilityTooltip.gameObject.SetActive(false);m_Battle=null;m_Menu=null;m_UnitId=null;}
    }
}

