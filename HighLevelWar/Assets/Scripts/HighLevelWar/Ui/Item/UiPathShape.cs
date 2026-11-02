using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    // Uses the owning Image's canvas, clipping and material; no extra draw objects.
    [RequireComponent(typeof(Image))]
    public sealed class UiPathShape : BbxUiItem, IMeshModifier
    {
        public Image Graphic;
        private Vector2 incoming,outgoing;
        private bool endpoint;
        private bool link;
        private float width=16;
        private Color outline,highlight,fill;
        public void Set(Vector2 from,Vector2 to,bool end,float bodyWidth,Color border,Color light,Color body)
        {
            bool wasLink=link;link=false;
            if(!wasLink && incoming==from && outgoing==to && endpoint==end && width==bodyWidth && outline==border && highlight==light && fill==body)return;
            incoming=from;outgoing=to;endpoint=end;width=bodyWidth;outline=border;highlight=light;fill=body;
            Graphic.SetVerticesDirty();
        }
        public void SetLink(Vector2 from,Vector2 to,float bodyWidth,Color border,Color light,Color body)
        {
            if(link && incoming==from && outgoing==to && width==bodyWidth && outline==border && highlight==light && fill==body)return;
            link=true;incoming=from;outgoing=to;endpoint=true;width=bodyWidth;
            outline=border;highlight=light;fill=body;Graphic.SetVerticesDirty();
        }
        public void ModifyMesh(VertexHelper mesh)
        {
            mesh.Clear();
            for(int layer=0;layer<3;layer++)
            {
                Color color=layer==0?outline:layer==1?highlight:fill;
                float half=(width+3-layer*1.5f)*.5f;
                if(link)
                {
                    var delta=outgoing-incoming;if(delta.sqrMagnitude<.001f)continue;
                    var forward=delta.normalized;var side=new Vector2(-forward.y,forward.x);
                    float head=Mathf.Min(10-layer,delta.magnitude*.3f);
                    Segment(mesh,incoming,outgoing-forward*head,half,color);
                    Triangle(mesh,outgoing,outgoing-forward*head*1.5f+side*head*.7f,
                        outgoing-forward*head*1.5f-side*head*.7f,color);
                    continue;
                }
                if(endpoint && incoming.sqrMagnitude>0)
                {
                    var forward=-incoming.normalized;var side=new Vector2(-forward.y,forward.x);
                    Segment(mesh,incoming.normalized*24.5f,-forward*6,half,color);
                    float head=16-layer*1.5f;
                    Triangle(mesh,forward*(14-layer*1.5f),-forward*8+side*head,-forward*8-side*head,color);
                }
                else if(incoming.sqrMagnitude>0 && outgoing.sqrMagnitude>0 && Mathf.Abs(Vector2.Dot(incoming.normalized,outgoing.normalized))<.1f)
                {
                    const float radius=16;
                    var from=incoming.normalized;var to=outgoing.normalized;
                    Segment(mesh,from*24.5f,from*radius,half,color);
                    var center=(from+to)*radius;
                    const int steps=12;int start=mesh.currentVertCount;
                    for(int i=0;i<=steps;i++)
                    {
                        float angle=i*Mathf.PI*.5f/steps;
                        var radial=-to*Mathf.Cos(angle)-from*Mathf.Sin(angle);
                        mesh.AddVert(center+radial*(radius-half),color,Vector2.zero);
                        mesh.AddVert(center+radial*(radius+half),color,Vector2.zero);
                        if(i==0)continue;
                        int previous=start+(i-1)*2,current=start+i*2;
                        mesh.AddTriangle(previous,previous+1,current);mesh.AddTriangle(previous+1,current+1,current);
                    }
                    Segment(mesh,to*radius,to*24.5f,half,color);
                }
                else
                {
                    if(incoming.sqrMagnitude>0)Segment(mesh,Vector2.zero,incoming.normalized*24.5f,half,color);
                    if(outgoing.sqrMagnitude>0)Segment(mesh,Vector2.zero,outgoing.normalized*24.5f,half,color);
                    Quad(mesh,new Vector2(-half,-half),new Vector2(-half,half),new Vector2(half,half),new Vector2(half,-half),color);
                }
            }
        }
        public void ModifyMesh(Mesh mesh)
        {
            using(var helper=new VertexHelper()){ModifyMesh(helper);helper.FillMesh(mesh);}
        }
        private static void Segment(VertexHelper mesh,Vector2 from,Vector2 to,float half,Color color)
        {
            var axis=(to-from).normalized;var side=new Vector2(-axis.y,axis.x)*half;
            Quad(mesh,from-side,from+side,to+side,to-side,color);
        }
        private static void Quad(VertexHelper mesh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
        {
            int start=mesh.currentVertCount;
            mesh.AddVert(a,color,Vector2.zero);mesh.AddVert(b,color,Vector2.zero);mesh.AddVert(c,color,Vector2.zero);mesh.AddVert(d,color,Vector2.zero);
            mesh.AddTriangle(start,start+1,start+2);mesh.AddTriangle(start,start+2,start+3);
        }
        private static void Triangle(VertexHelper mesh,Vector2 a,Vector2 b,Vector2 c,Color color)
        {
            int start=mesh.currentVertCount;
            mesh.AddVert(a,color,Vector2.zero);mesh.AddVert(b,color,Vector2.zero);mesh.AddVert(c,color,Vector2.zero);mesh.AddTriangle(start,start+1,start+2);
        }
    }
}
