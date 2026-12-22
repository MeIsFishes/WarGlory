using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;

namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private readonly CrownDropdownController headquartersDropdown=new();
        private bool villageFromToolbar;
        private string headquartersUpgradeProblem;
        protected override CrownDropdownController ActiveDropdown=>villageFromToolbar?headquartersDropdown:Dropdown;

        private static void BindToolbarMenu(UnityEngine.UI.Button button,UiEventListener hover,UnityEngine.Events.UnityAction open)
        {
            hover.AddCallback(EUiEvent.PointerEnter,e=>
            {
                if(!e.dragging && button.IsInteractable())open();
            });
            // Submit and touch can enter without a preceding mouse hover.
            button.onClick.AddListener(open);
        }

        private void PositionHeadquartersDropdown()
        {
            var panel=m_View.HeadquartersMenu;
            var bounds=((RectTransform)m_View.HeadquartersClip.parent).rect;
            float scale=Mathf.Clamp(Mathf.Min((bounds.width-24)/panel.rect.width,(bounds.height-108)/panel.rect.height),.1f,1);
            LayoutDropdown(headquartersDropdown,panel,ResourceBar,m_View.HeadquartersClip,scale:scale);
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
    }
}
