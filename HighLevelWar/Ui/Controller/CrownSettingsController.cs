using System;
using BbxCommon;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownSettingsController : UiControllerBase<CrownSettingsView>
    {
        private CrownBattleComponent battle;
        private int binding=-1,conflict=-1;
        private KeyCode requested;
        private static readonly KeyCode[] keys=(KeyCode[])Enum.GetValues(typeof(KeyCode));
        private static readonly string[] names={"取消 / 暂停","向上平移","向下平移","向左平移","向右平移","下一部队","聚焦选择","结束回合","查看详情"};
        protected override void OnUiInit()
        {
            m_View.Back.onClick.AddListener(()=>{CrownPreferences.Save();Hide();});
            m_View.Reset.onClick.AddListener(()=>{CrownPreferences.Reset();binding=conflict=-1;Refresh();});
            for(int i=0;i<m_View.Options.Length;i++){int index=i;m_View.Options[i].onClick.AddListener(()=>Change(index));}
            for(int i=0;i<m_View.Keys.Length;i++){int index=i;m_View.Keys[i].onClick.AddListener(()=>{binding=index;conflict=-1;Refresh();m_View.Status.text="请按下“"+names[index]+"”的新按键；鼠标右键取消。";});}
            m_View.CancelRebind.onClick.AddListener(()=>{binding=conflict=-1;Refresh();});
            m_View.Replace.onClick.AddListener(()=>{if(binding<0 || conflict<0)return;var p=CrownPreferences.Current;p.Keys[conflict]=p.Keys[binding];p.Keys[binding]=requested;binding=conflict=-1;CrownPreferences.Save();Refresh();});
        }
        protected override void OnUiShow()
        {
            battle=EcsApi.GetSingletonRawComponent<CrownBattleComponent>();if(battle!=null){battle.UiBlockers++;if(battle.State.Phase==CrownPhase.Handoff){Hide();return;}}
            binding=conflict=-1;Refresh();
        }
        protected override void OnUiHide(){if(battle!=null)battle.UiBlockers=Math.Max(0,battle.UiBlockers-1);battle=null;binding=conflict=-1;}
        protected override void OnUiUpdate(float deltaTime)
        {
            if(binding<0 || conflict>=0)return;
            if(Input.GetMouseButtonDown(1)){binding=-1;Refresh();return;}
            foreach(var key in keys)
            {
                if(key==KeyCode.None || key>=KeyCode.Mouse0 || !Input.GetKeyDown(key))continue;
                requested=key;var p=CrownPreferences.Current;conflict=Array.IndexOf(p.Keys,key);
                if(conflict>=0 && conflict!=binding){Refresh();m_View.Status.text="“"+key+"”已用于“"+names[conflict]+"”。替换将交换两个操作的键位。";return;}
                p.Keys[binding]=key;binding=conflict=-1;CrownPreferences.Save();Refresh();return;
            }
        }
        private void Change(int index)
        {
            var p=CrownPreferences.Current;
            switch(index)
            {
                case 0:p.Master=p.Master>=.99f?0:Mathf.Min(1,p.Master+.1f);break;
                case 1:p.Music=p.Music>=.99f?0:Mathf.Min(1,p.Music+.1f);break;
                case 2:p.Effects=p.Effects>=.99f?0:Mathf.Min(1,p.Effects+.1f);break;
                case 3:p.AnimationMode=(p.AnimationMode+1)%3;break;
                case 4:p.PanSpeed=p.PanSpeed>=1000?350:p.PanSpeed+150;break;
                case 5:p.ZoomSpeed=p.ZoomSpeed>=2?.5f:p.ZoomSpeed+.5f;break;
                case 6:p.Resolution=(p.Resolution+1)%3;CrownPreferences.ApplyDisplay();break;
                case 7:p.Fullscreen=!p.Fullscreen;CrownPreferences.ApplyDisplay();break;
            }
            CrownPreferences.Save();Refresh();
        }
        private void Refresh()
        {
            var p=CrownPreferences.Current;string[] labels={"主音量  "+Mathf.RoundToInt(p.Master*100)+"%","音乐  "+Mathf.RoundToInt(p.Music*100)+"%","音效  "+Mathf.RoundToInt(p.Effects*100)+"%","演出  "+new[]{"标准","2倍速","简化"}[p.AnimationMode],"平移速度  "+p.PanSpeed,"缩放速度  "+p.ZoomSpeed,"分辨率  "+new[]{"1280 × 720","1920 × 1080","2560 × 1440"}[p.Resolution],p.Fullscreen?"显示  全屏":"显示  窗口"};
            for(int i=0;i<labels.Length;i++)m_View.Options[i].GetComponentInChildren<TextMeshProUGUI>().text=labels[i];
            for(int i=0;i<names.Length;i++)m_View.Keys[i].GetComponentInChildren<TextMeshProUGUI>().text=names[i]+"  ["+p.Keys[i]+"]";
            m_View.Replace.gameObject.SetActive(conflict>=0);m_View.CancelRebind.gameObject.SetActive(binding>=0);
            m_View.Status.text="设置独立保存，读取战役不会覆盖设置。Shift + 切换部队键可反向选择。";
        }
    }
}
