using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    [RequireComponent(typeof(Image))]
    public sealed class UiCombatRollIcon : BbxUiItem,IMeshModifier
    {
        public void ModifyMesh(VertexHelper mesh)
        {
            mesh.Clear();var rect=((RectTransform)transform).rect;var color=GetComponent<Image>().color;
            Vector2 Point(Vector2 p)=>rect.min+new Vector2(p.x/64*rect.width,(52-p.y)/52*rect.height);
            Vector2 Bezier(Vector2 a,Vector2 b,Vector2 c,Vector2 d,float t)
            {float u=1-t;return u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d;}
            for(int i=0;i<=18;i++)
            {
                float t=i/18f;
                var inner=Bezier(new Vector2(2,48),new Vector2(22,48),new Vector2(35,37),new Vector2(40,21),t);
                var outer=Bezier(new Vector2(2,48),new Vector2(24,53),new Vector2(40,43),new Vector2(49,25),t);
                mesh.AddVert(Point(inner),color,Vector2.zero);mesh.AddVert(Point(outer),color,Vector2.zero);
                if(i>0){int k=i*2;mesh.AddTriangle(k-2,k-1,k);mesh.AddTriangle(k-1,k+1,k);}
            }
            int start=mesh.currentVertCount;
            mesh.AddVert(Point(new Vector2(28,20)),color,Vector2.zero);mesh.AddVert(Point(new Vector2(51,2)),color,Vector2.zero);mesh.AddVert(Point(new Vector2(63,29)),color,Vector2.zero);
            mesh.AddTriangle(start,start+1,start+2);
        }
        public void ModifyMesh(Mesh mesh)
        {using(var helper=new VertexHelper()){ModifyMesh(helper);helper.FillMesh(mesh);}}
    }
}
