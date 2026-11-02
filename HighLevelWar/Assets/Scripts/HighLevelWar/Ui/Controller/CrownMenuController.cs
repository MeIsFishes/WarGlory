using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownMenuController : CrownUiControllerBase<CrownMenuView>
    {
        private bool ready;
        protected override void OnCrownInit()
        {
            m_View.Skirmish.onClick.AddListener(()=>UiApi.GetUiController<CrownSetupController>().Show());
            m_View.MapEditor.onClick.AddListener(()=>{if(ready)HighLevelWarGameEngine.Instance.EnterMapEditorStageGroup();});
            m_View.Settings.onClick.AddListener(()=>{if(ready)UiApi.GetUiController<CrownSettingsController>().Show();});
            m_View.Quit.onClick.AddListener(()=>Application.Quit());
            m_View.Language.onClick.AddListener(()=>
            {
                CrownLocalization.SetLanguage(LocApi.GetCurrentLanguage()=="en_US"?"zh_CN":"en_US");
                RefreshLocalizedLabels();ready=false;
            });
        }
        protected override void OnCrownShow(){transform.SetAsLastSibling();ready=false;m_View.Skirmish.interactable=false;m_View.MapEditor.interactable=false;}
        protected override void OnCrownUpdate(float deltaTime)
        {
            if(ready || !HighLevelWarGameEngine.Instance.StageGroupReady || DataApi.GetData<CrownMapCatalogData>()==null || EcsApi.GetSingletonRawComponent<CrownFrontEndComponent>()==null)return;
            ready=true;m_View.Skirmish.interactable=true;m_View.MapEditor.interactable=true;
            for(int i=0;i<m_View.FactionEmblems.Length;i++)m_View.FactionEmblems[i].sprite=ResourceApi.LoadSprite(CrownFactionCsvData.Get((CrownFaction)i).EmblemKey);
            var front=EcsApi.GetSingletonRawComponent<CrownFrontEndComponent>();if(front.OpenSetup){front.OpenSetup=false;UiApi.GetUiController<CrownSetupController>().Show();}
        }

    }
}
