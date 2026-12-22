using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HighLevelWar
{
    // Compose the frame in canvas pixels. Resizing cannot stretch its bevels or the two edge marks.
    [RequireComponent(typeof(Image))]
    public sealed class UiCrownSurface : BbxUiItem, IMeshModifier, IUiUpdate,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler
    {
        public enum HighlightStyle { EdgeMarks, TintOnly }
        public HighlightStyle HoverStyle;
        public Button Control;
        public TextMeshProUGUI Label;
        public bool Primary;
        private Image image;
        private bool over,focus,down,disabled;
        private float highlight,press;

        private void OnEnable()
        {
            image=GetComponent<Image>();
            disabled=Control!=null && !Control.IsInteractable();
            image.SetVerticesDirty();
        }
        private void OnDisable()
        {
            over=focus=down=false;
            if(Label!=null)Label.rectTransform.anchoredPosition+=Vector2.up*(2*press);
            press=highlight=0;
        }
        public void OnPointerEnter(PointerEventData e)=>over=true;
        public void OnPointerExit(PointerEventData e){over=false;down=false;}
        public void OnPointerDown(PointerEventData e){if(e.button==PointerEventData.InputButton.Left)down=true;}
        public void OnPointerUp(PointerEventData e)=>down=false;
        public void OnSelect(BaseEventData e)=>focus=!(e is PointerEventData);
        public void OnDeselect(BaseEventData e)=>focus=false;
        public void OnUiUpdate(UiControllerBase controller,float deltaTime)
        {
            if(!isActiveAndEnabled || Control==null)return;
            bool off=!Control.IsInteractable();
            float target=!off && (over || focus)?1:0;
            float held=!off && down?1:0;
            if(off==disabled && target==highlight && held==press)return;
            disabled=off;
            float dt=CrownPreferences.Current.ReduceUiMotion || off?1:deltaTime;
            highlight=Mathf.MoveTowards(highlight,target,dt/.14f);
            float next=Mathf.MoveTowards(press,held,dt/.09f);
            if(Label!=null)Label.rectTransform.anchoredPosition+=Vector2.up*(2*(press-next));
            press=next;
            image.SetVerticesDirty();
        }

        public void ModifyMesh(VertexHelper mesh)
        {
            if(!enabled)return;
            var r=((RectTransform)transform).rect;
            if(r.width<12 || r.height<12)return;
            if(Control==null)
            {
                // Preserve the sliced frame and texture coordinates. Tint only its existing vertices.
                var source=GetComponent<Image>();
                bool progress=source.type==Image.Type.Filled;
                // Sample the solid center so the sprite's transparent rim cannot hide small fills.
                var centerUv=Vector2.zero;
                if(progress && source.overrideSprite!=null)
                {
                    var uv=UnityEngine.Sprites.DataUtility.GetOuterUV(source.overrideSprite);
                    centerUv=new Vector2(uv.x+uv.z,uv.y+uv.w)*.5f;
                }
                var vertex=UIVertex.simpleVert;
                for(int i=0;i<mesh.currentVertCount;i++)
                {
                    mesh.PopulateUIVertex(ref vertex,i);
                    if(progress)vertex.uv0=centerUv;
                    float f=.55f*Mathf.InverseLerp(r.yMin,r.yMax,vertex.position.y)
                        +.45f*Mathf.InverseLerp(r.xMax,r.xMin,vertex.position.x);
                    vertex.color=progress
                        ?Color.Lerp(new Color32(45,102,141,255),new Color32(134,186,209,255),Mathf.InverseLerp(r.yMin,r.yMax,vertex.position.y))
                        :(Color)vertex.color*Color.Lerp(new Color(.70f,.76f,.88f),new Color(1.55f,1.44f,1.31f),f);
                    mesh.SetUIVertex(vertex,i);
                }
                return;
            }
            mesh.Clear();
            float x=r.width>=100?6:2,y=r.height>=46?5:2;
            r.xMin+=x;r.xMax-=x;r.yMin+=y;r.yMax-=y;r.y-=press*2;
            Color tint=GetComponent<Image>().color;
            float t=1-(1-highlight)*(1-highlight);
            Color edge=Color.Lerp(Primary?new Color32(237,199,121,255):new Color32(181,154,99,255),new Color32(255,219,142,255),t);
            Color top=Color.Lerp(Primary?new Color32(41,102,152,255):new Color32(26,70,123,255),new Color32(50,109,159,255),t);
            Color mid=Color.Lerp(Primary?new Color32(21,69,118,255):new Color32(14,50,96,255),new Color32(21,62,112,255),t);
            Color bottom=Color.Lerp(new Color32(10,37,72,255),new Color32(10,42,79,255),t);
            if(disabled)
            {
                top=new Color32(59,70,82,255);mid=new Color32(44,52,64,255);bottom=new Color32(32,40,49,255);
                edge=new Color32(115,113,103,255);
            }
            float intensity=1-.12f*press;
            tint*=new Color(intensity,intensity,intensity,1);
            void Strip(float a,float b,float insetA,float insetB,Color ca,Color cb)
            {
                int n=mesh.currentVertCount;
                mesh.AddVert(new Vector2(r.xMin+insetA,a),ca*tint,Vector2.zero);
                mesh.AddVert(new Vector2(r.xMax-insetA,a),ca*tint,Vector2.zero);
                mesh.AddVert(new Vector2(r.xMax-insetB,b),cb*tint,Vector2.zero);
                mesh.AddVert(new Vector2(r.xMin+insetB,b),cb*tint,Vector2.zero);
                mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);
            }
            float hi=r.yMax,lo=r.yMin,center=r.center.y;
            Strip(hi,hi-4,4,0,edge,edge);
            Strip(hi-4,lo+4,0,0,edge,edge);
            Strip(lo+4,lo,0,4,edge,edge);
            Strip(hi-2,hi-4,4,2,Color.Lerp(top,Color.white,.26f),top);
            Strip(hi-4,center,2,2,top,mid);
            Strip(center,lo+4,2,2,mid,bottom);
            Strip(lo+4,lo+2,2,4,bottom,Color.Lerp(bottom,Color.black,.35f));
            if(t<=0 || HoverStyle==HighlightStyle.TintOnly)return;
            Color gold=new Color32(255,221,150,255);gold.a=t;
            for(int side=-1;side<=1;side+=2)
            {
                bool small=r.width<145;
                float d=small?2.5f:4;
                float cx=r.center.x+side*(r.width*.5f-(small?5:12));
                int n=mesh.currentVertCount;
                mesh.AddVert(new Vector2(cx+side*d,center),gold,Vector2.zero);
                mesh.AddVert(new Vector2(cx,center+d),gold,Vector2.zero);
                mesh.AddVert(new Vector2(cx-side*d,center),gold,Vector2.zero);
                mesh.AddVert(new Vector2(cx,center-d),gold,Vector2.zero);
                mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);
                if(small)continue;
                mesh.AddVert(new Vector2(cx-side*16,center),gold,Vector2.zero);
                mesh.AddTriangle(n+1,n+2,n+4);mesh.AddTriangle(n+2,n+3,n+4);
            }
        }
        public void ModifyMesh(Mesh mesh)
        {
            using var buffer=new VertexHelper();
            ModifyMesh(buffer);buffer.FillMesh(mesh);
        }
    }
}
