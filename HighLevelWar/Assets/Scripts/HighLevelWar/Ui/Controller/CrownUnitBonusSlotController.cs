using System.Collections.Generic;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownUnitBonusSlotController : CrownUiControllerBase<CrownUnitBonusSlotView>
    {
        public const float Pitch=88;
        private const float OverviewPitch=68;
        private const float OverviewScale=1.2f;
        private const float FrameSize=64;
        private CrownBattleComponent m_Battle;
        private string m_Source,m_Unit;
        private int m_Player;
        private bool m_Hovered,m_Focused;
        protected override void OnCrownInit()
        {
            m_View.Hover.AddCallback(EUiEvent.Hover,_=>{m_Hovered=true;OpenTooltip();});
            m_View.Hover.AddCallback(EUiEvent.PointerExit,_=>{m_Hovered=false;if(!m_Focused)CloseTooltip();});
            m_View.Focus.onClick.AddListener(OpenTooltip);
        }
        private void Bind(CrownBattleComponent battle,CrownBuildingState source,string unitId,int index,CrownSettlementStageDefinition previewStage,bool overview)
        {
            bool changed=!ReferenceEquals(m_Battle,battle) || m_Source!=source?.Id || m_Unit!=unitId || m_Player!=(source?.Owner??-1);
            if(changed){CloseTooltip();m_Hovered=m_Focused=false;}
            m_Player=source?.Owner??-1;m_Battle=battle;m_Source=previewStage==null?source?.Id:null;m_Unit=unitId;
            var rect=(RectTransform)m_View.transform;var content=(RectTransform)transform.parent;
            float pitch=overview?OverviewPitch:Pitch;
            float artSize=FrameSize*(overview?OverviewScale:1);
            rect.sizeDelta=new Vector2(overview?OverviewPitch:84,104);
            rect.position=content.TransformPoint(new Vector3(content.rect.xMin+Mathf.Max(pitch,artSize)*.5f+index*pitch,0,0));
            rect.localScale=Vector3.one;
            var frame=m_View.Background.rectTransform;
            frame.anchoredPosition=new Vector2(0,overview?0:18);
            frame.localScale=Vector3.one*(overview?OverviewScale:1);
            var level=m_View.Level.rectTransform;
            level.anchoredPosition=new Vector2(0,overview?-43:-26);
            level.sizeDelta=new Vector2(84,overview?16:24);
            var stage=previewStage??CrownUnitBonusRules.CurrentStage(battle.State,source);
            bool filled=stage!=null;
            m_View.Icon.enabled=filled;m_View.Empty.gameObject.SetActive(!filled);m_View.Level.gameObject.SetActive(filled);
            m_View.Background.color=filled?CrownUiColors.Panel:new Color(.44f,.42f,.37f,.65f);
            m_View.Focus.interactable=filled && previewStage==null;
            if(filled)
            {
                m_View.Icon.sprite=ResourceApi.LoadSprite(CrownUnitBonusRules.Icon(CrownUnitBonusRules.Kind(CrownSettlementConstructionRules.Definition(battle.State,source))));
                m_View.Level.text=BbxCommon.LocApi.GetLocText("CROWN_BONUS_UI_Level",stage.Level);
            }
        }
        private void OpenTooltip()
        {
            if(m_Source!=null && m_Battle?.State!=null)
                UiApi.GetUiController<CrownUnitBonusTooltipController>().Open(m_View.Background.rectTransform,m_Battle,m_Source,m_Unit,m_Player);
        }
        private void CloseTooltip()=>UiApi.GetUiController<CrownUnitBonusTooltipController>()?.CloseFor(m_View.Background.rectTransform);
        protected override void OnCrownUpdate(float deltaTime)
        {
            bool focused=EventSystem.current!=null && EventSystem.current.currentSelectedGameObject==m_View.Focus.gameObject;
            if(focused==m_Focused)return;
            m_Focused=focused;if(focused)OpenTooltip();else if(!m_Hovered)CloseTooltip();
        }
        protected override void OnUiHide(){CloseTooltip();m_Hovered=m_Focused=false;}
        protected override void OnUiClose(){CloseTooltip();m_Battle=null;m_Source=m_Unit=null;m_Hovered=m_Focused=false;}

        public static void Populate(UiList list,ScrollRect scroll,CrownBattleComponent battle,int player,string unitId,CrownBuildingState preview=null,CrownSettlementStageDefinition previewStage=null,bool overview=false)
        {
            var sources=SimplePool<List<CrownBuildingState>>.Alloc();
            try
            {
                CrownUnitBonusUiText.FillSources(battle.State,player,unitId,sources);
                int capacity=CrownUnitBonusRules.Capacity(battle.State,player,unitId);
                int count=Mathf.Max(capacity,sources.Count+(preview==null?0:1));
                list.ModifyCount<CrownUnitBonusSlotController>(count);
                float slotWidth=overview?count*OverviewPitch+Mathf.Max(0,FrameSize*OverviewScale-OverviewPitch):count*Pitch;
                float viewportWidth=scroll.viewport.rect.width;
                scroll.content.sizeDelta=new Vector2(Mathf.Max(viewportWidth,slotWidth),104);
                bool overflow=slotWidth>viewportWidth+.5f;
                scroll.horizontal=overflow;
                if(scroll.horizontalScrollbar!=null)scroll.horizontalScrollbar.gameObject.SetActive(overflow);
                if(!overflow)scroll.horizontalNormalizedPosition=0;
                for(int i=0;i<count;i++)list.GetItem<CrownUnitBonusSlotController>(i).Bind(battle,i<sources.Count?sources[i]:i==sources.Count?preview:null,unitId,i,i==sources.Count && preview!=null?previewStage:null,overview);
            }
            finally{sources.CollectToPool();}
        }
    }
}
