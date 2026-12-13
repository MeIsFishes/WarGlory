using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    // Terrain presentation only. Unit and settlement lifetime is independent of cells.
    public sealed class CrownTileController : CrownUiControllerBase<CrownTileView>
    {
        private bool forestShadow;
        public void Bind(Vector2 offset,Sprite sprite,int turns,Material material)
        {
            m_View.GroundShadow.enabled=false;
            ((RectTransform)m_View.transform).anchoredPosition=offset;
            m_View.Terrain.color=Color.white;
            m_View.Terrain.sprite=sprite;m_View.Terrain.material=material;
            m_View.Terrain.rectTransform.localRotation=Quaternion.Euler(0,0,turns*90);
            m_View.Terrain.rectTransform.sizeDelta=Vector2.one*48;
            m_View.Terrain.uvRect=new Rect(0,0,1,1);m_View.Terrain.Renderer.sortingOrder=CrownSpriteOrder.AuthoredTerrain;
        }
        public void BindForest(CrownForestTemplatePlacement placement,CrownMapDefinition map,Material material,Sprite sprite,RectTransform row,int order)
        {
            var rect=placement.DrawRect;
            var root=(RectTransform)m_View.transform;
            if(root.parent!=row)root.SetParent(row,false);
            root.anchoredPosition=new Vector2(
                (rect.center.x-map.Width*.5f)*48,(map.Height*.5f-rect.center.y)*48);
            forestShadow=!placement.NoShadow;
            if(forestShadow)
            {
                var rootOffset=placement.Foot-rect.center;
                var foot=new Vector2(rootOffset.x,-rootOffset.y)*48;
                float height=(placement.Foot.y-rect.yMin)*48;
                float thickness=Mathf.Clamp(rect.width*26,12,36);
                var shadow=m_View.GroundShadow;
                shadow.rectTransform.anchoredPosition=CrownGroundShadow.Project(shadow,foot,height,thickness,42);
            }
            SetForestColor(Color.white,1);
            if(forestShadow)m_View.GroundShadow.Refresh();
            m_View.Terrain.SetTextureFrame(sprite);
            m_View.Terrain.material=material;m_View.Terrain.uvRect=placement.SourceUv;
            m_View.Terrain.rectTransform.localRotation=Quaternion.identity;
            m_View.Terrain.rectTransform.sizeDelta=rect.size*48;
            m_View.Terrain.Renderer.sortingOrder=order;
            m_View.Terrain.Refresh();
        }
        protected override void OnUiClose()
        {
            if(!m_Destroying)m_View.GroundShadow.enabled=false;
        }
        internal void SetForestColor(Color tint,float opacity)
        {
            tint.a=opacity;
            m_View.Terrain.color=tint;
            var shadow=m_View.GroundShadow;
            shadow.color=new Color(.06f,.09f,.12f,.60f*opacity);
            shadow.enabled=forestShadow && opacity>0;
        }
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
