using System;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownAttributeTooltipController : CrownUiControllerBase<CrownAttributeTooltipView>
    {
        private RectTransform source;
        private Func<string> description;
        private Func<ICrownUnitStats> attacks;
        private Func<string> attackNote;
        private ListenableItemListener changed;
        private float outsideTime;
        protected override void InitListeners()=>changed=ModelWrapper.CreateVariableDirtyListener<int>(EControllerLifeCycle.Show,_=>Refresh());
        public void Open(RectTransform anchor,string title,Func<string> read)
        {
            attacks=null;attackNote=null;m_View.AttackColumns.ClearItems();
            source=anchor;description=read;m_View.Title.text=title??"";m_View.Title.gameObject.SetActive(!string.IsNullOrEmpty(title));outsideTime=0;
            Show();Refresh();ResetScroll();
        }
        public void OpenAttacks(RectTransform anchor,Func<ICrownUnitStats> read,Func<string> note=null)
        {
            source=anchor;description=null;attacks=read;attackNote=note;outsideTime=0;
            m_View.Title.text="";m_View.Title.gameObject.SetActive(false);
            Show();Refresh();ResetScroll();
        }
        private void ResetScroll(){m_View.Scroll.verticalNormalizedPosition=1;m_View.Scroll.horizontalNormalizedPosition=0;Position();}
        public void CloseFor(RectTransform anchor){if(source==anchor)Hide();}
        protected override void OnCrownShow()
        {
            transform.SetAsLastSibling();
            changed.RebindTarget(EcsApi.GetSingletonRawComponent<CrownBattleComponent>()?.Changed);
        }
        protected override void OnTypographyChanged()=>Refresh();
        private void Refresh()
        {
            if(attacks!=null){RefreshAttacks();return;}
            if(description==null)return;
            m_View.AttackColumns.gameObject.SetActive(false);
            m_View.Details.gameObject.SetActive(true);
            m_View.Details.text=description();
            float height=Mathf.Max(60,m_View.Details.GetPreferredValues(m_View.Details.text,400,0).y+8);
            m_View.Details.rectTransform.sizeDelta=new Vector2(400,height);
            LayoutPanel(400,height);
        }
        private void RefreshAttacks()
        {
            var stats=attacks();if(stats==null){Hide();return;}
            int count=stats.AttackIds.Length;
            m_View.Details.gameObject.SetActive(count==0);m_View.AttackColumns.gameObject.SetActive(count>0);
            if(count==0)
            {
                m_View.AttackColumns.ClearItems();
                m_View.Details.text=LocApi.GetLocText("CROWN_ATTACK_TOOLTIP_NONE");
                m_View.Details.rectTransform.sizeDelta=new Vector2(400,60);LayoutPanel(400,60);return;
            }
            float width=Mathf.Min(400,Mathf.Max(120,((RectTransform)m_View.Panel.parent).rect.width-128));
            m_View.AttackColumns.ModifyCount<CrownAttackTooltipColumnController>(count);
            float basicHeight=0,sourcesHeight=0;
            string note=attackNote?.Invoke()?.Trim();
            for(int i=0;i<count;i++)
            {
                var column=m_View.AttackColumns.GetItem<CrownAttackTooltipColumnController>(i);
                var entry=CrownAttributeRules.DescribeAttack(stats,stats.AttackIds[i]);
                if(!string.IsNullOrEmpty(note) && !new CrownAttackProfile(stats,stats.AttackIds[i]).Definition.IsHealing)
                    entry=new CrownAttackDescription(entry.Name,entry.Basic,string.IsNullOrEmpty(entry.Sources)?note:entry.Sources+"\n"+note);
                column.Bind(entry,width,i>0);
                basicHeight=Mathf.Max(basicHeight,column.BasicHeight);sourcesHeight=Mathf.Max(sourcesHeight,column.SourcesHeight);
            }
            float height=CrownAttackTooltipColumnController.NameHeight+CrownAttackTooltipColumnController.SectionGap+basicHeight+
                (sourcesHeight>0?CrownAttackTooltipColumnController.SectionGap+sourcesHeight:0);
            for(int i=0;i<count;i++)m_View.AttackColumns.GetItem<CrownAttackTooltipColumnController>(i).Layout(i,width,height,basicHeight);
            float contentWidth=count*width+(count-1)*CrownAttackTooltipColumnController.ColumnGap;
            ((RectTransform)m_View.AttackColumns.transform).sizeDelta=new Vector2(contentWidth,height);
            LayoutPanel(contentWidth,height);
        }
        private void LayoutPanel(float contentWidth,float height)
        {
            var area=(RectTransform)m_View.Panel.parent;
            bool titled=m_View.Title.gameObject.activeSelf;
            float padding=titled?140:80;
            float panelWidth=Mathf.Min(contentWidth+80,Mathf.Max(200,area.rect.width-48));
            m_View.Scroll.viewport.anchoredPosition=new Vector2(0,titled?-40:0);
            m_View.Scroll.viewport.sizeDelta=new Vector2(panelWidth-80,titled?-136:-80);
            float panelHeight=Mathf.Min(height+padding,Mathf.Max(180,area.rect.height-48));
            m_View.Panel.sizeDelta=new Vector2(panelWidth,panelHeight);
            m_View.Scroll.content.sizeDelta=new Vector2(contentWidth,height);
            m_View.Scroll.horizontal=contentWidth>panelWidth-80+.5f;
            m_View.Scroll.viewport.GetComponent<UnityEngine.UI.RectMask2D>().padding=attacks==null?Vector4.zero:new Vector4(0,-CrownAttackTooltipColumnController.DividerBottomInset,0,0);
            Position();
        }
        private void Position()
        {
            if(source==null)return;
            var parent=(RectTransform)m_View.Panel.parent;
            Vector3 point=parent.InverseTransformPoint(source.TransformPoint(new Vector3(source.rect.xMax,source.rect.center.y,0)));
            float width=m_View.Panel.rect.width,height=m_View.Panel.rect.height;
            float x=point.x+width*.5f+12;
            if(x+width*.5f>parent.rect.xMax-12)x=point.x-width*.5f-source.rect.width-12;
            m_View.Panel.anchoredPosition=new Vector2(Mathf.Clamp(x,parent.rect.xMin+width*.5f+12,parent.rect.xMax-width*.5f-12),
                Mathf.Clamp(point.y,parent.rect.yMin+height*.5f+12,parent.rect.yMax-height*.5f-12));
        }
        protected override void OnCrownUpdate(float deltaTime)
        {
            if(source==null || !source.gameObject.activeInHierarchy){Hide();return;}
            var canvas=transform.GetComponentInParent<Canvas>();var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            bool inside=RectTransformUtility.RectangleContainsScreenPoint(source,Input.mousePosition,camera) ||
                RectTransformUtility.RectangleContainsScreenPoint(m_View.Panel,Input.mousePosition,camera);
            outsideTime=inside?0:outsideTime+deltaTime;
            if(outsideTime>.25f)Hide();
        }
        private void ClearContent()
        {
            source=null;description=null;attacks=null;attackNote=null;outsideTime=0;
            m_View.AttackColumns.ClearItems();
        }
        protected override void OnUiHide()=>ClearContent();
        protected override void OnUiClose()=>ClearContent();
    }
}
