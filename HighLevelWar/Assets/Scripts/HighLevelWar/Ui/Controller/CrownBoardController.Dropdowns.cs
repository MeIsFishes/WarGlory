using BbxCommon.Ui;
using UnityEngine;

namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private readonly CrownDropdownController toolDropdown=new();
        private Vector2 toolDropdownPosition;
        private string MythicRitualDescription()
        {
            var state=component?.State;
            if(state==null)return "";
            if(state.Armies[state.CurrentPlayer].Info.Faction!=CrownFaction.Northern)return BbxCommon.LocApi.GetLocText("CROWN_RITUAL_NORTHERN_ONLY");
            if(CrownTechnologyRules.Headquarters(state,state.CurrentPlayer)==null)return BbxCommon.LocApi.GetLocText("CROWN_RITUAL_CAPITAL_ONLY");
            return BbxCommon.LocApi.GetLocText("CROWN_RITUAL_RULES");
        }
        private void OpenMythicRitual()
        {
            var state=component?.State;
            if(state==null || !CanNavigate() || !CrownObserver.CanControl(state) || state.Phase!=CrownPhase.Ready ||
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
            if(toolDropdown.Update(deltaTime,inside,false,CrownPreferences.Pressed(CrownHotkey.Cancel),Input.GetMouseButtonDown(0)))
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
