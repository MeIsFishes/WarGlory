using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    [RequireComponent(typeof(Image))]
    public sealed class UiVillagePips : BbxUiItem, IMeshModifier
    {
        public Image Graphic;
        public RectTransform rectTransform=>(RectTransform)transform;
        private Color tintColor=Color.white;
        public int Sides=32,Count;
        public bool Vertical;
        public void Set(int count,Color tint){Count=Mathf.Clamp(count,0,3);tintColor=tint;Graphic.SetVerticesDirty();}
        public void ModifyMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;float step=(Vertical?r.height:r.width)/3;
            float radius=Mathf.Min(step,Vertical?r.width:r.height)*.44f;
            for(int point=0;point<3;point++)
            {
                var center=Vertical?new Vector2(r.center.x,r.yMax-step*(point+.5f)):new Vector2(r.xMin+step*(point+.5f),r.center.y);
                Disc(vh,center,radius,Color.black);
                Disc(vh,center,Mathf.Max(0,radius-1.2f),point<Count?tintColor:new Color(.18f,.19f,.2f,1));
            }
        }
        public void ModifyMesh(Mesh mesh){}
        private void Disc(VertexHelper vh,Vector2 center,float radius,Color tint)
        {
            int start=vh.currentVertCount;vh.AddVert(center,tint,Vector2.zero);
            for(int i=0;i<Sides;i++){float a=2*Mathf.PI*i/Sides+Mathf.PI*.5f;vh.AddVert(center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,tint,Vector2.zero);}
            for(int i=0;i<Sides;i++)vh.AddTriangle(start,start+1+i,start+1+(i+1)%Sides);
        }
    }
}
