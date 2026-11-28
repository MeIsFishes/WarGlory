using BbxCommon;

namespace HighLevelWar
{
    /// <summary>
    /// 游戏启动与完整 Stage 组合边界。
    /// </summary>
    public sealed class HighLevelWarGameEngine : GameEngineBase<HighLevelWarGameEngine>
    {
        public UnityEngine.Material UnitColorMaterial;
        private GameStage m_BaseStage;
        private GameStage m_MenuStage;
        public bool StageGroupReady {get;private set;}
        private CrownBattleStageStartupData lastRequest;
        private string loadingError;
        private bool recoverToMenu;
        private bool failedInitialStage;
        private bool inMenu;
        private bool lastRequestWasEditor;
        private bool ownsCursor;

        private void LateUpdate() { if(ownsCursor)CrownCursor.Tick(); }
        private void OnApplicationFocus(bool focused) { if(!focused)CrownCursor.RestoreSystemCursor(); }
        private void OnDisable() { if(ownsCursor)CrownCursor.Shutdown(); }

        protected override void OnAwake()
        {
#if CROWN_POINT_WORKER
            UnityEngine.Debug.unityLogger.filterLogType=UnityEngine.LogType.Warning;
            EnterPointSimulationStageGroup();
#else
            ownsCursor=true;
            BbxCommon.Ui.UiApi.SetCursorConfinement(true);
            SetLoadingUi<CrownLoadingController>();
            RegisterSystemOrder(
                typeof(InputSystem),
                typeof(CrownAudioSystem),
                typeof(CrownPageInputSystem),
                typeof(CrownProjectileSystem),
                typeof(CrownBattleSystem),
                typeof(CrownAiSystem),
                typeof(TaskSystem));

            EnterInitialStageGroup();
#endif
        }

#if CROWN_POINT_WORKER
        private void EnterPointSimulationStageGroup()
        {
            var stage=StageWrapper.CreateStage("CrownPointSimulation");
            stage.AddDataGroup("Crown");
            StageWrapper.SetActiveGameStage(stage);
        }
#endif

        /// <summary>
        /// 首次初始化必须保留的 GameStage Group 入口。真实模式建立后，以同样方式新增具名入口。
        /// </summary>
        public void EnterInitialStageGroup()
        {
            if(StageGroupReady && inMenu && m_MenuStage!=null)return;
            if(m_MenuStage!=null && !StageGroupReady)return;
            StageGroupReady=false;
            m_BaseStage ??= CrownStages.CreateBaseStage(this);
            m_MenuStage ??= CrownStages.CreateMenuStage(this);
            StageWrapper.SetActiveGameStage(m_BaseStage,m_MenuStage);
        }

        public void EnterBattleStageGroup(CrownBattleStageStartupData startupData)
        {
            if(!StageGroupReady)return;
            lastRequestWasEditor=false;
            lastRequest=startupData?.CreateSnapshot();
            try
            {
                if(lastRequest==null)throw new System.ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0000"));lastRequest.ValidateStructure();
                var map=DataApi.GetData<CrownMapCatalogData>()?.Find(lastRequest.MapId);if(map==null)throw new System.ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0001")+lastRequest.MapId);map.Validate();
            }
            catch(System.Exception error){loadingError=error.Message;UnityEngine.Debug.LogException(error);GetLoadingUi<CrownLoadingController>().ShowFailure();return;}
            loadingError=null;failedInitialStage=false;
            m_BaseStage ??= CrownStages.CreateBaseStage(this);
            var front=EcsApi.GetSingletonRawComponent<CrownFrontEndComponent>();
            if(front!=null)front.Setup=startupData.CreateSnapshot();
            var battleStage=CrownStages.CreateBattleStage(this,startupData);
            StageGroupReady=false;
            StageWrapper.SetActiveGameStage(m_BaseStage,battleStage);
        }
        public void EnterMapEditorStageGroup()
        {
            if (!StageGroupReady) return;
            lastRequestWasEditor = true; loadingError = null; failedInitialStage = false;
            m_BaseStage ??= CrownStages.CreateBaseStage(this);
            var editorStage = CrownStages.CreateMapEditorStage(this);
            StageGroupReady = false;
            StageWrapper.SetActiveGameStage(m_BaseStage, editorStage);
        }
        protected override void OnStageLoadingCompleted(System.Collections.Generic.IReadOnlyList<GameStage> activeStages)
        {
#if CROWN_POINT_WORKER
            if(!StageGroupReady && !failedInitialStage)
            {
                StageGroupReady=true;
                UnityEngine.Application.Quit(CrownPointWorker.Run());
            }
#else
            StageGroupReady=true;
            inMenu=false;foreach(var stage in activeStages)if(stage.StageName=="CrownMenuStage")inMenu=true;
            if(recoverToMenu){recoverToMenu=false;EnterInitialStageGroup();return;}
            if(loadingError!=null)GetLoadingUi<CrownLoadingController>().ShowFailure();
#endif
        }
        protected override bool OnStageLoadingFailed(GameStage stage,System.Exception exception)
        {
#if CROWN_POINT_WORKER
            failedInitialStage=true;
            UnityEngine.Debug.LogException(exception);
            UnityEngine.Application.Quit(1);
            return true;
#else
            loadingError=exception.Message;failedInitialStage=stage.StageName!="CrownBattleStage" && stage.StageName!="CrownMapEditorStage";recoverToMenu=!failedInitialStage && EcsApi.GetSingletonRawComponent<CrownFrontEndComponent>()!=null;
            UnityEngine.Debug.LogException(exception);return true;
#endif
        }
        public void RetryLastLoad()
        {
            if(!StageGroupReady)return;loadingError=null;GetLoadingUi<CrownLoadingController>().Close();
            if(lastRequestWasEditor && !failedInitialStage)EnterMapEditorStageGroup();
            else if(lastRequest!=null && !failedInitialStage)EnterBattleStageGroup(lastRequest);else{failedInitialStage=false;m_BaseStage=null;m_MenuStage=null;EnterInitialStageGroup();}
        }
        public void ReturnAfterFailure()
        {
            if(!StageGroupReady)return;loadingError=null;GetLoadingUi<CrownLoadingController>().Close();EnterInitialStageGroup();
        }
    }
}
