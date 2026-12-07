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
            m_View.Terrain.color=Color.white;
            m_View.Terrain.sprite=sprite;m_View.Terrain.material=material;
            m_View.Terrain.rectTransform.localRotation=Quaternion.Euler(0,0,turns*90);
            m_View.Terrain.rectTransform.sizeDelta=Vector2.one*48;
            m_View.Terrain.uvRect=new Rect(0,0,1,1);m_View.Terrain.Renderer.sortingOrder=CrownSpriteOrder.Ground;
        }
        public void BindForest(CrownForestTemplatePlacement placement,CrownMapDefinition map,Material material,Sprite sprite,RectTransform row,int order)
        {
            var rect=placement.DrawRect;
            var root=(RectTransform)m_View.transform;
            if(root.parent!=row)root.SetParent(row,false);
            root.anchoredPosition=new Vector2(
                (rect.center.x-map.Width*.5f)*48,(map.Height*.5f-rect.center.y)*48);
            m_View.Terrain.SetTextureFrame(sprite);
            m_View.Terrain.material=material;m_View.Terrain.uvRect=placement.SourceUv;
            m_View.Terrain.rectTransform.localRotation=Quaternion.identity;
            m_View.Terrain.rectTransform.sizeDelta=rect.size*48;
            m_View.Terrain.Renderer.sortingOrder=order;
            m_View.Terrain.Refresh();
        }
        internal void SetForestOpacity(float opacity)=>m_View.Terrain.color=new Color(1,1,1,opacity);
        public void BindRock(CrownCell cell,CrownMapDefinition map,Material material)
        {
            Bind(new Vector2((cell.X+.5f-map.Width*.5f)*48,(map.Height*.5f-cell.Y-.5f)*48),
                BbxCommon.ResourceApi.LoadSprite("Crown_Terrain_Plain_Quiet"),0,material);
            m_View.Terrain.rectTransform.sizeDelta=Vector2.one*(48*1.3f);
            m_View.Terrain.Renderer.sortingOrder=CrownSpriteOrder.Ground+1+cell.Y;
            m_View.Terrain.Refresh();
        }
    }
}
