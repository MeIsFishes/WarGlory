using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    [RequireComponent(typeof(Image))]
    public sealed class UiCrownLaurel : BbxUiItem, IMeshModifier
    {
        public void ModifyMesh(VertexHelper mesh)
        {
            if(!enabled)return;
            mesh.Clear();
            var r=((RectTransform)transform).rect;
            Color tint=GetComponent<Image>().color;
            void Leaf(Vector2 root,Vector2 tip,float width,float bend)
            {
                Vector2 axis=tip-root;
                Vector2 normal=new Vector2(-axis.y,axis.x).normalized;
                for(int i=0;i<=8;i++)
                {
                    float t=i/8f,arc=4*t*(1-t);
                    Vector2 point=root+axis*t+normal*(arc*bend);
                    int n=mesh.currentVertCount;
                    mesh.AddVert(point-normal*(arc*width),tint,Vector2.zero);
                    mesh.AddVert(point+normal*(arc*width),tint,Vector2.zero);
                    if(i==0)continue;
                    mesh.AddTriangle(n-2,n-1,n);mesh.AddTriangle(n,n-1,n+1);
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                Vector2 At(float degrees)
                {
                    float angle=degrees*Mathf.Deg2Rad;
                    return r.center+new Vector2(side*(130+95*Mathf.Cos(angle)),39-99*Mathf.Sin(angle));
                }
                for(int i=0;i<8;i++)
                {
                    float a=10+i*10;
                    Vector2 node=At(a);
                    Vector2 up=(At(a-1)-node).normalized;
                    Vector2 outwards=new Vector2(side*up.y,-side*up.x);
                    Leaf(node,node+up*27+outwards*15,5,side*2);
                    Leaf(node,node+up*24-outwards*13,4,-side*2);
                    Leaf(At(a-1),At(a+12),1.3f,0);
                }
                Leaf(At(10),At(10)+Vector2.up*34,5,side*2);
            }
        }

        public void ModifyMesh(Mesh mesh)
        {
            using var buffer=new VertexHelper();
            ModifyMesh(buffer);buffer.FillMesh(mesh);
        }
    }
}
