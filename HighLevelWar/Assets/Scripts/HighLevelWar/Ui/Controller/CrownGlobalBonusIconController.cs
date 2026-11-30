using BbxCommon;
using BbxCommon.Ui;

namespace HighLevelWar
{
    public sealed class CrownGlobalBonusIconController : UiControllerBase<CrownGlobalBonusIconView>
    {
        public void Bind(ECrownUnitBonusKind kind)
        {
            m_View.Icon.sprite=ResourceApi.LoadSprite("Crown_Bonus_"+kind);
        }
    }
}
