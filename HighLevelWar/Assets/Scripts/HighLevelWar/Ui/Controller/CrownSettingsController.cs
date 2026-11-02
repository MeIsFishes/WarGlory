using System;
using BbxCommon;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownSettingsController : CrownUiControllerBase<CrownSettingsView>
    {
        private CrownBattleComponent battle;
        private int binding=-1,conflict=-1;
        private int tab;
        private float saveDelay=-1;
        private bool displayPending,proposedFullscreen;
        private int proposedResolution,previousWidth,previousHeight,shownSeconds=-1;
        private FullScreenMode previousDisplayMode;
        private float displayDeadline;
        private GameObject previousDisplaySelection;
        private KeyCode requested;
        public bool IsRebinding=>binding>=0;
        private static readonly KeyCode[] keys=(KeyCode[])Enum.GetValues(typeof(KeyCode));
        private static readonly string[] names={"CROWN_TEXT_0725","CROWN_TEXT_0726","CROWN_TEXT_0727","CROWN_TEXT_0728","CROWN_TEXT_0729","CROWN_TEXT_0730","CROWN_TEXT_0731","CROWN_TEXT_0150"};
        protected override void OnCrownInit()
        {
            for(int i=0;i<m_View.FactionEmblems.Length;i++)m_View.FactionEmblems[i].sprite=ResourceApi.LoadSprite(CrownFactionCsvData.Get((CrownFaction)i).EmblemKey);
            m_View.Back.onClick.AddListener(()=>{CrownPreferences.Save();Hide();});
            m_View.KeepDisplay.onClick.AddListener(()=>FinishDisplayPreview(true));
            m_View.RevertDisplay.onClick.AddListener(()=>FinishDisplayPreview(false));
            for(int i=0;i<m_View.Tabs.Length;i++){int index=i;m_View.Tabs[i].onClick.AddListener(()=>{tab=index;binding=conflict=-1;Refresh();});}
            m_View.Reset.onClick.AddListener(()=>
            {
                if(displayPending)return;
                CrownPreferences.Reset(true);binding=conflict=-1;Refresh();
                var defaults=new CrownPreferenceData();var p=CrownPreferences.Current;
                if(p.Resolution!=defaults.Resolution || p.Fullscreen!=defaults.Fullscreen)
                    BeginDisplayPreview(defaults.Resolution,defaults.Fullscreen);
            });
            for(int i=0;i<m_View.Options.Length;i++){int index=i;if(m_View.Options[i]!=null)m_View.Options[i].onClick.AddListener(()=>Change(index));}
            for(int i=0;i<m_View.Values.Length;i++){int index=i;if(m_View.Values[i]!=null)m_View.Values[i].onValueChanged.AddListener(value=>ChangeValue(index,value));}
            for(int i=0;i<m_View.Keys.Length;i++){int index=i;m_View.Keys[i].onClick.AddListener(()=>{binding=index;conflict=-1;Refresh();m_View.Status.text=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0733")+BbxCommon.LocApi.GetLocText(names[index])+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0734");});}
            m_View.CancelRebind.onClick.AddListener(()=>{binding=conflict=-1;Refresh();});
            m_View.Replace.onClick.AddListener(()=>{if(binding<0 || conflict<0)return;var p=CrownPreferences.Current;p.Keys[conflict]=p.Keys[binding];p.Keys[binding]=requested;binding=conflict=-1;CrownPreferences.Save();Refresh();});
        }
        protected override void OnCrownShow()
        {transform.SetAsLastSibling();
            battle=EcsApi.GetSingletonRawComponent<CrownBattleComponent>();if(battle!=null){battle.UiBlockers++;}
            binding=conflict=-1;m_View.DisplayPreview.SetActive(false);Refresh();
        }
        protected override void OnUiHide(){FinishDisplayPreview(false);if(saveDelay>=0){CrownPreferences.Save();saveDelay=-1;}if(battle!=null)battle.UiBlockers=Math.Max(0,battle.UiBlockers-1);battle=null;binding=conflict=-1;}
        protected override void OnCrownUpdate(float deltaTime)
        {
            if(saveDelay>=0){saveDelay-=deltaTime;if(saveDelay<0)CrownPreferences.Save();}
            if(displayPending)
            {
                if(Time.realtimeSinceStartup>=displayDeadline)FinishDisplayPreview(false);
                else RefreshDisplayPreview();
                return;
            }
            if(binding<0 || conflict>=0)return;
            foreach(var key in keys)
            {
                if(key==KeyCode.None || key>=KeyCode.Mouse0 || !Input.GetKeyDown(key))continue;
                AcceptBindingKey(key);return;
            }
        }
        // Both keyboard polling and input replay use the same pending UI transaction.
        public bool AcceptBindingKey(KeyCode key)
        {
            if(!IsShown() || displayPending || binding<0 || conflict>=0 || key==KeyCode.None || key>=KeyCode.Mouse0 || !Enum.IsDefined(typeof(KeyCode),key))return false;
            var front=EcsApi.GetSingletonRawComponent<CrownFrontEndComponent>();
            if(front!=null)front.UiInputConsumedFrame=Time.frameCount;
            requested=key;var p=CrownPreferences.Current;conflict=Array.IndexOf(p.Keys,key);
            if(conflict>=0 && conflict!=binding)
            {
                Refresh();m_View.Status.text="“"+key+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0735")+BbxCommon.LocApi.GetLocText(names[conflict])+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0736");return true;
            }
            p.Keys[binding]=key;binding=conflict=-1;CrownPreferences.Save();Refresh();return true;
        }
        private void ChangeValue(int index,float value)
        {
            var p=CrownPreferences.Current;
            switch(index)
            {
                case 0:p.Master=value;AudioListener.volume=value;break;
                case 1:p.Music=value;break;
                case 2:p.Effects=value;break;
                case 4:p.PanSpeed=value;break;
                case 5:p.ZoomSpeed=value;break;
                case 9:p.Flash=value;break;
                default:return;
            }
            // Apply immediately; coalesce disk writes while a pointer drags the slider.
            saveDelay=.25f;RefreshValues();
        }
        private void Change(int index)
        {
            if(displayPending)return;
            var p=CrownPreferences.Current;
            if(index==6 || index==7){BeginDisplayPreview(index==6?(p.Resolution+1)%3:p.Resolution,index==7?!p.Fullscreen:p.Fullscreen);return;}
            switch(index)
            {
                case 3:p.AnimationMode=(p.AnimationMode+1)%3;break;
                case 8:p.Shake=!p.Shake;break;
            }
            CrownPreferences.Save();Refresh();
        }
        private void BeginDisplayPreview(int resolution,bool fullscreen)
        {
            var events=UnityEngine.EventSystems.EventSystem.current;
            previousDisplaySelection=events==null?null:events.currentSelectedGameObject;
            previousWidth=Screen.width;previousHeight=Screen.height;previousDisplayMode=Screen.fullScreenMode;
            proposedResolution=resolution;proposedFullscreen=fullscreen;
            displayPending=true;displayDeadline=Time.realtimeSinceStartup+15;shownSeconds=-1;
            m_View.DisplayPreview.SetActive(true);m_View.DisplayPreview.transform.SetAsLastSibling();
            if(events!=null)events.SetSelectedGameObject(m_View.RevertDisplay.gameObject);
            RefreshDisplayPreview();CrownPreferences.PreviewDisplay(proposedResolution,proposedFullscreen);
        }
        public bool CancelDisplayPreview()
        {if(!displayPending)return false;FinishDisplayPreview(false);return true;}
        private void RefreshDisplayPreview()
        {
            int seconds=Mathf.Max(0,Mathf.CeilToInt(displayDeadline-Time.realtimeSinceStartup));
            if(seconds==shownSeconds)return;shownSeconds=seconds;
            string resolution=new[]{"1280 × 720","1920 × 1080","2560 × 1440"}[proposedResolution];
            m_View.DisplayMessage.text=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0737")+resolution+" · "+(proposedFullscreen?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0738"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0739"))+"\n"+seconds+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0740");
        }
        private void FinishDisplayPreview(bool keep)
        {
            if(!displayPending)return;
            keep=keep && Time.realtimeSinceStartup<displayDeadline;
            displayPending=false;
            if(keep)
            {
                var p=CrownPreferences.Current;p.Resolution=proposedResolution;p.Fullscreen=proposedFullscreen;CrownPreferences.Save();
            }
            else Screen.SetResolution(previousWidth,previousHeight,previousDisplayMode);
            m_View.DisplayPreview.SetActive(false);Refresh();
            var events=UnityEngine.EventSystems.EventSystem.current;
            if(events!=null && IsShown())events.SetSelectedGameObject(previousDisplaySelection!=null && previousDisplaySelection.activeInHierarchy?previousDisplaySelection:m_View.Reset.gameObject);
            previousDisplaySelection=null;
            m_View.Status.text=keep?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0741"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0742");
        }
        private void Refresh()
        {
            var p=CrownPreferences.Current;
            string[] labels={null,null,null,new[]{BbxCommon.LocApi.GetLocText("CROWN_TEXT_0743"),BbxCommon.LocApi.GetLocText("CROWN_TEXT_0744"),BbxCommon.LocApi.GetLocText("CROWN_TEXT_0745")}[p.AnimationMode],null,null,new[]{"1280 × 720","1920 × 1080","2560 × 1440"}[p.Resolution],p.Fullscreen?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0738"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0739"),p.Shake?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0746"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0747"),null};
            for(int i=0;i<m_View.Pages.Length;i++){m_View.Pages[i].SetActive(i==tab);m_View.Tabs[i].interactable=i!=tab;}
            for(int i=0;i<labels.Length;i++)if(m_View.Options[i]!=null)m_View.Options[i].GetComponentInChildren<TextMeshProUGUI>().text=labels[i];
            RefreshValues();
            for(int i=0;i<names.Length;i++)m_View.Keys[i].GetComponentInChildren<TextMeshProUGUI>().text=BbxCommon.LocApi.GetLocText(names[i])+"  ["+p.Keys[i]+"]";
            m_View.Replace.gameObject.SetActive(conflict>=0);m_View.CancelRebind.gameObject.SetActive(binding>=0);
            m_View.Status.text=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0748");
        }
        private void RefreshValues()
        {
            var p=CrownPreferences.Current;
            SetValue(0,p.Master,Mathf.RoundToInt(p.Master*100)+"%");
            SetValue(1,p.Music,Mathf.RoundToInt(p.Music*100)+"%");
            SetValue(2,p.Effects,Mathf.RoundToInt(p.Effects*100)+"%");
            SetValue(4,p.PanSpeed,Mathf.RoundToInt(p.PanSpeed).ToString());
            SetValue(5,p.ZoomSpeed,p.ZoomSpeed.ToString("0.00"));
            SetValue(9,p.Flash,Mathf.RoundToInt(p.Flash*100)+"%");
        }
        private void SetValue(int index,float value,string label)
        {m_View.Values[index].SetValueWithoutNotify(value);m_View.ValueLabels[index].text=label;}
    }
}
