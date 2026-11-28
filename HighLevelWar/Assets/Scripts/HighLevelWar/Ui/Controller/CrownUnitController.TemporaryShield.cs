using UnityEngine;
namespace HighLevelWar
{
    public sealed partial class CrownUnitController
    {
        private int m_TemporaryShield;
        private float m_TemporaryShieldFeedback;
        private void ClearTemporaryShield()
        {
            m_TemporaryShield=0;m_TemporaryShieldFeedback=0;
            SetTemporaryShieldVisible(false);
            m_View.TemporaryShieldBadge.localScale=m_View.TemporaryShieldTextBadge.localScale=Vector3.one;
            m_View.TemporaryShieldGlow.enabled=false;
        }
        private void RefreshTemporaryShield(CrownUnitState unit,bool changed)
        {
            if(unit==null){ClearTemporaryShield();return;}
            int value=unit.TemporaryShield;
            if(changed){ClearTemporaryShield();m_TemporaryShield=value;}
            else if(value!=m_TemporaryShield){m_TemporaryShieldFeedback=.35f;m_TemporaryShield=value;}
            m_View.TemporaryShieldValue.text="+"+value;
            UpdateTemporaryShield(0);
        }
        private void SetTemporaryShieldVisible(bool visible)
        {
            if(m_View.TemporaryShieldBadge.gameObject.activeSelf==visible)return;
            m_View.TemporaryShieldBadge.gameObject.SetActive(visible);
            m_View.TemporaryShieldTextBadge.gameObject.SetActive(visible);
            RefreshStatusTextLayer();
        }
        private void UpdateTemporaryShield(float deltaTime)
        {
            m_TemporaryShieldFeedback=Mathf.Max(0,m_TemporaryShieldFeedback-deltaTime);
            bool visible=DrawnUnitId>=0 && HasDrawnUnit && (m_TemporaryShield>0 || m_TemporaryShieldFeedback>0);
            SetTemporaryShieldVisible(visible);
            var glow=m_View.TemporaryShieldGlow;
            glow.enabled=visible && m_TemporaryShieldFeedback>0;
            if(glow.enabled)
            {
                animationImages.Bind(glow,m_View.Unit.sprite);glow.rectTransform.sizeDelta=m_View.Unit.rectTransform.sizeDelta;
                glow.rectTransform.anchoredPosition=m_View.Unit.rectTransform.anchoredPosition;
                glow.rectTransform.localScale=m_View.Unit.rectTransform.localScale*1.035f;
                glow.color=new Color(1,.84f,.4f,.25f*m_TemporaryShieldFeedback/.35f);
            }
            if(!visible)return;
            float progress=m_TemporaryShieldFeedback/.35f;
            float alpha=m_TemporaryShield>0?1:progress;
            m_View.TemporaryShieldIcon.color=new Color(1,.84f,.4f,alpha);
            m_View.TemporaryShieldValue.color=new Color(1,1,1,alpha);
            m_View.TemporaryShieldBadge.localScale=m_View.TemporaryShieldTextBadge.localScale=Vector3.one*(1+.18f*Mathf.Sin(progress*Mathf.PI));
        }
    }
}
