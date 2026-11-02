using System;
using System.Collections.Generic;
using System.Text;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownLogController : CrownUiControllerBase<CrownLogView>
    {
        private CrownBattleComponent battle;
        private readonly List<CrownActionLog> visible=new();
        private const int PageSize=8;
        private int page,observer;
        protected override void OnCrownInit()
        {
            m_View.Back.onClick.AddListener(Hide);
            m_View.Older.onClick.AddListener(()=>{page++;Refresh();});
            m_View.Newer.onClick.AddListener(()=>{page--;Refresh();});
        }
        protected override void OnCrownShow()
        {
            transform.SetAsLastSibling();battle=EcsApi.GetSingletonRawComponent<CrownBattleComponent>();
            if(battle==null){Hide();return;}battle.UiBlockers++;
            var s=battle.State;if(s==null || (s.Phase!=CrownPhase.Ready && s.Phase!=CrownPhase.Finished)){Hide();return;}
            observer=CrownObserver.Player(s);visible.Clear();page=0;
            if(s.History!=null)foreach(var record in s.History)if(record.ForPlayer(observer).Count>0)visible.Add(record);
            Refresh();
        }
        private void Refresh()
        {
            int pages=Math.Max(1,(visible.Count+PageSize-1)/PageSize);page=Mathf.Clamp(page,0,pages-1);
            var text=new StringBuilder();
            for(int i=visible.Count-1-page*PageSize;i>=Math.Max(0,visible.Count-(page+1)*PageSize);i--)
            {
                var record=visible[i];
                // An enemy's partially visible movement must not disclose its hidden final action.
                text.Append(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0680")).Append(record.Round).Append(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0681")).Append(record.Player+1).Append(" · ")
                    .Append(record.Player==observer?CrownLocalization.ResolveMessage(record.Action):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0682")).Append('\n');
                foreach(var line in record.ForPlayer(observer))text.Append("  ").Append(CrownLocalization.ResolveMessage(line)).Append('\n');
                text.Append('\n');
            }
            if(visible.Count==0)text.Append(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0683"));
            m_View.Entries.text=text.ToString();m_View.Page.text=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0684")+(observer+1)+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0685")+(page+1)+" / "+pages+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0686");
            m_View.Older.interactable=page+1<pages;m_View.Newer.interactable=page>0;
            float height=Mathf.Max(m_View.Scroll.viewport.rect.height,m_View.Entries.GetPreferredValues(m_View.Entries.text,m_View.Entries.rectTransform.rect.width,0).y+30);
            m_View.Scroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);
            m_View.Entries.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);
            m_View.Scroll.verticalNormalizedPosition=1;
        }
        protected override void OnUiHide()
        {if(battle!=null)battle.UiBlockers=Math.Max(0,battle.UiBlockers-1);battle=null;visible.Clear();}
    }
}
