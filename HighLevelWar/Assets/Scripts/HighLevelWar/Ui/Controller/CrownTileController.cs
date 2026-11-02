using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    // Terrain presentation only. Unit and settlement lifetime is independent of cells.
    public sealed class CrownTileController : CrownUiControllerBase<CrownTileView>
    {
        public void Bind(Vector2 offset,Sprite sprite,int turns,Material material)
        {
            ((RectTransform)m_View.transform).anchoredPosition=offset;
            m_View.Terrain.sprite=sprite;m_View.Terrain.material=material;
            m_View.Terrain.rectTransform.localRotation=Quaternion.Euler(0,0,turns*90);
        }
    }
}
