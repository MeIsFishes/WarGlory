using BbxCommon.Ui;
using UnityEngine;

namespace HighLevelWar
{
    public sealed class UiPathShape : BbxUiItem
    {
        private static readonly int KindId=Shader.PropertyToID("_CrownHintKind");
        private static readonly int DirectionsId=Shader.PropertyToID("_CrownHintDirections");
        private static readonly int GeometryId=Shader.PropertyToID("_CrownHintGeometry");
        private static readonly int OutlineId=Shader.PropertyToID("_CrownHintOutline");
        private static readonly int HighlightId=Shader.PropertyToID("_CrownHintHighlight");
        private static readonly int FillId=Shader.PropertyToID("_CrownHintFill");

        public SpriteRenderer Renderer;
        private MaterialPropertyBlock properties;
        private Vector2 from,to;
        private float width;
        private Color outline,highlight,fill;
        private int kind;

        public void Set(Vector2 incoming,Vector2 outgoing,bool endpoint,float bodyWidth,Color border,Color light,Color body)
            =>Draw(endpoint && incoming.sqrMagnitude>0?2:1,incoming.normalized,outgoing.normalized,bodyWidth,border,light,body);

        public void SetLink(Vector2 start,Vector2 end,float bodyWidth,Color border,Color light,Color body)
            =>Draw(3,start,end,bodyWidth,border,light,body);

        private void Draw(int mode,Vector2 start,Vector2 end,float bodyWidth,Color border,Color light,Color body)
        {
            bool link=mode==3;
            var delta=end-start;
            bool visible=!link || delta.sqrMagnitude>=.001f;
            Renderer.enabled=visible;
            if(!visible)return;
            if(kind==mode && from==start && to==end && width==bodyWidth && outline==border && highlight==light && fill==body)return;
            kind=mode;from=start;to=end;width=bodyWidth;outline=border;highlight=light;fill=body;
            float length=link?delta.magnitude:0;
            var size=link?new Vector2(length,Mathf.Max(bodyWidth+3,Mathf.Min(10,length*.3f)*1.4f)):
                Vector2.one*(49+Mathf.Max(0,(bodyWidth+3)-32));
            var drawing=Renderer.transform;
            var bounds=Renderer.sprite.bounds.size;
            drawing.localScale=new Vector3(size.x/bounds.x,size.y/bounds.y,1);
            drawing.localPosition=link?(Vector3)((start+end)*.5f):Vector3.zero;
            drawing.localRotation=link?Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg):Quaternion.identity;
            properties??=new MaterialPropertyBlock();
            properties.SetFloat(KindId,mode);
            properties.SetVector(DirectionsId,new Vector4(start.x,start.y,end.x,end.y));
            properties.SetVector(GeometryId,new Vector4(size.x,size.y,bodyWidth,0));
            properties.SetColor(OutlineId,border);
            properties.SetColor(HighlightId,light);
            properties.SetColor(FillId,body);
            Renderer.SetPropertyBlock(properties);
        }
    }
}
