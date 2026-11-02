using BbxCommon;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownLoadingController : UiLoadingControllerBase<CrownLoadingView>
    {
        private bool failed;
        public bool IsFailure=>failed;
        private CrownBattleComponent battle;
        private CrownMapDefinition map;
        private CrownMapPreview preview;
        private float progress;
        private bool labelsResolved;
        private BbxCommon.Ui.UiLocText[] labels;
        protected override void OnUiInit()
        {
            new CrownTextSizing(m_View).Apply();
            labels=m_View.GetComponentsInChildren<BbxCommon.Ui.UiLocText>(true);
            m_View.Retry.onClick.AddListener(()=>HighLevelWarGameEngine.Instance.RetryLastLoad());
            m_View.Back.onClick.AddListener(()=>HighLevelWarGameEngine.Instance.ReturnAfterFailure());
        }
        protected override void OnUiOpen()
        {
            base.OnUiOpen();
            failed=false;progress=0;
            var front=EcsApi.GetSingletonRawComponent<CrownFrontEndComponent>();
            map=front==null?null:DataApi.GetData<CrownMapCatalogData>()?.Find(front.Setup.MapId);
            m_View.Preview.enabled=false;m_View.Fill.fillAmount=0;
            m_View.Retry.gameObject.SetActive(false);m_View.Back.gameObject.SetActive(false);
            RefreshText();
            if(map==null || DataApi.GetData<CrownPresentationData>()==null)return;
            try
            {
                preview=new CrownMapPreview(m_View.PreviewMaterials);
                m_View.Preview.sprite=preview.Render(map,DataApi.GetData<CrownMapCatalogData>(),DataApi.GetData<CrownPresentationData>());
                m_View.Preview.enabled=true;
            }
            catch(System.Exception error){Debug.LogException(error);ReleasePreview();}
        }
        protected override void OnUiShow()
        {
            LocApi.LanguageChanged+=OnLanguageChanged;
            RefreshText();
            transform.SetAsLastSibling();battle=EcsApi.GetSingletonRawComponent<CrownBattleComponent>();
            if(battle!=null)battle.UiBlockers++;
            base.OnUiShow();
        }
        protected override void OnUiHide()
        {
            LocApi.LanguageChanged-=OnLanguageChanged;
            if(battle!=null)battle.UiBlockers=System.Math.Max(0,battle.UiBlockers-1);
            battle=null;
        }
        private void ReleasePreview(){m_View.Preview.sprite=null;m_View.Preview.enabled=false;preview?.Dispose();preview=null;}
        protected override void OnUiClose(){LocApi.LanguageChanged-=OnLanguageChanged;ReleasePreview();map=null;}
        protected override void OnUiDestroy(){LocApi.LanguageChanged-=OnLanguageChanged;ReleasePreview();labels=null;}
        private void OnLanguageChanged(){if(this!=null && IsShown() && labels!=null)RefreshText();}
        private void RefreshText()
        {
            labelsResolved=true;
            foreach(var label in labels)
            {
                if(LocApi.GetLocText(label.LocKey)==label.LocKey)
                {
                    labelsResolved=false;
                    if(label.TmpText!=null)label.TmpText.text=string.Empty;
                }
                else label.SetLocText(label.LocKey);
            }
            if(failed)RefreshFailureText();
            else
            {
                m_View.Title.text=!labelsResolved?string.Empty:LocApi.GetLocText(map?.Name??"CROWN_TEXT_0678");
                m_View.Objective.text=!labelsResolved?string.Empty:LocApi.GetLocText(map?.Objective??"CROWN_TEXT_0679");
            }
            float height=Mathf.Max(150,m_View.Objective.GetPreferredValues(m_View.Objective.text,1000,0).y);
            m_View.Objective.rectTransform.sizeDelta=new Vector2(1000,height);
            m_View.Objective.rectTransform.anchoredPosition=new Vector2(-360,215-height*.5f);
            RefreshProgressText();
        }
        private void RefreshFailureText()
        {
            m_View.Title.text=labelsResolved?LocApi.GetLocText("CROWN_TEXT_0675"):string.Empty;
            m_View.Objective.text=labelsResolved?LocApi.GetLocText("CROWN_LOADING_FAILURE_MESSAGE")+LocApi.GetLocText("CROWN_TEXT_0676"):string.Empty;
        }
        public void ShowFailure()
        {
            Show();failed=true;RefreshText();
            m_View.Fill.fillAmount=0;m_View.Retry.gameObject.SetActive(true);m_View.Back.gameObject.SetActive(true);m_View.Back.interactable=DataApi.GetData<CrownMapCatalogData>()!=null;
        }
        private void RefreshProgressText()=>m_View.Progress.text=failed || !labelsResolved?string.Empty:LocApi.GetLocText("CROWN_TEXT_0677",Mathf.RoundToInt(progress*100));
        public override void OnLoading(float amount)
        {
            if(failed)return;
            progress=float.IsNaN(amount)||float.IsInfinity(amount)?0:Mathf.Clamp01(amount);
            m_View.Fill.fillAmount=progress;
            RefreshProgressText();
        }
    }
}
