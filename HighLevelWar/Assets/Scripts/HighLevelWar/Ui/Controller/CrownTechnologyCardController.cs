using System;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownTechnologyCardController : CrownUiControllerBase<CrownTechnologyCardView>
    {
        private string id;
        private bool hovered,researching;
        private Action<string> select;
        private Action<string,bool> hover;
        protected override void OnCrownInit()
        {
            m_View.Select.onClick.AddListener(()=>select?.Invoke(id));
            m_View.Hover.AddCallback(EUiEvent.Hover,_=>
            {
                hovered=true;m_View.Selection.enabled=true;hover?.Invoke(id,true);
                if(id!=null)UiApi.GetUiController<CrownTechnologyTooltipController>().Open((RectTransform)m_View.transform,id);
            });
            m_View.Hover.AddCallback(EUiEvent.PointerExit,_=>{hovered=false;m_View.Selection.enabled=researching;hover?.Invoke(id,false);});
        }
        public void Bind(CrownTechnologyCsvData data,Action<string> clicked,Action<string,bool> hovering=null)
        {
            id=data.Id;select=clicked;hover=hovering;hovered=researching=false;m_View.Name.text=data.DisplayName;
            m_View.Icon.sprite=ResourceApi.LoadSprite(data.IconKey);
            m_View.transform.localScale=Vector3.one;
        }
        public void Refresh(CrownBattleState state,string selected)
        {
            var data=DataApi.GetData<CrownTechnologyCsvData>(id);
            m_View.Lock.gameObject.SetActive(data.Placeholder);
            m_View.Hourglass.gameObject.SetActive(state.Armies[state.CurrentPlayer].Progression.Research.TechnologyId==id);
            m_View.CompletedMark.gameObject.SetActive(CrownTechnologyRules.Completed(state.Armies[state.CurrentPlayer],id));
            var army=state.Armies[state.CurrentPlayer];
            bool completed=CrownTechnologyRules.Completed(army,id);
            researching=state.Armies[state.CurrentPlayer].Progression.Research.TechnologyId==id;
            bool resourceShort=!completed && !researching && (army.Economy.Food<data.Food || army.Economy.Gold<data.Gold);
            m_View.Name.color=CrownUiColors.Ink;
            m_View.Icon.material=resourceShort?m_View.Grayscale:null;
            m_View.Icon.color=resourceShort?new Color(.74f,.74f,.74f):Color.white;
            m_View.Selection.enabled=hovered || researching;
        }
        public void SetPosition(Vector2 position)
        {
            var content=(RectTransform)transform.parent;
            m_View.transform.position=content.TransformPoint(new Vector3(position.x,content.rect.yMax+position.y,0));
        }
        protected override void OnUiClose()
        {
            UiApi.GetUiController<CrownTechnologyTooltipController>().CloseFor((RectTransform)m_View.transform);
            hover?.Invoke(id,false);id=null;select=null;hover=null;
        }
    }
}
