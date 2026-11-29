using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;

namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private readonly CrownDropdownController toolDropdown=new();
        private readonly CrownDropdownController headquartersDropdown=new();
        private bool villageFromToolbar;
        private string headquartersUpgradeProblem;
        private Vector2 toolDropdownPosition;
        protected override CrownDropdownController ActiveDropdown=>villageFromToolbar?headquartersDropdown:Dropdown;

        private void PositionHeadquartersDropdown()
        {
            var panel=m_View.HeadquartersMenu;
            var bounds=((RectTransform)panel.parent).rect;
            float scale=Mathf.Clamp(Mathf.Min((bounds.width-24)/panel.rect.width,(bounds.height-108)/panel.rect.height),.1f,1);
            LayoutDropdown(headquartersDropdown,panel,ResourceBar,scale:scale);
        }

        private void RefreshHeadquartersOptions(CrownBattleState state,CrownBuildingState home,bool manageable,bool queued)
        {
            var family=CrownHeadquartersCsvData.Get(state.Armies[home.Owner].Info.Faction);
            for(int i=0;i<family.LevelCount;i++)
            {
                var tier=family.GetLevel(i+1);
                bool current=tier.Tier==home.Tier;
                Color border=current?new Color(.56f,.38f,.15f):new Color(.59f,.47f,.29f,.37f);
                for(int side=0;side<4;side++)m_View.HeadquartersTierBorders[i*4+side].color=border;
                m_View.HeadquartersTierCards[i].color=current?new Color(.83f,.64f,.34f,.30f):new Color(1,.96f,.85f,.14f);
                m_View.HeadquartersTierChecks[i].SetActive(tier.Tier<=home.Tier);
                m_View.HeadquartersTierModels[i].sprite=ResourceApi.LoadSprite(tier.ModelKey);
                m_View.HeadquartersTierNames[i].text=tier.DisplayName;
                m_View.HeadquartersTierLevels[i].text=LocApi.GetLocText("CROWN_BUILD_OPTION_Level",tier.Tier);
            }

            bool hasNext=home.Tier<family.LevelCount;
            bool cancelling=home.Order==CrownOrderKind.Upgrade;
            bool resourcesMissing=false;
            headquartersUpgradeProblem=!hasNext?LocApi.GetLocText("CROWN_TEXT_0202"):
                !manageable || !CanAct() || state.Phase!=CrownPhase.Ready?LocApi.GetLocText("CROWN_BUILD_OPTION_ReadOnly"):
                queued?LocApi.GetLocText("CROWN_BUILD_OPTION_Queued"):
                cancelling?null:CrownEconomyRules.UpgradeProblem(state,home,out resourcesMissing);
            m_View.HeadquartersUpgradeAction.interactable=headquartersUpgradeProblem==null || resourcesMissing;
            m_View.HeadquartersUpgradeLabel.text=!hasNext?LocApi.GetLocText("CROWN_TEXT_0202"):
                cancelling?LocApi.GetLocText("CROWN_TEXT_0975"):
                LocApi.GetLocText("CROWN_BUILD_OPTION_UpgradeTarget",family.GetLevel(home.Tier+1).DisplayName);
            bool showCost=hasNext && !cancelling;
            m_View.HeadquartersCost.gameObject.SetActive(showCost);
            m_View.HeadquartersUpgradeLabel.rectTransform.anchoredPosition=new Vector2(0,showCost?12:0);
            if(showCost)
            {
                var rules=DataApi.GetData<CrownRulesData>();
                m_View.HeadquartersFoodCost.text=rules.UpgradeFood[home.Tier-1].ToString();
                m_View.HeadquartersGoldCost.text=rules.UpgradeGold[home.Tier-1].ToString();
            }
        }

        private void SubmitHeadquartersUpgrade()
        {
            if(!villageFromToolbar || !m_View.HeadquartersUpgradeAction.interactable)return;
            var state=component?.State;
            var home=state==null?null:CrownTechnologyRules.Headquarters(state,state.CurrentPlayer);
            if(home==null || !CrownObserver.CanOrderFromPanel(state) || home.Id!=villageActionId)return;
            SubmitVillageConstruction(home.Order==CrownOrderKind.Upgrade?CrownActionKind.CancelOrder:CrownActionKind.Upgrade,null);
        }
        private string MythicRitualDescription()
        {
            var state=component?.State;
            if(state==null)return "";
            int player=CrownObserver.PanelPlayer(state);
            if(state.Armies[player].Info.Faction!=CrownFaction.Northern)return BbxCommon.LocApi.GetLocText("CROWN_RITUAL_NORTHERN_ONLY");
            if(CrownTechnologyRules.Headquarters(state,player)==null)return BbxCommon.LocApi.GetLocText("CROWN_RITUAL_CAPITAL_ONLY");
            return BbxCommon.LocApi.GetLocText("CROWN_RITUAL_RULES");
        }
        private void OpenMythicRitual()
        {
            var state=component?.State;
            if(state==null || !CanNavigate() || !CrownObserver.CanOrderFromPanel(state) || state.Phase!=CrownPhase.Ready ||
                state.Armies[state.CurrentPlayer].Info.Faction!=CrownFaction.Northern)return;
            var home=CrownTechnologyRules.Headquarters(state,state.CurrentPlayer);if(home==null)return;
            CloseToolDropdown();
            var production=UiApi.GetUiController<CrownProductionController>();production.OpenRitual(home.Id);
            Canvas.ForceUpdateCanvases();
            Refresh();
            var map=CrownBoardRules.Map(state);var definition=map.Buildings.Find(b=>b.Id==home.Id);
            var point=MapPoint(definition.Anchor,map);
            if(production.TryRitualFootprint(out var birth))point=MapPoint(birth.Anchor,map)+new Vector2((birth.Width-1)*24,(birth.Height-1)*24);
            spriteViewport.Pan=NavigationRect().center-point*spriteViewport.Zoom;
            ClampMap();
        }
        private void ToggleToolDropdown()
        {
            if(m_View.ToolPanel.activeSelf)
            {
                if(toolDropdown.IsClosing)toolDropdown.Open();else toolDropdown.Dismiss();
                return;
            }
            var panel=(RectTransform)m_View.ToolPanel.transform;
            toolDropdownPosition=panel.anchoredPosition;
            toolDropdown.Open(true);m_View.ToolPanel.SetActive(true);
            toolDropdown.Apply(panel,toolDropdownPosition);
        }
        private void UpdateToolDropdown(float deltaTime)
        {
            if(!m_View.ToolPanel.activeSelf)return;
            var panel=(RectTransform)m_View.ToolPanel.transform;
            var canvas=m_View.GetComponentInParent<Canvas>();
            var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            bool inside=RectTransformUtility.RectangleContainsScreenPoint(panel,UiApi.PointerScreenPosition,camera) ||
                RectTransformUtility.RectangleContainsScreenPoint((RectTransform)m_View.Tools.transform,UiApi.PointerScreenPosition,camera);
            if(CrownPreferences.Pressed(CrownHotkey.Cancel) || !inside && !toolDropdown.OpenedThisFrame && Input.GetMouseButtonDown(0))
                toolDropdown.Dismiss();
            if(toolDropdown.Update(deltaTime))
                CloseToolDropdown();
            else toolDropdown.Apply(panel,toolDropdownPosition);
        }
        private void CloseToolDropdown()
        {
            UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseFor((RectTransform)m_View.MythicRitual.transform);
            var panel=(RectTransform)m_View.ToolPanel.transform;
            if(m_View.ToolPanel.activeSelf)panel.anchoredPosition=toolDropdownPosition;
            m_View.ToolPanel.SetActive(false);toolDropdown.Reset();CrownDropdownController.Restore(panel);
        }
    }
}
