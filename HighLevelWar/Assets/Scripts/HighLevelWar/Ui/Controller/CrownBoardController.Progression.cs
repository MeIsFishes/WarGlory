using BbxCommon;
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
            var unit=state.Phase==CrownPhase.Presenting && component.VisualSnapshot?
                component.VisualUnits.Find(x=>x.Id==selected):state.Units.Find(x=>x.Id==selected);
            RefreshHeroProgression(unit);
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
            m_View.HeroExperienceRoot.gameObject.SetActive(show && m_View.InfoPortraitFrame.gameObject.activeSelf);
            m_View.HeroUpgrades.ModifyCount<CrownHeroUpgradeChoiceController>(show?hero.UpgradeIds.Length:0);
            if(!show)return;
            var data=DataApi.GetData<CrownHeroProgressionData>();
            int threshold=data.NextThreshold(unit.HeroLevel);
            m_View.HeroExperienceFill.fillAmount=threshold==0?1:Mathf.Clamp01((float)unit.HeroExperience/threshold);
            m_View.HeroLevel.text=unit.HeroLevel.ToString();
            m_View.HeroExperienceValue.text=threshold==0?LocApi.GetLocText("CROWN_HERO_XP_MAX"):
                unit.HeroExperience+" / "+threshold;
            m_View.HeroUpgradePoints.text=LocApi.GetLocText("CROWN_HERO_POINTS",unit.HeroUpgradePoints);
            LayoutHeroUpgradeTray(hero.UpgradeIds.Length);
            for(int i=0;i<hero.UpgradeIds.Length;i++)
            {
                var option=DataApi.GetData<CrownHeroUpgradeCsvData>(hero.UpgradeIds[i]);
                bool learned=unit.HeroUpgrades.Contains(option.Id);
                m_View.HeroUpgrades.GetItem<CrownHeroUpgradeChoiceController>(i).Bind(option,unit.Id,i,
                    CrownHeroRules.UpgradeProblem(component.State,unit,option.Id)==null,learned,
                    CrownHeroRules.UpgradeBlockedBy(unit,option.Id)!=null,QueueHeroUpgrade,PreviewHeroUpgradeLocks);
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
        private void LayoutHeroUpgradeTray(int count)
        {
            var info=(RectTransform)m_View.UnitPanel.transform;
            var infoSurface=info.GetComponent<Image>();var traySurface=m_View.HeroUpgradePanel.GetComponent<Image>();
            float infoInset=m_View.PanelVisibleBottomPadding/(infoSurface.pixelsPerUnit*infoSurface.pixelsPerUnitMultiplier);
            float trayInset=m_View.PanelVisibleBottomPadding/(traySurface.pixelsPerUnit*traySurface.pixelsPerUnitMultiplier);
            float bottom=info.anchoredPosition.y-info.rect.height*info.pivot.y+infoInset-trayInset;
            float left=info.anchoredPosition.x+info.rect.width*(1-info.pivot.x)-infoInset+8+m_View.HeroUpgradeSidebar.rect.width-trayInset;
            float contentWidth=count*CrownHeroUpgradeChoiceView.Width+Mathf.Max(0,count-1)*CrownHeroUpgradeChoiceView.Spacing;
            float endWidth=m_View.EndTurn.gameObject.activeSelf?((RectTransform)m_View.EndTurn.transform).rect.width+16:0;
            float available=Mathf.Max(140,((RectTransform)transform).rect.width-left-24-endWidth);
            float width=Mathf.Min(contentWidth+40,available);
            bool resized=!Mathf.Approximately(m_View.HeroUpgradePanel.rect.width,width) ||
                !Mathf.Approximately(m_View.HeroUpgradeScroll.content.rect.width,contentWidth);
            m_View.HeroUpgradePanel.sizeDelta=new Vector2(width,188);
            m_View.HeroUpgradePanel.anchoredPosition=new Vector2(left+width*.5f,bottom+140+8+94);
            m_View.HeroUpgradeSidebar.anchoredPosition=new Vector2(trayInset,0);
            m_View.HeroUpgradeScroll.viewport.sizeDelta=new Vector2(width-40,124);
            m_View.HeroUpgradeScroll.content.sizeDelta=new Vector2(contentWidth,124);
            m_View.HeroUpgradePoints.rectTransform.sizeDelta=new Vector2(width-40,26);
            if(resized)m_View.HeroUpgradeScroll.horizontalNormalizedPosition=0;
        }
    }
}
