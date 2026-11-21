using UnityEngine;

namespace HighLevelWar
{
    public sealed class CrownCombatLineController : CrownUiControllerBase<CrownCombatLineView>
    {
        public string Text=>m_View.Text.text;
        public void Bind(string text)
        {
            m_View.Text.text=text;
            float height=Mathf.Max(22,m_View.Text.GetPreferredValues(text,279,0).y);
            ((RectTransform)transform).sizeDelta=new Vector2(279,height);
            ((RectTransform)m_View.transform).sizeDelta=new Vector2(279,height);
        }
        protected override void OnUiClose(){m_View.Text.text="";}
    }
}
