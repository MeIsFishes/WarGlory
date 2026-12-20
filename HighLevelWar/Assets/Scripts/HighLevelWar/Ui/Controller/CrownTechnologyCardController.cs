using System;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownTechnologyCardController : CrownUiControllerBase<CrownTechnologyCardView>
    {
        private string id;
        private Action<string> select;
        private Action<string,bool> hover;
        protected override void OnCrownInit()
        {
            m_View.Select.onClick.AddListener(()=>select?.Invoke(id));
            m_View.Focus.Changed=active=>
            {
                if(id==null)return;
                hover?.Invoke(id,active);
                if(active)OpenTooltip();
            };
            m_View.Hover.AddCallback(EUiEvent.PointerEnter,_=>
            {
                hover?.Invoke(id,true);
                OpenTooltip();
            });
            m_View.Hover.AddCallback(EUiEvent.PointerExit,_=>hover?.Invoke(id,false));
        }
        public void Bind(CrownTechnologyCsvData data,Action<string> clicked,Action<string,bool> hovering=null)
        {
            if(id!=data.Id)CloseTooltip();
            id=data.Id;select=clicked;hover=hovering;m_View.Selection.enabled=false;m_View.Name.text=data.DisplayName;
            m_View.Icon.sprite=ResourceApi.LoadSprite(data.IconKey);
            m_View.transform.localScale=Vector3.one;
        }
        private void OpenTooltip()
        {
            if(id==null)return;
            var technology=DataApi.GetData<CrownTechnologyCsvData>(id);
            var panel=UiApi.GetUiController<CrownTechnologyController>();
            if(technology==null || panel==null)return;

            var battle=panel.BattleData?.State;
            if(battle==null)return;
            var faction=battle.Armies[CrownObserver.PanelPlayer(battle)].Info.Faction;
            if(!technology.SupportsFaction(faction))return;
            string category=technology.Building(faction)+" · "+CrownTechnologyController.TierName(faction,technology.Tier);
            string title=technology.DisplayName+"\n<size=-6>"+category+"</size>";
            UiApi.GetUiController<CrownAttributeTooltipController>()?.Open((RectTransform)m_View.Hover.transform,title,()=>
            {
                var state=panel.BattleData?.State;
                if(id!=technology.Id || state==null || !panel.IsShown())return null;
                var economy=state.Armies[CrownObserver.PanelPlayer(state)].Economy;
                string food=Cost("CROWN_TEXT_0702",technology.Food,economy.Food);
                string gold=Cost("CROWN_TEXT_0703",technology.Gold,economy.Gold);
                return "<b>"+LocApi.GetLocText("CROWN_TEXT_0955")+"</b>\n"+technology.Description+
                    CrownAttributeTooltipController.SectionBreak+"<b>"+LocApi.GetLocText("CROWN_TEXT_0956")+"</b>\n"+food+"\n"+gold;
            },m_View.Icon.sprite,frame:CrownTooltipFrame.Dropdown,preview:true);
        }

        private static string Cost(string label,int amount,int available)
        {
            string text=LocApi.GetLocText(label)+amount;
            return available<amount?"<color=#B3291A>"+text+"</color>":text;
        }

        private void CloseTooltip() =>
            UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseFor((RectTransform)m_View.Hover.transform);

        public void Refresh(CrownBattleState state,string previewId)
        {
            var data=DataApi.GetData<CrownTechnologyCsvData>(id);
            int player=CrownObserver.PanelPlayer(state);
            var currentArmy=state.Armies[player];
            bool locked=data.Placeholder || CrownTechnologyRules.Locked(currentArmy,data) || !CrownTechnologyRules.PrerequisitesMet(currentArmy,data);
            var preview=string.IsNullOrEmpty(previewId)?null:DataApi.GetData<CrownTechnologyCsvData>(previewId);
            bool previewing=!locked && preview!=null && !CrownTechnologyRules.Completed(currentArmy,preview.Id) &&
                string.IsNullOrEmpty(currentArmy.Progression.Research.TechnologyId) && !preview.Placeholder &&
                CrownTechnologyRules.PrerequisitesMet(currentArmy,preview) && !CrownTechnologyRules.Locked(currentArmy,preview) && CrownTechnologyRules.Locks(preview,data);
            m_View.Lock.gameObject.SetActive(locked || previewing);
            m_View.Lock.color=Color.white;
            m_View.LockMask.gameObject.SetActive(locked || previewing);
            m_View.LockMask.color=new Color(.18f,.18f,.18f,.72f);
            m_View.Hourglass.gameObject.SetActive(currentArmy.Progression.Research.TechnologyId==id);
            bool completed=CrownTechnologyRules.Completed(currentArmy,id);
            m_View.CompletedMark.gameObject.SetActive(completed);
            m_View.Name.color=CrownUiColors.Ink;
            m_View.Icon.material=completed?null:m_View.Grayscale;
            m_View.Icon.color=Color.white;
            m_View.Selection.enabled=completed || !locked && !previewing && CrownTechnologyRules.Problems(state,player,data).Count==0;
        }
        public void SetPosition(Vector2 position)
        {
            var content=(RectTransform)transform.parent;
            m_View.transform.position=content.TransformPoint(new Vector3(position.x,content.rect.yMax+position.y,0));
        }
        protected override void OnUiClose()
        {
            CloseTooltip();
            hover?.Invoke(id,false);id=null;select=null;hover=null;
        }
    }
}
