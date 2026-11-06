using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private readonly CrownDropdownController heroDropdown=new();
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
            bool opening=!m_View.HeroMenu.gameObject.activeSelf;heroDropdown.Open(opening);m_HeroMenuPlayer=player;m_HeroMenuTurn=state.CurrentPlayer;m_View.HeroMenu.gameObject.SetActive(true);
            m_View.HeroMenu.SetAsLastSibling();RefreshHeroRecruitment();PositionHeroMenu();
        }
        private void RefreshHeroRecruitment()
        {
            var state=component?.State;if(state==null)return;
            m_View.Hero.interactable=state.Phase!=CrownPhase.Finished && CrownObserver.IsLocal(state,CrownObserver.Player(state));
            if(!m_View.HeroMenu.gameObject.activeSelf)return;
            if(m_HeroMenuPlayer!=CrownObserver.Player(state) || m_HeroMenuTurn!=state.CurrentPlayer){CloseHeroMenu();return;}
            var heroes=CrownHeroRules.Roster(state.Armies[m_HeroMenuPlayer].Info.Faction);
            int recruitedCount=0;
            foreach(var hero in heroes)
                if(state.Units.Exists(unit=>unit.Owner==m_HeroMenuPlayer && unit.UnitId==hero.UnitId && unit.Hp>0))recruitedCount++;
            int recruitCount=heroes.Count;
            m_View.HeroEmpty.gameObject.SetActive(recruitedCount==0);
            m_View.HeroRosterScroll.gameObject.SetActive(recruitedCount>0);
            m_View.HeroRecruitScroll.gameObject.SetActive(recruitCount>0);
            m_View.HeroRoster.ModifyCount<CrownHeroRosterCardController>(recruitedCount);
            m_View.HeroRecruitRoster.ModifyCount<CrownHeroRosterCardController>(recruitCount);
            m_View.HeroRosterScroll.content.sizeDelta=new Vector2(392,Mathf.Max(168,recruitedCount*96-8));
            int portraitRows=(recruitCount+CrownHeroRosterCardView.PortraitColumns-1)/CrownHeroRosterCardView.PortraitColumns;
            float portraitHeight=portraitRows==0?0:CrownHeroRosterCardView.PortraitSize+(portraitRows-1)*CrownHeroRosterCardView.PortraitStride;
            m_View.HeroRecruitScroll.content.sizeDelta=new Vector2(392,portraitHeight);
            m_View.HeroRecruitScroll.viewport.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,portraitHeight);
            m_View.HeroRecruitScroll.viewport.anchoredPosition=new Vector2(0,-276-portraitHeight*.5f);
            m_View.HeroDivider.gameObject.SetActive(recruitCount>0);
            m_View.HeroMenu.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,288+(recruitCount>0?16+portraitHeight:0));
            int recruitedIndex=0,recruitIndex=0;
            System.Action<string> select=id=>OpenHeroRecruitment(CrownTechnologyRules.Headquarters(state,m_HeroMenuPlayer)?.Id,id);
            System.Action<string> hover=id=>UiApi.GetUiController<CrownHeroPreviewController>().Open(m_View.HeroMenu,id,m_HeroMenuPlayer);
            foreach(var hero in heroes)
            {
                bool recruited=state.Units.Exists(unit=>unit.Owner==m_HeroMenuPlayer && unit.UnitId==hero.UnitId && unit.Hp>0);
                if(recruited)
                {
                    m_View.HeroRoster.GetItem<CrownHeroRosterCardController>(recruitedIndex).Bind(state,m_HeroMenuPlayer,hero,recruitedIndex,false,select,hover);
                    recruitedIndex++;
                }
                m_View.HeroRecruitRoster.GetItem<CrownHeroRosterCardController>(recruitIndex).Bind(state,m_HeroMenuPlayer,hero,recruitIndex,true,select,hover);
                recruitIndex++;
            }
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
            var parent=(RectTransform)m_View.HeroMenu.parent;var bounds=parent.rect;
            var trigger=(RectTransform)m_View.Hero.transform;
            var point=parent.InverseTransformPoint(trigger.TransformPoint(new Vector3(trigger.rect.xMin,trigger.rect.yMin,0)));
            float half=m_View.HeroMenu.rect.width*.5f;
            heroDropdown.Apply(m_View.HeroMenu,new Vector2(Mathf.Clamp(point.x+half,bounds.xMin+half+8,bounds.xMax-half-8),point.y-8-m_View.HeroMenu.rect.height*.5f));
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
            if(heroDropdown.Update(deltaTime,inside,true))CloseHeroMenu();else PositionHeroMenu();
        }
        private void CloseHeroMenu()
        {
            m_View.HeroMenu.gameObject.SetActive(false);m_View.HeroRoster.ClearItems();m_View.HeroRecruitRoster.ClearItems();m_HeroMenuPlayer=m_HeroMenuTurn=-1;heroDropdown.Reset();CrownDropdownController.Restore(m_View.HeroMenu);
            UiApi.GetUiController<CrownHeroPreviewController>()?.Hide();
        }
        public bool CancelHeroMenu()
        {
            if(!m_View.HeroMenu.gameObject.activeSelf)return false;
            if(UiApi.GetUiController<CrownHeroPreviewController>().CancelAbility())return true;
            heroDropdown.Dismiss();return true;
        }
    }
}
