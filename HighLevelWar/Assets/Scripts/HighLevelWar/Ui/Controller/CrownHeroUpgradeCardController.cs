using System;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownHeroUpgradeCardController : CrownUiControllerBase<CrownHeroUpgradeCardView>
    {
        private CrownHeroUpgradeCsvData m_Option;
        private Action<CrownHeroUpgradeCsvData,RectTransform> m_Hover;
        private Action m_Exit;
        protected override void OnCrownInit()
        {
            m_View.Hover.AddCallback(EUiEvent.Hover,_=>m_Hover?.Invoke(m_Option,m_View.Icon.rectTransform));
            m_View.Hover.AddCallback(EUiEvent.PointerExit,_=>m_Exit?.Invoke());
        }
        public void Bind(CrownHeroUpgradeCsvData option,int index,Action<CrownHeroUpgradeCsvData,RectTransform> hover,Action exit,int row=0,int rows=1)
        {
            if(m_Option?.Id!=option.Id)m_Exit?.Invoke();
            m_Option=option;m_Hover=hover;m_Exit=exit;
            m_View.Name.text=option.DisplayName;
            m_View.Icon.sprite=ResourceApi.LoadSprite(option.IconKey);
            var content=(RectTransform)transform.parent;
            m_View.transform.position=content.TransformPoint(new Vector3(content.rect.xMin+54+index*108,((rows-1)*.5f-row)*140,0));
        }
        protected override void OnTypographyChanged(){if(m_Option!=null)m_View.Name.text=m_Option.DisplayName;}
        protected override void OnUiHide(){m_Exit?.Invoke();}
        protected override void OnUiClose(){m_Exit?.Invoke();m_Option=null;m_Hover=null;m_Exit=null;m_View.Icon.sprite=null;}
    }
}
