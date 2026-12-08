using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class UiVillagePips : BbxUiItem,IUiOpen
    {
        private static readonly int PipsId=Shader.PropertyToID("_SettlementPips");
        public SpriteRenderer Renderer;
        public RectTransform rectTransform=>(RectTransform)transform;
        public bool Vertical;
        private int count;
        private MaterialPropertyBlock properties;
        private Vector4 lastPips;

        public void OnUiOpen(UiControllerBase controller)=>Refresh();
        private void OnEnable()=>Refresh();
        private void OnRectTransformDimensionsChange()=>Refresh();

        public void Set(int filled,Color tint)
        {
            count=Mathf.Clamp(filled,0,3);
            if(Renderer.color!=tint)Renderer.color=tint;
            Refresh();
        }
        private void Refresh()
        {
            if(Renderer==null || Renderer.sprite==null)return;
            var rect=rectTransform.rect;
            var pips=new Vector4(Vertical?-1:1,count,rect.width,rect.height);
            if(properties!=null && lastPips==pips && Renderer.transform.localPosition==(Vector3)rect.center)return;
            var size=Renderer.sprite.bounds.size;
            Renderer.transform.localScale=new Vector3(rect.width/size.x,rect.height/size.y,1);
            Renderer.transform.localPosition=rect.center;
            properties??=new MaterialPropertyBlock();
            lastPips=pips;
            properties.SetVector(PipsId,pips);
            Renderer.SetPropertyBlock(properties);
        }
    }
}
