using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownTechnologyTooltipController : CrownUiControllerBase<CrownTechnologyTooltipView>
    {
        private RectTransform source;
        private string technologyId;
        private ListenableItemListener changed;
        protected override void InitListeners()=>changed=ModelWrapper.CreateVariableDirtyListener<int>(EControllerLifeCycle.Show,_=>Refresh());
        public void Open(RectTransform anchor,string id)
        {source=anchor;technologyId=id;Show();Refresh();m_View.Scroll.verticalNormalizedPosition=1;Position();}
        public void CloseFor(RectTransform anchor){if(source==anchor)Hide();}
        protected override void OnCrownShow()
        {transform.SetAsLastSibling();changed.RebindTarget(UiApi.GetUiController<CrownTechnologyController>().BattleData?.Changed);}
        protected override void OnTypographyChanged()=>Refresh();
        private void Refresh()
        {
            if(technologyId==null)return;
            var state=UiApi.GetUiController<CrownTechnologyController>().BattleData?.State;
            if(state==null){Hide();return;}
            var data=DataApi.GetData<CrownTechnologyCsvData>(technologyId);if(data==null){Hide();return;}
            m_View.Title.text=data.DisplayName;m_View.Icon.sprite=ResourceApi.LoadSprite(data.IconKey);
            m_View.Category.text=data.Building+" · "+CrownTechnologyController.TierName(data.Faction,data.Tier);
            var army=state.Armies[state.CurrentPlayer];
            m_View.FoodCost.text=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0702")+data.Food;m_View.GoldCost.text=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0703")+data.Gold;
            m_View.FoodCost.color=army.Economy.Food<data.Food?new Color(.7f,.16f,.1f):CrownUiColors.Ink;
            m_View.GoldCost.color=army.Economy.Gold<data.Gold?new Color(.7f,.16f,.1f):CrownUiColors.Ink;
            m_View.Details.text=data.Description;
            float height=Mathf.Max(164,m_View.Details.GetPreferredValues(m_View.Details.text,394,0).y+8);
            m_View.Details.rectTransform.sizeDelta=m_View.Scroll.content.sizeDelta=new Vector2(394,height);Position();
        }
        private void Position()
        {
            var panel=UiApi.GetUiController<CrownTechnologyController>();if(!panel.IsShown())return;
            var parent=(RectTransform)m_View.Panel.parent;var anchor=panel.Panel;
            var point=parent.InverseTransformPoint(anchor.TransformPoint(new Vector3(anchor.rect.xMax,anchor.rect.yMax,0)));
            float scale=panel.PanelScale;m_View.Panel.localScale=Vector3.one*scale;
            m_View.Panel.anchoredPosition=new Vector2(point.x+(12+230)*scale,point.y-280*scale);
        }
        public bool ContainsPointer()
        {
            if(!IsShown())return false;
            var canvas=transform.GetComponentInParent<Canvas>();var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            return RectTransformUtility.RectangleContainsScreenPoint(m_View.Panel,Input.mousePosition,camera);
        }
        protected override void OnCrownUpdate(float deltaTime)
        {if(source==null || !source.gameObject.activeInHierarchy || !UiApi.GetUiController<CrownTechnologyController>().IsShown()){Hide();return;}Position();}
        protected override void OnUiHide(){source=null;technologyId=null;}
    }
}
