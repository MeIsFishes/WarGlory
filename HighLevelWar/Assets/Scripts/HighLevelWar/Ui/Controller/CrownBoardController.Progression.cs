using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private int m_HeroUpgradeAccess=-1;
        private int m_HeroFeedbackRevision=-1;
        private string m_PendingHeroFeedback;
        private float m_HeroFeedbackSeconds;
        private int m_HeroLockPreviewUnit=-1;
        private string m_HeroLockPreviewOption;
        private int m_HeroExperienceTooltipUnit=-1;
        private void ClearHeroFeedback()
        {
            m_HeroFeedbackRevision=component?.State?.Revision ?? -1;m_HeroUpgradeAccess=-1;m_PendingHeroFeedback=null;m_HeroFeedbackSeconds=0;
            m_View.HeroFeedback.gameObject.SetActive(false);m_View.HeroFeedback.text="";
        }
        private void UpdateHeroFeedback(float deltaTime)
        {
            if(component.State.Phase!=CrownPhase.Ready || component.UiBlockers>0)
            {
                // Cancel a visible, older notice; retain an unseen settlement notice until Ready.
                m_HeroFeedbackSeconds=0;
                m_View.HeroFeedback.gameObject.SetActive(false);
                m_View.HeroFeedback.text="";
                return;
            }
            if(m_PendingHeroFeedback!=null)
            {
                m_View.HeroFeedback.text=m_PendingHeroFeedback;m_PendingHeroFeedback=null;m_HeroFeedbackSeconds=2.5f;
                m_View.HeroFeedback.gameObject.SetActive(true);
            }
            m_HeroFeedbackSeconds=Mathf.Max(0,m_HeroFeedbackSeconds-deltaTime);
            if(m_HeroFeedbackSeconds==0)m_View.HeroFeedback.gameObject.SetActive(false);
        }
        private void UpdateHeroUpgradeAccess()
        {
            var state=component.State;
            int access=(int)state.Phase*16+(component.UiBlockers>0?1:0)+(component.Movements.Count>0?2:0)+
                (CrownObserver.CanControl(state)?4:0);
            if(access==m_HeroUpgradeAccess)return;
            m_HeroUpgradeAccess=access;
            if(!m_View.HeroUpgradePanel.gameObject.activeSelf)return;
            RefreshHeroProgression(ProgressionSelection(state));
        }
        private CrownUnitState ProgressionSelection(CrownBattleState state)
        {
            return state.Phase==CrownPhase.Presenting && component.VisualSnapshot?
                component.VisualUnits.Find(x=>x.Id==selected):state.Units.Find(x=>x.Id==selected);
        }
        private void ShowHeroExperienceTooltip()
        {
            var anchor=m_View.HeroExperienceRoot;
            if(m_HeroExperienceTooltipUnit<0 || !anchor.gameObject.activeInHierarchy)return;
            UiApi.GetUiController<CrownAttributeTooltipController>()?.Open(anchor,null,DescribeHeroExperience);
        }
        private string DescribeHeroExperience()
        {
            var state=component?.State;
            if(state==null || selected!=m_HeroExperienceTooltipUnit)return string.Empty;
            var unit=ProgressionSelection(state);
            if(unit==null)return string.Empty;
            int threshold=DataApi.GetData<CrownHeroProgressionData>().NextThreshold(unit.HeroLevel);
            return threshold==0?LocApi.GetLocText("CROWN_HERO_XP_MAX"):
                LocApi.GetLocText("CROWN_HERO_XP_PROGRESS",unit.HeroExperience,threshold);
        }
        private void ClearHeroExperienceTooltip()
        {
            if(m_HeroExperienceTooltipUnit<0)return;
            m_HeroExperienceTooltipUnit=-1;
            UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseFor(m_View.HeroExperienceRoot);
        }
        private void RefreshHeroProgression(CrownUnitState unit)
        {
            if(component?.State!=null && m_HeroFeedbackRevision!=component.State.Revision)
            {
                m_HeroFeedbackRevision=component.State.Revision;
                if(!string.IsNullOrEmpty(component.State.HeroFeedbackMessage))m_PendingHeroFeedback=component.State.HeroFeedbackMessage;
            }
            var hero=unit==null?null:CrownHeroRules.Definition(unit.UnitId);
            bool show=hero!=null && selectedUnits.Count==1;
            m_View.HeroUpgradePanel.gameObject.SetActive(show);
            bool showExperience=show && m_View.InfoPortraitFrame.gameObject.activeSelf;
            int experienceUnit=showExperience?unit.Id:-1;
            if(m_HeroExperienceTooltipUnit!=experienceUnit)
            {
                ClearHeroExperienceTooltip();
                m_HeroExperienceTooltipUnit=experienceUnit;
            }
            m_View.HeroExperienceRoot.gameObject.SetActive(showExperience);
            m_View.HeroUpgrades.ModifyCount<CrownHeroUpgradeChoiceController>(show?hero.UpgradeIds.Length:0);
            if(!show)return;
            var data=DataApi.GetData<CrownHeroProgressionData>();
            int threshold=data.NextThreshold(unit.HeroLevel);
            m_View.HeroExperienceFill.fillAmount=threshold==0?1:Mathf.Clamp01((float)unit.HeroExperience/threshold);
            m_View.HeroLevel.text=unit.HeroLevel.ToString();
            m_View.HeroUpgradePoints.text=LocApi.GetLocText("CROWN_HERO_POINTS",unit.HeroUpgradePoints);
            var layout=CrownHeroUpgradeLayout.Size(hero.UpgradeIds);
            LayoutHeroUpgradeTray(layout.x,layout.y);
            for(int i=0;i<hero.UpgradeIds.Length;i++)
            {
                var option=DataApi.GetData<CrownHeroUpgradeCsvData>(hero.UpgradeIds[i]);
                bool learned=unit.HeroUpgrades.Contains(option.Id);
                var cell=CrownHeroUpgradeLayout.Cell(hero.UpgradeIds,i);
                m_View.HeroUpgrades.GetItem<CrownHeroUpgradeChoiceController>(i).Bind(option,unit.Id,i,hero.UpgradeIds.Length,
                    CrownHeroRules.UpgradeProblem(component.State,unit,option.Id)==null,learned,
                    CrownHeroRules.UpgradeBlockedBy(unit,option.Id)!=null || CrownHeroRules.GroupFull(unit,option),
                    QueueHeroUpgrade,PreviewHeroUpgradeLocks,cell.y,cell.x,layout.y);
            }
            if(m_HeroLockPreviewUnit==unit.Id && m_HeroLockPreviewOption!=null)
                PreviewHeroUpgradeLocks(unit.Id,m_HeroLockPreviewOption);
        }
        private void PreviewHeroUpgradeLocks(int unitId,string optionId)
        {
            m_HeroLockPreviewUnit=unitId;m_HeroLockPreviewOption=optionId;
            if(unitId!=selected)return;
            var unit=component?.State?.Units.Find(x=>x.Id==unitId);
            var hero=unit==null?null:CrownHeroRules.Definition(unit.UnitId);
            if(hero==null || !m_View.HeroUpgradePanel.gameObject.activeSelf)return;
            var option=optionId==null?null:DataApi.GetData<CrownHeroUpgradeCsvData>(optionId);
            if(option!=null && (unit.HeroUpgrades.Contains(option.Id) || CrownHeroRules.UpgradeBlockedBy(unit,option.Id)!=null ||
                CrownHeroRules.GroupFull(unit,option)))option=null;
            for(int i=0;i<hero.UpgradeIds.Length;i++)
                m_View.HeroUpgrades.GetItem<CrownHeroUpgradeChoiceController>(i).SetLockPreview(
                    CrownHeroRules.UpgradesConflict(option,DataApi.GetData<CrownHeroUpgradeCsvData>(hero.UpgradeIds[i])));
        }
        private void QueueHeroUpgrade(int unitId,string optionId)
        {
            var state=component.State;
            var unit=state.Units.Find(x=>x.Id==unitId);
            if(CrownHeroRules.UpgradeProblem(state,unit,optionId)!=null)return;
            component.QueueUnitIntent(new CrownAction{Kind=CrownActionKind.BuyHeroUpgrade,
                Player=state.CurrentPlayer,Revision=state.Revision,Unit=unitId,HeroUpgradeId=optionId});
        }
        private void LayoutHeroUpgradeTray(int columns,int rows)
        {
            var info=(RectTransform)m_View.UnitPanel.transform;
            var infoSurface=info.GetComponent<Image>();var traySurface=m_View.HeroUpgradePanel.GetComponent<Image>();
            float infoInset=m_View.PanelVisibleBottomPadding/(infoSurface.pixelsPerUnit*infoSurface.pixelsPerUnitMultiplier);
            float trayInset=m_View.PanelVisibleBottomPadding/(traySurface.pixelsPerUnit*traySurface.pixelsPerUnitMultiplier);
            float bottom=info.anchoredPosition.y-info.rect.height*info.pivot.y+infoInset-trayInset;
            float left=info.anchoredPosition.x+info.rect.width*(1-info.pivot.x)-infoInset+8+m_View.HeroUpgradeSidebar.rect.width-trayInset;
            if(columns>CrownHeroUpgradeChoiceView.Columns || rows>CrownHeroUpgradeChoiceView.MaxRows)
                throw new System.InvalidOperationException("Hero upgrade tray supports up to eight options per row and three rows.");
            float contentWidth=columns*CrownHeroUpgradeChoiceView.Width+Mathf.Max(0,columns-1)*CrownHeroUpgradeChoiceView.Spacing;
            float contentHeight=rows*CrownHeroUpgradeChoiceView.Height+(rows-1)*CrownHeroUpgradeChoiceView.RowSpacing;
            float width=contentWidth+40,height=contentHeight+36;
            float skillHeight=CrownSkillItemView.ButtonSize+CrownSkillItemView.Padding*2;
            // The lower row stays next to the skill tray; additional options lift the original row.
            m_View.HeroUpgradePanel.sizeDelta=new Vector2(width,height);
            m_View.HeroUpgradePanel.anchoredPosition=new Vector2(left+width*.5f,bottom+skillHeight+4+height*.5f);
            m_View.HeroUpgradeSidebar.anchoredPosition=new Vector2(trayInset,0);
            m_View.HeroUpgradeSidebar.sizeDelta=new Vector2(36,height-trayInset*2);
            m_View.HeroUpgradeViewport.sizeDelta=new Vector2(contentWidth,contentHeight);
            m_View.HeroUpgradeViewport.anchoredPosition=new Vector2(0,-10);
            ((RectTransform)m_View.HeroUpgrades.transform).sizeDelta=new Vector2(contentWidth,contentHeight);
            m_View.HeroUpgradePoints.rectTransform.sizeDelta=new Vector2(width-40,20);
            m_View.HeroUpgradePoints.rectTransform.anchoredPosition=new Vector2(0,height*.5f-17);
        }
    }
}
