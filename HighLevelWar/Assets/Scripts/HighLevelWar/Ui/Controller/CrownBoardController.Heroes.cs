using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private int m_HeroMenuPlayer=-1;
        private int m_HeroMenuTurn=-1;
        private void InitHeroRecruitment()
        {
            m_View.Hero.onClick.AddListener(OpenHeroMenu);
            m_View.HeroHover.AddCallback(EUiEvent.Hover,_=>OpenHeroMenu());
            m_View.VillageHeroRecruit.onClick.AddListener(()=>OpenHeroRecruitment(villageActionId,null));
        }
        private void OpenHeroMenu()
        {
            var state=component?.State;
            if(state==null || state.Phase==CrownPhase.Finished || CrownUnitBonusRules.Pending(state,state.CurrentPlayer)!=null || component.UiBlockers>component.NonPausingUiBlockers)return;
            int player=CrownObserver.Player(state);
            if(!CrownObserver.IsLocal(state,player))return;
            UiApi.GetUiController<CrownUnitOverviewController>().Hide();
            UiApi.GetUiController<CrownUpgradeController>().Dismiss();UiApi.GetUiController<CrownTechnologyController>().Dismiss();CloseVillageActions();
            bool opening=!m_View.HeroMenu.gameObject.activeSelf;Dropdown.Open(opening);m_HeroMenuPlayer=player;m_HeroMenuTurn=state.CurrentPlayer;m_View.HeroMenu.gameObject.SetActive(true);
            m_View.HeroMenu.SetAsLastSibling();RefreshHeroRecruitment();PositionHeroMenu();
        }
        private void RefreshHeroRecruitment()
        {
            var state=component?.State;if(state==null)return;
            m_View.Hero.interactable=state.Phase!=CrownPhase.Finished && CrownObserver.IsLocal(state,CrownObserver.Player(state));
            if(!m_View.HeroMenu.gameObject.activeSelf)return;
            if(m_HeroMenuPlayer!=CrownObserver.Player(state) || m_HeroMenuTurn!=state.CurrentPlayer){CloseHeroMenu();return;}
            var heroes=CrownHeroRules.Roster(state.Armies[m_HeroMenuPlayer].Info.Faction);
            int recruitCount=heroes.Count;
            m_View.HeroRosterScroll.gameObject.SetActive(true);
            m_View.HeroRecruitScroll.gameObject.SetActive(recruitCount>0);
            m_View.HeroRoster.ModifyCount<CrownHeroRosterCardController>(CrownHeroRules.RecruitmentLimit);
            m_View.HeroRecruitRoster.ModifyCount<CrownHeroRosterCardController>(recruitCount);
            m_View.HeroRosterScroll.content.sizeDelta=new Vector2(392,168);
            int portraitRows=(recruitCount+CrownHeroRosterCardView.PortraitColumns-1)/CrownHeroRosterCardView.PortraitColumns;
            float portraitHeight=portraitRows==0?0:CrownHeroRosterCardView.PortraitSize+(portraitRows-1)*CrownHeroRosterCardView.PortraitStride;
            m_View.HeroRecruitScroll.content.sizeDelta=new Vector2(392,portraitHeight);
            m_View.HeroRecruitScroll.viewport.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,portraitHeight);
            m_View.HeroRecruitScroll.viewport.anchoredPosition=new Vector2(0,-276-portraitHeight*.5f);
            m_View.HeroDivider.gameObject.SetActive(recruitCount>0);
            m_View.HeroMenu.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,288+(recruitCount>0?16+portraitHeight:0));
            int recruitIndex=0;
            System.Action<string> select=id=>
            {
                var headquarters=CrownTechnologyRules.Headquarters(state,m_HeroMenuPlayer);
                if(headquarters!=null)BeginRecruitPlacement(id,headquarters.Id);
            };
            System.Action<string> hover=id=>UiApi.GetUiController<CrownHeroPreviewController>().Open(m_View.HeroMenu,id,m_HeroMenuPlayer);
            for(int index=0;index<CrownHeroRules.RecruitmentLimit;index++)
                m_View.HeroRoster.GetItem<CrownHeroRosterCardController>(index).BindSlot(state,m_HeroMenuPlayer,index,SelectRosterHero,hover);
            foreach(var hero in heroes)
            {
                m_View.HeroRecruitRoster.GetItem<CrownHeroRosterCardController>(recruitIndex).BindPortrait(state,m_HeroMenuPlayer,hero,recruitIndex,select,hover);
                recruitIndex++;
            }
        }
        private void SelectRosterHero(int id)
        {
            var state=component?.State;
            if(state==null || m_HeroMenuPlayer!=CrownObserver.Player(state) || !CrownObserver.IsLocal(state,m_HeroMenuPlayer))return;
            var fallen=state.FallenHeroes.Find(unit=>unit.Id==id && CrownHeroRules.RosterOwner(unit)==m_HeroMenuPlayer);
            if(fallen!=null)
            {
                BeginSettlementPlacement(fallen.UnitId,null,fallen.Id);
                return;
            }
            var living=state.Units.Find(unit=>unit.Id==id && unit.Hp>0 && CrownHeroRules.RosterOwner(unit)==m_HeroMenuPlayer);
            if(living==null || !CrownBoardRules.UnitVisible(state,m_HeroMenuPlayer,living) || !CanNavigate())return;
            ClearRecruitPlacement();CloseHeroMenu();
            spriteViewport.Pan=NavigationRect().center-UnitPoint(living,CrownBoardRules.Map(state))*spriteViewport.Zoom;
            ClampMap();pointerPreviewDirty=true;
        }
        private void OpenHeroRecruitment(string buildingId,string unitId)
        {
            var state=component?.State;
            if(state==null || !CrownObserver.CanControl(state) || state.Phase!=CrownPhase.Ready || component.Commands.Count>0)return;
            var home=CrownBoardRules.Building(state,buildingId);
            if(home?.Owner!=state.CurrentPlayer || CrownBoardRules.Map(state).Buildings.Find(row=>row.Id==buildingId)?.Headquarters!=true)return;
            CloseHeroMenu();CloseVillageActions();UiApi.GetUiController<CrownProductionController>().OpenHeroes(buildingId,unitId);
        }
        private void PositionHeroMenu()
        {
            LayoutDropdown(Dropdown,m_View.HeroMenu,ResourceBar);
        }
        private void UpdateHeroMenu(float deltaTime)
        {
            if(!m_View.HeroMenu.gameObject.activeSelf)return;
            if(component?.State==null || component.State.CurrentPlayer!=m_HeroMenuTurn || CrownObserver.Player(component.State)!=m_HeroMenuPlayer || component.UiBlockers>component.NonPausingUiBlockers)
            {CloseHeroMenu();return;}
            PositionHeroMenu();var canvas=m_View.GetComponentInParent<Canvas>();var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            var preview=UiApi.GetUiController<CrownHeroPreviewController>();
            var screenPoint=UiApi.PointerScreenPosition;
            bool inside=RectTransformUtility.RectangleContainsScreenPoint((RectTransform)m_View.Hero.transform,screenPoint,camera) ||
                RectTransformUtility.RectangleContainsScreenPoint(m_View.HeroMenu,screenPoint,camera) || preview.ContainsPointer(camera);
            // Keep the connecting gaps inside the same hover group, without a fullscreen raycast cover.
            if(!inside)
            {
                var groupBounds=new Bounds(m_View.HeroMenu.position,Vector3.zero);
                Encapsulate(m_View.HeroMenu);Encapsulate((RectTransform)m_View.Hero.transform);
                if(preview.IsShown())Encapsulate(preview.Panel);
                if(preview.ActiveAbilityTooltip!=null)Encapsulate(preview.ActiveAbilityTooltip);
                RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)transform,screenPoint,camera,out var pointer);
                inside=groupBounds.Contains(pointer);
                void Encapsulate(RectTransform rect){rect.GetWorldCorners(framingCorners);for(int i=0;i<4;i++)groupBounds.Encapsulate(framingCorners[i]);}
            }
            Dropdown.TrackHover(deltaTime,inside);
            if(Dropdown.Update(deltaTime))CloseHeroMenu();else PositionHeroMenu();
        }
        private void CloseHeroMenu()
        {
            m_View.HeroMenu.gameObject.SetActive(false);m_View.HeroRoster.ClearItems();m_View.HeroRecruitRoster.ClearItems();m_HeroMenuPlayer=m_HeroMenuTurn=-1;Dropdown.Reset();CrownDropdownController.Restore(m_View.HeroMenu);
            UiApi.GetUiController<CrownHeroPreviewController>()?.Hide();
        }
        public bool CancelHeroMenu()
        {
            if(!m_View.HeroMenu.gameObject.activeSelf)return false;
            if(UiApi.GetUiController<CrownHeroPreviewController>().CancelAbility())return true;
            Dismiss();return true;
        }
    }
}
