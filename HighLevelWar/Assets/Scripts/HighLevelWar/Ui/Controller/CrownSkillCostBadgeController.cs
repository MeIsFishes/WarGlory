using UnityEngine;

namespace HighLevelWar
{
    public sealed class CrownSkillCostBadgeController : CrownUiControllerBase<CrownSkillCostBadgeView>
    {
        public void Bind(Texture texture,Rect uv,int amount)
        {
            m_View.Icon.texture=texture;
            m_View.Icon.uvRect=uv;
            m_View.Amount.text=amount.ToString();
        }

        protected override void OnUiClose()
        {
            m_View.Icon.texture=null;
            m_View.Amount.text=string.Empty;
        }
    }
}
